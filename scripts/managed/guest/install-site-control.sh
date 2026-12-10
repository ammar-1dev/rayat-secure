#!/bin/sh
# Training LINUX GUEST ONLY. Default is a plan. Never run on either Windows host.
set -eu
if [ "$#" -lt 2 ]; then
  echo 'Usage: sh install-site-control.sh GUEST_CONTROL_USER /absolute/prepared-sites.json [--apply --confirm-training-guest]' >&2
  exit 2
fi
user=$1
sites=$2
shift 2
apply=false
confirmed=false
for arg in "$@"; do
  case "$arg" in --apply) apply=true;; --confirm-training-guest) confirmed=true;; *) echo 'Unknown option.' >&2; exit 2;; esac
done
case "$user" in ''|*[!a-zA-Z0-9_-]*|-*) echo 'Use an existing dedicated guest-only account.' >&2; exit 2;; esac
case "$sites" in /*) ;; *) echo 'Use an absolute local prepared-sites.json path.' >&2; exit 2;; esac
[ "$(id -u "$user")" != 0 ] || { echo 'The guest control account must not be root.' >&2; exit 1; }
for group in $(id -Gn "$user"); do
  case "$group" in sudo|wheel|docker|lxd|libvirt) echo 'Use a guest account without broad administrative groups.' >&2; exit 1;; esac
done
here=$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)
helper=/usr/local/sbin/rayat-site-control
config=/etc/rayat/sites.json
sudo_file=/etc/sudoers.d/rayat-site-control
for file in "$helper" "$config" "$sudo_file"; do
  [ ! -e "$file" ] && [ ! -L "$file" ] || { echo 'An existing helper/config/permission file is preserved. Review updates manually.' >&2; exit 1; }
done
[ -f "$sites" ] && [ ! -L "$sites" ] && [ -f "$here/rayat-site-control" ] && [ ! -L "$here/rayat-site-control" ] || { echo 'Regular local source files required.' >&2; exit 1; }
printf '%s\n' 'PLAN: install a root-owned fixed allowlist helper and one narrowly scoped guest sudo permission.' 'No service will be started/stopped; no website content, flag, network or password will be changed.'
if [ "$apply" != true ]; then echo 'Plan only. No files were written.'; exit 0; fi
[ "$confirmed" = true ] && [ "$(id -u)" = 0 ] || { echo 'Apply requires root and --confirm-training-guest.' >&2; exit 1; }
[ -d /run/systemd/system ] && [ -x /usr/bin/vmware-toolbox-cmd ] && [ -x /usr/bin/python3 ] && [ -x /usr/bin/systemctl ] && [ -x /usr/sbin/visudo ] || { echo 'Requires an intentionally prepared systemd VMware Linux guest, open-vm-tools, Python 3 and sudo. No packages are installed automatically.' >&2; exit 1; }
[ ! -L /etc/rayat ] && [ ! -L /etc/sudoers.d ] && [ ! -L /usr/local/sbin ] || { echo 'Linked installation directories are refused.' >&2; exit 1; }
made_helper=false
made_config=false
made_sudo=false
temp=''
success=false
cleanup() {
  if [ "$success" != true ]; then
    [ "$made_sudo" != true ] || rm -f -- "$sudo_file"
    [ "$made_config" != true ] || rm -f -- "$config"
    [ "$made_helper" != true ] || rm -f -- "$helper"
  fi
  [ -z "$temp" ] || rm -f -- "$temp"
}
trap cleanup EXIT HUP INT TERM
if [ ! -d /etc/rayat ]; then install -d -o root -g root -m 0700 /etc/rayat; fi
install -o root -g root -m 0755 "$here/rayat-site-control" "$helper"
made_helper=true
install -o root -g root -m 0600 "$sites" "$config"
made_config=true
/usr/bin/python3 -I - "$helper" <<'PY'
import runpy,sys
m=runpy.run_path(sys.argv[1],run_name='rayat_install_validation')
m['trusted_path'](sys.argv[1]);m['trusted_path']('/etc/sudoers.d',directory=True);m['trusted_path']('/usr/bin/systemctl')
m['read_sites']()
PY
temp=$(mktemp /etc/sudoers.d/.rayat-site-control.XXXXXX)
chmod 0440 "$temp"
printf '%s\n' "$user ALL=(root) NOPASSWD: /usr/local/sbin/rayat-site-control start *, /usr/local/sbin/rayat-site-control stop *" > "$temp"
/usr/sbin/visudo -cf "$temp" >/dev/null
ln -- "$temp" "$sudo_file"
made_sudo=true
success=true
printf '%s\n' 'Installed inside this guest only. No service was started. Verify a permitted site and a rejected unknown ID before making the clean powered-off template.' 'This helper is not a security boundary against a compromised guest root. Host/gateway/IPv4/IPv6/LAN enforcement is still mandatory.'
