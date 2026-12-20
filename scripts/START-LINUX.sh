#!/bin/sh
# تشغيل مباشر RayatSecure على Linux/.NET — مكافئ لـ START-LOCAL.cmd / START-LAN.cmd
# الاستخدام:
#   ./START-LINUX.sh local     # مراجعة محلية http://127.0.0.1:5080
#   ./START-LINUX.sh lan PORT  # HTTPS على الشبكة ( needs cert في .local/lan.settings.json )
#   ./START-LINUX.sh cloud     # Railway/Render (يستخدم PORT و Volume)
set -eu
ROOT="$(cd "$(dirname "$0")" && pwd)"
MODE="${1:-local}"

# إزالة manifests قديمة تحتوي مسارات Windows المطلقة (تتعارض مع Linux)
find "$ROOT/runtime" -name "*.staticwebassets*.json" -delete 2>/dev/null || true

case "$MODE" in
  local)
    export ASPNETCORE_ENVIRONMENT=Development
    export ASPNETCORE_URLS="http://127.0.0.1:5080"
    echo "LOCAL REVIEW ONLY: http://localhost:5080"
    ;;
  lan)
    PORT="${2:-8443}"
    LAN_FILE="$ROOT/.local/lan.settings.json"
    if [ ! -f "$LAN_FILE" ]; then
      echo "يتطلب .local/lan.settings.json (شغّل scripts/setup-lan.ps1 -ServerName YOUR_IP أولاً)." >&2
      exit 1
    fi
    # استخراج كلمات المرور والإعدادات من ملف JSON
    CERT_PASS=$(grep -o '"CertificatePassword"[^,]*' "$LAN_FILE" | head -1 | sed 's/.*"CertificatePassword"[[:space:]]*:[[:space:]]*"//;s/".*//')
    export ASPNETCORE_ENVIRONMENT=Production
    export ASPNETCORE_URLS="https://0.0.0.0:${PORT}"
    export Kestrel__Certificates__Default__Path="$ROOT/.local/server.pfx"
    export Kestrel__Certificates__Default__Password="$CERT_PASS"
    export AllowedHosts="localhost;127.0.0.1"
    echo "HTTPS server: https://0.0.0.0:${PORT}"
    ;;
  cloud)
    DATA_ROOT="${RAILWAY_VOLUME_MOUNT_PATH:-${Cloud__DataRoot:-/var/data}}"
    case "$DATA_ROOT" in /*) ;; *) echo "CLOUD_VOLUME_PATH: مسار مطلق مطلوب." >&2; exit 1;; esac
    if [ "$DATA_ROOT" = '/' ] || ! mountpoint -q "$DATA_ROOT" 2>/dev/null; then
      echo "CLOUD_VOLUME_MISSING: ألحِق Volume بهذه الخدمة." >&2; exit 1
    fi
    export Cloud__DataRoot="$DATA_ROOT"
    export ASPNETCORE_URLS="http://0.0.0.0:${PORT:-10000}"
    for part in '' /control /storage /work /backups; do
      mkdir -p "$DATA_ROOT$part"
    done
    ;;
  *)
    echo "الاستخدام: $0 local | lan PORT | cloud" >&2
    exit 1
    ;;
esac

echo "شغّل التطبيق.Ctrl+C لإيقافه."
cd "$ROOT/runtime"
exec dotnet CyberLabs.Api.dll
