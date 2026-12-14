# JSB-PQM — One-page report

**Route.** Native PE (`PartAssist.exe`, 17.9 MB, PE32 x86, SHA-256 `b6cd7bbe…08d`) → REA/Ghidra static analysis, Win32 resource parsing, shipped localization table, and live UI observation. Reason: the target is a signed MFC 14 desktop application with no source or packaged web layer; its UI and copy live in PE resources and `lang\*.txt`.

**Discovered identity.** AOMEI Partition Assistant Professional Edition 11.0.0.0, MFC 14, 2,265 PE resources (233 dialogs, 9 menus, 44 string blocks, 1,035 PNG assets), 58 imported DLLs (MFC, WebView2, libcurl/OpenSSL, WIMGAPI, VirtDisk, GDI+), companion driver `ampa.sys` and 25-language `lang\*.txt` tables. Evidence index: 16 established facts (`JSB-PQM-E-001`–`E-016`), 12 open questions (`JSB-PQM-G-001`–`G-012`).

**Stack decision.** Delivery stack was not supplied, so the stack precedence fell to “stack mirrored from the target” and then to a labeled recreation decision: the target is C++/MFC 14 x86, but no MSVC/CMake/.NET SDK was installed; only the in-box .NET Framework compiler existed. JSB-PQM is therefore C# WinForms compiled with `csc.exe` 4.0.30319, reproducing the native Windows desktop shell, menus, dialogs and staged-operation model without third-party dependencies. **Precedence rule applied: recreation decision (labeled), after mirroring proved unavailable.**

**Built.** `dist\jsb-pqm.exe` (GUI) and `dist\jsb-pqm-cli.exe` (CLI). The GUI reproduces the main console (System/Disk/Partition/Wizard/Settings/Help/Register menus (Purchase/Buy Now removed); Undo/Redo/Apply/Discard/Reload toolbar; Disk and Drivers grid; proportional disk map; Pending Operations; Partition/Disk Operations panel), the target's operation descriptions, staged preview/undo/redo/discard/apply, and 50+ operations/wizards/settings/properties. The CLI shares the same engine and state. State: `%LOCALAPPDATA%\JSB-PQM\jsb_pqm_state.json`, override `JSB_PQM_STATE_DIR`.

**Verified.** Boot status: **boots**. Clean-checkout build → start passed; the 43-check headless acceptance suite passed 43/43; the primary GUI flow was driven through the running artifact (Create 10 GB E: Archive → Proceed → completion) and confirmed in persisted state. Naming check passed. Screenshots: `evidence/recreation_window.png`, `evidence/recreation_verified2.png`, `evidence/recreation_pending.png`, `evidence/recreation_applied.png`.

**Declared deviations.**
1. Virtual disk model (host-seeded) instead of physical writes through `ampa.sys`; reboot/PreOS flow absent (G-007).
2. `asInvoker` instead of administrator requirement.
3. Simplified clone/extend/migrate/recovery wizards; simulated check/surface/wipe work.
4. CLI grammar reconstructed because `pacmd.exe` exits `0xC0000135` (G-001).
5. English dialog captions resolved from menus/language table; template captions are Chinese (G-012).
6. Target promo/ad WebView2 pages not reproduced (G-009).
7. Target product names in About/Help/Register and target copy in operation strings (see NAMING.md).
8. Dynamic disks, BitLocker, VHD, AppMover, defrag, cluster-size, bootable media, WinToGo, recovery integration, SSD erase, licensing and live update are labeled stubs (G-004–G-008, G-011).

**Fidelity.** Matched: menu copy/order, grid columns, operation descriptions, pending-operation model. Approximated: shell geometry, dialog layouts, disk map, right-panel grouping, operation effects, wizards, persistence, CLI. Contradicted: none. Unverified: physical writes, driver protocol, dynamic disks, bootable media, licensing, ads, exact DPI. Full table: `docs/FIDELITY.md`.

**Open gaps.** 12, led by `G-001` (pacmd CLI), `G-004` (dynamic/BitLocker/VHD), `G-005` (bootable media/WinToGo), `G-007` (physical write semantics), `G-008`/`G-011` (licence/update services).

**Deliverables.** Source in `src/` (≈3,800 lines), build in `build.cmd`, run in `run.cmd`/`cli.cmd`, spec in `docs/SPEC.md`, evidence in `docs/EVIDENCE.md`, fidelity in `docs/FIDELITY.md`, naming in `docs/NAMING.md`, captured target evidence and screenshots in `evidence/`.

