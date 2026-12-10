"""Generate only the R16 supplement. Original complete R15 HTML/DOCX are not overwritten.
Developer dependencies: markdown2 and python-docx; no runtime config is read.
"""
from pathlib import Path
import html,re
import markdown2
from docx import Document
from docx.shared import Pt,Inches
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
ROOT=Path(__file__).resolve().parents[1]
chapters=[ROOT/'START-HERE-AR.md',ROOT/'docs/FULL-WINDOWS-PACKAGE-AR.md',ROOT/'docs/SHARED-CATALOG-AR.md',ROOT/'docs/SHARED-NATIVE-ACCEPTANCE-AR.md']
css='*{box-sizing:border-box}body{margin:0;background:#f2f6f3;color:#17392e;font:16px/1.95 Tahoma,Arial,sans-serif}header{padding:36px max(20px,6vw);background:#173f32;color:white}header h1{color:white;font-size:30px}main{max-width:1100px;margin:auto;padding:20px}section{background:white;border:1px solid #d8e4dc;border-radius:11px;padding:26px;margin-bottom:22px}h1,h2,h3{line-height:1.55;color:#15533e}h2{border-bottom:1px solid #dae5dd;padding-bottom:9px}p,li{overflow-wrap:anywhere}a{color:#16704f}header a{color:#c0e4d1}pre{direction:ltr;text-align:left;overflow:auto;background:#102d23;color:#ecfff0;padding:16px;border-radius:7px;font:13px/1.7 Consolas,monospace}code{direction:ltr;unicode-bidi:embed;font-family:Consolas,monospace}table{border-collapse:collapse;display:block;width:100%;overflow-x:auto}td,th{border:1px solid #d7e3da;padding:10px;text-align:right;vertical-align:top}th{background:#eef5ef}blockquote{margin:16px 0;border-right:4px solid #b07b28;background:#fff5dd;padding:10px 16px}@media(max-width:600px){main{padding:8px}section{padding:16px}body{font-size:14px}header h1{font-size:24px}}@media print{body{background:white}header{background:white;color:black}header h1{color:black}main{max-width:none;padding:0}section{border:0;page-break-before:always}pre{white-space:pre-wrap;background:#eee;color:black}table{display:table}}'
body=''.join('<section>'+markdown2.markdown(p.read_text(encoding='utf-8-sig'),extras=['tables','fenced-code-blocks'])+'</section>' for p in chapters)
(ROOT/'docs/R16-Update-Guide-AR.html').write_text('<!doctype html><html lang="ar" dir="rtl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>CyberLabs R16 — تحديث النسخة الكاملة R15</title><style>'+css+'</style></head><body><header><h1>التعديل الأخير على نسخة R15 الكاملة الأصلية</h1><p>ملحق R16 • الدمج والحفظ والبنك المشترك والقبول • <a href="CyberLabs-Guide-AR.html">الدليل الشامل الأصلي R15 محفوظ هنا</a></p></header><main>'+body+'</main></body></html>',encoding='utf-8')
doc=Document();sec=doc.sections[0];sec.top_margin=sec.bottom_margin=Inches(.7);doc.styles['Normal'].font.name='Arial';doc.styles['Normal'].font.size=Pt(11);sec.header.paragraphs[0].text='CYBERLABS — R16 SUPPLEMENT TO COMPLETE ORIGINAL R15'
def rtl(p):
 b=OxmlElement('w:bidi');p._p.get_or_add_pPr().append(b)
 for run in p.runs:
  f=OxmlElement('w:rFonts');f.set(qn('w:cs'),'Arial');run._r.get_or_add_rPr().append(f)
def add(text,level=None,code=False):
 text=re.sub(r'\*\*([^*]+)\*\*',r'\1',text).replace('`','');p=doc.add_heading(text,level) if level is not None else doc.add_paragraph(text)
 if code:
  for run in p.runs:run.font.name='Consolas';run.font.size=Pt(9)
 else:rtl(p)
add('ملحق R16 — تحديث نسخة R15 الكاملة',0);add('الدليل الأساسي الكامل Word محفوظ دون تغيير في CyberLabs-Operations-AR.docx. هذا الملحق يشرح التعديل الجديد ولا يستبدل الفصول السابقة.')
for index,path in enumerate(chapters):
 if index:doc.add_page_break()
 lines=path.read_text(encoding='utf-8-sig').splitlines();i=0;code=False
 while i<len(lines):
  line=lines[i]
  if line.startswith('```'):code=not code;i+=1;continue
  if not line.strip():i+=1;continue
  if not code and line.startswith('|'):
   rows=[]
   while i<len(lines) and lines[i].startswith('|'):
    if not re.fullmatch(r'[| :\-]+',lines[i]):rows.append([c.strip().replace('`','').replace('**','') for c in lines[i].strip('|').split('|')])
    i+=1
   if rows:
    table=doc.add_table(rows=0,cols=len(rows[0]));table.style='Light Shading Accent 1';b=OxmlElement('w:bidiVisual');table._tbl.tblPr.append(b)
    for row in rows:
     for cell,text in zip(table.add_row().cells,row):cell.text=text;rtl(cell.paragraphs[0])
   continue
  m=re.match(r'^(#{1,4}) (.+)',line)
  add(m.group(2),min(3,len(m.group(1)))) if m and not code else add(line.lstrip('> '),code=code)
  i+=1
sec.footer.paragraphs[0].text='Full file set; software tests passed. Native Windows/VMware deployment acceptance remains required.'
doc.save(ROOT/'docs/R16-Update-Operations-AR.docx')
print('R16 supplement generated. Original complete R15 HTML and DOCX untouched.')
