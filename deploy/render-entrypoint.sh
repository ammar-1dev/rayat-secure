#!/bin/sh
# مشترك لـRailway/Render: مسار Volume الحقيقي أولاً. لا رجوع إلى تخزين زائل.
set -eu
umask 077
DATA_ROOT="${RAILWAY_VOLUME_MOUNT_PATH:-${Cloud__DataRoot:-/var/data}}"
case "$DATA_ROOT" in /*) ;; *) echo 'CLOUD_VOLUME_PATH: absolute mount path required.' >&2; exit 1;; esac
if [ "$DATA_ROOT" = '/' ] || ! mountpoint -q "$DATA_ROOT"; then
 echo 'CLOUD_VOLUME_MISSING: attach a Volume to THIS application service. Never use ephemeral /tmp as a fallback.' >&2
 exit 1
fi
export Cloud__DataRoot="$DATA_ROOT"
case "${PORT:-10000}" in *[!0-9]*|'') echo 'Invalid PORT' >&2; exit 1;; esac
export ASPNETCORE_URLS="http://0.0.0.0:${PORT:-10000}"
for part in '' /control /storage /work /backups; do
 path="${DATA_ROOT}${part}"
 if [ -L "$path" ]; then echo 'CLOUD_VOLUME_LINK: linked control/storage directories refused.' >&2; exit 1; fi
 mkdir -p "$path"
 chown app:app "$path"
 chmod 700 "$path"
done
# env يأتي من Railway؛ gosu يخفض صلاحيات الموقع بعد تجهيز مجلدات القرص فقط.
exec gosu app dotnet /app/CyberLabs.Api.dll
