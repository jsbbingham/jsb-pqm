using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace JsbPqm
{
    public enum DiskStyle { MBR = 0, GPT = 1 }
    public enum PartKind { Primary = 0, Logical = 1 }

    public class Partition
    {
        public int Id;
        public int DiskNumber;
        public string Letter = "";
        public string Label = "";
        public string FileSystem = "NTFS";
        public long SizeBytes;
        public long UsedBytes;
        public long Offset;
        public PartKind Kind = PartKind.Primary;
        public bool Active;
        public bool Hidden;
        public bool System;
        public bool Boot;
        public int TypeId = 0x07;
        public string Serial = "00000000";
        public string Status = "Healthy";

        public long FreeBytes { get { return SizeBytes - UsedBytes; } }
        public string Display { get { return Letter.Length > 0 ? "(" + Letter + ":)" : Label; } }
    }

    public class Disk
    {
        public int Number;
        public DiskStyle Style = DiskStyle.MBR;
        public string Model = "Virtual Disk";
        public string BusType = "SATA";
        public long SizeBytes;
        public bool Removable;
        public bool Offline;
        public bool Dynamic;
        public string Signature = "00000000";
        public int BytesPerSector = 512;
        public List<Partition> Partitions = new List<Partition>();

        public void Sort() { Partitions.Sort(delegate(Partition a, Partition b) { return a.Offset.CompareTo(b.Offset); }); }

        public List<Gap> Gaps()
        {
            Sort();
            var list = new List<Gap>();
            long cursor = 0;
            foreach (Partition p in Partitions)
            {
                if (p.Offset > cursor) list.Add(new Gap { Start = cursor, Length = p.Offset - cursor });
                long end = p.Offset + p.SizeBytes;
                if (end > cursor) cursor = end;
            }
            if (cursor < SizeBytes) list.Add(new Gap { Start = cursor, Length = SizeBytes - cursor });
            return list;
        }

        public Gap LargestGap()
        {
            Gap best = null;
            foreach (Gap g in Gaps()) if (best == null || g.Length > best.Length) best = g;
            return best;
        }

        public bool Overlaps(long offset, long size, int ignoreId)
        {
            foreach (Partition p in Partitions)
            {
                if (p.Id == ignoreId) continue;
                if (offset < p.Offset + p.SizeBytes && p.Offset < offset + size) return true;
            }
            return false;
        }
    }

    public class Gap
    {
        public long Start;
        public long Length;
    }

    public class PendingOperation
    {
        public string Kind = "";
        public Dictionary<string, string> Args = new Dictionary<string, string>();
        public string Description = "";
        public bool RebootRequired;

        public string Get(string key, string fallback)
        {
            string v;
            return Args.TryGetValue(key, out v) ? v : fallback;
        }
        public long GetLong(string key, long fallback)
        {
            string v;
            long n;
            if (Args.TryGetValue(key, out v) && long.TryParse(v, out n)) return n;
            return fallback;
        }
        public int GetInt(string key, int fallback)
        {
            string v;
            int n;
            if (Args.TryGetValue(key, out v) && int.TryParse(v, out n)) return n;
            return fallback;
        }
        public bool GetBool(string key)
        {
            string v;
            return Args.TryGetValue(key, out v) && v == "1";
        }
    }

    public class State
    {
        public int SchemaVersion = 1;
        public string Product = "JSB-PQM";
        public List<Disk> Disks = new List<Disk>();
        public List<PendingOperation> Pending = new List<PendingOperation>();
        public int PendingIndex = 0;
        public int NextPartitionId = 100;
        public bool CheckBeforeExecution = true;
        public bool AutoFixErrors;
        public bool UxImprovement = true;
        public string Language = "en";
        public string Seed = "demo";
        public string SavedAt = "";

        public Partition FindPartition(int id)
        {
            foreach (Disk d in Disks) foreach (Partition p in d.Partitions) if (p.Id == id) return p;
            return null;
        }
        public Disk FindDisk(int number)
        {
            foreach (Disk d in Disks) if (d.Number == number) return d;
            return null;
        }
        public Disk DiskOf(Partition p)
        {
            return p == null ? null : FindDisk(p.DiskNumber);
        }
        public Partition SelectedPartition;
        public int SelectedDisk = 0;

        public Partition NewPartition(Disk d)
        {
            Partition p = new Partition();
            p.Id = NextPartitionId++;
            p.DiskNumber = d.Number;
            return p;
        }
    }

    public static class Fmt
    {
        public static string Size(long bytes)
        {
            double b = bytes;
            if (b >= 1024.0 * 1024 * 1024 * 1024) return (b / (1024.0 * 1024 * 1024 * 1024)).ToString("0.00", CultureInfo.InvariantCulture) + " TB";
            if (b >= 1024.0 * 1024 * 1024) return (b / (1024.0 * 1024 * 1024)).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
            if (b >= 1024.0 * 1024) return (b / (1024.0 * 1024)).ToString("0.00", CultureInfo.InvariantCulture) + " MB";
            if (b >= 1024.0) return (b / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) + " KB";
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }

        public static string Percent(long used, long total)
        {
            if (total <= 0) return "0.00%";
            return ((used * 100.0) / total).ToString("0.00", CultureInfo.InvariantCulture) + "%";
        }

        public static long ParseSize(string text)
        {
            if (string.IsNullOrEmpty(text)) throw new FormatException("Size is empty.");
            string s = text.Trim().ToUpperInvariant().Replace(" ", "");
            double mult = 1024.0 * 1024.0;
            if (s.EndsWith("TB") || s.EndsWith("T")) { mult = 1024.0 * 1024 * 1024 * 1024; s = s.TrimEnd('B').TrimEnd('T'); }
            else if (s.EndsWith("GB") || s.EndsWith("G")) { mult = 1024.0 * 1024 * 1024; s = s.TrimEnd('B').TrimEnd('G'); }
            else if (s.EndsWith("MB") || s.EndsWith("M")) { mult = 1024.0 * 1024; s = s.TrimEnd('B').TrimEnd('M'); }
            else if (s.EndsWith("KB") || s.EndsWith("K")) { mult = 1024.0; s = s.TrimEnd('B').TrimEnd('K'); }
            else if (s.EndsWith("B")) { mult = 1.0; s = s.TrimEnd('B'); }
            double val;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out val) || val < 0) throw new FormatException("Invalid size: " + text);
            long result = (long)(val * mult);
            if (result < 0) result = 0;
            return result;
        }

        public static string Hex(int v) { return "0x" + v.ToString("X2", CultureInfo.InvariantCulture); }
    }

    public static class Store
    {
        public static string Dir()
        {
            string env = Environment.GetEnvironmentVariable("JSB_PQM_STATE_DIR");
            if (!string.IsNullOrEmpty(env)) return env;
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(local, "JSB-PQM");
        }

        public static string PathFile() { return Path.Combine(Dir(), "jsb_pqm_state.json"); }

        public static State Load()
        {
            try
            {
                string f = PathFile();
                if (!File.Exists(f)) return null;
                string json = File.ReadAllText(f, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = 16 * 1024 * 1024;
                State s = ser.Deserialize<State>(json);
                if (s == null || s.Disks == null) return null;
                return s;
            }
            catch { return null; }
        }

        public static void Save(State s)
        {
            try
            {
                Directory.CreateDirectory(Dir());
                s.SavedAt = DateTime.Now.ToString("s", CultureInfo.InvariantCulture);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = 16 * 1024 * 1024;
                string json = ser.Serialize(s);
                File.WriteAllText(PathFile(), json, new UTF8Encoding(false));
            }
            catch { /* labeled local substitute; storage failure must not crash the shell */ }
        }
    }

    public static class Seeder
    {
        static Partition P(State s, Disk d, char letter, string label, string fs, long size, long used, long offset, PartKind kind, bool system, bool boot, bool hidden, int typeId)
        {
            Partition p = s.NewPartition(d);
            p.Letter = letter == '\0' ? "" : letter.ToString();
            p.Label = label;
            p.FileSystem = fs;
            p.SizeBytes = size;
            p.UsedBytes = used;
            p.Offset = offset;
            p.Kind = kind;
            p.System = system;
            p.Boot = boot;
            p.Hidden = hidden;
            p.TypeId = typeId;
            p.Active = boot;
            d.Partitions.Add(p);
            return p;
        }

        public static State Demo()
        {
            State s = new State();
            s.Seed = "demo";
            long mb = 1024L * 1024L;
            long gb = 1024L * mb;

            Disk d0 = new Disk();
            d0.Number = 0; d0.Style = DiskStyle.GPT; d0.Model = "Samsung SSD 980 PRO 500GB"; d0.BusType = "NVMe";
            d0.SizeBytes = 500L * 1024 * mb;
            d0.Signature = "A1B2C3D4";
            s.Disks.Add(d0);
            long off = 1024 * 1024;
            P(s, d0, '\0', "EFI System Partition", "FAT32", 100 * mb, 32 * mb, off, PartKind.Primary, true, true, false, 0xEF); off += 100 * mb;
            P(s, d0, '\0', "Microsoft Reserved", "Other", 16 * mb, 0, off, PartKind.Primary, false, false, true, 0x0D); off += 16 * mb;
            P(s, d0, 'C', "System", "NTFS", 237 * gb, 148 * gb, off, PartKind.Primary, true, true, false, 0x07); off += 237 * gb;
            P(s, d0, '\0', "Recovery", "NTFS", 529 * mb, 320 * mb, off, PartKind.Primary, false, false, true, 0x27); off += 529 * mb;
            d0.Sort();

            Disk d1 = new Disk();
            d1.Number = 1; d1.Style = DiskStyle.MBR; d1.Model = "WDC WD10EZEX-08WN4A0"; d1.BusType = "SATA";
            d1.SizeBytes = 1000L * 1024 * mb;
            d1.Signature = "5E6F7A8B";
            s.Disks.Add(d1);
            P(s, d1, 'D', "Data", "NTFS", 200 * gb, 84 * gb, 1024 * 1024, PartKind.Primary, false, false, false, 0x07);
            d1.Sort();

            Disk d2 = new Disk();
            d2.Number = 2; d2.Style = DiskStyle.MBR; d2.Model = "SanDisk Ultra USB 3.0"; d2.BusType = "USB";
            d2.SizeBytes = 29L * 1024 * mb + 700 * mb;
            d2.Removable = true;
            d2.Signature = "11AA22BB";
            s.Disks.Add(d2);
            P(s, d2, 'U', "USB", "FAT32", 29L * 1024 * mb + 600 * mb, 4 * gb, 1024 * 1024, PartKind.Primary, false, false, false, 0x0C);
            d2.Sort();
            return s;
        }

        public static State Host()
        {
            State s = new State();
            s.Seed = "host";
            long mb = 1024L * 1024L;
            long gb = 1024L * mb;
            long total = 0;
            DriveInfo[] drives = null;
            try { drives = DriveInfo.GetDrives(); } catch { }
            List<DriveInfo> fixedDrives = new List<DriveInfo>();
            if (drives != null)
            {
                foreach (DriveInfo di in drives)
                {
                    try
                    {
                        if (di.DriveType == DriveType.Fixed && di.IsReady && di.TotalSize > 0) fixedDrives.Add(di);
                    }
                    catch { }
                }
            }
            if (fixedDrives.Count == 0)
            {
                State demo = Demo();
                demo.Seed = "host-fallback";
                return demo;
            }
            foreach (DriveInfo di in fixedDrives) total += di.TotalSize;
            total += 512 * mb;
            if (total < 128 * gb) total = 128 * gb;

            Disk d0 = new Disk();
            d0.Number = 0; d0.Style = total > 2L * 1024 * gb ? DiskStyle.GPT : DiskStyle.GPT;
            d0.Model = "Host fixed disk (read-only seed)"; d0.BusType = "SATA";
            d0.SizeBytes = total; d0.Signature = "4A5B6C7D";
            s.Disks.Add(d0);
            long off = 1024 * 1024;
            P(s, d0, '\0', "EFI System Partition", "FAT32", 100 * mb, 32 * mb, off, PartKind.Primary, true, true, false, 0xEF); off += 100 * mb;
            P(s, d0, '\0', "Microsoft Reserved", "Other", 16 * mb, 0, off, PartKind.Primary, false, false, true, 0x0D); off += 16 * mb;
            foreach (DriveInfo di in fixedDrives)
            {
                char letter = '\0';
                try { if (di.Name.Length >= 2) letter = di.Name[0]; } catch { }
                string label = "";
                try { label = di.VolumeLabel; } catch { }
                if (string.IsNullOrEmpty(label)) label = "Local Disk";
                string fs = "NTFS";
                try { fs = string.IsNullOrEmpty(di.DriveFormat) ? "NTFS" : di.DriveFormat; } catch { }
                long used = 0;
                try { used = di.TotalSize - di.AvailableFreeSpace; } catch { }
                long size = 0;
                try { size = di.TotalSize; } catch { }
                if (size <= 0) continue;
                if (off + size > d0.SizeBytes) size = d0.SizeBytes - off - 16 * mb;
                P(s, d0, letter, label, fs, size, used, off, PartKind.Primary, true, true, false, 0x07);
                off += size;
            }
            P(s, d0, '\0', "Recovery", "NTFS", 529 * mb, 320 * mb, off, PartKind.Primary, false, false, true, 0x27);
            d0.Sort();

            Disk d1 = new Disk();
            d1.Number = 1; d1.Style = DiskStyle.MBR; d1.Model = "Virtual disk for pending operations"; d1.BusType = "SATA";
            d1.SizeBytes = 1000L * 1024 * mb; d1.Signature = "5E6F7A8B";
            s.Disks.Add(d1);
            P(s, d1, 'D', "Data", "NTFS", 200 * gb, 84 * gb, 1024 * 1024, PartKind.Primary, false, false, false, 0x07);
            d1.Sort();
            return s;
        }
    }
}
