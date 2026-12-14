# JSB-PQM Specification and Acceptance Checks

Project: **JSB-PQM**
Discovered target: **AOMEI Partition Assistant Professional Edition 11.0.0.0** (`PartAssist.exe`, PE32 x86, SHA-256 `b6cd7bbe…08d`)
Evidence index: [EVIDENCE.md](EVIDENCE.md) · Fidelity: [FIDELITY.md](FIDELITY.md)

Each feature records four independent fields: estimated importance (user-visible weight), evidence coverage (how well `JSB-PQM-E-*` support it), an observable acceptance check, and implementation status. Importance is not lowered because a feature is hard to inspect; inaccessible but prominent features stay high-importance and blocked.

Status vocabulary: `implemented`, `partial`, `stub`, `not implemented`.
Coverage vocabulary: `full`, `partial`, `none`.

## Feature table

| ID | Feature | Importance | Coverage | Acceptance check | Status |
|---|---|---|---|---|---|
| F-01 | Main console shell (menu bar, toolbar, disk grid, disk map, pending pane, operations panel, status bar) | high | full | Start `dist\jsb-pqm.exe`: window titled JSB-PQM shows 7 top-level menus (System, Disk, Partition, Wizard, Settings, Help, Register) with no Purchase/Buy Now entry, 7 grid headers, three disk rows, the disk map and the Pending Operations pane. E-005/E-008 | implemented |
| F-02 | Disk and partition enumeration | high | partial | `jsb-pqm-cli.exe --cli list` prints disks with style/model/size, partitions with letter/label/FS/capacity/used/free/offset, and unallocated gaps. E-008/E-009 | implemented |
| F-03 | Proportional disk map with segment selection | high | partial | Clicking a partition segment selects it (grid selection and status text update); clicking unallocated selects the disk. E-008 | implemented |
| F-04 | Pending operations: stage, preview, undo, redo, discard, apply | high | full | Create an operation → one pending row and previewed model change; Undo restores the previous label/size; Redo reapplies; Discard restores the committed model; Apply processes with total/current progress and persists. E-013/E-014 | implemented |
| F-05 | Resize partition | high | full | Select D:, Resize/Move, enter 250G, OK → pending `Resize (D:) on disk 1`; Apply → capacity 250.00 GB. E-006/E-014 | implemented |
| F-06 | Move partition | high | partial | Select a non-system partition, enable “I need to move”, choose an offset inside unallocated space, OK → pending `Move (…)`; Apply → new offset with no overlap. E-006/E-014 | implemented |
| F-07 | Create partition | high | full | Select disk 0, Create Partition, size 10G, letter E:, label Archive, FS NTFS → pending `Create (E:) on disk 0`; Apply → grid row `(E:) Archive NTFS 10.00 GB`. Verified through the GUI driver. E-006/E-014 | implemented |
| F-08 | Delete partition (quick / wipe) | high | full | Delete E: quick → pending row; Apply → E: gone. Wipe option selects the overwrite branch. E-006 | implemented |
| F-09 | Format partition | high | full | Format E: as exFAT → pending `Format (E:) as exFAT`; Apply → file system column changes to exFAT; used space resets. E-006/E-014 | implemented |
| F-10 | Merge partitions | high | full | Two adjacent NFTS/FAT32 partitions, Merge → pending `Merge … into …`; Apply → target spans the union, source row disappears, used space sums. E-013/E-014 | implemented |
| F-11 | Split partition | high | full | Split E: with 5G new size and letter F: → pending `Split (E:) and Create (F:)`; Apply → E: shrinks, F: appears. E-006/E-013 | implemented |
| F-12 | Allocate free space | high | partial | Adjacent D: (free) and E:, allocate 1G → pending; Apply → D: shrinks by 1 GB and E: grows by 1 GB. E-006/E-013 | implemented |
| F-13 | Change partition label | medium | full | Change label to “Archive” → pending `Set (E:) label to Archive`; Apply → label column updates. E-006/E-014 | implemented |
| F-14 | Change drive letter | medium | full | Choose a free letter → pending `Change letter (E:) to (F:)`; Apply → letter updates; an in-use letter is rejected. E-006/E-014 | implemented |
| F-15 | Hide / unhide partition | medium | partial | Hide → flag becomes Hidden and letter is cleared; Unhide → hidden flag clears. E-005 | implemented |
| F-16 | Set active partition | medium | partial | On MBR, Set Active → pending; Apply → target flag Active, other active flags clear. E-005 | implemented |
| F-17 | Convert to NTFS | medium | partial | On FAT32, Convert to NTFS → pending `Convert (E:) to NTFS on disk …`; Apply → FS becomes NTFS. E-005/E-014 | implemented |
| F-18 | Convert primary / logical | medium | partial | On MBR, Convert to Logical → flag Logical; Convert to Primary → flag Primary; GPT rejects the operation. E-005 | implemented |
| F-19 | Change partition type ID | medium | partial | Enter `0C` → pending `Change (E:) type to 0x0C`; Apply → Properties shows `0x0C`. E-006 | implemented |
| F-20 | Change serial number | medium | partial | Enter `DEADBEEF` → pending `Change (E:) Serial Number`; Apply → Properties shows the new serial. E-006 | implemented |
| F-21 | Partition alignment | low | partial | Choose 4096 → pending `Align Partition E: to 4096`; Apply completes without structural change. E-006 | implemented |
| F-22 | Wipe partition / hard drive / unallocated space | high | partial | Choose passes 1–100 → pending wipe row; Apply clears partition data (partition/disk variants clear their targets). E-006 | implemented |
| F-23 | Initialize disk | high | full | On a disk with no partitions, choose MBR/GPT → pending `Initialize disk N to GPT`; Apply → style column updates. E-006 | implemented |
| F-24 | Convert MBR/GPT | high | partial | On a ≤2 TB disk with ≤4 primaries, convert → pending `Convert disk N to GPT`; Apply → style changes; >2 TB or >4 primaries is rejected. E-013 | implemented |
| F-25 | Rebuild MBR | medium | partial | On MBR, choose OS type → pending `Rebuild MBR on Disk N`; Apply → disk signature changes. E-006 | implemented |
| F-26 | Delete all partitions | high | full | Choose delete-all (optionally wipe) → pending; Apply → disk has zero partitions. E-006 | implemented |
| F-27 | Surface test | medium | partial | Start → total/current progress advances, sector log grows, bad-sector count stays 0 and “Checking finished” appears. E-006 | partial |
| F-28 | Check partition | medium | partial | Select chkdsk / bad-sector options → pending `Check (E:)`; Apply logs success. E-006 | partial |
| F-29 | Partition properties (General / Partition Info / File System Info) | medium | full | Open Properties → three tabs show disk, letter, FS, label, size, used/free, first/last sector, type ID, serial, style. E-006 | implemented |
| F-30 | Disk properties | medium | partial | Open disk Properties → model, bus, signature, style, size, sector counts, partition counts. E-006 | implemented |
| F-31 | Quick Partition | high | partial | Select disk 1, Quick Partition, count 4 → preview; Start → deletes existing partitions and creates 4 equal NTFS partitions with letters. E-006/E-013 | implemented |
| F-32 | Disk Clone Wizard | high | partial | Choose source/destination, quick or sector method, Finish → pending `Clone disk N to disk M`; Apply copies partition metadata and sizes. E-005/E-013 | partial |
| F-33 | Partition Clone Wizard | high | partial | Choose source partition/destination disk, method, Finish → pending clone; Apply creates a copy in the destination gap. E-006 | partial |
| F-34 | Extend Partition Wizard | high | partial | Choose partition, enter new size, Finish → pending resize; Apply grows into adjacent free space. E-005 | partial |
| F-35 | Migrate OS to SSD/HDD | high | partial | Choose destination disk, Finish → pending disk clone; Apply recreates the source layout on the destination. E-005 | partial |
| F-36 | Partition Recovery Wizard | high | partial | Choose disk, Scan → found-partition list; Finish → pending recovery; Apply creates recovered NTFS partitions in gaps. E-005 | partial |
| F-37 | Backup/Restore Wizard | medium | none | Wizard entry opens a labeled stub explaining that backup is delegated to AOMEI Backupper. TODO(JSB-PQM-G-004) | stub |
| F-38 | Make Bootable Media Wizard | medium | none | Entry opens a labeled stub citing missing Windows AIK/ADK. TODO(JSB-PQM-G-005) | stub |
| F-39 | Windows To Go Creator | medium | none | Entry opens a labeled stub citing the required Windows image/USB device. TODO(JSB-PQM-G-005) | stub |
| F-40 | Integrate to Recovery Env | low | none | Entry opens a labeled stub citing the missing recovery environment. TODO(JSB-PQM-G-005) | stub |
| F-41 | SSD Secure Erase Wizard | medium | none | Entry opens a labeled stub citing the physical SSD requirement. TODO(JSB-PQM-G-006) | stub |
| F-42 | Dynamic Disk Converter / Dynamic Volume Management | medium | none | Entries open labeled stubs citing the separate Dynamic Disk Manager component. TODO(JSB-PQM-G-004) | stub |
| F-43 | Partition Backup | low | none | Menu entry opens a labeled stub citing AOMEI Backupper. TODO(JSB-PQM-G-004) | stub |
| F-44 | Settings: language, UX program, check-before-execution | medium | partial | Change language/UX/check option, OK, restart → state JSON retains the values. Language copy is stored, not applied to every string. E-011 | partial |
| F-45 | Help, About, Register, update check | medium | full | About shows product/version/copyright and the recreation disclosure; Register accepts a non-empty code; update check shows the target copy; no Buy Now link or Purchase menu is present. E-016 | implemented |
| F-46 | Command-line partitioning | high | partial | `--cli create/resize/format/merge/split/allocate/apply/list` mutate the same state used by the GUI; `selftest` runs 43 checks. E-015/G-001 | partial |
| F-47 | Local persistence | high | full | Apply operations, close, restart → grid reflects the committed model; state file is `%LOCALAPPDATA%\JSB-PQM\jsb_pqm_state.json`. E-011 | implemented |
| F-48 | BitLocker context actions | medium | none | Context menu shows the observed BitLocker submenu; each entry opens a labeled stub. TODO(JSB-PQM-G-004) | stub |
| F-49 | Embedded promo/ad WebView2 pages | low | none | Not reproduced; the console does not display ads. TODO(JSB-PQM-G-009) | not implemented |
| F-50 | Live update service | low | none | Update check is the target's static “latest version” copy. TODO(JSB-PQM-G-011) | stub |
| F-51 | Licence validation service | medium | none | Register accepts any non-empty code; server validation is declared absent. TODO(JSB-PQM-G-008) | partial |

## Delivery contract (restated)

- **Artifact**: standalone Windows desktop project plus console companion.
- **Runtime**: .NET Framework 4.x, compiled with the in-box `csc.exe` 4.0.30319; no SDK, NuGet, or global install.
- **Install**: `build-setup.cmd` from a clean checkout, or run `dist\jsb-pqm-setup.exe`.
- **Start**: `dist\jsb-pqm.exe` (GUI) or `dist\jsb-pqm-cli.exe --cli …` (CLI). No port.
- **Deps**: BCL only (`System`, `System.Core`, `System.Drawing`, `System.Windows.Forms`, `System.Web.Extensions`); no external lockfile is required.
- **Assets**: brand mark and all icons are drawn at runtime; extracted evidence is shipped under `evidence/` with provenance. No third-party runtime assets.
- **External**: no required network calls to boot; Buy/Help links open the target's real URLs. No unreachable service is mocked on the boot path.
- **Persistence**: real local JSON store (`jsb_pqm_state.json`); the target's physical-disk store is substituted and declared.
- **Secrets**: none; `.env.example` documents the optional `JSB_PQM_STATE_DIR`.
- **Naming**: canonical `JSB-PQM`; derived forms in [NAMING.md](NAMING.md).

## Exit condition

Every identified feature is listed above with either an observable acceptance check tied to evidence or a `JSB-PQM-G-*` entry explaining why no check can yet be defined. This is coverage of the inspected surface, not a claim that every target feature was discovered.



