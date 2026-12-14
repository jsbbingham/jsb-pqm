# JSB-PQM Fidelity Report (Phase 4)

Comparison basis: the original `PartAssist.exe` was inspected statically (REA/Ghidra) and observed live (Win32 window probe + screenshots). The recreation was run on the same Windows host.

## Run gate

| Gate | Result | Evidence |
|---|---|---|
| 1. Clean checkout → install → start using only stated commands | **Pass.** Copied `src\`, `assets\`, `installer\` and the build scripts to an empty directory; `build-setup.cmd` produced the applications and installer; `--cli selftest` returned 43 passed, 0 failed; GUI started. | `C:\Users\jbing\AppData\Local\Temp\opencode\jsb-pqm-clean` session log; `README.md`; `evidence/recreation_window.png` |
| 2. Primary flow acceptance against the running artifact | **Pass.** GUI driver opened Create Partition from the running shell, set size 10G, letter E:, label Archive, clicked OK, Proceed, and dismissed the completion dialog. `--cli list` on the same state then showed `#106 (E:) Archive NTFS 10.00 GB` on Disk 0. | `evidence/gui_flow.ps1`, `evidence/recreation_pending.png`, `evidence/recreation_applied.png`, `evidence/recreation_verified2.png` |
| 3. No missing assets, secrets, services or env values to boot | **Pass.** BCL-only build; runtime assets drawn in code; no network on boot; no required environment variable. | `build.cmd`, `.env.example` |
| 4. Naming check | **Pass.** Window title, executable, namespace, state file and evidence IDs resolve from `JSB-PQM`; target product names appear only in target-facing copy and are declared. | `docs/NAMING.md` |

**Boot status: boots.** Build/start commands and the GUI flow above were executed successfully. Feature status is reported separately in [SPEC.md](SPEC.md).

## Per-feature fidelity

| Area | Classification | Notes |
|---|---|---|
| Menu structure and menu copy (System / Disk / Partition / Wizard / Settings / Help / Register; disk and partition context menus) | **approximated** | Recreated from parsed menu resources #128/#150/#151; labels and order follow the target, except the target's Purchase/Buy Now entry, removed by delivery requirement. |
| Grid columns and column copy (Disk, Partition, File System, Capacity, Used Space, Free Space, Status, Flag) | **matched** | 7 columns confirmed by the live `SysHeader32` count; names from the language table. E-008/E-009 |
| Operation descriptions (`Create (E:) on disk N`, `Resize (…)`, `Format … as …`, etc.) | **matched** | Uses the target's templates from `lang/en.txt` keys 0001–0031. E-014 |
| Dialog labels and fields (create, resize/move, format, delete, wipe, check, properties, quick partition, initialize, convert, rebuild MBR, type ID, serial, letter, label) | **approximated** | Field names and order follow dialog templates #440/#185/#186/#187/#200/#60260 etc.; pixel geometry and control IDs are recreated, not identical. E-006 |
| Main console layout (toolbar, Disk and Drivers grid, disk map, pending pane, right operations panel, status bar) | **approximated** | Matches the target's information architecture and grouping; spacing, colors, fonts and exact split proportions differ. E-008 |
| Disk map (proportional bars, unallocated hatch, labels, selection) | **approximated** | Same visual model; target uses owner-draw buttons, recreation uses a custom-painted panel. E-008 |
| Right operations panel contents and order | **approximated** | Visible target cards (Clone Disk, Quick Partition, Rebuild MBR, Delete All, Wipe Hard Drive, Dynamic Disk Manager, Disk Defrag) are covered or stubbed; hidden card order is inferred (G-002). E-010 |
| Partition operations: create, resize, move, delete, format, merge, split, allocate, label, letter, type ID, serial, hide/unhide, active, convert NTFS/primary/logical, alignment | **approximated** | Semantics and validations follow the target copy and limits; effects apply to a virtual model instead of physical sectors. All pass the acceptance checks in SPEC.md. E-013/E-014 |
| Disk operations: initialize, convert MBR/GPT, rebuild MBR, delete all, wipe, quick partition, surface test | **approximated** | Validation follows observed limits (2 TB, 4 primaries, 20 MB minimum, 10 GB quick-partition minimum). Surface/wipe work is simulated. E-013 |
| Partition and disk properties | **approximated** | Field set follows language keys 0390–0469; values derive from the model rather than live hardware. E-006 |
| Wizards: disk copy, partition copy, extend, migrate OS, recovery | **approximated** | Multi-page flows with source/destination/method/summary; produce real pending operations. Sector-by-sector byte semantics and recovery scanning are simplified. E-005/E-013 |
| Command-line partitioning | **approximated** | Grammar reconstructed from `lang/en.txt` 1172–1201 because `pacmd.exe` would not start (G-001). Same engine and state as the GUI. |
| Pending Operations model and undo/redo/discard/apply | **matched** | Matches the target's staged model and toolbar keys (Ctrl+Z/Y/Enter/D). E-005 |
| Persistence (local JSON state) | **approximated** | Real local store, but the target persists to physical disks/registry. E-011 |
| Physical disk writes, driver protocol, PreOS reboot flow | **unverified** | Original uses `ampa.sys`; recreation does not write disks. G-007 |
| Dynamic disks, dynamic volumes, BitLocker, VHD, AppMover, defragmentation, cluster-size change | **unverified / stub** | Not reachable in the inspected surface; labeled stubs. G-004 |
| Bootable media, Windows To Go, recovery integration, SSD secure erase | **unverified / stub** | Require AIK/ADK, USB, recovery environment or physical SSD. G-005/G-006 |
| Registration/licence validation, live update service | **unverified / stub** | Server-side. G-008/G-011 |
| Embedded promo/ad WebView2 pages | **unverified / not implemented** | Shipped HTML/PNG promo assets were not reproduced. G-009 |
| Exact DPI, theme metrics and pixel geometry | **unverified** | Live probe indicated DPI virtualization; layout is template/screenshot-derived. G-010 |

**Contradicted:** none. No acceptance check produced behavior that conflicts with observed target copy or layout. Known differences are declared substitutions or stubs, not contradictions.

## Interpreting this report

A passing build, a labeled stub, or a screenshot match alone does not establish behavioral fidelity. The classifications above use the acceptance checks in [SPEC.md](SPEC.md): “matched” means the check showed equivalence on the observable surface; “approximated” means a declared difference (virtual model, simplified wizard, recreated geometry); “unverified” means implemented but the original was unavailable for an equivalent destructive or hardware-dependent comparison.
