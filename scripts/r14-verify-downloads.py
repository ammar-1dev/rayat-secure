import io,json,zipfile,hashlib,re,sys
from pathlib import Path
import openpyxl
from pypdf import PdfReader
assert len(sys.argv)==2, 'Usage: python scripts/r14-verify-downloads.py HTTP_OUTPUT_DIRECTORY (requires openpyxl and pypdf)';Q=Path(sys.argv[1]);expected=json.loads((Q/'private-created-fixture.json').read_text());checks=[]
def ok(name,condition=True):
 assert condition,name
 checks.append(name)

def workbook(data,student_indices,individual=False):
 with zipfile.ZipFile(io.BytesIO(data)) as z:
  ok('XLSX contains no formulas, hyperlinks, macros or external relationships',all(b'<f>' not in z.read(n) and b'<f ' not in z.read(n) and b'TargetMode="External"' not in z.read(n) for n in z.namelist() if n.endswith(('.xml','.rels'))))
 wb=openpyxl.load_workbook(io.BytesIO(data));ok('XLSX worksheet count is guide plus selected students',len(wb.worksheets)==len(student_indices)+1)
 media=[]
 for sheet,index in zip(wb.worksheets[1:],student_indices):
  rows=list(sheet.values);text='\n'.join(str(c) for r in rows for c in r if c is not None);student=expected['students'][index]
  ok('student identity is present on its own sheet',student['fullName'] in text and student['universityId'] in text and student['username'] in text)
  for other in expected['students'][:2]:
   if other['id']!=student['id']:ok('student sheets do not contain another selected student identity',other['universityId'] not in text and other['username'] not in text)
  ok('student sheet is RTL with bounded printable settings',sheet.sheet_view.rightToLeft and sheet.page_setup.fitToWidth==1)
  attempts=[a for a in expected['expectedAttempts'] if a['studentIndex']==index]
  # Each question and every displayed choice must appear, in exact order, once per included attempt.
  questions=[q for a in attempts for q in a['questions']]
  question_rows=[(rn,r) for rn,r in enumerate(rows) if r[0] is not None and re.match(r'^السؤال \d+$',str(r[0]))]
  ok('XLSX has every selected attempt question, no hidden-bank expansion',len(question_rows)==len(questions))
  for n,((rn,r),q) in enumerate(zip(question_rows,questions)):
   ok('XLSX question text and possible raw grade match saved attempt',r[1]==q['text'] and r[3]==q['weight'])
   end=question_rows[n+1][0] if n+1<len(question_rows) else len(rows)
   section=rows[rn+1:end];opts=[x for x in section if x[0] is not None and str(x[0]).isdigit()]
   ok('XLSX option text sequence is exactly what the student saw',[x[1] for x in opts]==[o['text'] for o in q['options']])
   ok('XLSX selections and correctness keys match saved snapshot',all((x[2]=='اختاره')==o['selected'] and (x[3]=='صحيح معتمد')==o['correct'] for x,o in zip(opts,q['options'])))
   selected={o['id'] for o in q['options'] if o['selected']};correct={o['id'] for o in q['options'] if o['correct']};grade=next(x for x in section if x[0]=='نتيجة الإجابة')
   ok('XLSX per-question earned raw grade is exact',grade[3]==(q['weight'] if selected==correct else 0))
  ok('each question/option image occurrence is embedded, not linked',len(sheet._images)==2*len(attempts))
  for a in attempts:
   ok('XLSX preserves the saved attempt points and percentage',any(r[0]=='نقاط المحاولة المحفوظة' and r[1]==a['points'] and r[3]==a['percentage'] for r in rows))
  media+=sheet._images
 with zipfile.ZipFile(io.BytesIO(data)) as z:ok('identical image binary is shared rather than multiplied per question',len([n for n in z.namelist() if n.startswith('xl/media/')])==1)
 return wb

def pdf(data,student_indices):
 p=PdfReader(io.BytesIO(data));texts=[page.extract_text() for page in p.pages];alltext='\n'.join(texts)
 ok('PDF is non-encrypted and contains actual pages',not p.is_encrypted and len(p.pages)>=len(student_indices))
 import unicodedata
 normal=unicodedata.normalize('NFKC',alltext)
 ok('PDF retains actual Arabic glyph text without replacement boxes',sum('\u0600'<=c<='\u06ff' for c in normal)>100 and '\ufffd' not in normal and '\u25a1' not in normal)
 ok('PDF fonts are embedded IBM Arabic programs, not OS or placeholder fallback',all('IBMPlexSansArabic' in str(obj.get_object().get('/BaseFont','')) for page in p.pages for obj in page['/Resources'].get('/Font',{}).get_object().values()))
 for index in student_indices:
  student=expected['students'][index];marker='ARCHIVE_STUDENT_'+chr(65+index)
  pages=[i for i,t in enumerate(texts) if marker in t]
  ok('PDF contains selected student marker and university ID',pages and student['universityId'] in alltext)
  for other in range(2):
   if other!=index:
    othermarker='ARCHIVE_STUDENT_'+chr(65+other)
    ok('different students never start on the same PDF page',all(othermarker not in texts[i] for i in pages))
    if other not in student_indices:ok('individual PDF contains no other student identity',othermarker not in alltext)
  attempts=[a for a in expected['expectedAttempts'] if a['studentIndex']==index]
  for q in [q for a in attempts for q in a['questions']]:
   ok('PDF has each actual question marker',q['text'].split()[0] in alltext)
   for o in q['options']:ok('PDF has every displayed option text',o['text'] in alltext)
 images=sum(len(page.images) for page in p.pages);ok('PDF embeds actual question/option raster images',images>=2*sum(1 for a in expected['expectedAttempts'] if a['studentIndex'] in student_indices))
 embedded=0
 for page in p.pages:
  for obj in page['/Resources'].get('/Font',{}).get_object().values():
   font=obj.get_object();fonts=[font]+[f.get_object() for f in font.get('/DescendantFonts',[])];embedded+=sum(1 for f in fonts if '/FontDescriptor' in f and any(key in f['/FontDescriptor'] for key in ['/FontFile','/FontFile2','/FontFile3']))
 ok('PDF has embedded font programs for offline Arabic display',embedded>0)
 return len(p.pages)

wb=openpyxl.load_workbook(Q/'students-selected.xlsx');sh=wb.active;heads=[c.value for c in sh[5]];ok('table column order matches selected username/universityID/name/year',heads==['اسم المستخدم','الرقم الجامعي','اسم الطالب','السنة']);ok('table IDs are text cells and preserve leading zeros',all(row[1].data_type=='s' and row[1].value.startswith('000') for row in list(sh.iter_rows(min_row=6,max_row=8))));ok('table numeric year column stays numeric in its selected position',all(row[3].data_type=='n' for row in sh.iter_rows(min_row=6,max_row=8)))
workbook((Q/'exam-combined.xlsx').read_bytes(),[0,1]);pages=pdf((Q/'exam-combined.pdf').read_bytes(),[0,1]);
for name,ext,validate in [('exam-individual-pdf.zip','pdf',pdf),('exam-individual-xlsx.zip','xlsx',workbook)]:
 with zipfile.ZipFile(Q/name) as z:
  ok('ZIP has two opaque student files plus manifest and readme',sorted(z.namelist())==sorted(['student-0001.'+ext,'student-0002.'+ext,'MANIFEST.json','README-AR.txt']))
  manifest=json.loads(z.read('MANIFEST.json'))
  for i,entry in enumerate(manifest['files']):
   data=z.read(entry['file']);ok('ZIP manifest size and SHA256 verify against actual nested file',len(data)==entry['bytes'] and hashlib.sha256(data).hexdigest()==entry['sha256']);validate(data,[i],True) if ext=='xlsx' else validate(data,[i])
summary={'status':'PASS','checks':len(checks),'assertions':checks,'combinedPdfPages':pages,'formats':'real OpenXML workbook content, nested ZIP streams, PDF text/images/font programs','source':'saved actual HTTP submission snapshots, not current lab definitions','notClaimed':['PDF/A certification','native Windows Excel/Adobe Reader UI','digital signature']}
(Q/'export-content-proof.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2));print(json.dumps({k:v for k,v in summary.items() if k!='assertions'},ensure_ascii=False,indent=2))
