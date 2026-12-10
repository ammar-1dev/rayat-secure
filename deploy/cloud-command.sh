#!/bin/sh
# يستعمل من SSH الخاص بالمشغل، وليس من متصفح الطالب. لا يجري نسخاً آلياً أو حذفاً دورياً.
set -eu
cd /app
case "${1:-}" in maintenance-on|maintenance-off|export) ;;
 *) echo 'Usage: cloud-command.sh maintenance-on|export|maintenance-off' >&2; exit 1;; esac
if [ "$(id -u)" = '0' ]; then
 exec gosu app dotnet /app/transfer/CyberLabs.Transfer.dll "$1"
else
 exec dotnet /app/transfer/CyberLabs.Transfer.dll "$1"
fi
