# JSB-PQM Naming Map

Canonical name: **JSB-PQM** (uppercase ASCII, 3–15 characters after `JSB-`: `PQM`).

## Derived forms in use

| Context | Form | Where |
|---|---|---|
| Display, docs, window title | `JSB-PQM` | Window title, README/docs, About, Help, spec tables |
| Repository directory | `jsb-pqm` | `C:\Users\jbing\jsb-pqm` |
| Executable | `jsb-pqm.exe` | `dist\jsb-pqm.exe` |
| Console companion / CLI | `jsb-pqm-cli.exe` | `dist\jsb-pqm-cli.exe`, `cli.cmd` |
| CLI command | `jsb-pqm-cli.exe --cli …` | README, help dialog, evidence scripts |
| C# namespace, class/type prefix | `JsbPqm` | all `src\*.cs` |
| State file / schema prefix | `jsb_pqm_state.json` | `%LOCALAPPDATA%\JSB-PQM\` |
| Environment prefix | `JSB_PQM_` | `JSB_PQM_STATE_DIR` in `.env.example` |
| Evidence and gap IDs | `JSB-PQM-E-001` / `JSB-PQM-G-001` | `docs/EVIDENCE.md`, stub dialogs, code comments |
| Build script / helper | `build.cmd`, `run.cmd`, `cli.cmd` | repository root |

No npm package, container image, Python module or Java package exists in this delivery, so those derived forms are unused rather than aliased.

## Artifact identity

- Project root: `C:\Users\jbing\jsb-pqm`
- Main form title: `JSB-PQM`
- Assembly identity (manifest): `JSB-PQM`, version `11.0.0.0` (mirrors the target version)
- About dialog: `JSB-PQM`, “Partition Assistant — recreation of AOMEI Partition Assistant Professional Edition 11.0.0.0”
- CLI banner: `JSB-PQM command line`, state file `jsb_pqm_state.json`
- Test fixture seed value: `demo` — a data-set label (also `host`, `host-fallback`), not a product or artifact alias.

## Declared deviations (target name displayed for fidelity)

The naming rule requires one brand, with target copy preserved where fidelity needs it. These are the only places the target's own product identity appears:

| Location | Target copy shown | Why |
|---|---|---|
| About dialog | “AOMEI Partition Assistant Professional Edition 11.0.0.0”, “Copyright © 2009-2026 AOMEI” | Mirrors the target's About identity for comparison; the recreation disclosure is shown directly below. |
| Help / Manual / Upgrade links | `www.diskpart.com`, `www.aomeitech.com`, `home-upgrade.html?pa` | The original opens these real URLs; keeping them preserves the external contract. |
| Register dialog | AOMEI licence wording | Mirrors target registration copy; validation is declared local. |
| Operation descriptions and errors | Target strings from `lang/en.txt` (`Create (E:) on disk 0`, `Format … as …`, `Four primary partitions existing already…`) | Target-facing copy; required for fidelity. |
| Stub reasons | References to AOMEI Backupper, Dynamic Disk Manager, Defrager.exe, `ampa.sys` | Names the missing target component. |
| Window title (target) vs recreation | Target: “AOMEI Partition Assistant Professional Edition - Tap into the disk potential…” · Recreation: `JSB-PQM` | Canonical display name takes precedence; the target title is recorded here as a deviation. |

## Checks

- Every executable, window title, state file, namespace, environment variable and evidence ID resolves from the canonical name.
- No `app`, `my-app`, `project`, `example` or second brand appears as an artifact identity.
- The word `demo` appears only as the deterministic seed value used by `--cli reset seed=demo` and the selftest; it is not a product name.
- Target product names occur only in the declared locations above.

