#Requires -Version 5.1
<#
.SYNOPSIS
  فحص صحة عميل RayatSecure (Lab Agent) وأدوات VMware — تشخيص سريع بلا تعديل.
.DESCRIPTION
  يقرأ حالة العميل والشبكة المعزولة والقوالب ويطبع تقريراً واضحاً.
  لا يغيّر أي إعداد ولا يشغّل أي جهاز — قراءة فقط.
.PARAMETER DataRoot
  مجلد بيانات العميل (افتراضي D:\RayatSecure-Labs).
.PARAMETER PublicHost
  اسم مضيف العميل (افتراضي من agent.json).
.EXAMPLE
  .\Check-AgentHealth.ps1 -DataRoot "D:\RayatSecure-Labs"
#>
param(
  [string]$DataRoot = 'D:\RayatSecure-Labs'
)

$ErrorActionPreference = 'Stop'
$ok = 0; $warn = 0; $fail = 0
function Pass($m) { Write-Host "  [OK]   $m" -ForegroundColor Green; $script:ok++ }
function Warn($m) { Write-Host "  [WARN] $m" -ForegroundColor Yellow; $script:warn++ }
function Fail($m) { Write-Host "  [FAIL] $m" -ForegroundColor Red; $script:fail++ }

Write-Host "`n═══ فحص صحة عميل RayatSecure ═══`n" -ForegroundColor Cyan

# 1) مجلد البيانات والإعدادات
Write-Host "1) مجلد البيانات" -ForegroundColor Cyan
$cfgPath = Join-Path $DataRoot 'agent.json'
if (Test-Path -LiteralPath $cfgPath) {
  Pass "agent.json موجود"
  try {
    $cfg = Get-Content -LiteralPath $cfgPath -Raw | ConvertFrom-Json
    Pass ("المنفذ: " + $cfg.port + " | الميزانية: " + $cfg.memoryBudgetMiB + "MiB | السعة: " + $cfg.maxSessions)
    if ([int]$cfg.memoryBudgetMiB -lt 2048) {
      Warn "الميزانية $($cfg.memoryBudgetMiB)MiB قد ترفض قالب كالي/أوبنتو (يحتاج 2048MiB) — أعد التهيئة بـ -MemoryBudgetMiB 4096"
    } else { Pass "الميزانية كافية لقالب 2048MiB" }
  } catch { Fail "agent.json غير صالح: $_" }
} else { Fail "agent.json غير موجود في $DataRoot — شغّل Initialize-LabAgent.ps1 أولاً" }

# 2) الشهادة الخاصة
Write-Host "`n2) الشهادة والمفاتيح" -ForegroundColor Cyan
if (Test-Path -LiteralPath (Join-Path $DataRoot 'agent.pfx')) { Pass "agent.pfx موجود" } else { Fail "agent.pfx مفقود" }
$ca = Join-Path $DataRoot 'RayatSecure-Lab-CA.crt'
if (Test-Path -LiteralPath $ca) {
  Pass "RayatSecure-Lab-CA.crt موجود (هذا وحده يُوزَّع)"
  try {
    $fp = (Get-FileHash -LiteralPath $ca -Algorithm SHA256).Hash
    Write-Host "         بصمة الشهادة العامة: $fp" -ForegroundColor DarkGray
  } catch {}
} else { Fail "RayatSecure-Lab-CA.crt مفقود" }

# 3) العميل يعمل؟
Write-Host "`n3) حالة العميل" -ForegroundColor Cyan
if ($cfg) {
  $port = [int]$cfg.port
  $proc = Get-Process -Name 'CyberLabs.LabAgent' -ErrorAction SilentlyContinue
  if ($proc) {
    Pass ("العميل يعمل (PID " + ($proc[0].Id) + ")")
    $mem = [math]::Round($proc[0].WorkingSet64 / 1MB, 1)
    Write-Host "         ذاكرة العميل: $mem MB" -ForegroundColor DarkGray
  } else { Fail "العميل غير مشغّل — شغّل Start-Agent.cmd" }

  $listen = netstat -ano | Select-String ":$port\s" | Select-String 'LISTENING'
  if ($listen) { Pass "المنفذ $port يستمع" } else { Fail "المنفذ $port لا يستمع" }
}

# 4) vmrun
Write-Host "`n4) أدوات VMware" -ForegroundColor Cyan
$vmrun = 'C:\Program Files (x86)\VMware\VMware Workstation\vmrun.exe'
if (cfg.PSObject.Properties.Name -contains 'vmrun' -and $cfg.vmrun) { $vmrun = $cfg.vmrun }
if (Test-Path -LiteralPath $vmrun) {
  Pass "vmrun موجود: $vmrun"
  try {
    $v = & $vmrun -T ws list 2>&1
    if ($LASTEXITCODE -eq 0) { Pass "vmrun يعمل" } else { Warn "vmrun يرد بخطأ (قد لا تكون هناك أجهزة)" }
  } catch { Warn "vmrun لم يستجب: $_" }
} else { Fail "vmrun غير موجود — ثبّت VMware Workstation 17" }

# 5) الشبكات المعزولة
Write-Host "`n5) الشبكات المعزولة" -ForegroundColor Cyan
if ($cfg.PSObject.Properties.Name -contains 'networks' -and $cfg.networks) {
  foreach ($n in $cfg.networks) {
    $nic = Get-NetAdapter -Name $n.interface -ErrorAction SilentlyContinue
    if ($nic -and $nic.Status -eq 'Up') {
      Pass ("$($n.name): $($n.interface) — $($n.subnet) — يعمل")
    } else {
      Fail ("$($n.name): $($n.interface) غير متاح أو متوقف")
    }
    $fw = @(Get-NetFirewallRule -DisplayName "RayatSecure-Labs-$($n.name)-*" -ErrorAction SilentlyContinue)
    if ($fw.Count -ge 3) { Pass ("$($n.name): $($fw.Count) قاعدة جدار حماية") } else { Warn ("$($n.name): قواعد الحماية ناقصة — أعد Install-VMnetPolicy.ps1") }
  }
} else { Warn "لا توجد شبكة معزولة مسجلة — شغّل Add-VMnetSlot.ps1" }

# 6) القوالب
Write-Host "`n6) القوالب المسجلة" -ForegroundColor Cyan
if ($cfg.PSObject.Properties.Name -contains 'templates' -and $cfg.templates) {
  foreach ($t in $cfg.templates) {
    $p = Join-Path $DataRoot $t.path
    if (Test-Path -LiteralPath $p) {
      Pass ("$($t.id): $($t.name) — $($t.memoryMiB)MiB — $($t.flagKeys -join ',')")
    } else {
      Fail ("$($t.id): الملف مفقود: $p")
    }
  }
} else { Warn "لا قوالب مسجلة — شغّل Register-Template.ps1" }

# 7) مساحة القرص
Write-Host "`n7) مساحة القرص" -ForegroundColor Cyan
try {
  $drive = (Get-Item -LiteralPath $DataRoot).PSDrive
  if ($drive) {
    $free = [math]::Round($drive.Free / 1GB, 1)
    $total = [math]::Round(($drive.Used + $drive.Free) / 1GB, 1)
    if ($free -ge 50) { Pass "مساحة حرة: $free GB من $total GB" }
    elseif ($free -ge 20) { Warn "مساحة حرة محدودة: $free GB — كل جلسة تحتاج 2-40GB" }
    else { Fail "مساحة حرة خطيرة: $free GB" }
  }
} catch { Warn "تعذّر قراءة مساحة القرص" }

# الخلاصة
Write-Host "`n═══ الخلاصة ═══" -ForegroundColor Cyan
Write-Host "  نجاح: $ok | تحذير: $warn | فشل: $fail" -ForegroundColor $(if ($fail -eq 0) { 'Green' } elseif ($fail -le 2) { 'Yellow' } else { 'Red' })
if ($fail -eq 0 -and $warn -eq 0) { Write-Host "`n  ✅ كل شيء سليم — العميل جاهز للطلاب`n" -ForegroundColor Green }
elseif ($fail -eq 0) { Write-Host "`n  ⚠ يعمل، لكن راجع التحذيرات قبل النشر`n" -ForegroundColor Yellow }
else { Write-Host "`n  ❌ هناك مشاكل — راجع الفشل أعلاه`n" -ForegroundColor Red }
exit ([Math]::Min($fail, 99))
