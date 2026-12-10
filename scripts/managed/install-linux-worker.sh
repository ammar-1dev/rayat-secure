#!/usr/bin/env bash
# Native Linux worker setup, INSIDE a dedicated VMware Linux VM. Not WSL, not the Windows host.
# Deliberately does not install Docker/.NET, change Windows networking, or start target containers.
set -euo pipefail
umask 077
PUBLIC=''; ROOT=/var/lib/rayat-labs; CONTROL=''; IFACE=''; PORT=9543; WEB=9550; DOTNET=$(command -v dotnet || true); CONFIRM=0; MEM=4096; SESS=1
while (($#)); do
 case "$1" in
 --public-host) PUBLIC=$2;shift 2;; --root) ROOT=$2;shift 2;; --control-source) CONTROL=$2;shift 2;; --interface) IFACE=$2;shift 2;; --port) PORT=$2;shift 2;; --web-port-start) WEB=$2;shift 2;; --dotnet) DOTNET=$2;shift 2;; --memory-mib) MEM=$2;shift 2;; --max-sessions) SESS=$2;shift 2;; --confirm-dedicated-vm) CONFIRM=1;shift;; *) echo 'Unknown/missing option. Options: --public-host --root --control-source --interface --port --web-port-start --dotnet --memory-mib --max-sessions --confirm-dedicated-vm' >&2;exit 1;;
 esac
done
[[ $EUID = 0 && $CONFIRM = 1 ]] || { echo 'Run as root in the dedicated Linux VM, using its VMware console, with --confirm-dedicated-vm.' >&2;exit 1; }
python3 - "$PUBLIC" "$ROOT" "$CONTROL" "$IFACE" "$PORT" "$WEB" "$DOTNET" "$MEM" "$SESS" <<'PY'
import ipaddress,pathlib,re,sys
host,root,control,interface,port,web,dotnet,mem,sess=sys.argv[1:]
assert re.fullmatch(r'[A-Za-z0-9.-]{1,200}',host)and host not in ['localhost','127.0.0.1']
assert re.fullmatch(r'/[A-Za-z0-9_./-]+',root)and '..'not in pathlib.Path(root).parts and root not in ['/','/var','/var/lib','/home','/opt']
assert ipaddress.IPv4Address(control).is_private and not ipaddress.ip_address(control).is_loopback
assert re.fullmatch(r'[A-Za-z0-9_.:-]{1,40}',interface)
assert 1024<=int(port)<=65000 and 1024<=int(web)<=65300 and int(port)not in range(int(web),int(web)+6)
assert 256<=int(mem)<=262144,'Use --memory-mib 256..262144 (default 4096).'
assert 1<=int(sess)<=8,'Use --max-sessions 1..8 (default 1).'
assert re.fullmatch(r'/[A-Za-z0-9_./-]+',dotnet)and pathlib.Path(dotnet).is_file()
p=pathlib.Path(root);assert not p.is_symlink()and (not p.exists()or not any(p.iterdir())),'Use a new empty private state folder; never overwrite agent keys/state.'
PY
[[ -e /sys/class/net/"$IFACE" ]] || { echo 'Dedicated host-only interface is missing.' >&2;exit 1; }
[[ "$($DOTNET --list-runtimes)" == *Microsoft.AspNetCore.App\ 10.* ]] || { echo 'Install ASP.NET Core Runtime 10 inside this Linux VM first.' >&2;exit 1; }
command -v iptables-restore >/dev/null;command -v ip6tables-restore >/dev/null;command -v systemctl >/dev/null
docker compose version >/dev/null
VERSION=$(docker version --format '{{.Server.Version}}')
python3 - "$VERSION" <<'PY'
import re,sys
assert int(re.match(r'\d+',sys.argv[1]).group())>=28,'Docker Engine 28+ required. Verify the exact deployed patch and its isolation behavior.'
PY
for FILE in /etc/systemd/system/rayat-lab-agent.service /etc/systemd/system/rayat-worker-firewall.service /usr/local/sbin/rayat-worker-firewall; do [[ ! -e "$FILE" ]] || { echo 'Existing RayatSecure installation found. Not overwriting lifecycle/security files.' >&2;exit 1; }; done
SOURCE=$(cd -- "$(dirname -- "$0")/../.." && pwd)/runtime/lab-agent-linux
[[ -f "$SOURCE/CyberLabs.LabAgent.dll" ]] || { echo 'Packaged Linux worker is missing.' >&2;exit 1; }
[[ ! -e /opt/rayat-worker ]] || { echo 'Existing executable directory found. Review/update it manually while drained; do not reinitialize.' >&2;exit 1; }
install -d -m 0755 /opt/rayat-worker
cp -a "$SOURCE/." /opt/rayat-worker/
chown -R root:root /opt/rayat-worker;chmod -R go-w /opt/rayat-worker
"$DOTNET" /opt/rayat-worker/CyberLabs.LabAgent.dll --init "$ROOT" "$PUBLIC"
python3 - "$ROOT/agent.json" "$PORT" "$WEB" "$MEM" "$SESS" <<'PY'
import json,os,sys
p,m=sys.argv[1],sys.argv[4:];c=json.load(open(p));c.update(port=int(sys.argv[2]),webPortStart=int(sys.argv[3]),maxSessions=int(m[1]),memoryBudgetMiB=int(m[0]));t=p+'.setup.tmp'
with open(t,'x')as f:json.dump(c,f,indent=2);f.flush();os.fsync(f.fileno())
os.chmod(t,0o600);os.replace(t,p)
PY
END=$((WEB+5))
# Atomically replace OUR chain only. Never flush Docker or the machine's existing rules.
cat > /usr/local/sbin/rayat-worker-firewall <<EOF
#!/usr/bin/env bash
set -euo pipefail
JUMP='';iptables -C INPUT -j RayatSecure-WORKER-IN 2>/dev/null || JUMP='-I INPUT 1 -j RayatSecure-WORKER-IN'
iptables-restore --noflush <<RULES
*filter
:RayatSecure-WORKER-IN - [0:0]
-F RayatSecure-WORKER-IN
-A RayatSecure-WORKER-IN -i lo -j ACCEPT
-A RayatSecure-WORKER-IN -m conntrack --ctstate ESTABLISHED,RELATED -j ACCEPT
-A RayatSecure-WORKER-IN -i $IFACE -s $CONTROL -p tcp --dport $PORT -j ACCEPT
-A RayatSecure-WORKER-IN -i $IFACE -s $CONTROL -p tcp --dport $WEB:$END -j ACCEPT
-A RayatSecure-WORKER-IN -i $IFACE -s $CONTROL -p tcp --dport 22 -j ACCEPT
-A RayatSecure-WORKER-IN -i $IFACE -p udp --sport 67 --dport 68 -j ACCEPT
-A RayatSecure-WORKER-IN -j DROP
\$JUMP
COMMIT
RULES
JUMP='';ip6tables -C INPUT -j RayatSecure-WORKER-IN 2>/dev/null || JUMP='-I INPUT 1 -j RayatSecure-WORKER-IN'
ip6tables-restore --noflush <<RULES
*filter
:RayatSecure-WORKER-IN - [0:0]
-F RayatSecure-WORKER-IN
-A RayatSecure-WORKER-IN -i lo -j ACCEPT
-A RayatSecure-WORKER-IN -m conntrack --ctstate ESTABLISHED,RELATED -j ACCEPT
-A RayatSecure-WORKER-IN -j DROP
\$JUMP
COMMIT
RULES
EOF
chmod 0700 /usr/local/sbin/rayat-worker-firewall
cat > /etc/systemd/system/rayat-worker-firewall.service <<EOF
[Unit]
Description=RayatSecure dedicated Linux worker inbound policy
Wants=network-online.target
After=network-online.target docker.service
Before=rayat-lab-agent.service
[Service]
Type=oneshot
ExecStart=/usr/local/sbin/rayat-worker-firewall
RemainAfterExit=yes
[Install]
WantedBy=multi-user.target
EOF
cat > /etc/systemd/system/rayat-lab-agent.service <<EOF
[Unit]
Description=RayatSecure authenticated managed-lab worker
Requires=docker.service rayat-worker-firewall.service
After=docker.service rayat-worker-firewall.service network-online.target time-sync.target
[Service]
Type=simple
User=root
WorkingDirectory=$ROOT
ExecStart=$DOTNET /opt/rayat-worker/CyberLabs.LabAgent.dll --config $ROOT/agent.json
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_GCServer=0
Environment=DOTNET_GCHeapHardLimit=0x10000000
Restart=on-failure
RestartSec=5
TimeoutStopSec=20
MemoryMax=384M
CPUQuota=100%
UMask=0077
NoNewPrivileges=yes
PrivateTmp=yes
ProtectHome=yes
ProtectSystem=strict
ReadWritePaths=$ROOT /run
[Install]
WantedBy=multi-user.target
EOF
chmod 0644 /etc/systemd/system/rayat-{lab-agent,worker-firewall}.service
systemctl daemon-reload
systemctl enable --now rayat-worker-firewall.service
systemctl enable rayat-lab-agent.service
printf '\nInitialized private root %s; capacity 1 / target memory budget 256 MiB. Agent NOT started yet.\n' "$ROOT"
echo 'Prepare and approve the shipped Docker example, export a private worker registration, remove any temporary NAT/bridged install NIC, configure Windows TLS passthrough, then start the worker and synchronize templates.'
echo 'This script is not a native isolation/capacity acceptance test. Follow the mandatory field checklist before admitting students.'
