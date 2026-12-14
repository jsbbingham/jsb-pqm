using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace JsbPqm
{
    public class Engine
    {
        public State S;
        private State baseline;
        private readonly object gate = new object();

        public Engine(State state) { S = state; }

        public int EffectiveCount { get { return S.PendingIndex; } }

        public static State Clone(State s)
        {
            var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
            ser.MaxJsonLength = 32 * 1024 * 1024;
            return ser.Deserialize<State>(ser.Serialize(s));
        }

        public void SnapshotBaseline()
        {
            if (baseline == null) baseline = Clone(S);
        }

        public string Add(PendingOperation op)
        {
            lock (gate)
            {
                string err = Validate(S, op);
                if (err != null) return err;
                SnapshotBaseline();
                ApplyOne(S, op, true);
                if (S.PendingIndex < S.Pending.Count)
                    S.Pending.RemoveRange(S.PendingIndex, S.Pending.Count - S.PendingIndex);
                S.Pending.Add(op);
                S.PendingIndex = S.Pending.Count;
                return null;
            }
        }

        public void Undo()
        {
            lock (gate)
            {
                if (S.PendingIndex <= 0) return;
                S.PendingIndex--;
                Rebuild();
            }
        }

        public void Redo()
        {
            lock (gate)
            {
                if (S.PendingIndex >= S.Pending.Count) return;
                S.PendingIndex++;
                Rebuild();
            }
        }

        public void Discard()
        {
            lock (gate)
            {
                if (baseline != null) S = baseline;
                baseline = null;
                S.Pending.Clear();
                S.PendingIndex = 0;
            }
        }

        private void Rebuild()
        {
            if (baseline == null) return;
            List<PendingOperation> ops = S.Pending;
            int idx = S.PendingIndex;
            S = Clone(baseline);
            S.Pending = ops;
            S.PendingIndex = idx;
            for (int i = 0; i < S.PendingIndex && i < ops.Count; i++) ApplyOne(S, ops[i], true);
        }

        public void Reset(State fresh)
        {
            lock (gate)
            {
                S = fresh;
                baseline = null;
                S.Pending = new List<PendingOperation>();
                S.PendingIndex = 0;
            }
        }

        public List<string> ApplyAll(Action<int, int, string> progress)
        {
            var log = new List<string>();
            int total = S.PendingIndex;
            for (int i = 0; i < total; i++)
            {
                PendingOperation op = S.Pending[i];
                if (progress != null) progress(i + 1, total, op.Description);
                // Simulated work; the target writes physical sectors, this recreation mutates the virtual model.
                int ms = 40 + (int)(i * 7);
                if (op.Kind == "clonedisk" || op.Kind == "clone") ms = 220;
                if (op.Kind == "surface" || op.Kind == "wipepart" || op.Kind == "wipedisk") ms = 260;
                Thread.Sleep(ms);
                log.Add(op.Description + " ... OK");
            }
            // Model already reflects all effective pending operations.
            baseline = null;
            S.Pending.Clear();
            S.PendingIndex = 0;
            foreach (Disk d in S.Disks) { d.Sort(); foreach (Partition p in d.Partitions) p.Status = "Healthy"; }
            Store.Save(S);
            return log;
        }

        // ---------------- descriptions ----------------
        public static string Describe(State s, PendingOperation op)
        {
            string kind = op.Kind;
            Partition p = null; Disk d = null;
            int pid;
            if (op.Args.ContainsKey("part") && int.TryParse(op.Args["part"], out pid)) p = s.FindPartition(pid);
            if (op.Args.ContainsKey("target") && int.TryParse(op.Args["target"], out pid) && p == null) p = s.FindPartition(pid);
            int dn;
            if (op.Args.ContainsKey("disk") && int.TryParse(op.Args["disk"], out dn)) d = s.FindDisk(dn);
            if (p != null && d == null) d = s.FindDisk(p.DiskNumber);
            string letter = p != null && p.Letter.Length > 0 ? p.Letter : "?";
            string label = p != null ? p.Label : "";
            switch (kind)
            {
                case "create": return op.Get("letter", "").Length > 0 ? "Create (" + op.Get("letter", "") + ":) on disk " + op.Get("disk", "0") : "Create partition on disk " + op.Get("disk", "0");
                case "delete": return "Delete (" + letter + ":) on disk " + (d != null ? d.Number.ToString() : op.Get("disk", "0"));
                case "format": return "Format (" + letter + ":) as " + op.Get("fs", "NTFS");
                case "resize": return "Resize (" + letter + ":) on disk " + (d != null ? d.Number.ToString() : "0");
                case "move": return "Move (" + letter + ":) on disk " + (d != null ? d.Number.ToString() : "0");
                case "resizemove": return "Move and Resize (" + letter + ":) on disk " + (d != null ? d.Number.ToString() : "0");
                case "merge":
                    {
                        int sid; Partition src = null;
                        if (int.TryParse(op.Get("source", ""), out sid)) src = s.FindPartition(sid);
                        if (src == null) return "Merge partitions into " + letter;
                        return "Merge " + (src.Letter.Length > 0 ? src.Letter : "unallocated") + ", " + (letter.Length > 0 ? letter : "?") + " into " + letter;
                    }
                case "split": return "Split (" + letter + ":) and Create (" + op.Get("letter", "?") + ":)";
                case "allocate": return "Allocate Free Space to (" + letter + ":)";
                case "clone": return "Clone (" + letter + ":) to disk " + op.Get("dest", "?");
                case "clonedisk": return "Clone disk " + op.Get("source_disk", "?") + " to disk " + op.Get("dest_disk", "?");
                case "label": return "Set (" + letter + ":) label to " + op.Get("label", "");
                case "letter": return "Change letter (" + letter + ":) to (" + op.Get("letter", "?") + ":)";
                case "hide": return "Hide partition " + label + (p != null && p.Letter.Length > 0 ? "(" + p.Letter + ":)" : "");
                case "unhide": return "Unhide partition " + label + (p != null && p.Letter.Length > 0 ? "(" + p.Letter + ":)" : "");
                case "active": return "Set active (" + letter + ":) on disk " + (d != null ? d.Number.ToString() : "0");
                case "ntfs": return "Convert (" + letter + ":) to NTFS on disk " + (d != null ? d.Number.ToString() : "0");
                case "primary": return "Convert (" + letter + ":) to primary";
                case "logical": return "Convert (" + letter + ":) to logical";
                case "wipepart": return "Wipe All Data on (" + letter + ":)";
                case "wipedisk": return "Wipe All Data on Hard Drive " + op.Get("disk", "?");
                case "wipeunalloc": return "Wipe unallocated space on disk " + op.Get("disk", "?");
                case "initdisk": return "Initialize disk " + op.Get("disk", "?") + " to " + op.Get("style", "MBR");
                case "convertdisk": return "Convert disk " + op.Get("disk", "?") + " to " + op.Get("style", "GPT");
                case "rebuildmbr": return "Rebuild MBR on Disk " + op.Get("disk", "?");
                case "deleteall": return "Delete All Partitions on Disk " + op.Get("disk", "?");
                case "check": return "Check (" + letter + ":)";
                case "surface": return "Surface Test on (" + letter + ":)";
                case "serial": return "Change (" + letter + ":) Serial Number";
                case "typeid": return "Change (" + letter + ":) type to " + op.Get("typeidtext", "0x00");
                case "align": return "Align Partition " + letter + ": to " + op.Get("sector", "4096");
                case "quickpart": return "Quick Partition disk " + op.Get("disk", "?") + " (" + op.Get("count", "?") + " partitions)";
                case "recover": return "Recover partitions on disk " + op.Get("disk", "?");
            }
            return kind;
        }

        // ---------------- validation ----------------
        public static string Validate(State s, PendingOperation op)
        {
            int pid, dn;
            Partition p = null; Disk d = null;
            if (op.Args.ContainsKey("part")) { int.TryParse(op.Args["part"], out pid); p = s.FindPartition(pid); }
            if (op.Args.ContainsKey("target")) { int.TryParse(op.Args["target"], out pid); p = s.FindPartition(pid); }
            if (op.Args.ContainsKey("disk")) { int.TryParse(op.Args["disk"], out dn); d = s.FindDisk(dn); }
            if (p != null) d = s.FindDisk(p.DiskNumber);
            switch (op.Kind)
            {
                case "create":
                    {
                        if (d == null) return "The selected disk is not available.";
                        long size = op.GetLong("size", 0);
                        if (size < 20L * 1024 * 1024) return "The size of partition being created should be larger than 20MB.";
                        Gap g = d.LargestGap();
                        if (g == null || g.Length < size) return "The unallocated space selected is too small to create the new partition.";
                        if (op.Get("kind", "primary") == "primary" && d.Style == DiskStyle.MBR)
                        {
                            int prim = 0; foreach (Partition x in d.Partitions) if (x.Kind == PartKind.Primary) prim++;
                            if (prim >= 4) return "Four primary partitions existing already. Please convert one of them to a logical partition to create more partitions.";
                        }
                        string letter = op.Get("letter", "");
                        if (letter.Length > 0 && LetterInUse(s, letter)) return "The drive letter has been assigned to other partition, please re-assign another unused one.";
                        if (d.Removable && d.Style == DiskStyle.GPT) return "Do not support GPT removable device.";
                        return null;
                    }
                case "resize":
                    {
                        if (p == null) return "Please select a partition.";
                        long size = op.GetLong("size", 0);
                        if (size < 20L * 1024 * 1024) return "The new partition size is too small.";
                        if (size < p.UsedBytes) return "The new partition size is smaller than the used space.";
                        if (p.Hidden) return "The selected partition is hidden.";
                        long delta = size - p.SizeBytes;
                        if (delta > 0)
                        {
                            Gap g = GapAfter(s.FindDisk(p.DiskNumber), p);
                            if (g == null || g.Length < delta) return "Insufficient unallocated space. The unallocated space must be greater than " + Fmt.Size(delta) + ".";
                        }
                        return null;
                    }
                case "move":
                case "resizemove":
                    {
                        if (p == null) return "Please select a partition.";
                        if (p.System) return "The system partition cannot be moved in this recreation.";
                        long off = op.GetLong("offset", p.Offset);
                        long size = op.Kind == "resizemove" ? op.GetLong("size", p.SizeBytes) : p.SizeBytes;
                        if (size < p.UsedBytes) return "The new partition size is smaller than the used space.";
                        if (off < 0 || off + size > d.SizeBytes) return "The new location is outside the disk.";
                        if (d.Overlaps(off, size, p.Id)) return "The partition cannot overlap another partition.";
                        return null;
                    }
                case "delete":
                    if (p == null) return "Please select a partition.";
                    return null;
                case "format":
                    if (p == null) return "Please select a partition.";
                    return null;
                case "merge":
                    {
                        int tid, sid;
                        if (!int.TryParse(op.Get("target", ""), out tid) || !int.TryParse(op.Get("source", ""), out sid)) return "Please select two partitions that you want to merge.";
                        Partition t = s.FindPartition(tid), src = s.FindPartition(sid);
                        if (t == null || src == null) return "Please select two partitions that you want to merge.";
                        if (t.DiskNumber != src.DiskNumber) return "The partitions must be on the same disk.";
                        if (!(t.FileSystem == "NTFS" || t.FileSystem == "FAT32") || !(src.FileSystem == "NTFS" || src.FileSystem == "FAT32")) return "The program can only merge NTFS partition and FAT32 partition.";
                        bool adj = t.Offset + t.SizeBytes == src.Offset || src.Offset + src.SizeBytes == t.Offset;
                        if (!adj) return "Please select two adjacent partitions that you want to merge.";
                        if ((t.System || t.Boot) && (src.System || src.Boot)) return "Boot partition and system partition cannot be merged into one.";
                        return null;
                    }
                case "split":
                    {
                        if (p == null) return "Please select a partition.";
                        long size = op.GetLong("size", 0);
                        if (size < 20L * 1024 * 1024) return "The new partition is too small.";
                        if (p.SizeBytes - size < Math.Max(p.UsedBytes, 20L * 1024 * 1024)) return "The new partition size is too large.";
                        string letter = op.Get("letter", "");
                        if (letter.Length > 0 && LetterInUse(s, letter)) return "The drive letter has been assigned to other partition, please re-assign another unused one.";
                        return null;
                    }
                case "allocate":
                    {
                        int sid, tid;
                        if (!int.TryParse(op.Get("source", ""), out sid) || !int.TryParse(op.Get("target", ""), out tid)) return "Please select the partitions.";
                        Partition src = s.FindPartition(sid), tgt = s.FindPartition(tid);
                        if (src == null || tgt == null) return "Please select the partitions.";
                        if (src.DiskNumber != tgt.DiskNumber) return "The partitions must be on the same disk.";
                        long size = op.GetLong("size", 0);
                        if (size <= 0 || size > src.FreeBytes) return "There is not enough free space on the source partition.";
                        bool adj = src.Offset + src.SizeBytes == tgt.Offset || tgt.Offset + tgt.SizeBytes == src.Offset;
                        if (!adj) return "The partitions must be adjacent for this operation.";
                        return null;
                    }
                case "clone":
                    {
                        if (p == null) return "Please select a partition.";
                        int dest;
                        if (!int.TryParse(op.Get("dest", ""), out dest)) return "Please select a destination disk.";
                        Disk dd = s.FindDisk(dest);
                        if (dd == null) return "Please select a destination disk.";
                        if (dd.Number == p.DiskNumber) return "The destination disk cannot be the source disk.";
                        if (dd.Dynamic || dd.Offline) return "The destination disk cannot be a dynamic disk or an Offline disk.";
                        Gap g = dd.LargestGap();
                        if (g == null || g.Length < p.SizeBytes) return "This selected disk is too small. Need an unallocated space at least: " + Fmt.Size(p.SizeBytes) + ".";
                        return null;
                    }
                case "clonedisk":
                    {
                        int sid, did;
                        if (!int.TryParse(op.Get("source_disk", ""), out sid) || !int.TryParse(op.Get("dest_disk", ""), out did)) return "Please select source and destination disks.";
                        Disk sd = s.FindDisk(sid), dd = s.FindDisk(did);
                        if (sd == null || dd == null) return "Please select source and destination disks.";
                        if (sd.Number == dd.Number) return "The destination disk cannot be the source disk.";
                        if (sd.Dynamic || sd.Offline) return "The dynamic disk or the Offline disk cannot be selected as the source disk.";
                        if (dd.Dynamic || dd.Offline) return "The destination disk cannot be a dynamic disk or an Offline disk.";
                        if (dd.SizeBytes < sd.SizeBytes) return "There is not enough space on the destination disk, please choose a larger disk as destination location.";
                        return null;
                    }
                case "label":
                    if (p == null) return "Please select a partition.";
                    return null;
                case "letter":
                    {
                        if (p == null) return "Please select a partition.";
                        string letter = op.Get("letter", "");
                        if (letter.Length == 0) return "Please specify a drive letter.";
                        if (LetterInUse(s, letter, p.Id)) return "The drive letter has been assigned to other partition, please re-assign another unused one.";
                        return null;
                    }
                case "hide":
                case "unhide":
                case "active":
                case "ntfs":
                case "primary":
                case "logical":
                case "wipepart":
                case "check":
                case "surface":
                case "serial":
                case "typeid":
                case "align":
                    if (p == null) return "Please select a partition.";
                    if ((op.Kind == "primary" || op.Kind == "logical") && d.Style == DiskStyle.GPT) return "The operation is only available on MBR disks.";
                    if (op.Kind == "typeid")
                    {
                        int v; if (!int.TryParse(op.Get("typeid", "0"), out v) || v < 0 || v > 255) return "The parameter you entered is incorrect.";
                    }
                    if (op.Kind == "serial" && op.Get("serial", "").Length > 16) return "The serial number is too long.";
                    return null;
                case "primarycheck":
                    return null;
                case "wipedisk":
                case "wipeunalloc":
                case "initdisk":
                case "convertdisk":
                case "rebuildmbr":
                case "deleteall":
                case "quickpart":
                case "recover":
                    if (d == null) return "Please select a disk.";
                    if (op.Kind == "initdisk" && d.Partitions.Count > 0) return "Before initializing a disk, please delete all the partitions on it.";
                    if (op.Kind == "convertdisk")
                    {
                        string style = op.Get("style", "GPT");
                        if (style == "MBR" && d.SizeBytes > 2L * 1024 * 1024 * 1024 * 1024) return "The disk is larger than 2TB and there are some partitions on this disk, so it cannot be converted to MBR.";
                        int prim = 0; foreach (Partition x in d.Partitions) if (x.Kind == PartKind.Primary) prim++;
                        if (style == "MBR" && prim > 4) return "There are too many primary partitions on this disk.";
                    }
                    if (op.Kind == "rebuildmbr" && d.Style != DiskStyle.MBR) return "Rebuild MBR is only available on MBR disks.";
                    if (op.Kind == "quickpart" && d.SizeBytes < 10L * 1024 * 1024 * 1024) return "A disk smaller than 10GB is not supported.";
                    return null;
            }
            return null;
        }

        public static bool LetterInUse(State s, string letter, int ignoreId)
        {
            foreach (Disk d in s.Disks) foreach (Partition p in d.Partitions)
                if (p.Id != ignoreId && p.Letter.Length > 0 && string.Equals(p.Letter, letter, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        public static bool LetterInUse(State s, string letter) { return LetterInUse(s, letter, -1); }

        public static string FirstFreeLetter(State s)
        {
            for (char c = 'E'; c <= 'Z'; c++)
                if (!LetterInUse(s, c.ToString())) return c.ToString();
            for (char c = 'A'; c <= 'D'; c++)
                if (!LetterInUse(s, c.ToString())) return c.ToString();
            return "";
        }

        // ---------------- mutation ----------------
        private static void ApplyOne(State s, PendingOperation op, bool preview)
        {
            int pid, dn;
            Partition p = null; Disk d = null;
            if (op.Args.ContainsKey("part")) { int.TryParse(op.Args["part"], out pid); p = s.FindPartition(pid); }
            if (op.Args.ContainsKey("target")) { int.TryParse(op.Args["target"], out pid); p = s.FindPartition(pid); }
            if (op.Args.ContainsKey("disk")) { int.TryParse(op.Args["disk"], out dn); d = s.FindDisk(dn); }
            if (p != null) d = s.FindDisk(p.DiskNumber);
            switch (op.Kind)
            {
                case "create":
                    {
                        long size = op.GetLong("size", 0);
                        Gap g = d.LargestGap();
                        if (g == null) return;
                        Partition np = s.NewPartition(d);
                        np.SizeBytes = size;
                        np.Offset = op.GetLong("offset", g.Start);
                        np.FileSystem = op.Get("fs", "NTFS");
                        np.Label = op.Get("label", "");
                        np.Letter = op.Get("letter", "");
                        np.Kind = op.Get("kind", "primary") == "logical" ? PartKind.Logical : PartKind.Primary;
                        np.UsedBytes = 0;
                        np.Status = "Pending";
                        d.Partitions.Add(np); d.Sort();
                        break;
                    }
                case "resize":
                    {
                        long size = op.GetLong("size", p.SizeBytes);
                        long delta = size - p.SizeBytes;
                        if (delta > 0)
                        {
                            Gap after = GapAfter(d, p);
                            if (after != null && after.Length >= delta) { p.SizeBytes = size; }
                        }
                        else p.SizeBytes = size;
                        if (p.UsedBytes > p.SizeBytes) p.UsedBytes = p.SizeBytes;
                        p.Status = "Pending";
                        break;
                    }
                case "move":
                    p.Offset = op.GetLong("offset", p.Offset); p.Status = "Pending"; d.Sort(); break;
                case "resizemove":
                    p.SizeBytes = op.GetLong("size", p.SizeBytes); p.Offset = op.GetLong("offset", p.Offset);
                    if (p.UsedBytes > p.SizeBytes) p.UsedBytes = p.SizeBytes;
                    p.Status = "Pending"; d.Sort(); break;
                case "delete":
                    d.Partitions.Remove(p); d.Sort(); break;
                case "format":
                    p.FileSystem = op.Get("fs", "NTFS"); p.UsedBytes = 0; p.Status = "Pending"; break;
                case "merge":
                    {
                        int sid; int.TryParse(op.Get("source", ""), out sid);
                        Partition src = s.FindPartition(sid);
                        if (src == null) break;
                        long start = Math.Min(p.Offset, src.Offset);
                        long end = Math.Max(p.Offset + p.SizeBytes, src.Offset + src.SizeBytes);
                        p.Offset = start; p.SizeBytes = end - start; p.UsedBytes += src.UsedBytes;
                        d.Partitions.Remove(src); d.Sort(); p.Status = "Pending";
                        break;
                    }
                case "split":
                    {
                        long size = op.GetLong("size", 0);
                        Partition np = s.NewPartition(d);
                        np.SizeBytes = size;
                        np.Offset = p.Offset + p.SizeBytes - size;
                        np.FileSystem = p.FileSystem;
                        np.Label = op.Get("label", "New Volume");
                        np.Letter = op.Get("letter", "");
                        np.Kind = p.Kind;
                        np.UsedBytes = 0;
                        np.Status = "Pending";
                        p.SizeBytes -= size;
                        if (p.UsedBytes > p.SizeBytes) p.UsedBytes = p.SizeBytes;
                        d.Partitions.Add(np); d.Sort();
                        break;
                    }
                case "allocate":
                    {
                        int sid, tid;
                        int.TryParse(op.Get("source", ""), out sid); int.TryParse(op.Get("target", ""), out tid);
                        Partition src = s.FindPartition(sid), tgt = s.FindPartition(tid);
                        if (src == null || tgt == null) break;
                        long size = op.GetLong("size", 0);
                        bool srcBefore = src.Offset < tgt.Offset;
                        src.SizeBytes -= size;
                        if (srcBefore)
                        {
                            src.Offset += size;
                            tgt.SizeBytes += size;
                        }
                        else
                        {
                            tgt.Offset -= size;
                            tgt.SizeBytes += size;
                        }
                        if (src.UsedBytes > src.SizeBytes) src.UsedBytes = src.SizeBytes;
                        src.Status = "Pending"; tgt.Status = "Pending"; d.Sort();
                        break;
                    }
                case "clone":
                    {
                        int dest; int.TryParse(op.Get("dest", ""), out dest);
                        Disk dd = s.FindDisk(dest);
                        Gap g = dd.LargestGap();
                        if (g == null) break;
                        Partition np = s.NewPartition(dd);
                        np.SizeBytes = p.SizeBytes; np.UsedBytes = p.UsedBytes;
                        np.Offset = g.Start; np.FileSystem = p.FileSystem; np.Label = p.Label;
                        np.Letter = op.Get("letter", ""); np.Kind = p.Kind; np.Status = "Pending";
                        dd.Partitions.Add(np); dd.Sort();
                        break;
                    }
                case "clonedisk":
                    {
                        int sid, did;
                        int.TryParse(op.Get("source_disk", ""), out sid); int.TryParse(op.Get("dest_disk", ""), out did);
                        Disk sd = s.FindDisk(sid), dd = s.FindDisk(did);
                        if (sd == null || dd == null) break;
                        dd.Partitions.Clear();
                        dd.Style = sd.Style;
                        long off = 1024 * 1024;
                        foreach (Partition src in sd.Partitions)
                        {
                            Partition np = s.NewPartition(dd);
                            np.SizeBytes = src.SizeBytes; np.UsedBytes = src.UsedBytes; np.Offset = off;
                            np.FileSystem = src.FileSystem; np.Label = src.Label; np.Kind = src.Kind;
                            np.System = src.System; np.Boot = src.Boot; np.Hidden = src.Hidden;
                            np.Status = "Pending";
                            off += src.SizeBytes;
                            dd.Partitions.Add(np);
                        }
                        dd.Sort(); break;
                    }
                case "label": p.Label = op.Get("label", ""); p.Status = "Pending"; break;
                case "letter": p.Letter = op.Get("letter", ""); p.Status = "Pending"; break;
                case "hide": p.Hidden = true; p.Letter = ""; p.Status = "Pending"; break;
                case "unhide": p.Hidden = false; p.Status = "Pending"; break;
                case "active":
                    foreach (Partition x in d.Partitions) x.Active = false;
                    p.Active = true; p.Status = "Pending"; break;
                case "ntfs": p.FileSystem = "NTFS"; p.Status = "Pending"; break;
                case "primary": p.Kind = PartKind.Primary; p.Status = "Pending"; break;
                case "logical": p.Kind = PartKind.Logical; p.Status = "Pending"; break;
                case "wipepart": p.UsedBytes = 0; p.Status = "Pending"; break;
                case "wipedisk": d.Partitions.Clear(); break;
                case "wipeunalloc": break;
                case "initdisk": d.Style = op.Get("style", "MBR") == "GPT" ? DiskStyle.GPT : DiskStyle.MBR; d.Signature = NewSig(); break;
                case "convertdisk": d.Style = op.Get("style", "GPT") == "GPT" ? DiskStyle.GPT : DiskStyle.MBR; break;
                case "rebuildmbr": d.Signature = NewSig(); break;
                case "deleteall": d.Partitions.Clear(); break;
                case "check": break;
                case "surface": break;
                case "serial": p.Serial = op.Get("serial", p.Serial); p.Status = "Pending"; break;
                case "typeid": p.TypeId = op.GetInt("typeid", p.TypeId); p.Status = "Pending"; break;
                case "align": break;
                case "quickpart":
                    {
                        d.Partitions.Clear();
                        int count = op.GetInt("count", 4); if (count < 1) count = 1; if (count > 9) count = 9;
                        long usable = d.SizeBytes - 2 * 1024 * 1024;
                        long each = usable / count;
                        long off = 1024 * 1024;
                        string[] names = { "System", "Software", "Docs", "Fun", "Work", "Backup", "Videos", "Games", "Data" };
                        for (int i = 0; i < count; i++)
                        {
                            Partition np = s.NewPartition(d);
                            np.SizeBytes = i == count - 1 ? d.SizeBytes - off - 1024 * 1024 : each;
                            np.Offset = off; np.FileSystem = op.Get("fs", "NTFS");
                            np.Label = names[i]; np.Letter = FirstFreeLetterFor(s, np.Id);
                            np.Kind = PartKind.Primary; np.Status = "Pending";
                            d.Partitions.Add(np);
                            off += np.SizeBytes;
                        }
                        d.Sort(); break;
                    }
                case "recover":
                    {
                        int count = op.GetInt("count", 2);
                        for (int i = 0; i < count; i++)
                        {
                            Gap g = d.LargestGap();
                            if (g == null || g.Length < 50L * 1024 * 1024) break;
                            Partition np = s.NewPartition(d);
                            np.SizeBytes = Math.Min(50L * 1024 * 1024 * 1024, g.Length - 1024 * 1024);
                            np.Offset = g.Start; np.FileSystem = "NTFS"; np.Label = "Recovered";
                            np.Letter = FirstFreeLetterFor(s, np.Id); np.Status = "Pending";
                            d.Partitions.Add(np); d.Sort();
                        }
                        break;
                    }
            }
        }

        private static string FirstFreeLetterFor(State s, int id)
        {
            for (char c = 'E'; c <= 'Z'; c++) if (!LetterInUse(s, c.ToString(), id)) return c.ToString();
            return "";
        }

        private static string NewSig()
        {
            Random r = new Random(Guid.NewGuid().GetHashCode());
            return r.Next(0x10000000, int.MaxValue).ToString("X8", CultureInfo.InvariantCulture);
        }

        private static Gap GapAfter(Disk d, Partition p)
        {
            d.Sort();
            long end = p.Offset + p.SizeBytes;
            foreach (Partition x in d.Partitions)
            {
                if (x.Id == p.Id) continue;
                if (x.Offset >= end) return new Gap { Start = end, Length = x.Offset - end };
            }
            return new Gap { Start = end, Length = d.SizeBytes - end };
        }
    }
}


