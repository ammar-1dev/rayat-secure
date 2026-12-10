#!/usr/bin/env python3
"""
فحص علامة RayatSecure — يفشل إن ظهر اسم قديم في أي واجهة مبنية.
يُشغَّل قبل كل تسليم:  python scripts/verify-rayat-brand.py
"""
import pathlib, re, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
BUILDS = [ROOT/'frontend/dist', ROOT/'runtime/wwwroot', ROOT/'backend/src/CyberLabs.Api/wwwroot']
# العناصر المسموح بقاؤها (عقود تقنية وامتدادات ملفات — لا تظهر كاسم علامة)
ALLOWED = ('rayatlab', 'RayatSecure-Connect', 'X-RayatSecure-Tab', 'RayatSecure_READY', 'RayatSecureRT1',
           'rayat_theme', 'rayat.json', 'RayatSecure Arabic', 'rayat-core', 'rayat-network',
           'rayat-mark', 'rayat-logo', 'welcome-', '.vg-', 'rayat_')

fail = 0
for build in BUILDS:
    if not build.exists():
        print(f'⚠  {build} غير موجود — تخطٍ'); continue
    index = build/'index.html'
    html = index.read_text(encoding='utf-8') if index.exists() else ''
    m = re.search(r'<title>([^<]*)</title>', html)
    title = m.group(1) if m else '?'
    ok = 'RayatSecure' in title and 'RayatSecure' not in html
    print(f'{"✅" if ok else "❌"} {build.relative_to(ROOT)}/index.html → {title}')
    if not ok: fail += 1
    # افحص حزم JS
    for js in (build/'assets').glob('*.js'):
        s = js.read_text(encoding='utf-8', errors='ignore')
        for hit in re.finditer(r'RayatSecure[A-Za-z]*', s):
            frag = hit.group(0)
            if any(a in s[max(0,hit.start()-40):hit.end()+40] for a in ALLOWED): continue
            print(f'❌ {js.name}: اسم قديم «{frag}» ظاهر في النص')
            fail += 1

print('\n' + ('✅ كل الواجهات تحمل RayatSecure' if fail == 0 else f'❌ {fail} مشكلة'))
sys.exit(1 if fail else 0)
