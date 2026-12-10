"""Create a separate Arabic-annotated edition from a clean release tree.
Usage: python scripts/make-explained.py SOURCE NEW_DESTINATION
Never run this over an installed application's runtime or private data.
"""
from pathlib import Path
import csv, hashlib, json, os, re, shutil, sys

EXCLUDE={'.git','.local','.vault','bin','obj','node_modules','dist','test-results','backups','.cache','coverage','.vite','__pycache__'}
MARK='شرح عربي للملف — CyberLabs 0.7.0'

def inventory(root):
    result=[]
    for base,dirs,names in os.walk(root):
        dirs[:]=[d for d in dirs if d not in EXCLUDE]
        for name in names:
            p=Path(base)/name
            if p.is_symlink():raise ValueError('Symlinks are not release files')
            if name=='appsettings.Local.json' or name.endswith(('.pfx','.dump','.age','.rayat','.rar','.key','.log')) or name in {'transfer-key.txt','cloud-secrets.txt'}:raise ValueError('Private/runtime file found; use a clean distribution')
            if name.endswith('.tsbuildinfo'):continue
            result.append(p.relative_to(root).as_posix())
    return sorted(result)

def facts(root,path):
    p=root/path
    if p.stat().st_size>600000 or path.startswith('runtime/') or '/wwwroot/' in path:return []
    try:text=p.read_text(encoding='utf-8-sig')
    except (UnicodeError,OSError):return []
    result=[]
    if p.suffix=='.cs':
        names=re.findall(r'\b(?:class|record|enum|interface)\s+([A-Za-z_]\w*)',text)
        deps=re.findall(r'^using ([\w.]+);',text,re.M)
        if names:result.append('تعريفات مسماة: '+', '.join(dict.fromkeys(names))[:1800]+'.')
        if deps:result.append('مساحات الأسماء المباشرة: '+', '.join(dict.fromkeys(deps))+'. ارجع إلى المشروع والمراجع لمعرفة التبعية الفعلية.')
    elif p.suffix in {'.ts','.tsx','.mjs'}:
        imports=re.findall(r'from\s+[\'"]([^\'"]+)',text)
        names=re.findall(r'\bfunction\s+([A-Za-z_$][\w$]*)',text)
        if imports:result.append('استيرادات مباشرة: '+', '.join(dict.fromkeys(imports))+'. المسارات النسبية داخل الواجهة؛ أسماء الحزم في package.json.')
        if names:result.append('دوال مسماة تسهّل البحث: '+', '.join(dict.fromkeys(names))[:1800]+'.')
    elif p.suffix=='.ps1':
        names=re.findall(r'function\s+([\w-]+)',text,re.I)
        if names:result.append('دوال السكربت: '+', '.join(dict.fromkeys(names))+'.')
        result.append('ينفذ على Windows من غلاف CMD المقصود. القراءة/الكتابة تخص حساب التشغيل؛ لا تنسخ إعداداته السرية إلى الدعم.')
    elif p.suffix=='.json':
        try:
            value=json.loads(text)
            if isinstance(value,dict):result.append('المفاتيح العليا، دون نسخ قيمها: '+', '.join(list(value)[:45])+'. JSON لا يقبل تعليقات؛ عدّل القيم المقصودة فقط بأداة تحقق.')
        except ValueError:pass
    elif p.suffix in {'.csproj','.props'}:
        refs=re.findall(r'(?:ProjectReference|PackageReference)\s+Include="([^"]+)"',text)
        if refs:result.append('مراجع المشروع/الحزم: '+', '.join(refs)+'. تحديث NuGet يتطلب مراجعة lockfile وإعادة الاختبارات.')
    return result

def annotation(path,lines,original):
    # Generated runtime, third-party bytes, references and docs remain untouched.
    if path.startswith(('runtime/','tools/','docs/')) or '/wwwroot/' in path or '/public/' in path:return None
    p=Path(path);suffix=p.suffix.lower();bom=b'\xef\xbb\xbf' if original.startswith(b'\xef\xbb\xbf') else b''
    try:text=original[len(bom):].decode('utf-8')
    except UnicodeError:return None
    newline='\r\n' if '\r\n' in text else '\n';lines=[MARK]+lines
    style=None
    if suffix in {'.cs','.ts','.tsx','.mjs','.js','.css'}:style='block'
    elif suffix in {'.ps1','.py','.sh'} or p.name in {'Dockerfile','.gitignore','.dockerignore'}:style='hash'
    elif suffix=='.cmd':style='cmd'
    elif suffix in {'.csproj','.props','.xml'}:style='xml'
    elif suffix=='.html' and path.startswith('frontend/'):style='xml'
    elif suffix=='.sql':style='sql'
    if style is None:return None
    if style=='block':header='/*'+newline+newline.join(' * '+s.replace('*/','* /') for s in lines)+newline+' */'+newline
    elif style=='xml':header='<!--'+newline+newline.join(s.replace('--','—') for s in lines)+newline+'-->'+newline
    elif style=='cmd':header=newline.join('@REM '+re.sub(r'[&|<>^()%!]',' ',s) for s in lines)+newline
    else:header=newline.join(('# ' if style=='hash' else '-- ')+s for s in lines)+newline
    offset=0
    if text.startswith('#!') or text.startswith('@charset'):offset=text.find('\n')+1
    elif text.startswith('<?xml'):offset=text.find('?>')+2
    elif text.lower().startswith('<!doctype'):offset=text.find('>')+1
    added=header.encode();prefix=bom+text[:offset].encode();result=prefix+added+text[offset:].encode()
    return result,len(prefix),len(added)

def main():
    if len(sys.argv)!=3:raise SystemExit('Usage: make-explained.py SOURCE NEW_DESTINATION')
    root=Path(sys.argv[1]).resolve();dest=Path(sys.argv[2]).resolve()
    if dest.exists() or root==dest or root in dest.parents:raise SystemExit('Use a new, separate destination')
    if not (root/'docs/FILE-INVENTORY.csv').is_file():raise SystemExit('Generate the release file inventory first')
    paths=inventory(root)
    with (root/'docs/FILE-INVENTORY.csv').open(encoding='utf-8-sig',newline='') as f:lookup={row[0]:row[1:] for row in list(csv.reader(f))[1:]}
    # Self-explanatory generated inventory/manifest files may be excluded by the guide generator.
    generated={'MANIFEST.sha256','docs/FILE-INVENTORY.csv','docs/FILE-GUIDE-AR.md','docs/CyberLabs-Guide-AR.html','docs/CyberLabs-Operations-AR.docx'}
    missing=[p for p in paths if p not in lookup and p not in generated]
    if missing:raise SystemExit('Missing individual descriptions: '+', '.join(missing))
    dest.mkdir(parents=True);notes=dest/'docs/annotations';notes.mkdir(parents=True);mapping=[];changes=[]
    for i,path in enumerate(paths,1):
        source=root/path;target=dest/path;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,target)
        typ,what,why,edit=lookup.get(path,('دليل/بصمة مولدة','ملف الجرد أو دليل التشغيل أو بصمات الإصدار المولدة.','ربط الملفات الفعلية بشرحها والتحقق منها.','أعد التوليد بعد تعديل المصدر؛ لا تغير بصمة ملف لتخفي تغييره.'))
        extra=facts(root,path);lines=['المسار: '+path,'المحتوى: '+what,'سبب الوجود: '+why,'التعديل/التشغيل: '+edit]+extra
        data=source.read_bytes();answer=annotation(path,lines,data)
        if answer:
            annotated,offset,length=answer;target.write_bytes(annotated)
            assert annotated[:offset]+annotated[offset+length:]==data
            changes.append({'path':path,'offset':offset,'length':length,'originalSha256':hashlib.sha256(data).hexdigest(),'explainedSha256':hashlib.sha256(annotated).hexdigest()})
        note=f'docs/annotations/{i:04d}.md';mapping.append([path,note,typ])
        text='# شرح الملف: `'+path+'`\n\n**النوع:** '+typ+'\n\n## ماذا يحتوي؟\n\n'+what+'\n\n## لماذا يوجد؟ وما علاقته بالنظام؟\n\n'+why+'\n\n## متى أعدّله أو أشغّله؟\n\n'+edit+'\n\n'
        if extra:text+='## مفاتيح القراءة من النص الفعلي\n\n'+'\n'.join('- '+x for x in extra)+'\n\n'
        text+='## حدود التعامل\n\n'+('أضيف تعليق عربي في المصدر مع إبقاء الشفرة الأصلية كما هي؛ إعادة بناء النسخة المشروحة اختُبرت منفصلة.\n' if answer else 'لم نحقن تعليقًا في هذا الملف. قد يكون JSON أو ناتجًا مولدًا أو ثنائيًا أو وثيقة/رخصة أصلية؛ الشرح هنا يحافظ على سلامة صيغته وحقوقه.\n')
        text+='\nلا تضع بيانات تشغيل أو كلمات مرور في المصدر. الاختبارات على بيئة صناعية فقط؛ النسخ والتحديث وفق الدليل الخاص بهما، لا بحذف ملفات غير مألوفة.\n'
        (dest/note).write_text(text)
    with (dest/'docs/ANNOTATIONS-INDEX.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['ملف الأساس','ملاحظة الشرح','النوع']);w.writerows(mapping)
    (dest/'docs/EXPLANATION-COVERAGE.json').write_text(json.dumps({'release':'0.7.0','baseFilesExplainedExternally':len(paths),'commentedSourceFiles':len(changes),'scope':'Every base distribution file; generated annotation notes are not recursively annotated','reversibleCommentInsertions':changes},ensure_ascii=False,indent=2))
    (dest/'EDITION.json').write_text(json.dumps({'release':'0.7.0','edition':'Explained','runtime':'Same bytes as Execution; additional Arabic comments and external notes'},indent=2))
    print('Explained edition created:',len(paths),'individual external notes;',len(changes),'reversible source comment insertions.')

if __name__=='__main__':main()
