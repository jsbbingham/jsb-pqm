using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace JsbPqm
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--cli", StringComparison.OrdinalIgnoreCase))
            {
                AttachConsole(-1);
                try
                {
                    StreamWriter w = new StreamWriter(Console.OpenStandardOutput());
                    w.AutoFlush = true;
                    Console.SetOut(w);
                }
                catch { }
                return Cli.Run(args);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            State s = Store.Load();
            if (s == null)
            {
                s = Seeder.Host();
                Store.Save(s);
            }
            Cli.Normalize(s);
            Engine engine = new Engine(s);
            Application.Run(new MainForm(engine));
            return 0;
        }
    }

    public static class Cli
    {
        static int passed, failed;

        public static void Normalize(State s)
        {
            if (s.Disks == null) s.Disks = new List<Disk>();
            foreach (Disk d in s.Disks)
            {
                if (d.Partitions == null) d.Partitions = new List<Partition>();
                d.Sort();
            }
            if (s.Pending == null) s.Pending = new List<PendingOperation>();
            if (s.PendingIndex < 0) s.PendingIndex = 0;
            if (s.PendingIndex > s.Pending.Count) s.PendingIndex = s.Pending.Count;
            if (s.NextPartitionId < 100) s.NextPartitionId = 100;
            if (s.PendingIndex == 0) foreach (Disk d in s.Disks) foreach (Partition p in d.Partitions) p.Status = "Healthy";
        }

        public static int Run(string[] argv)
        {
            string cmd = argv.Length > 1 ? argv[1].ToLowerInvariant() : "help";
            Dictionary<string, string> a = new Dictionary<string, string>();
            bool queue = false;
            for (int i = 2; i < argv.Length; i++)
            {
                if (argv[i] == "--queue") { queue = true; continue; }
                int eq = argv[i].IndexOf('=');
                if (eq > 0) a[argv[i].Substring(0, eq).ToLowerInvariant()] = argv[i].Substring(eq + 1);
            }
            if (cmd == "selftest") return SelfTest();
            if (cmd == "help" || cmd == "--help" || cmd == "-h") { Help(); return 0; }
            if (cmd == "reset")
            {
                string seed = a.ContainsKey("seed") ? a["seed"].ToLowerInvariant() : "demo";
                State ns = seed == "host" ? Seeder.Host() : Seeder.Demo();
                Store.Save(ns);
                Console.WriteLine("OK: reset (" + ns.Seed + ") at " + Store.PathFile());
                return 0;
            }
            State s = Store.Load();
            if (s == null) { s = Seeder.Demo(); Store.Save(s); }
            Normalize(s);
            Engine e = new Engine(s);
            try
            {
                switch (cmd)
                {
                    case "list":
                    case "disks":
                    case "parts":
                        List(s);
                        return 0;
                    case "info":
                        Console.WriteLine("product=" + s.Product);
                        Console.WriteLine("seed=" + s.Seed);
                        Console.WriteLine("state=" + Store.PathFile());
                        Console.WriteLine("disks=" + s.Disks.Count + " partitions=" + Count(s) + " pending=" + s.PendingIndex);
                        return 0;
                    case "create":
                        {
                            Disk d = DiskArg(s, a);
                            long size = SizeArg(a, "size");
                            string letter = a.ContainsKey("letter") ? a["letter"].TrimEnd(':').ToUpperInvariant() : Engine.FirstFreeLetter(s);
                            long offset = a.ContainsKey("offset") ? Fmt.ParseSize(a["offset"]) : d.LargestGap().Start;
                            return Mutate(e, Ops.Create(s, d, letter, Get(a, "label", "New Volume"), Get(a, "fs", "NTFS"), size, offset, Get(a, "kind", "primary") == "logical"), queue);
                        }
                    case "resize":
                        return Mutate(e, Ops.Resize(s, PartArg(s, a, "part"), SizeArg(a, "size")), queue);
                    case "move":
                        return Mutate(e, Ops.Move(s, PartArg(s, a, "part"), SizeArg(a, "offset")), queue);
                    case "resizemove":
                        return Mutate(e, Ops.ResizeMove(s, PartArg(s, a, "part"), SizeArg(a, "size"), SizeArg(a, "offset")), queue);
                    case "delete":
                        return Mutate(e, Ops.Delete(s, PartArg(s, a, "part"), Get(a, "wipe", "0") == "1"), queue);
                    case "format":
                        return Mutate(e, Ops.Format(s, PartArg(s, a, "part"), Get(a, "fs", "NTFS"), Get(a, "cluster", "Default")), queue);
                    case "merge":
                        return Mutate(e, Ops.Merge(s, PartArg(s, a, "target"), PartArg(s, a, "source")), queue);
                    case "split":
                        {
                            Partition p = PartArg(s, a, "part");
                            return Mutate(e, Ops.Split(s, p, SizeArg(a, "size"), Get(a, "letter", Engine.FirstFreeLetter(s)), Get(a, "label", "New Volume"), p.FileSystem), queue);
                        }
                    case "allocate":
                        return Mutate(e, Ops.Allocate(s, PartArg(s, a, "source"), PartArg(s, a, "target"), SizeArg(a, "size")), queue);
                    case "label":
                        return Mutate(e, Ops.Label(s, PartArg(s, a, "part"), Get(a, "label", "")), queue);
                    case "letter":
                        return Mutate(e, Ops.Letter(s, PartArg(s, a, "part"), Get(a, "letter", "E").TrimEnd(':').ToUpperInvariant()), queue);
                    case "hide":
                        return Mutate(e, Ops.Hide(s, PartArg(s, a, "part")), queue);
                    case "unhide":
                        return Mutate(e, Ops.Unhide(s, PartArg(s, a, "part")), queue);
                    case "active":
                        return Mutate(e, Ops.Active(s, PartArg(s, a, "part")), queue);
                    case "ntfs":
                        return Mutate(e, Ops.ToNtfs(s, PartArg(s, a, "part")), queue);
                    case "primary":
                        return Mutate(e, Ops.ToPrimary(s, PartArg(s, a, "part")), queue);
                    case "logical":
                        return Mutate(e, Ops.ToLogical(s, PartArg(s, a, "part")), queue);
                    case "serial":
                        return Mutate(e, Ops.Serial(s, PartArg(s, a, "part"), Get(a, "serial", "00000000")), queue);
                    case "typeid":
                        return Mutate(e, Ops.TypeId(s, PartArg(s, a, "part"), Convert.ToInt32(Get(a, "typeid", "07").Replace("0x", ""), 16)), queue);
                    case "wipepart":
                        return Mutate(e, Ops.WipePartition(s, PartArg(s, a, "part"), IntArg(a, "passes", 1)), queue);
                    case "wipedisk":
                        return Mutate(e, Ops.WipeDisk(s, DiskArg(s, a), IntArg(a, "passes", 1), true), queue);
                    case "initdisk":
                        return Mutate(e, Ops.Initialize(s, DiskArg(s, a), Get(a, "style", "GPT")), queue);
                    case "convertdisk":
                        return Mutate(e, Ops.ConvertDisk(s, DiskArg(s, a), Get(a, "style", "GPT")), queue);
                    case "rebuildmbr":
                        return Mutate(e, Ops.RebuildMbr(s, DiskArg(s, a), Get(a, "mbrtype", "Windows 7/8/10/11")), queue);
                    case "deletedisk":
                        return Mutate(e, Ops.DeleteAll(s, DiskArg(s, a), Get(a, "wipe", "0") == "1"), queue);
                    case "check":
                        return Mutate(e, Ops.Check(s, PartArg(s, a, "part"), true, true), queue);
                    case "surface":
                        return Mutate(e, Ops.SurfaceTest(s, PartArg(s, a, "part")), queue);
                    case "quickpart":
                        {
                            Disk d = DiskArg(s, a);
                            return Mutate(e, Ops.QuickPartition(s, d, IntArg(a, "count", 4), d.Style == DiskStyle.GPT ? "GPT" : "MBR", Get(a, "fs", "NTFS")), queue);
                        }
                    case "recover":
                        return Mutate(e, Ops.Recover(s, DiskArg(s, a), IntArg(a, "count", 2)), queue);
                    case "clone":
                        return Mutate(e, Ops.ClonePartition(s, PartArg(s, a, "part"), DiskArg(s, a, "dest"), Get(a, "letter", ""), Get(a, "sector", "0") == "1"), queue);
                    case "clonedisk":
                        return Mutate(e, Ops.CloneDisk(s, DiskArg(s, a, "source_disk"), DiskArg(s, a, "dest_disk"), Get(a, "sector", "0") == "1"), queue);
                    case "apply":
                        if (s.PendingIndex == 0) { Console.WriteLine("No pending operations."); return 0; }
                        e.ApplyAll(null);
                        Console.WriteLine("OK: applied " + s.Pending.Count + " operation(s)");
                        return 0;
                    case "undo":
                        e.Undo(); Store.Save(e.S); Console.WriteLine("OK: undo, pending=" + e.S.PendingIndex); return 0;
                    case "redo":
                        e.Redo(); Store.Save(e.S); Console.WriteLine("OK: redo, pending=" + e.S.PendingIndex); return 0;
                    case "discard":
                        e.Discard(); Store.Save(e.S); Console.WriteLine("OK: pending operations discarded"); return 0;
                }
                Console.WriteLine("Unknown command: " + cmd);
                Help();
                return 2;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
        }

        static int Mutate(Engine e, PendingOperation op, bool queue)
        {
            string err = e.Add(op);
            if (err != null) { Console.WriteLine("ERROR: " + err); return 1; }
            if (queue)
            {
                Store.Save(e.S);
                Console.WriteLine("QUEUED: " + op.Description);
                return 0;
            }
            e.ApplyAll(null);
            Console.WriteLine("OK: " + op.Description);
            return 0;
        }

        static string Get(Dictionary<string, string> a, string k, string d)
        {
            string v; return a.TryGetValue(k, out v) ? v : d;
        }
        static int IntArg(Dictionary<string, string> a, string k, int d)
        {
            string v; int n; return a.TryGetValue(k, out v) && int.TryParse(v, out n) ? n : d;
        }
        static long SizeArg(Dictionary<string, string> a, string k)
        {
            if (!a.ContainsKey(k)) throw new Exception("Missing required argument: " + k);
            return Fmt.ParseSize(a[k]);
        }
        static Disk DiskArg(State s, Dictionary<string, string> a) { return DiskArg(s, a, "disk"); }
        static Disk DiskArg(State s, Dictionary<string, string> a, string key)
        {
            string v = Get(a, key, "1");
            int n; if (!int.TryParse(v, out n)) throw new Exception("Invalid disk number: " + v);
            Disk d = s.FindDisk(n);
            if (d == null) throw new Exception("Disk not found: " + n);
            return d;
        }
        static Partition PartArg(State s, Dictionary<string, string> a, string key)
        {
            string v = Get(a, key, "");
            int n; if (!int.TryParse(v, out n)) throw new Exception("Missing or invalid partition id: " + key);
            Partition p = s.FindPartition(n);
            if (p == null) throw new Exception("Partition not found: " + n);
            return p;
        }
        static int Count(State s) { int n = 0; foreach (Disk d in s.Disks) n += d.Partitions.Count; return n; }

        static void List(State s)
        {
            Console.WriteLine("JSB-PQM state: " + Store.PathFile() + "  (" + s.Seed + ")");
            foreach (Disk d in s.Disks)
            {
                Console.WriteLine("Disk " + d.Number + " [" + (d.Style == DiskStyle.GPT ? "GPT" : "MBR") + "] " + d.Model + "  " + Fmt.Size(d.SizeBytes) + (d.Removable ? "  Removable" : ""));
                foreach (Partition p in d.Partitions)
                    Console.WriteLine("  #" + p.Id + "  " + (p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "  " + p.FileSystem + "  " + Fmt.Size(p.SizeBytes) + "  used " + Fmt.Size(p.UsedBytes) + "  free " + Fmt.Size(p.FreeBytes) + "  " + p.Kind + (p.Hidden ? " Hidden" : "") + (p.System ? " System" : "") + "  offset " + p.Offset);
                foreach (Gap g in d.Gaps())
                    if (g.Length > 1024 * 1024) Console.WriteLine("  -- unallocated  " + Fmt.Size(g.Length) + "  offset " + g.Start);
            }
        }

        static void Help()
        {
            Console.WriteLine("JSB-PQM command line");
            Console.WriteLine("  jsb-pqm.exe --cli list");
            Console.WriteLine("  jsb-pqm.exe --cli create disk=1 size=10G fs=NTFS letter=E label=Data");
            Console.WriteLine("  jsb-pqm.exe --cli resize part=<id> size=20G");
            Console.WriteLine("  jsb-pqm.exe --cli split part=<id> size=5G");
            Console.WriteLine("  jsb-pqm.exe --cli apply | undo | redo | discard");
            Console.WriteLine("  jsb-pqm.exe --cli reset [seed=demo|host]");
            Console.WriteLine("  jsb-pqm.exe --cli selftest");
            Console.WriteLine("Add --queue to stage a mutation instead of applying it immediately.");
        }

        // ---------------- selftest ----------------
        static int SelfTest()
        {
            passed = 0; failed = 0;
            string dir = Path.Combine(Path.GetTempPath(), "jsb-pqm-selftest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("JSB_PQM_STATE_DIR", dir);
            try
            {
                State s = Seeder.Demo();
                Engine e = new Engine(s);
                Check("seed has 3 disks", s.Disks.Count == 3, "disks=" + s.Disks.Count);

                Disk d1 = s.FindDisk(1);
                PendingOperation create = Ops.Create(s, d1, "E", "Archive", "NTFS", 10L * 1024 * 1024 * 1024, d1.LargestGap().Start, false);
                CheckAddApply(e, "create 10GB NTFS E:", create);
                Partition ePart = FindByLetter(s, "E");
                Check("created partition exists", ePart != null && ePart.SizeBytes == 10L * 1024 * 1024 * 1024, ePart == null ? "missing" : Fmt.Size(ePart.SizeBytes));
                Check("created partition is NTFS", ePart != null && ePart.FileSystem == "NTFS", ePart == null ? "" : ePart.FileSystem);

                CheckAddApply(e, "resize to 20GB", Ops.Resize(s, ePart, 20L * 1024 * 1024 * 1024));
                ePart = FindByLetter(s, "E");
                Check("resize applied", ePart != null && ePart.SizeBytes == 20L * 1024 * 1024 * 1024, ePart == null ? "missing" : Fmt.Size(ePart.SizeBytes));

                CheckAddApply(e, "split 5GB", Ops.Split(s, ePart, 5L * 1024 * 1024 * 1024, "F", "Split", "NTFS"));
                Partition fPart = FindByLetter(s, "F");
                Check("split created F:", fPart != null && fPart.SizeBytes == 5L * 1024 * 1024 * 1024, fPart == null ? "missing" : Fmt.Size(fPart.SizeBytes));

                ePart = FindByLetter(s, "E");
                CheckAddApply(e, "merge F: into E:", Ops.Merge(s, ePart, fPart));
                ePart = FindByLetter(s, "E");
                Check("merge restored 20GB", ePart != null && ePart.SizeBytes == 20L * 1024 * 1024 * 1024, ePart == null ? "missing" : Fmt.Size(ePart.SizeBytes));

                Partition dPart = FindByLetter(s, "D");
                long beforeSrc = dPart.SizeBytes, beforeTgt = ePart.SizeBytes;
                CheckAddApply(e, "allocate 1GB from D: to E:", Ops.Allocate(s, dPart, ePart, 1L * 1024 * 1024 * 1024));
                Check("allocate moved space", ePart.SizeBytes == beforeTgt + 1024L * 1024 * 1024 && dPart.SizeBytes == beforeSrc - 1024L * 1024 * 1024, Fmt.Size(dPart.SizeBytes) + " / " + Fmt.Size(ePart.SizeBytes));

                CheckAddApply(e, "format E: exFAT", Ops.Format(s, ePart, "exFAT", "Default"));
                Check("format applied", ePart.FileSystem == "exFAT", ePart.FileSystem);
                CheckAddApply(e, "label E: Archive", Ops.Label(s, ePart, "Archive"));
                Check("label applied", ePart.Label == "Archive", ePart.Label);
                CheckAddApply(e, "serial E:", Ops.Serial(s, ePart, "DEADBEEF"));
                Check("serial applied", ePart.Serial == "DEADBEEF", ePart.Serial);
                CheckAddApply(e, "change type id", Ops.TypeId(s, ePart, 0x0C));
                Check("type id applied", ePart.TypeId == 0x0C, Fmt.Hex(ePart.TypeId));

                // undo / redo / discard
                int beforeCount = e.S.Pending.Count;
                e.Add(Ops.Label(s, dPart, "UndoTest"));
                e.Add(Ops.Label(s, dPart, "RedoTest"));
                Check("pending queued", e.S.PendingIndex == 2 && dPart.Label == "RedoTest", "idx=" + e.S.PendingIndex + " label=" + dPart.Label);
                e.Undo();
                dPart = e.S.FindPartition(dPart.Id);
                Check("undo restores previous label", dPart.Label == "UndoTest" && e.S.PendingIndex == 1, dPart.Label + " idx=" + e.S.PendingIndex);
                e.Redo();
                dPart = e.S.FindPartition(dPart.Id);
                Check("redo reapplies label", dPart.Label == "RedoTest" && e.S.PendingIndex == 2, dPart.Label);
                e.Discard();
                dPart = e.S.FindPartition(dPart.Id);
                Check("discard restores committed label", dPart.Label == "Data" && e.S.PendingIndex == 0, dPart.Label);

                // persistence
                Store.Save(e.S);
                State loaded = Store.Load();
                Check("persistence roundtrip", loaded != null && loaded.Disks.Count == e.S.Disks.Count && Count(loaded) == Count(e.S), loaded == null ? "null" : "disks=" + loaded.Disks.Count);

                // delete
                ePart = FindByLetter(e.S, "E");
                CheckAddApply(e, "delete E:", Ops.Delete(e.S, ePart, false));
                Check("delete applied", FindByLetter(e.S, "E") == null, "still present");

                // convert MBR <-> GPT
                d1 = e.S.FindDisk(1);
                ePart = FindByLetter(e.S, "D");
                if (d1.Partitions.Count > 4) Check("precondition <=4 primaries", false, d1.Partitions.Count + " partitions");
                CheckAddApply(e, "convert disk 1 to GPT", Ops.ConvertDisk(e.S, d1, "GPT"));
                Check("disk converted to GPT", d1.Style == DiskStyle.GPT, d1.Style.ToString());
                CheckAddApply(e, "convert disk 1 to MBR", Ops.ConvertDisk(e.S, d1, "MBR"));
                Check("disk converted to MBR", d1.Style == DiskStyle.MBR, d1.Style.ToString());

                // logical partition create on MBR
                Discard(e);
                ePart = FindByLetter(e.S, "D");
                CheckAddApply(e, "create logical 1GB", Ops.Create(e.S, d1, "G", "Logical", "NTFS", 1L * 1024 * 1024 * 1024, d1.LargestGap().Start, true));
                Partition g = FindByLetter(e.S, "G");
                Check("logical partition applied", g != null && g.Kind == PartKind.Logical, g == null ? "missing" : g.Kind.ToString());
                CheckAddApply(e, "delete logical", Ops.Delete(e.S, g, false));

                // clone partition to disk 0
                Discard(e);
                d1 = e.S.FindDisk(1);
                ePart = FindByLetter(e.S, "D");
                Disk d0 = e.S.FindDisk(0);
                int d0count = d0.Partitions.Count;
                CheckAddApply(e, "clone D: to disk 0", Ops.ClonePartition(e.S, ePart, d0, "H", false));
                Check("clone created a partition", d0.Partitions.Count == d0count + 1, "count=" + d0.Partitions.Count);

                // quick partition
                Discard(e);
                CheckAddApply(e, "quick partition disk 1 (4)", Ops.QuickPartition(e.S, d1, 4, "MBR", "NTFS"));
                Check("quick partition created 4", d1.Partitions.Count == 4, "count=" + d1.Partitions.Count);

                // wipe + initialize
                CheckAddApply(e, "wipe disk 1", Ops.WipeDisk(e.S, d1, 1, true));
                Check("wipe removed partitions", d1.Partitions.Count == 0, "count=" + d1.Partitions.Count);
                CheckAddApply(e, "initialize disk 1 GPT", Ops.Initialize(e.S, d1, "GPT"));
                Check("initialize applied", d1.Style == DiskStyle.GPT, d1.Style.ToString());

                // invalid operation
                Discard(e);
                Disk d2 = e.S.FindDisk(2);
                PendingOperation bad = Ops.Create(e.S, d2, "J", "TooBig", "NTFS", 100L * 1024 * 1024 * 1024, 1024 * 1024, false);
                string err = e.Add(bad);
                Check("invalid create rejected", err != null, err == null ? "accepted" : err);

                // reclaim
                Discard(e);
            }
            catch (Exception ex)
            {
                Check("unhandled exception", false, ex.ToString());
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
            Console.WriteLine();
            Console.WriteLine("SELFTEST: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }

        static void Discard(Engine e) { if (e.S.PendingIndex > 0) e.Discard(); }
        static Partition FindByLetter(State s, string letter)
        {
            foreach (Disk d in s.Disks) foreach (Partition p in d.Partitions)
                if (string.Equals(p.Letter, letter, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }
        static void CheckAddApply(Engine e, string name, PendingOperation op)
        {
            string err = e.Add(op);
            if (err != null) { Check(name, false, err); return; }
            e.ApplyAll(null);
            Check(name, true, "");
        }
        static void Check(string name, bool ok, string detail)
        {
            if (ok) { passed++; Console.WriteLine("PASS  " + name); }
            else { failed++; Console.WriteLine("FAIL  " + name + (detail.Length > 0 ? "  (" + detail + ")" : "")); }
        }
    }
}

