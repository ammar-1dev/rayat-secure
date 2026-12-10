# Complete Windows build — development/review scope, NOT deployment approval

This delivery is based on the byte-verified original complete R15 archive supplied by the user, with the latest source and freshly published runtime overlaid. It is not the earlier source-only or reduced-accessory build, and not a delta. No old archive is required. The user's request authorizes delivery of the complete build, not installing/enabling it on either computer.

## Included

- Windows x64 framework-dependent API, Transfer, Recovery and lab agent with policy.
- Physical locally bundled Vite webroot, fonts/assets and gzip/Brotli neighbours.
- Windows x64 self-contained, fully trimmed, single-file `RayatSecure-Connect.exe`.
- Additional Linux x64 framework-dependent lab agent; no switch away from Windows VMware is implied.
- Complete backend/frontend source, lockfiles, tests, guest helper, guarded activation plans, documentation and third-party notices.

Start with `START-HERE-AR.md` and `docs/FULL-WINDOWS-PACKAGE-AR.md`. Verify the entire release with `scripts/verify-release.ps1` (read-only) or `verify-release.py` (Python 3 standard library). `verify-source.py` verifies only the source inventory, not all runtime files.

## Not included / not authorized

No private user uploads, institutional database, worker state, PFX or keys. No VM disks or ready-made vulnerable sites. No OS, VMware, PostgreSQL or licensed RAR installer. No injected QA worker or private fixture. No production/native deployment acceptance or 120-minute soak. This does not replace an existing F drive, registration, key or certificate.

The published server/worker require ASP.NET Core Runtime 10 x64; PostgreSQL and its tools remain prerequisites. The self-contained student connector does not need a .NET installation. SDK and Node are only for developers.

For source-only rebuild checks in a new development directory: SDK 10.0.100 from global.json, Node 24.11.1, locked NuGet and npm dependencies.

```text
dotnet restore backend/tests/CyberLabs.Tests/CyberLabs.Tests.csproj --locked-mode
dotnet test backend/tests/CyberLabs.Tests/CyberLabs.Tests.csproj --no-restore
cd frontend
npm ci
npm run test:design:unit
npm run build
```

Guest logic and pure-plan checks:

```text
python -m unittest discover -s scripts/managed/tests -p test_guest_control.py -v
pwsh -NoProfile -File scripts/managed/tests/shared-activation-tests.ps1
```

The full release was cross-published on Linux. Actual published managed API DLLs were exercised on Linux with a fresh synthetic PostgreSQL cluster; this is not execution of Windows EXEs or native DLLs. The Linux connector counterpart passed actual pinned TLS/WebSocket/credentialed-SOCKS checks; it is not Windows connector execution. Windows/VMware/production TLS/firewall/load acceptance remains outstanding.

Historical preservation reports were recorded before the user explicitly requested deletion of all previous deliveries and uploads. They do not imply that deleted archives are retained. Legacy update scripts are historical administrative tools, not an approved plan for this new migration; never run SETUP over an existing installation.

## Exact full-base preservation

Original R15 launchers, age tools, comprehensive guides, references, deployment files and historical evidence have been retained. The original comprehensive HTML/DOCX stay at their original paths; the R16 supplement is separate. Every base path is classified in docs/qa-r16/base-preservation.json. Only content-hashed generated web assets with replacements are retired. Zero unexplained base omissions is required.
