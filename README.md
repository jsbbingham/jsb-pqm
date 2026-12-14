# JSB-PQM

JSB-PQM is a Windows desktop recreation of **AOMEI Partition Assistant Professional Edition 11.0.0.0** (`PartAssist.exe`), built from the shipped binary with the REA reverse-engineering workflow. It reproduces the main console, menus, operation dialogs, pending-operation model and the partition/disk operations discovered in the target.

![JSB-PQM main console](docs/screenshot.png)

- Canonical name: **JSB-PQM**
- Target: `C:\Program Files (x86)\AOMEI Partition Assistant\PartAssist.exe`
- Target SHA-256: `b6cd7bbe1d81ba5d5347e4545bfb8f7d289df096b317dbae8f1f992b6ba7c08d`
- Route: native PE → Ghidra/REA static analysis + Win32 resource parsing + live UI observation
- Stack: C# WinForms on the in-box .NET Framework 4.x compiler (**recreation decision**; the original is x86 C++/MFC 14 and no MSVC toolchain was installed)

## Install (Windows)

Download the latest installer from [GitHub Releases](https://github.com/jsbbingham/jsb-pqm/releases), or build it locally:

```bat
build-setup.cmd
```

Run the installer:

```bat
dist\jsb-pqm-setup.exe
```

![JSB-PQM installer](docs/installer.png)

The installer is per-user (no administrator rights), installs under `%LOCALAPPDATA%\Programs\JSB-PQM`, creates a Start Menu shortcut, registers an Add/Remove Programs entry, and installs an uninstaller. Silent mode:

```bat
dist\jsb-pqm-setup.exe --silent
dist\jsb-pqm-setup.exe --silent --dir="D:\Apps\JSB-PQM"
```

Uninstall from Settings → Apps, or run `uninstall.exe --uninstall` in the install folder.

## Build

From a clean checkout, with .NET Framework 4.x present (in-box on Windows 10/11):

```bat
build.cmd
```

This uses `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, requires no SDK, NuGet package or global install, and produces standard Windows PE executables with an embedded icon and version metadata:

- `dist\jsb-pqm.exe` — GUI desktop shell (standalone except for the in-box .NET Framework 4.x)
- `dist\jsb-pqm-cli.exe` — console companion exposing the same engine and state
- `dist\jsb-pqm-setup.exe` — single-file per-user installer (`build-setup.cmd`)
- `dist\jsb-pqm-portable.zip` — portable GUI + CLI package (`package.cmd`)

The repository includes a GitHub Actions workflow template at `docs/github-actions-build.yml`. Move it to `.github/workflows/build.yml` and push with a token that has the `workflow` scope to enable CI.

## Run

```bat
run.cmd
```

or start `dist\jsb-pqm.exe` directly. The window title is `JSB-PQM`.

Command line:

```bat
dist\jsb-pqm-cli.exe --cli list
dist\jsb-pqm-cli.exe --cli create disk=1 size=10G fs=NTFS letter=E label=Data
dist\jsb-pqm-cli.exe --cli apply
dist\jsb-pqm-cli.exe --cli selftest
```

`selftest` runs 43 headless acceptance checks against the same engine and exits non-zero on failure.

State is stored at `%LOCALAPPDATA%\JSB-PQM\jsb_pqm_state.json`; override the directory with `JSB_PQM_STATE_DIR` (see `.env.example`). No secrets or services are required to boot.

## What is implemented

- Main console: menu bar, toolbar (Undo/Redo/Apply/Discard/Reload), Disk and Drivers grid, proportional disk map, Pending Operations pane, Partition/Disk Operations panel, status bar.
- Pending-operation model: stage, preview, undo, redo, discard, apply with total/current progress, persistence.
- Partition operations: resize, move, resize+move, create, delete (quick/wipe), format, merge, split, allocate free space, change label/letter/type ID/serial, hide/unhide, set active, convert NTFS, convert primary/logical, alignment, wipe, check.
- Disk operations: clone disk, quick partition, initialize, convert MBR/GPT, rebuild MBR, delete all, surface test, wipe, properties.
- Wizards (simplified): disk copy, partition copy, extend partition, migrate OS, partition recovery.
- Help/About/Register, language and UX settings, CLI, local persistence.

Features that need hardware or target-only components are labeled stubs with `TODO(JSB-PQM-E-*/JSB-PQM-G-*)`.

## Fidelity and deviations

The original writes physical disks through a kernel driver (`ampa.sys`) and requires administrator rights. JSB-PQM mutates a local virtual disk model seeded from the host's fixed volumes; it boots as `asInvoker`. This is the main declared substitution. See [docs/FIDELITY.md](docs/FIDELITY.md) and [docs/NAMING.md](docs/NAMING.md).

Target product names in About/Register/Help and target copy in operation descriptions are kept for fidelity and declared in the naming map.

JSB-PQM is an independent recreation and is not affiliated with or endorsed by AOMEI. AOMEI Partition Assistant is a trademark of Chengdu AOMEI Tech Co., Ltd. The MIT license covers the recreation's source code, not the target product or its assets.

## Documentation

- [docs/REPORT.md](docs/REPORT.md) — one-page route/stack/deviation/gap report
- [docs/SPEC.md](docs/SPEC.md) — feature, importance, coverage, acceptance check, status
- [docs/EVIDENCE.md](docs/EVIDENCE.md) — evidence index (`JSB-PQM-E-*`) and gaps (`JSB-PQM-G-*`)
- [docs/FIDELITY.md](docs/FIDELITY.md) — matched / approximated / contradicted / unverified
- [docs/NAMING.md](docs/NAMING.md) — canonical name, derived forms, declared deviations

## Source layout

```
build.cmd                 in-box compiler build
build-setup.cmd           application + single-file installer
package.cmd               portable ZIP
run.cmd, cli.cmd          start helpers
installer/Setup.cs        per-user installer and uninstaller
src/Model.cs              disk/partition model, sizes, seeding, JSON store
src/Engine.cs             operation validation, staging, undo/redo, apply
src/Ops.cs                pending-operation factories
src/MainForm.cs           main console shell
src/DiskMapPanel.cs       proportional disk map
src/Dialogs.cs            operation dialogs, wizards, progress, help/about
src/Theme.cs              visual theme and brand mark
src/Program.cs            GUI entry, CLI, selftest
src/jsb-pqm.manifest      DPI awareness, asInvoker
src/AssemblyInfo.cs       executable title/product/version metadata
assets/jsb-pqm.ico         embedded Windows icon
evidence/                 captured target evidence (local only, not committed)
docs/                     spec, evidence, fidelity, naming, report
LICENSE                   MIT license
```


