# JSB-PQM Evidence Index

Target: `C:\Program Files (x86)\AOMEI Partition Assistant\PartAssist.exe`
SHA-256: `b6cd7bbe1d81ba5d5347e4545bfb8f7d289df096b317dbae8f1f992b6ba7c08d`
Size: 17,972,104 bytes · PE32 x86 · FileVersion/ProductVersion 11.0.0.0 · language zh-CN

Route: native PE, opened with REA (`open_binary`, Ghidra 12.2 provider), plus Win32 resource parsing, the shipped localization table, and live UI observation of the running target.

The `evidence/` directory is kept locally and excluded from the public repository (target-derived files); docs still reference it for provenance.`r`n`r`nEvidence IDs below are project-local. Where a REA evidence ID exists it is cited; runtime observations cite the captured screenshot and the Win32 probe that produced them.

## Established facts

| ID | Fact | Source / evidence | Confidence |
|---|---|---|---|
| JSB-PQM-E-001 | Target identity: AOMEI Partition Assistant Professional Edition, 11.0.0.0, 17,972,104 bytes, PE32 x86, SHA-256 as above. | File metadata; REA `binary_overview` `ev_59ea2f04b3e155bb2db3cfcda9f85cbbe9470d9057087ab9c76b33dc13019eb1` | observed |
| JSB-PQM-E-002 | PE hardening: NX compat and dynamic base enabled, CFG instrumented, Authenticode and debug directories present (presence only). | REA `inspect_binary_hardening` `ev_70e0fadc02af96c15fdc10eb5ba678087472aa26a13578cb2fe5822c73a1bcc3` | observed |
| JSB-PQM-E-003 | Architecture: MFC 14 (`mfc140u.dll`, 866 imports), WebView2Loader, libcurl/OpenSSL, WIMGAPI/libwim, VirtDisk, GDI+, and AOMEI component DLLs (ScanPartition, PE, DiskInfo, WimMgr, SSDSecurityErase, Encrypt, AMMCD). 58 DLLs, 1,863 imports. | REA `inspect_pe_imports` `ev_0261685348be05a32a6b3c7e00567d1a557371d934431783e6fda256df1dd937` (parent `ev_6a833d5f78f1dcbe1016246a4a71bf428d2c022dd1f5333edc004f4ec0c8e960`) | observed |
| JSB-PQM-E-004 | Resource inventory: 2,265 resources, 2,283 directory entries; 233 dialogs, 44 string-table blocks, 9 menus, 754 bitmaps, 1,035 custom `PNG` resources, 92 `AFX_DIALOG_LAYOUT`, 37 icon groups, 1 SVG. | REA `inspect_pe_resources` `ev_901afeb65546fe086753d041d89a7294c18fd0e88b5d9d9ef5176be9a7b0cf1a`, summary `ev_88fc8faa5d9828a9d92a554a25a3573a2309d0bc3578cd975f70f623436af356`; parsed copy `evidence/resources/resources.json` | observed |
| JSB-PQM-E-005 | Main menu structure and copy. Menu #128: System (Undo/Redo/Apply/Discard/Reload Disk/Exit), Disk (Copy/Initialize/Wipe/Surface Test/Rebuild MBR/Delete all/Convert MBR-GPT/Command Line/Dynamic Disk Converter/Dynamic Volume Management/Properties), Partition (Resize/Move/Merge/Split/Allocate/Copy/Create/Delete/Format/Label/Wipe/Partition Backup + Advanced + Properties), Wizard (10 entries), Settings, Help, Purchase, Register. Context menu #150 (disk) and #151 (partition, including Bitlocker) were also captured. | Parsed PE menu resources in `evidence/resources/resources.json`; live menu matched in `evidence/resources/pa_main.png` | observed |
| JSB-PQM-E-006 | Dialog surface: 233 dialog templates, 145 with controls. Key layouts captured: resize/move #440, create #185, format #186, size-position #187, delete-all #189, wipe #199, surface test #202, copy partition #264/#269, clone edit #272, quick partition #60260, preset #60270, initialize #6009, type ID #680, serial #6008, rebuild MBR #683, drive letter #181, label #174, check #200, properties #194–#198, disk info #102. | `evidence/resources/resources.json`; REA resource evidence in E-004 | observed |
| JSB-PQM-E-007 | Localization table: `lang\en.txt`, 4,073 lines, 483,582 bytes, keys `0001`–`10399`. Contains operation descriptions (`0001`–`0031`), dialog labels, errors, wizard copy, URLs, and a command-line grammar section (`1172`–`1199`). | Extracted copy `evidence/lang/en.txt` (SHA-256 `72955ca3…78c7c`), key map in E-005/E-006 | observed |
| JSB-PQM-E-008 | Live shell: top-level class `AfxMDIFrame140u`; window 1280×800 at (320,116); custom `#32770` toolbar; 7-column `SysHeader32` header (count=7); MDI child views; disk bars drawn as owner-draw buttons; right-hand scrolling operations panel; `msctls_statusbar32`. | Runtime Win32 enumeration (session probe), `evidence/resources/pa_main.png` | observed |
| JSB-PQM-E-009 | Main console content seen live: Disk 0 (1.82 TB, Basic, GPT) with EFI/16 MB/C: 1.82 TB (92% free, NTFS, Boot, Primary); Disk 1 (7.28 TB, Basic, GPT) with D: 7.28 TB (38% free, NTFS, Primary). Grid columns read Disk, Partition, File System, Capacity, Used Space, Free Space, Status, Flag. | `evidence/resources/pa_main.png` | observed |
| JSB-PQM-E-010 | Right operations panel observed entries: Clone Disk, Quick Partition, Rebuild MBR, Delete All Partitions, Wipe Hard Drive, Dynamic Disk Manager, Disk Defrag. | `evidence/resources/pa_main.png` | observed |
| JSB-PQM-E-011 | Configuration and distribution: `pacfg.ini`, `cfg.ini`, `gconfig.ini`, `Other.ini`, `language.ini`, `lang.lang`, per-language `lang\*.txt` (25 languages), `install.bat`, `unins000.*`, `Manual.PDF`. | Install directory inventory; copies in `evidence/config/` | observed |
| JSB-PQM-E-012 | Companion components: `pacmd.exe` 2,361,600 bytes, `PE.dll` 9,482,120 bytes, `ScanPartition.dll`, `DiskInfo.dll`, `ampa.sys` kernel driver, `ampe.iso` 1,083,637,760 bytes, `WinToGo.exe`, `Defrager.exe`, `DupFiles.exe`. | Install directory inventory | observed |
| JSB-PQM-E-013 | Operation semantics copy: merge is limited to NTFS/FAT32 adjacent partitions; split creates a second partition; allocate moves free space between partitions; clone offers quick vs sector-by-sector; quick partition deletes and recreates; MBR/GPT conversion has 2 TB and 4-primary-partition limits. | `evidence/lang/en.txt` keys 0022–0031, 0082–0084, 0119, 0236–0252, 0477–0496, 1110–1201 | observed |
| JSB-PQM-E-014 | GUI operation descriptions use colored (`<font>`) templates such as `Create (%c:) on disk %d`, `Resize (%c:) on disk %d`, `Move and Resize (%c:) on disk %d`, `Format (%c:) as %s`, `Set (%c:) label to %s`, `Change letter (%c:) to (%c:)`. | `evidence/lang/en.txt` keys 0001–0031 | observed |
| JSB-PQM-E-015 | Command-line grammar: create/resize/extend/move/split/merge/format/delete/letter/label/active/hide/convert/initialize/quick-partition operations with `/size`, `/offset`, `/end`, `/letter`, `/fs`, `/pri` parameters; reboot countdown, parameter errors. | `evidence/lang/en.txt` keys 1172–1201 | observed |
| JSB-PQM-E-016 | Brand/edition strings: Professional Edition, Server Edition, Unlimited, Technician, Demo/Lite editions; copyright 2009–2026; websites `www.diskpart.com`, `www.aomeitech.com`. | `evidence/lang/en.txt` keys 0317–0338 | observed |

## Gaps

| ID | Unanswered question | What was checked / why insufficient |
|---|---|---|
| JSB-PQM-G-001 | Exact `pacmd.exe` CLI grammar and behavior. | `pacmd.exe` exits with `0xC0000135` (missing dependency) from the install directory. Grammar is reconstructed from `lang/en.txt` keys 1172–1201; recreation CLI is a labeled approximation. |
| JSB-PQM-G-002 | Exact labels and order of every owner-drawn right-panel card. | Card text is drawn, not a child window. Only the visible subset in `pa_main.png` could be read; the rest is inferred from menu/language copy. |
| JSB-PQM-G-003 | Exact live grid row model and row order. | The grid is a custom `AfxWnd` view with a 7-column header; `LVM_GETITEMCOUNT` returned 0 because it is not a `SysListView32`. Rows were read from the screenshot only. |
| JSB-PQM-G-004 | Dynamic-disk, dynamic-volume, BitLocker, VHD, AppMover, defragmentation and cluster-size behavior. | These open external components/wizards or need elevated volume handles; not reached in the inspected surface. Implemented as labeled stubs. |
| JSB-PQM-G-005 | Bootable-media, Windows To Go and recovery-environment integration behavior. | Requires Windows AIK/ADK, a USB device and a recovery environment; not present. Labeled stubs. |
| JSB-PQM-G-006 | SSD secure-erase behavior. | Requires a physical SSD with vendor erase support. Labeled stub. |
| JSB-PQM-G-007 | Physical write semantics, driver protocol and reboot/PreOS flow. | The original writes through `ampa.sys` and can reboot into PreOS. The recreation mutates a virtual model; physical writes are unverified. |
| JSB-PQM-G-008 | Registration/licence validation and server protocol. | Requires the AOMEI licence service. Recreation accepts any non-empty code and declares it. |
| JSB-PQM-G-009 | Embedded WebView2 promo/ad pages and their content. | 1,035 PNG resources and HTML assets are shipped for the store/promo UI; not part of the console flow and not reproduced. |
| JSB-PQM-G-010 | Exact pixel geometry at the target's DPI and theme. | Live probe returned 1280×800 but child coordinates span a larger logical canvas (DPI virtualization); layout was approximated from resource templates and screenshots. |
| JSB-PQM-G-011 | Live update server response and latest-version logic. | Network service; recreation shows the target's static “current version is the latest” copy. |
| JSB-PQM-G-012 | English captions for every dialog whose template text is Chinese. | Template text is largely Chinese; English labels were resolved from menu resources and `lang/en.txt`, not from a shipped English dialog resource. |

## Evidence files

| File | SHA-256 |
|---|---|
| `evidence/lang/en.txt` | `72955ca30aa23e42b21b8a9a5d3562937e08c99977fedf7461bd1a2f70a78c7c` |
| `evidence/resources/resources.json` | `dd4c5918a7c14be4e829df5dbf43cc2edb195b75746e92bc3e09a6aac5deae45` |
| `evidence/recreation_window.png` | `413e2f73a7d24c833bf1616595113747a5010c03fe8b38c0fa98cb90a187744c` |
| `evidence/recreation_verified2.png` | `279ae750740ff269a299c4150d357692e20f29c9926ca5c07968892626792547` |

Additional captures: `evidence/resources/pa_main.png` (target window), `evidence/recreation_main3.png` (clean recreation boot), `evidence/recreation_pending.png` (staged create), `evidence/recreation_applied.png` (after apply), `evidence/gui_flow.ps1` (Win32 GUI acceptance driver).

## Observation / inference / unknown

- **Observed**: identity, imports, resources, menus, dialog templates, language keys, live window classes, menu copy, operation copy, companion files.
- **Inferred**: right-panel card order and hidden cards; exact dialog English captions; the original's per-operation progress timing; CLI grammar details.
- **Unknown**: physical write effects, driver protocol, dynamic-disk internals, licensing protocol, promo pages, exact DPI/theme metrics.
