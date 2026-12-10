#!/usr/bin/env python3
"""Run locally on the dedicated Linux worker, NOT on Windows and NEVER with student-uploaded input.
Creates an immutable example Compose template; does not expose a target or start student sessions.
"""
from pathlib import Path
import argparse,json,subprocess,sys,shutil,os
p=argparse.ArgumentParser();p.add_argument('--template-root',required=True);p.add_argument('--source',required=True,help='Shipped samples/managed-web/app.py');a=p.parse_args()
if not sys.platform.startswith('linux'):raise SystemExit('Use the approved Linux Docker worker VM.')
root=Path(a.template_root).resolve();root.mkdir(parents=True,exist_ok=True);target=root/'demo-files-v1'
if target.exists():raise SystemExit('Template already exists; versioned approvals are never overwritten.')
subprocess.run(['docker','pull','python:3.12-alpine'],check=True)
image=subprocess.check_output(['docker','image','inspect','--format','{{.Id}}','python:3.12-alpine'],text=True).strip()
assert len(image)==71 and image.startswith('sha256:')
target.mkdir();shutil.copyfile(a.source,target/'app.py')
compose={'services':{'web':{'image':image,'user':'10001:10001','command':['python','/app/app.py'],'read_only':True,'tmpfs':['/tmp:rw,noexec,nosuid,size=8m'],'volumes':[{'type':'bind','source':'./app.py','target':'/app/app.py','read_only':True}],'environment':{'PYTHONDONTWRITEBYTECODE':'1'}}}}
(target/'compose.json').write_text(json.dumps(compose,indent=2));(target/'app.py').chmod(0o444)
print('Created',target/'compose.json');print('Image pinned to local immutable ID:',image)
print('Approve the entire folder hash with CyberLabs.LabAgent --hash-template, register Docker template: webService=web, webPort=8080, tcpPorts=[8080], memoryMiB=256, healthPath=/health, healthContains=RayatSecure_READY, flagKeys=[USER,ROOT].')
