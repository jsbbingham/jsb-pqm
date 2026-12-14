using System;
using System.Collections.Generic;
using System.Globalization;

namespace JsbPqm
{
    public static class Ops
    {
        static PendingOperation New(State s, string kind)
        {
            PendingOperation op = new PendingOperation();
            op.Kind = kind;
            return op;
        }
        static string I(long v) { return v.ToString(CultureInfo.InvariantCulture); }
        static void Finish(State s, PendingOperation op) { op.Description = Engine.Describe(s, op); }

        public static PendingOperation Create(State s, Disk d, string letter, string label, string fs, long size, long offset, bool logical)
        {
            PendingOperation op = New(s, "create");
            op.Args["disk"] = I(d.Number);
            op.Args["letter"] = letter ?? "";
            op.Args["label"] = label ?? "";
            op.Args["fs"] = fs ?? "NTFS";
            op.Args["size"] = I(size);
            op.Args["offset"] = I(offset);
            op.Args["kind"] = logical ? "logical" : "primary";
            Finish(s, op);
            return op;
        }

        public static PendingOperation Resize(State s, Partition p, long size)
        {
            PendingOperation op = New(s, "resize");
            op.Args["part"] = I(p.Id); op.Args["size"] = I(size); Finish(s, op); return op;
        }
        public static PendingOperation Move(State s, Partition p, long offset)
        {
            PendingOperation op = New(s, "move");
            op.Args["part"] = I(p.Id); op.Args["offset"] = I(offset); Finish(s, op); return op;
        }
        public static PendingOperation ResizeMove(State s, Partition p, long size, long offset)
        {
            PendingOperation op = New(s, "resizemove");
            op.Args["part"] = I(p.Id); op.Args["size"] = I(size); op.Args["offset"] = I(offset); Finish(s, op); return op;
        }
        public static PendingOperation Delete(State s, Partition p, bool wipe)
        {
            PendingOperation op = New(s, "delete");
            op.Args["part"] = I(p.Id); op.Args["wipe"] = wipe ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation Format(State s, Partition p, string fs, string cluster)
        {
            PendingOperation op = New(s, "format");
            op.Args["part"] = I(p.Id); op.Args["fs"] = fs; op.Args["cluster"] = cluster ?? "Default"; Finish(s, op); return op;
        }
        public static PendingOperation Merge(State s, Partition target, Partition source)
        {
            PendingOperation op = New(s, "merge");
            op.Args["target"] = I(target.Id); op.Args["source"] = I(source.Id); Finish(s, op); return op;
        }
        public static PendingOperation Split(State s, Partition p, long size, string letter, string label, string fs)
        {
            PendingOperation op = New(s, "split");
            op.Args["part"] = I(p.Id); op.Args["size"] = I(size); op.Args["letter"] = letter ?? "";
            op.Args["label"] = label ?? ""; op.Args["fs"] = fs ?? p.FileSystem; Finish(s, op); return op;
        }
        public static PendingOperation Allocate(State s, Partition source, Partition target, long size)
        {
            PendingOperation op = New(s, "allocate");
            op.Args["source"] = I(source.Id); op.Args["target"] = I(target.Id); op.Args["size"] = I(size); Finish(s, op); return op;
        }
        public static PendingOperation ClonePartition(State s, Partition p, Disk dest, string letter, bool sector)
        {
            PendingOperation op = New(s, "clone");
            op.Args["part"] = I(p.Id); op.Args["dest"] = I(dest.Number); op.Args["letter"] = letter ?? "";
            op.Args["sector"] = sector ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation CloneDisk(State s, Disk source, Disk dest, bool sector)
        {
            PendingOperation op = New(s, "clonedisk");
            op.Args["source_disk"] = I(source.Number); op.Args["dest_disk"] = I(dest.Number);
            op.Args["sector"] = sector ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation Label(State s, Partition p, string label)
        {
            PendingOperation op = New(s, "label"); op.Args["part"] = I(p.Id); op.Args["label"] = label ?? ""; Finish(s, op); return op;
        }
        public static PendingOperation Letter(State s, Partition p, string letter)
        {
            PendingOperation op = New(s, "letter"); op.Args["part"] = I(p.Id); op.Args["letter"] = letter; Finish(s, op); return op;
        }
        public static PendingOperation Hide(State s, Partition p) { PendingOperation op = New(s, "hide"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation Unhide(State s, Partition p) { PendingOperation op = New(s, "unhide"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation Active(State s, Partition p) { PendingOperation op = New(s, "active"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation ToNtfs(State s, Partition p) { PendingOperation op = New(s, "ntfs"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation ToPrimary(State s, Partition p) { PendingOperation op = New(s, "primary"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation ToLogical(State s, Partition p) { PendingOperation op = New(s, "logical"); op.Args["part"] = I(p.Id); Finish(s, op); return op; }
        public static PendingOperation WipePartition(State s, Partition p, int passes)
        {
            PendingOperation op = New(s, "wipepart"); op.Args["part"] = I(p.Id); op.Args["passes"] = I(passes); Finish(s, op); return op;
        }
        public static PendingOperation WipeDisk(State s, Disk d, int passes, bool deleteAll)
        {
            PendingOperation op = New(s, "wipedisk"); op.Args["disk"] = I(d.Number); op.Args["passes"] = I(passes);
            op.Args["deleteall"] = deleteAll ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation WipeUnallocated(State s, Disk d, int passes)
        {
            PendingOperation op = New(s, "wipeunalloc"); op.Args["disk"] = I(d.Number); op.Args["passes"] = I(passes); Finish(s, op); return op;
        }
        public static PendingOperation Initialize(State s, Disk d, string style)
        {
            PendingOperation op = New(s, "initdisk"); op.Args["disk"] = I(d.Number); op.Args["style"] = style; Finish(s, op); return op;
        }
        public static PendingOperation ConvertDisk(State s, Disk d, string style)
        {
            PendingOperation op = New(s, "convertdisk"); op.Args["disk"] = I(d.Number); op.Args["style"] = style; Finish(s, op); return op;
        }
        public static PendingOperation RebuildMbr(State s, Disk d, string type)
        {
            PendingOperation op = New(s, "rebuildmbr"); op.Args["disk"] = I(d.Number); op.Args["mbrtype"] = type; Finish(s, op); return op;
        }
        public static PendingOperation DeleteAll(State s, Disk d, bool wipe)
        {
            PendingOperation op = New(s, "deleteall"); op.Args["disk"] = I(d.Number); op.Args["wipe"] = wipe ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation Check(State s, Partition p, bool chkdsk, bool bad)
        {
            PendingOperation op = New(s, "check"); op.Args["part"] = I(p.Id);
            op.Args["chkdsk"] = chkdsk ? "1" : "0"; op.Args["bad"] = bad ? "1" : "0"; Finish(s, op); return op;
        }
        public static PendingOperation SurfaceTest(State s, Partition p)
        {
            PendingOperation op = New(s, "surface"); op.Args["part"] = I(p.Id); Finish(s, op); return op;
        }
        public static PendingOperation QuickPartition(State s, Disk d, int count, string style, string fs)
        {
            PendingOperation op = New(s, "quickpart"); op.Args["disk"] = I(d.Number); op.Args["count"] = I(count);
            op.Args["style"] = style; op.Args["fs"] = fs; Finish(s, op); return op;
        }
        public static PendingOperation Recover(State s, Disk d, int count)
        {
            PendingOperation op = New(s, "recover"); op.Args["disk"] = I(d.Number); op.Args["count"] = I(count); Finish(s, op); return op;
        }
        public static PendingOperation Serial(State s, Partition p, string serial)
        {
            PendingOperation op = New(s, "serial"); op.Args["part"] = I(p.Id); op.Args["serial"] = serial; Finish(s, op); return op;
        }
        public static PendingOperation TypeId(State s, Partition p, int typeId)
        {
            PendingOperation op = New(s, "typeid"); op.Args["part"] = I(p.Id); op.Args["typeid"] = I(typeId);
            op.Args["typeidtext"] = Fmt.Hex(typeId); Finish(s, op); return op;
        }
        public static PendingOperation Align(State s, Partition p, string sector)
        {
            PendingOperation op = New(s, "align"); op.Args["part"] = I(p.Id); op.Args["sector"] = sector; Finish(s, op); return op;
        }
    }
}
