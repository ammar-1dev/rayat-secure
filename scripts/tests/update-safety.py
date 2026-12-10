from pathlib import Path
import hashlib,json,os,shutil,subprocess,tempfile
R=Path(__file__).resolve().parents[2];work=Path(tempfile.mkdtemp(prefix='cyberlabs-update-mock-'));checks=[]
if os.name!='posix': raise SystemExit('Optional Linux CI harness; does not certify native Windows behavior.')
PWSH=shutil.which('pwsh')
if not PWSH: raise SystemExit('PowerShell 7 (pwsh) is needed for this optional mock test only.')
common=(R/'scripts/common.ps1').read_text(encoding='utf-8-sig')+'\nfunction Protect-Directory([string]$Path) { if (!(Test-Path -LiteralPath $Path)) { throw "Missing mock directory" } }\nfunction Read-Host([string]$Prompt) { if ($Prompt -like "*LEGACY_UNENCRYPTED*") { return "LEGACY_UNENCRYPTED" }; throw "Mock confirmation denied" }\n'
backup=r'''param([string]$Destination,[switch]$ConfirmStopped)
$ErrorActionPreference='Stop'
if (!$ConfirmStopped) { throw 'Missing maintenance flag' }
New-Item -ItemType Directory -Path $Destination | Out-Null
[IO.File]::WriteAllText((Join-Path $Destination 'database.dump'),'MOCK DUMP - not a database backup')
Copy-Item (Join-Path (Split-Path $PSScriptRoot -Parent) 'runtime/appsettings.Local.json') $Destination
$files=@(Get-ChildItem -LiteralPath $Destination -File | ForEach-Object {@{Path=$_.Name;Bytes=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
@{Format=2;Files=$files} | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $Destination 'manifest.json') -Encoding UTF8
'''
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def case(name,mode='good'):
 root=work/name;root.mkdir();src=root/'package';target=root/'existing';fake=root/'fake-bin';fake.mkdir();(src/'scripts').mkdir(parents=True);(src/'runtime').mkdir();(target/'scripts').mkdir(parents=True);(target/'runtime').mkdir();(target/'.local/storage').mkdir(parents=True)
 (src/'scripts/common.ps1').write_text(common);(src/'scripts/apply-update.ps1').write_bytes((R/'scripts/apply-update.ps1').read_bytes());(src/'scripts/upgrade.ps1').write_text('# update mock entry');(src/'runtime/CyberLabs.Api.dll').write_text('NEW R15 mock code');(src/'README.md').write_text('new docs')
 (target/'scripts/backup.ps1').write_text(backup);(target/'runtime/CyberLabs.Api.dll').write_text('OLD R14 mock code');config=target/'runtime/appsettings.Local.json';config.write_text(json.dumps({'Jwt':{'Key':'UNCHANGED_TEST_KEY'},'Storage':{'Root':str(target/'.local/storage')},'Name':'بيانات عربية'},ensure_ascii=False));media=target/'.local/storage/keep.bin';media.write_bytes(b'KEEP MEDIA');original=sha(config)
 fakeexe=fake/'dotnet';fakeexe.write_text('#!/bin/sh\n[ "$2" = "--migrate" ] || exit 33\n[ -f "CyberLabs.Api.dll" ] || exit 34\necho called >> "$REVIEW04_CALL_LOG"\n[ "$REVIEW04_FAKE_FAIL" = "1" ] && exit 9\nexit 0\n');fakeexe.chmod(0o755)
 entries=[sha(f)+'  '+f.relative_to(src).as_posix() for f in sorted(src.rglob('*')) if f.is_file()];manifest=src/'MANIFEST.sha256';manifest.write_text('\n'.join(entries)+'\n')
 env=os.environ.copy();env['PATH']=str(fake)+':'+env['PATH'];env['REVIEW04_CALL_LOG']=str(root/'migration-called.txt')
 if mode=='tamper':(src/'runtime/CyberLabs.Api.dll').write_text('TAMPERED')
 if mode=='path':manifest.write_text('0'*64+'  ../outside\n')
 if mode=='override':env['ConnectionStrings__Database']='TEST OVERRIDE MUST NOT BE USED'
 if mode=='badbackup':(target/'scripts/backup.ps1').write_text(backup+'\n[IO.File]::WriteAllText((Join-Path $Destination "database.dump"),"tampered after manifest")\n')
 if mode=='migration':env['REVIEW04_FAKE_FAIL']='1'
 if mode=='symlink':(target/'runtime/CyberLabs.Api.dll').unlink();outside=root/'outside.dll';outside.write_text('OUTSIDE');(target/'runtime/CyberLabs.Api.dll').symlink_to(outside)
 cmd=[PWSH,'-NoProfile','-NonInteractive','-File',str(src/'scripts/apply-update.ps1'),'-ExistingRoot',str(target)]
 if mode!='confirm':cmd+=['-ConfirmStopped']
 result=subprocess.run(cmd,env=env,text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT);(root/'result.log').write_text(result.stdout)
 assert sha(config)==original and media.read_bytes()==b'KEEP MEDIA',name+' private state changed'
 if mode=='good':
  assert result.returncode==0,result.stdout
  assert (target/'runtime/CyberLabs.Api.dll').read_text()=='NEW R15 mock code'
  backups=list((target/'backups').glob('before-RayatSecure-R15-*'));assert len(backups)==1
  assert (backups[0]/'application-files-before-update/runtime/CyberLabs.Api.dll').read_text()=='OLD R14 mock code'
  assert (root/'migration-called.txt').read_text().strip()=='called'
 else:
  assert result.returncode!=0,name+' should fail'
  if mode!='migration':assert not(root/'migration-called.txt').exists(),name+' unexpectedly migrated'
  if mode not in ['symlink','migration']:assert (target/'runtime/CyberLabs.Api.dll').read_text()=='OLD R14 mock code',name+' changed code before preflight passed'
  if mode=='symlink':assert outside.read_text()=='OUTSIDE'
  if mode=='migration':assert list((target/'backups').glob('before-RayatSecure-R15-*/application-files-before-update/runtime/CyberLabs.Api.dll'))
 checks.append(name);print('PASS',name)
for name,mode in [('reject_without_maintenance_confirmation','confirm'),('reject_tampered_release','tamper'),('reject_parent_traversal','path'),('reject_environment_config_override','override'),('reject_bad_backup_manifest','badbackup'),('reject_symlink_target','symlink'),('successful_update_preserves_config_media_and_rollback_code','good'),('migration_failure_retains_recovery_material','migration')]:case(name,mode)
report={'passed':len(checks),'cases':checks,'native_database_dotnet_and_windows_acl':'MOCKED; not a Windows PowerShell 5.1 acceptance test','configuration_and_storage_preserved':True}
(work/'update-script-tests.json').write_text(json.dumps(report,indent=2))

print("Mock test evidence directory:",work)
