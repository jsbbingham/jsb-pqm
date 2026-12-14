using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace JsbPqm
{
    public class JsbPqmDialog : Form
    {
        public JsbPqmDialog(string title, int width, int height)
        {
            Text = title;
            Font = Theme.Ui(9f);
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(width, height);
        }
        protected Label Header(string text, int x, int y, int w)
        {
            Label l = Theme.Label(text, x, y, w, 20);
            l.Font = Theme.Ui(10f, FontStyle.Bold);
            l.ForeColor = Theme.Text;
            return l;
        }
        protected Label Body(string text, int x, int y, int w, int h)
        {
            Label l = Theme.Hint(text, x, y, w, h);
            return l;
        }
        protected void Place(Control c, int x, int y) { c.Location = new Point(x, y); Controls.Add(c); }
        protected void StdButtons(Action ok)
        {
            Button b = Theme.Button("&OK", ClientSize.Width - 236, ClientSize.Height - 36, 70, 26);
            b.Click += delegate { if (ok == null) { DialogResult = DialogResult.OK; } else ok(); };
            Button c = Theme.Button("&Cancel", ClientSize.Width - 160, ClientSize.Height - 36, 70, 26);
            c.DialogResult = DialogResult.Cancel;
            Button h = Theme.Button("&Help", ClientSize.Width - 84, ClientSize.Height - 36, 70, 26);
            h.Click += delegate { MessageBox.Show(this, "Online help: https://www.diskpart.com/help/", "Help", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            Controls.Add(b); Controls.Add(c); Controls.Add(h);
            AcceptButton = b; CancelButton = c;
        }
        protected void PrimaryButtons(string okText, Action ok)
        {
            Button b = Theme.Primary(okText, ClientSize.Width - 236, ClientSize.Height - 36, 70, 26);
            b.Click += delegate { ok(); };
            Button c = Theme.Button("&Cancel", ClientSize.Width - 160, ClientSize.Height - 36, 70, 26);
            c.DialogResult = DialogResult.Cancel;
            Button h = Theme.Button("&Help", ClientSize.Width - 84, ClientSize.Height - 36, 70, 26);
            h.Click += delegate { MessageBox.Show(this, "Online help: https://www.diskpart.com/help/", "Help", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            Controls.Add(b); Controls.Add(c); Controls.Add(h);
            AcceptButton = b; CancelButton = c;
        }
    }

    // ---------------------------------------------------------------- create
    public class CreatePartitionDialog : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly Disk disk;
        readonly ComboBox letter, fs, kind, align;
        readonly TextBox label, size, before, after;
        readonly Gap gap;
        readonly long beforeAvail, afterAvail;
        bool adjusting;

        public CreatePartitionDialog(MainForm owner, Disk d)
            : base("Create Partition", 460, 430)
        {
            main = owner; disk = d;
            gap = d.LargestGap();
            if (gap == null) throw new InvalidOperationException("No unallocated space.");
            long prevEnd = 0; long nextStart = d.SizeBytes;
            d.Sort();
            foreach (Partition p in d.Partitions)
            {
                long end = p.Offset + p.SizeBytes;
                if (end <= gap.Start && end > prevEnd) prevEnd = end;
                if (p.Offset >= gap.Start + gap.Length && p.Offset < nextStart) nextStart = p.Offset;
            }
            beforeAvail = gap.Start - prevEnd;
            afterAvail = nextStart - (gap.Start + gap.Length);
            if (afterAvail < 0) afterAvail = 0;

            Controls.Add(Header("Create Partition", 14, 12, 300));
            Controls.Add(Body("Please specify the size and the location of the new partition.", 14, 34, 420, 18));

            Controls.Add(Theme.Label("&Drive Letter:", 16, 62, 100, 20));
            letter = Theme.Combo(140, 60, 90, Letters(), 0);
            Controls.Add(letter);
            Controls.Add(Theme.Label("Partition &Label:", 250, 62, 100, 20));
            label = Theme.TextBox("New Volume", 350, 60, 90);
            Controls.Add(label);

            Controls.Add(Theme.Label("&File System:", 16, 92, 100, 20));
            fs = Theme.Combo(140, 90, 110, new string[] { "NTFS", "FAT32", "exFAT", "EXT2", "EXT3", "EXT4", "ReFS" }, 0);
            Controls.Add(fs);
            Controls.Add(Theme.Label("&Create As:", 250, 92, 80, 20));
            kind = Theme.Combo(330, 90, 110, new string[] { "Primary Partition", "Logical Partition" }, disk.Style == DiskStyle.GPT ? 0 : 0);
            Controls.Add(kind);

            GroupBox sp = Theme.Group("Size and Position", 12, 124, 436, 150);
            Controls.Add(sp);
            sp.Controls.Add(Theme.Label("&Unallocated space before:", 12, 24, 165, 20));
            before = Theme.TextBox(Fmt.Size(beforeAvail), 180, 22, 100);
            sp.Controls.Add(before);
            sp.Controls.Add(Theme.Label("Partition &size:", 12, 54, 165, 20));
            size = Theme.TextBox(Fmt.Size(gap.Length), 180, 52, 100);
            sp.Controls.Add(size);
            sp.Controls.Add(Theme.Label("Unallocated space a&fter:", 12, 84, 165, 20));
            after = Theme.TextBox("0 KB", 180, 82, 100);
            after.ReadOnly = true;
            sp.Controls.Add(after);
            sp.Controls.Add(Theme.Label("&SSD partition alignment:", 12, 114, 165, 20));
            align = Theme.Combo(180, 112, 100, new string[] { "Default", "4096", "2048", "1024", "512" }, 0);
            sp.Controls.Add(align);

            before.TextChanged += delegate { Recompute(); };
            size.TextChanged += delegate { Recompute(); };
            PrimaryButtons("&OK", Ok);
        }

        string[] Letters()
        {
            List<string> l = new List<string>();
            l.Add("None");
            for (char c = 'A'; c <= 'Z'; c++) if (!Engine.LetterInUse(main.Engine.S, c.ToString())) l.Add(c.ToString() + ":");
            return l.ToArray();
        }

        void Recompute()
        {
            if (adjusting) return;
            adjusting = true;
            try
            {
                long b = 0, s = 0;
                try { b = Fmt.ParseSize(before.Text); } catch { }
                try { s = Fmt.ParseSize(size.Text); } catch { }
                long rest = gap.Length - b - s;
                if (rest < 0) rest = 0;
                after.Text = Fmt.Size(rest);
            }
            finally { adjusting = false; }
        }

        void Ok()
        {
            long s, b;
            try { s = Fmt.ParseSize(size.Text); b = Fmt.ParseSize(before.Text); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (b + s > gap.Length) { MessageBox.Show(this, "The unallocated space selected is too small to create the new partition.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            string l = letter.SelectedIndex > 0 ? letter.SelectedItem.ToString().Substring(0, 1) : "";
            Result = Ops.Create(main.Engine.S, disk, l, label.Text, fs.SelectedItem.ToString(), s, gap.Start + b, kind.SelectedIndex == 1);
            DialogResult = DialogResult.OK;
        }
    }

    // ---------------------------------------------------------------- resize / move
    public class ResizeMoveDialog : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly Partition p;
        readonly TextBox size, before, after;
        readonly CheckBox move;
        readonly long beforeAvail, afterAvail;

        public ResizeMoveDialog(MainForm owner, Partition part, bool moveMode)
            : base(moveMode ? "Move Partition" : "Resize/Move Partition", 470, 380)
        {
            main = owner; p = part;
            Disk d = main.Engine.S.FindDisk(p.DiskNumber);
            d.Sort();
            long prevEnd = 0, nextStart = d.SizeBytes;
            foreach (Partition x in d.Partitions)
            {
                if (x.Id == p.Id) continue;
                if (x.Offset + x.SizeBytes <= p.Offset) prevEnd = Math.Max(prevEnd, x.Offset + x.SizeBytes);
                if (x.Offset >= p.Offset + p.SizeBytes) nextStart = Math.Min(nextStart, x.Offset);
            }
            beforeAvail = p.Offset - prevEnd;
            afterAvail = nextStart - (p.Offset + p.SizeBytes);

            Controls.Add(Header(moveMode ? "Move Partition" : "Resize/Move Partition", 14, 12, 300));
            Controls.Add(Body(moveMode ? "Please drag the slider to move the partition." : "Enter the new size and specify the new location of the partition.", 14, 34, 430, 18));

            GroupBox sp = Theme.Group("Size and Position", 12, 60, 446, 140);
            Controls.Add(sp);
            sp.Controls.Add(Theme.Label("Original partition size:", 12, 24, 160, 20));
            sp.Controls.Add(Theme.Label(Fmt.Size(p.SizeBytes), 180, 24, 120, 20));
            sp.Controls.Add(Theme.Label("New partition size:", 12, 52, 160, 20));
            size = Theme.TextBox(Fmt.Size(p.SizeBytes), 180, 50, 110);
            sp.Controls.Add(size);
            sp.Controls.Add(Theme.Label("&Unallocated space before:", 12, 80, 160, 20));
            before = Theme.TextBox(Fmt.Size(beforeAvail), 180, 78, 110);
            sp.Controls.Add(before);
            sp.Controls.Add(Theme.Label("Unallocated space a&fter:", 12, 108, 160, 20));
            after = Theme.TextBox(Fmt.Size(afterAvail), 180, 106, 110);
            after.ReadOnly = true;
            sp.Controls.Add(after);

            move = new CheckBox();
            move.Text = "&I need to move this partition.";
            move.Checked = moveMode;
            move.Location = new Point(18, 214);
            move.AutoSize = true;
            Controls.Add(move);

            CheckBox align = new CheckBox();
            align.Text = "&Allow partition alignment to optimize performance for SSD.";
            align.Location = new Point(18, 238);
            align.AutoSize = true;
            Controls.Add(align);

            Controls.Add(Body("It's strongly recommended to backup your important data before moving or resizing the partition.", 18, 266, 430, 18));
            size.TextChanged += delegate { Recompute(); };
            before.TextChanged += delegate { Recompute(); };
            PrimaryButtons("&OK", Ok);
        }

        void Recompute()
        {
            long s;
            try { s = Fmt.ParseSize(size.Text); } catch { return; }
            long rem = p.SizeBytes + afterAvail - s;
            after.Text = Fmt.Size(rem < 0 ? 0 : rem);
        }

        void Ok()
        {
            long s, b;
            try { s = Fmt.ParseSize(size.Text); b = Fmt.ParseSize(before.Text); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (s < p.UsedBytes) { MessageBox.Show(this, "The new partition size is smaller than the used space.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            long delta = b - beforeAvail;
            long offset = p.Offset - delta;
            if (move.Checked) Result = Ops.ResizeMove(main.Engine.S, p, s, offset);
            else Result = Ops.Resize(main.Engine.S, p, s);
            DialogResult = DialogResult.OK;
        }
    }

    // ---------------------------------------------------------------- format
    public class FormatDialog : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly Partition p;
        readonly ComboBox fs, cluster;
        readonly TextBox label;

        public FormatDialog(MainForm owner, Partition part)
            : base("Format Partition", 430, 360)
        {
            main = owner; p = part;
            Controls.Add(Header("Format Partition", 14, 12, 280));
            Controls.Add(Body("Formatting the partition you selected.", 14, 34, 390, 18));
            Controls.Add(Theme.Label("&Partition Label:", 18, 64, 110, 20));
            label = Theme.TextBox(p.Label, 140, 62, 160);
            Controls.Add(label);
            Controls.Add(Theme.Label("&File System:", 18, 96, 110, 20));
            fs = Theme.Combo(140, 94, 160, new string[] { "NTFS", "FAT32", "exFAT", "EXT2", "EXT3", "EXT4", "ReFS" }, Math.Max(0, Array.IndexOf(new string[] { "NTFS", "FAT32", "exFAT", "EXT2", "EXT3", "EXT4", "ReFS" }, p.FileSystem)));
            Controls.Add(fs);
            Controls.Add(Theme.Label("Cluster &Size:", 18, 128, 110, 20));
            cluster = Theme.Combo(140, 126, 160, new string[] { "Default", "512", "1024", "2048", "4096", "8192", "16K", "32K", "64K" }, 0);
            Controls.Add(cluster);

            Label warn = Theme.Hint("Formatting the partition will DESTROY all the data on the partition!", 18, 196, 380, 40);
            warn.Font = Theme.Ui(9f, FontStyle.Bold);
            warn.ForeColor = Theme.Danger;
            Controls.Add(warn);
            PrimaryButtons("&OK", Ok);
        }
        void Ok()
        {
            Result = Ops.Format(main.Engine.S, p, fs.SelectedItem.ToString(), cluster.SelectedItem.ToString());
            DialogResult = DialogResult.OK;
        }
    }

    // ---------------------------------------------------------------- delete
    public class DeleteDialog : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly Partition p;
        readonly RadioButton quick, wipe;

        public DeleteDialog(MainForm owner, Partition part)
            : base("Delete Partition", 420, 300)
        {
            main = owner; p = part;
            Controls.Add(Header("Delete Partition", 14, 12, 280));
            Controls.Add(Body("Deleting the selected partition and optionally wiping all data.", 14, 34, 380, 18));
            quick = new RadioButton();
            quick.Text = "&Delete partition quickly (Recommended).";
            quick.Checked = true;
            quick.Location = new Point(20, 70);
            quick.AutoSize = true;
            Controls.Add(quick);
            wipe = new RadioButton();
            wipe.Text = "D&elete partition and prevent data recovery, it will take more time.";
            wipe.Location = new Point(20, 96);
            wipe.AutoSize = true;
            Controls.Add(wipe);
            Controls.Add(Body("The selected partition: " + (p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "  " + Fmt.Size(p.SizeBytes), 20, 132, 380, 20));
            PrimaryButtons("&OK", delegate { Result = Ops.Delete(main.Engine.S, p, wipe.Checked); DialogResult = DialogResult.OK; });
        }
    }

    public class DeleteAllDialog : JsbPqmDialog
    {
        public bool Wipe;
        readonly RadioButton keep, wipe;

        public DeleteAllDialog(Disk d)
            : base("Delete All Partitions", 460, 330)
        {
            Controls.Add(Header("Delete All Partitions", 14, 12, 300));
            Controls.Add(Body("Deleting all partitions on disk " + d.Number + ".", 14, 34, 420, 18));
            keep = new RadioButton();
            keep.Text = "&Delete all partitions";
            keep.Checked = true;
            keep.Location = new Point(20, 70);
            keep.AutoSize = true;
            Controls.Add(keep);
            wipe = new RadioButton();
            wipe.Text = "D&elete all partitions and wipe all data on the hard drive";
            wipe.Location = new Point(20, 96);
            wipe.AutoSize = true;
            Controls.Add(wipe);
            Label warn = Theme.Hint("This disk contains a system partition. If this system partition is deleted, your computer won't start the next time!\n\nAre you sure you want to delete all partitions on this disk?", 20, 132, 420, 84);
            warn.ForeColor = Theme.Danger;
            Controls.Add(warn);
            PrimaryButtons("&OK", delegate { Wipe = wipe.Checked; DialogResult = DialogResult.OK; });
        }
    }

    // ---------------------------------------------------------------- wipe
    public class WipeDialog : JsbPqmDialog
    {
        public int Passes = 1;
        readonly NumericUpDown num;
        public WipeDialog(string title, string label, string hint)
            : base(title, 420, 300)
        {
            Controls.Add(Header(title, 14, 12, 300));
            Controls.Add(Body(hint, 14, 34, 380, 40));
            Controls.Add(Theme.Label(label, 18, 96, 260, 20));
            num = new NumericUpDown();
            num.Minimum = 1; num.Maximum = 100; num.Value = 1;
            num.Location = new Point(280, 94); num.Width = 70;
            Controls.Add(num);
            Controls.Add(Body("Please enter an integer between 1 and 100.", 18, 128, 340, 18));
            PrimaryButtons("&OK", delegate { Passes = (int)num.Value; DialogResult = DialogResult.OK; });
        }
    }

    public class WipeDiskDialog : JsbPqmDialog
    {
        public int Passes = 1; public bool DeleteAll = true;
        readonly NumericUpDown num;
        readonly CheckBox del;
        public WipeDiskDialog(Disk d)
            : base("Wipe Hard Drive", 440, 330)
        {
            Controls.Add(Header("Wipe Hard Drive", 14, 12, 300));
            Controls.Add(Body("Delete all partitions and erase all data on the selected hard drive by overwriting it.", 14, 34, 400, 36));
            Controls.Add(Theme.Label("&Specify the number of times to wipe the hard drive:", 18, 90, 300, 20));
            num = new NumericUpDown();
            num.Minimum = 1; num.Maximum = 100; num.Value = 1;
            num.Location = new Point(320, 88); num.Width = 70;
            Controls.Add(num);
            del = new CheckBox();
            del.Text = "&Delete all partitions";
            del.Checked = true;
            del.Location = new Point(20, 126);
            del.AutoSize = true;
            Controls.Add(del);
            PrimaryButtons("&OK", delegate { Passes = (int)num.Value; DeleteAll = del.Checked; DialogResult = DialogResult.OK; });
        }
    }

    // ---------------------------------------------------------------- small inputs
    public class InputDialog : JsbPqmDialog
    {
        public string Value;
        readonly TextBox box;
        public InputDialog(string title, string label, string hint, string initial, int max)
            : base(title, 430, 260)
        {
            Controls.Add(Header(title, 14, 12, 300));
            Controls.Add(Body(hint, 14, 34, 390, 34));
            Controls.Add(Theme.Label(label, 18, 84, 260, 20));
            box = Theme.TextBox(initial, 18, 108, 390);
            box.MaxLength = max;
            Controls.Add(box);
            PrimaryButtons("&OK", delegate
            {
                if (box.Text.Length == 0) { MessageBox.Show(this, "Please enter a value.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Value = box.Text; DialogResult = DialogResult.OK;
            });
        }
    }

    public class LetterDialog : JsbPqmDialog
    {
        public string Value;
        readonly ComboBox combo;
        public LetterDialog(MainForm main, Partition p)
            : base("Change Drive Letter", 400, 280)
        {
            Controls.Add(Header("Change Drive Letter", 14, 12, 300));
            Controls.Add(Body("Changing the logical drive letter.", 14, 34, 360, 18));
            Controls.Add(Theme.Label("Current Drive Letter:", 18, 74, 150, 20));
            Controls.Add(Theme.Label(p.Letter.Length > 0 ? p.Letter + ":" : "None", 180, 74, 100, 20));
            Controls.Add(Theme.Label("New Drive &Letter:", 18, 106, 150, 20));
            List<string> items = new List<string>();
            for (char c = 'A'; c <= 'Z'; c++) if (!Engine.LetterInUse(main.Engine.S, c.ToString(), p.Id)) items.Add(c.ToString() + ":");
            combo = Theme.Combo(180, 104, 100, items.ToArray(), 0);
            if (p.Letter.Length > 0) { int idx = items.IndexOf(p.Letter + ":"); if (idx >= 0) combo.SelectedIndex = idx; }
            Controls.Add(combo);
            PrimaryButtons("&OK", delegate { Value = combo.SelectedItem.ToString().Substring(0, 1); DialogResult = DialogResult.OK; });
        }
    }

    // ---------------------------------------------------------------- merge / split / allocate
    public class MergeDialog : JsbPqmDialog
    {
        public Partition Source;
        readonly ListBox list;
        readonly List<Partition> candidates = new List<Partition>();
        public MergeDialog(MainForm main, Partition target)
            : base("Merge Partitions", 470, 360)
        {
            Disk d = main.Engine.S.FindDisk(target.DiskNumber);
            Controls.Add(Header("Merge Partitions", 14, 12, 300));
            Controls.Add(Body("Merge two adjacent partitions into a bigger one, or merge unallocated disk space with a partition.", 14, 34, 430, 36));
            Controls.Add(Theme.Label("Merge the selected partitions above with the target partition:", 16, 78, 430, 20));
            Controls.Add(Theme.Label("Target partition: " + (target.Letter.Length > 0 ? "(" + target.Letter + ":) " : "") + target.Label + "  " + Fmt.Size(target.SizeBytes), 16, 102, 430, 20));
            list = new ListBox();
            list.Location = new Point(18, 130); list.Size = new Size(430, 140);
            foreach (Partition p in d.Partitions)
            {
                if (p.Id == target.Id) continue;
                bool adj = p.Offset + p.SizeBytes == target.Offset || target.Offset + target.SizeBytes == p.Offset;
                if (!adj) continue;
                candidates.Add(p);
                list.Items.Add((p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "  " + Fmt.Size(p.SizeBytes) + "  " + p.FileSystem);
            }
            if (list.Items.Count > 0) list.SelectedIndex = 0;
            Controls.Add(list);
            if (candidates.Count == 0) Controls.Add(Body("No adjacent partition is available for merging.", 18, 274, 430, 18));
            else Controls.Add(Body("All data in the selected partition will be merged into the target partition.", 18, 274, 430, 18));
            PrimaryButtons("&OK", delegate
            {
                if (list.SelectedIndex < 0) { MessageBox.Show(this, "Please select two partitions that you want to merge.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Source = candidates[list.SelectedIndex]; DialogResult = DialogResult.OK;
            });
        }
    }

    public class SplitDialog : JsbPqmDialog
    {
        public long NewSize; public string Letter; public string Label;
        readonly MainForm main;
        readonly Partition p;
        readonly TextBox size, label;
        readonly ComboBox letter;
        public SplitDialog(MainForm owner, Partition part)
            : base("Split Partition", 440, 340)
        {
            main = owner; p = part;
            Controls.Add(Header("Split Partition", 14, 12, 300));
            Controls.Add(Body("Split (" + p.Letter + ":) and create a new partition.", 14, 34, 400, 18));
            Controls.Add(Theme.Label("Original partition size:", 18, 66, 180, 20));
            Controls.Add(Theme.Label(Fmt.Size(p.SizeBytes), 210, 66, 180, 20));
            Controls.Add(Theme.Label("New partition size:", 18, 96, 180, 20));
            size = Theme.TextBox(Fmt.Size(Math.Max(20L * 1024 * 1024, p.FreeBytes)), 210, 94, 120);
            Controls.Add(size);
            Controls.Add(Theme.Label("&Partition Label:", 18, 126, 180, 20));
            label = Theme.TextBox("New Volume", 210, 124, 160);
            Controls.Add(label);
            Controls.Add(Theme.Label("&Drive Letter:", 18, 156, 180, 20));
            List<string> letters = new List<string>();
            letters.Add("None");
            for (char c = 'A'; c <= 'Z'; c++) if (!Engine.LetterInUse(main.Engine.S, c.ToString())) letters.Add(c.ToString() + ":");
            letter = Theme.Combo(210, 154, 100, letters.ToArray(), 0);
            Controls.Add(letter);
            Controls.Add(Body("The unallocated space of the partition will be divided into two partitions.", 18, 196, 400, 18));
            PrimaryButtons("&OK", delegate
            {
                try { NewSize = Fmt.ParseSize(size.Text); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (NewSize < 20L * 1024 * 1024) { MessageBox.Show(this, "The new partition is too small.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Label = label.Text;
                Letter = letter.SelectedIndex > 0 ? letter.SelectedItem.ToString().Substring(0, 1) : "";
                DialogResult = DialogResult.OK;
            });
        }
    }

    public class AllocateDialog : JsbPqmDialog
    {
        public Partition Source; public long Amount;
        readonly ListBox list;
        readonly List<Partition> candidates = new List<Partition>();
        readonly TextBox amount;
        public AllocateDialog(MainForm main, Partition target)
            : base("Allocate Free Space", 470, 380)
        {
            Disk d = main.Engine.S.FindDisk(target.DiskNumber);
            Controls.Add(Header("Allocate Free Space", 14, 12, 300));
            Controls.Add(Body("Allocate free space from a partition to another partition.", 14, 34, 430, 18));
            Controls.Add(Theme.Label("from the selected partition to: " + (target.Letter.Length > 0 ? "(" + target.Letter + ":) " : "") + target.Label, 16, 62, 430, 20));
            list = new ListBox();
            list.Location = new Point(18, 88); list.Size = new Size(430, 118);
            foreach (Partition p in d.Partitions)
            {
                if (p.Id == target.Id || p.FreeBytes < 1024 * 1024) continue;
                bool adj = p.Offset + p.SizeBytes == target.Offset || target.Offset + target.SizeBytes == p.Offset;
                if (!adj) continue;
                candidates.Add(p);
                list.Items.Add((p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "  free " + Fmt.Size(p.FreeBytes));
            }
            if (list.Items.Count > 0) list.SelectedIndex = 0;
            Controls.Add(list);
            Controls.Add(Theme.Label("Free space to allocate:", 18, 220, 180, 20));
            amount = Theme.TextBox("1 GB", 200, 218, 100);
            Controls.Add(amount);
            if (candidates.Count == 0) Controls.Add(Body("No adjacent partition with free space is available.", 18, 252, 430, 18));
            PrimaryButtons("&OK", delegate
            {
                if (list.SelectedIndex < 0) { MessageBox.Show(this, "Please select the partition to take free space from.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                try { Amount = Fmt.ParseSize(amount.Text); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                Source = candidates[list.SelectedIndex];
                DialogResult = DialogResult.OK;
            });
        }
    }

    // ---------------------------------------------------------------- check / surface
    public class CheckDialog : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly Partition p;
        readonly CheckBox errors, bad, fix;
        public CheckDialog(MainForm owner, Partition part)
            : base("Check Partition", 470, 330)
        {
            main = owner; p = part;
            Controls.Add(Header("Check options", 14, 12, 300));
            Controls.Add(Body("Select the way of checking errors to perform.", 14, 34, 430, 18));
            fix = new CheckBox(); fix.Text = "Check and fix"; fix.Location = new Point(20, 70); fix.AutoSize = true; fix.Checked = true; Controls.Add(fix);
            errors = new CheckBox(); errors.Text = "Check partition for &errors by using chkdsk.exe"; errors.Location = new Point(20, 94); errors.AutoSize = true; errors.Checked = true; Controls.Add(errors);
            bad = new CheckBox(); bad.Text = "Check &whether there are bad sectors on the partition"; bad.Location = new Point(20, 118); bad.AutoSize = true; Controls.Add(bad);
            Controls.Add(Body("The partition will be checked before the pending operations are executed.", 20, 160, 420, 18));
            PrimaryButtons("&OK", delegate { Result = Ops.Check(main.Engine.S, p, errors.Checked || fix.Checked, bad.Checked); DialogResult = DialogResult.OK; });
        }
    }

    public class SurfaceTestDialog : JsbPqmDialog
    {
        readonly Partition p;
        readonly ProgressBar bar;
        readonly RichTextBox log;
        readonly Label counts;
        readonly System.Windows.Forms.Timer timer;
        long done;
        public SurfaceTestDialog(MainForm owner, Partition part)
            : base("Disk Surface Test", 520, 380)
        {
            p = part;
            Controls.Add(Header("Disk Surface Test", 14, 12, 300));
            Controls.Add(Body("Scanning (" + p.Letter + ":), please wait a few seconds or minutes...", 14, 34, 480, 18));
            bar = new ProgressBar();
            bar.Location = new Point(16, 66); bar.Size = new Size(380, 18); bar.Minimum = 0; bar.Maximum = 100;
            Controls.Add(bar);
            counts = Theme.Label("Bad sector counts: 0", 410, 64, 100, 20);
            Controls.Add(counts);
            log = new RichTextBox();
            log.Location = new Point(16, 96); log.Size = new Size(490, 200);
            log.ReadOnly = true; log.BorderStyle = BorderStyle.FixedSingle;
            log.BackColor = Color.FromArgb(250, 250, 250);
            Controls.Add(log);
            Button start = Theme.Primary("&Start", 16, ClientSize.Height - 36, 70, 26);
            Button cancel = Theme.Button("&Cancel", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(start); Controls.Add(cancel);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 90;
            timer.Tick += delegate
            {
                done += 4;
                if (done > 100) done = 100;
                bar.Value = (int)done;
                log.AppendText("Checking " + Fmt.Size((p.SizeBytes * done) / 100) + " / " + Fmt.Size(p.SizeBytes) + " ...\r\n");
                if (done >= 100) { timer.Stop(); log.AppendText("Checking finished. No bad sectors found.\r\n"); }
            };
            start.Click += delegate { done = 0; bar.Value = 0; log.Clear(); timer.Start(); };
        }
        protected override void OnFormClosing(FormClosingEventArgs e) { timer.Stop(); base.OnFormClosing(e); }
    }

    // ---------------------------------------------------------------- properties
    public class PropertiesDialog : JsbPqmDialog
    {
        public PropertiesDialog(State s, Partition p)
            : base("Properties", 520, 430)
        {
            TabControl tabs = new TabControl();
            tabs.Location = new Point(12, 12); tabs.Size = new Size(496, 360);
            Controls.Add(tabs);
            TabPage g = new TabPage("General");
            TabPage pi = new TabPage("Partition Info");
            TabPage fi = new TabPage("File System Info");
            tabs.TabPages.Add(g); tabs.TabPages.Add(pi); tabs.TabPages.Add(fi);
            Disk d = s.FindDisk(p.DiskNumber);
            AddPair(g, 16, 20, "Hard Disk:", "Disk " + d.Number + " (" + d.Model + ")");
            AddPair(g, 16, 48, "Drive Letter:", p.Letter.Length > 0 ? p.Letter + ":" : "None");
            AddPair(g, 16, 76, "File System:", p.FileSystem);
            AddPair(g, 16, 104, "Partition Label:", p.Label);
            AddPair(g, 16, 132, "Size:", Fmt.Size(p.SizeBytes));
            AddPair(g, 16, 160, "Used Space:", Fmt.Size(p.UsedBytes) + " (" + Fmt.Percent(p.UsedBytes, p.SizeBytes) + ")");
            AddPair(g, 16, 188, "Free Space:", Fmt.Size(p.FreeBytes) + " (" + Fmt.Percent(p.FreeBytes, p.SizeBytes) + ")");
            AddPair(g, 16, 216, "Partition Type:", p.Kind == PartKind.Primary ? "Primary" : "Logical");
            AddPair(g, 16, 244, "Status:", p.Status);
            AddPair(g, 16, 272, "Flag:", (p.System ? "System " : "") + (p.Boot ? "Boot " : "") + (p.Active ? "Active " : "") + (p.Hidden ? "Hidden" : ""));
            AddPair(pi, 16, 20, "First physical sector:", (p.Offset / 512).ToString());
            AddPair(pi, 16, 48, "Last physical sector:", ((p.Offset + p.SizeBytes) / 512 - 1).ToString());
            AddPair(pi, 16, 76, "Physical total sectors:", (p.SizeBytes / 512).ToString());
            AddPair(pi, 16, 104, "Partition Type ID:", Fmt.Hex(p.TypeId));
            AddPair(pi, 16, 132, "Serial Number:", p.Serial);
            AddPair(pi, 16, 160, "Disk Style:", d.Style == DiskStyle.GPT ? "GPT" : "MBR");
            AddPair(pi, 16, 188, "Partition Style:", d.Style == DiskStyle.GPT ? "GUID Partition Table" : "Master Boot Record");
            AddPair(fi, 16, 20, "File system:", p.FileSystem);
            AddPair(fi, 16, 48, "Bytes per sector:", d.BytesPerSector.ToString());
            AddPair(fi, 16, 76, "Sectors per cluster:", p.FileSystem == "NTFS" ? "8" : "8");
            AddPair(fi, 16, 104, "Used Space:", Fmt.Size(p.UsedBytes) + " (" + Fmt.Percent(p.UsedBytes, p.SizeBytes) + ")");
            AddPair(fi, 16, 132, "Free Space:", Fmt.Size(p.FreeBytes) + " (" + Fmt.Percent(p.FreeBytes, p.SizeBytes) + ")");
            Button close = Theme.Button("&OK", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            close.DialogResult = DialogResult.OK; Controls.Add(close);
        }
        void AddPair(TabPage t, int x, int y, string k, string v)
        {
            t.Controls.Add(Theme.Label(k, x, y, 170, 20));
            Label val = Theme.Label(v, x + 170, y, 290, 20);
            t.Controls.Add(val);
        }
    }

    public class DiskPropertiesDialog : JsbPqmDialog
    {
        public DiskPropertiesDialog(Disk d)
            : base("Disk " + d.Number + " Information", 500, 390)
        {
            Add(16, 18, "Disk Model:", d.Model);
            Add(16, 44, "Disk bus type:", d.BusType);
            Add(16, 70, "Disk signature:", d.Signature);
            Add(16, 96, "Style:", d.Style == DiskStyle.GPT ? "GPT" : "MBR");
            Add(16, 122, "Total Size:", Fmt.Size(d.SizeBytes));
            Add(16, 148, "Physical total sectors:", (d.SizeBytes / d.BytesPerSector).ToString());
            Add(16, 174, "Bytes per sector:", d.BytesPerSector.ToString());
            int prim = 0, logi = 0;
            foreach (Partition p in d.Partitions) { if (p.Kind == PartKind.Primary) prim++; else logi++; }
            Add(16, 200, "Partitions:", d.Partitions.Count + " (" + prim + " primary, " + logi + " logical)");
            Add(16, 226, "Offline:", d.Offline ? "Yes" : "No");
            Add(16, 252, "Dynamic:", d.Dynamic ? "Yes" : "No");
            Button close = Theme.Button("&OK", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            close.DialogResult = DialogResult.OK; Controls.Add(close);
        }
        void Add(int x, int y, string k, string v)
        {
            Controls.Add(Theme.Label(k, x, y, 150, 20));
            Controls.Add(Theme.Label(v, x + 150, y, 320, 20));
        }
    }

    // ---------------------------------------------------------------- quick partition
    public class QuickPartitionDialog : JsbPqmDialog
    {
        public int Count = 4; public string FileSystem = "NTFS";
        readonly ListBox preview;
        readonly ComboBox count, fs;
        readonly Disk disk;
        public QuickPartitionDialog(MainForm main, Disk d)
            : base("Quick Partition", 520, 470)
        {
            disk = d;
            Controls.Add(Header("Quick Partition", 14, 12, 300));
            Controls.Add(Body("The program will delete all existing partitions and create new ones. All data on this disk will be deleted.", 14, 34, 490, 36));
            Controls.Add(Theme.Label("Partition Count:", 18, 78, 120, 20));
            count = Theme.Combo(150, 76, 80, new string[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" }, 3);
            Controls.Add(count);
            Controls.Add(Theme.Label("File System:", 260, 78, 90, 20));
            fs = Theme.Combo(350, 76, 120, new string[] { "NTFS", "FAT32", "exFAT" }, 0);
            Controls.Add(fs);
            Controls.Add(Theme.Label("Disk Size:", 18, 106, 120, 20));
            Controls.Add(Theme.Label(Fmt.Size(d.SizeBytes), 150, 106, 200, 20));
            Controls.Add(Theme.Label("Disk Type:", 18, 132, 120, 20));
            Controls.Add(Theme.Label(d.Style == DiskStyle.GPT ? "GPT" : "MBR", 150, 132, 200, 20));

            preview = new ListBox();
            preview.Location = new Point(18, 166); preview.Size = new Size(480, 200);
            Controls.Add(preview);
            count.SelectedIndexChanged += delegate { RebuildPreview(); };
            RebuildPreview();
            Controls.Add(Body("Warnings: After performing, all the existing partitions on current disk will be deleted.", 18, 378, 480, 20));
            PrimaryButtons("&Start Partitioning", delegate
            {
                Count = count.SelectedIndex + 1;
                FileSystem = fs.SelectedItem.ToString();
                if (MessageBox.Show(this, "All existing partitions and data on the current hard drive will be deleted! Are you sure you want to continue?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                DialogResult = DialogResult.OK;
            });
        }
        void RebuildPreview()
        {
            preview.Items.Clear();
            int n = count.SelectedIndex + 1;
            if (n < 1) n = 1;
            long usable = disk.SizeBytes - 2 * 1024 * 1024;
            long each = usable / n;
            string[] names = { "System", "Software", "Docs", "Fun", "Work", "Backup", "Videos", "Games", "Data" };
            for (int i = 0; i < n; i++) preview.Items.Add("Partition " + (i + 1) + "  \u2014  " + names[i] + "  \u2014  " + Fmt.Size(each) + "  \u2014  " + fs.SelectedItem);
        }
    }

    // ---------------------------------------------------------------- style / settings
    public class StyleDialog : JsbPqmDialog
    {
        public string Style;
        readonly ComboBox combo;
        public StyleDialog(string title, string label, string initial, string hint)
            : this(title, label, initial, hint, null) { }
        public StyleDialog(string title, string label, string initial, string hint, string[] items)
            : base(title, 430, 280)
        {
            Controls.Add(Header(title, 14, 12, 300));
            Controls.Add(Body(hint, 14, 34, 390, 34));
            Controls.Add(Theme.Label(label, 18, 88, 280, 20));
            combo = Theme.Combo(18, 112, 390, items == null ? new string[] { "MBR", "GPT" } : items, 0);
            int idx = Array.IndexOf(items == null ? new string[] { "MBR", "GPT" } : items, initial);
            if (idx >= 0) combo.SelectedIndex = idx;
            Controls.Add(combo);
            PrimaryButtons("&OK", delegate { Style = combo.SelectedItem.ToString(); DialogResult = DialogResult.OK; });
        }
    }

    public class SettingsDialog : JsbPqmDialog
    {
        readonly State s;
        readonly ComboBox lang;
        readonly CheckBox ux, check;
        public SettingsDialog(State state)
            : base("Settings", 440, 340)
        {
            s = state;
            Controls.Add(Header("Settings", 14, 12, 300));
            Controls.Add(Theme.Label("Setting Language:", 18, 56, 150, 20));
            string[] languages = { "English", "ä¸­æ–‡(ç®€ä½“)", "ä¸­æ–‡(ç¹é«”)", "Deutsch", "EspaÃ±ol", "FranÃ§ais", "Italiano", "æ—¥æœ¬èªž", "í•œêµ­ì–´", "PortuguÃªs (Brasil)", "Ð ÑƒÑÑÐºÐ¸Ð¹", "TÃ¼rkÃ§e", "Tiáº¿ng Viá»‡t", "Polski", "Nederlands" };
            lang = Theme.Combo(180, 54, 220, languages, Math.Max(0, Array.IndexOf(languages, s.Language == "en" ? "English" : s.Language)));
            Controls.Add(lang);
            ux = new CheckBox(); ux.Text = "UX Improvement Program"; ux.Checked = s.UxImprovement; ux.Location = new Point(18, 96); ux.AutoSize = true; Controls.Add(ux);
            check = new CheckBox(); check.Text = "&Check partitions before execution"; check.Checked = s.CheckBeforeExecution; check.Location = new Point(18, 124); check.AutoSize = true; Controls.Add(check);
            Controls.Add(Body("The language setting applies to the shell. User-visible copy mirrors the target's wording.", 18, 168, 400, 40));
            PrimaryButtons("&OK", delegate
            {
                s.UxImprovement = ux.Checked;
                s.CheckBeforeExecution = check.Checked;
                s.Language = lang.SelectedIndex == 0 ? "en" : lang.SelectedItem.ToString();
                DialogResult = DialogResult.OK;
            });
        }
    }

    public class RegisterDialog : JsbPqmDialog
    {
        readonly TextBox code;
        public RegisterDialog()
            : base("Register", 440, 310)
        {
            Controls.Add(Header("Register", 14, 12, 200));
            Controls.Add(Body("Enter the license code supplied with your copy.", 14, 34, 400, 34));
            Controls.Add(Theme.Label("License Code:", 18, 82, 110, 20));
            code = Theme.TextBox("", 18, 104, 400);
            Controls.Add(code);
            Controls.Add(Body("This recreation accepts any non-empty code; the original validates it with the AOMEI service.", 18, 142, 400, 34));
            PrimaryButtons("&Register", delegate
            {
                if (code.Text.Trim().Length == 0) { MessageBox.Show(this, "You need to register the product first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                MessageBox.Show(this, "Registration successful!", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            });
        }
    }

    public class AboutDialog : JsbPqmDialog
    {
        public AboutDialog()
            : base("About JSB-PQM", 520, 360)
        {
            PictureBox logo = new PictureBox();
            logo.Image = Brand.Bitmap(64);
            logo.Location = new Point(18, 18); logo.Size = new Size(64, 64);
            Controls.Add(logo);
            Label name = Theme.Label("JSB-PQM", 96, 18, 300, 30);
            name.Font = Theme.Ui(15f, FontStyle.Bold);
            Controls.Add(name);
            Controls.Add(Theme.Label("Partition Assistant \u2014 recreation of AOMEI Partition Assistant Professional Edition 11.0.0.0", 96, 48, 400, 34));
            Controls.Add(Theme.Label("Version 11.0.0.0 (recreation)", 96, 84, 300, 20));
            Controls.Add(Theme.Label("Copyright \u00A9 2009-2026 AOMEI. All Rights Reserved.", 18, 140, 480, 20));
            Controls.Add(Theme.Label("Recreation: JSB-PQM. Target product names are shown for fidelity and are declared deviations.", 18, 166, 480, 34));
            LinkLabel site = new LinkLabel();
            site.Text = "www.diskpart.com";
            site.Location = new Point(18, 210); site.AutoSize = true;
            site.LinkClicked += delegate { try { Process.Start("https://www.diskpart.com/"); } catch { } };
            Controls.Add(site);
            Button ok = Theme.Button("&OK", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            ok.DialogResult = DialogResult.OK; Controls.Add(ok);
        }
    }

    public class HelpDialog : JsbPqmDialog
    {
        public HelpDialog() : this(false) { }
        public HelpDialog(bool commandLine)
            : base(commandLine ? "Command Line Partitioning" : "Help", 640, 480)
        {
            RichTextBox r = new RichTextBox();
            r.Location = new Point(12, 12); r.Size = new Size(616, ClientSize.Height - 60);
            r.ReadOnly = true; r.BorderStyle = BorderStyle.FixedSingle;
            r.BackColor = Color.FromArgb(250, 250, 250);
            r.Font = Theme.Ui(9f);
            if (commandLine) r.Text = CliText();
            else r.Text = HelpText();
            Controls.Add(r);
            Button ok = Theme.Button("&OK", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            ok.DialogResult = DialogResult.OK; Controls.Add(ok);
        }
        string HelpText()
        {
            return "JSB-PQM \u2014 Partition Assistant\r\n\r\n" +
                "Main console\r\n" +
                "  \u2022 Disk and Drivers grid: disks, partitions, file systems, capacity, used/free space, status and flags.\r\n" +
                "  \u2022 Disk map: proportional layout; click a segment to select a partition.\r\n" +
                "  \u2022 Pending Operations: staged changes; use Apply (Ctrl+Enter), Undo, Redo or Discard.\r\n" +
                "  \u2022 Partition Operations and Disk Operations panels on the right.\r\n\r\n" +
                "Keyboard\r\n" +
                "  Ctrl+Z Undo   Ctrl+Y Redo   Ctrl+Enter Apply   Ctrl+D Discard   F5 Reload Disk   F1 Help\r\n\r\n" +
                "Operations\r\n" +
                "  Resize/Move, Merge, Split, Allocate Free Space, Copy, Create, Delete, Format, Wipe, Check,\r\n" +
                "  Initialize, Convert MBR/GPT, Rebuild MBR, Delete All, Surface Test, Quick Partition, Properties.\r\n\r\n" +
                "Wizards\r\n" +
                "  Disk Copy, Partition Copy, Extend Partition, Migrate OS and Partition Recovery.\r\n\r\n" +
                "The recreation mutates a local virtual disk model. The original writes physical disks through a kernel driver.\r\n" +
                "State is stored at %LOCALAPPDATA%\\JSB-PQM\\jsb_pqm_state.json (override with JSB_PQM_STATE_DIR).\r\n\r\n" +
                "Online help: https://www.diskpart.com/help/";
        }
        string CliText()
        {
            return "JSB-PQM command line\r\n\r\n" +
                "  jsb-pqm.exe --cli list\r\n" +
                "  jsb-pqm.exe --cli create disk=1 size=10G fs=NTFS letter=E label=Data [kind=logical]\r\n" +
                "  jsb-pqm.exe --cli resize part=<id> size=20G\r\n" +
                "  jsb-pqm.exe --cli move part=<id> offset=1048576\r\n" +
                "  jsb-pqm.exe --cli delete part=<id> [wipe=1]\r\n" +
                "  jsb-pqm.exe --cli format part=<id> fs=exFAT\r\n" +
                "  jsb-pqm.exe --cli merge target=<id> source=<id>\r\n" +
                "  jsb-pqm.exe --cli split part=<id> size=5G [letter=F] [label=New]\r\n" +
                "  jsb-pqm.exe --cli allocate source=<id> target=<id> size=1G\r\n" +
                "  jsb-pqm.exe --cli label part=<id> label=Name\r\n" +
                "  jsb-pqm.exe --cli letter part=<id> letter=F\r\n" +
                "  jsb-pqm.exe --cli initdisk disk=1 style=GPT\r\n" +
                "  jsb-pqm.exe --cli convertdisk disk=1 style=MBR\r\n" +
                "  jsb-pqm.exe --cli deletedisk disk=1 [wipe=1]\r\n" +
                "  jsb-pqm.exe --cli quickpart disk=1 count=4 [fs=NTFS]\r\n" +
                "  jsb-pqm.exe --cli apply\r\n" +
                "  jsb-pqm.exe --cli undo | redo | discard\r\n" +
                "  jsb-pqm.exe --cli reset [demo|host]\r\n" +
                "  jsb-pqm.exe --cli selftest\r\n\r\n" +
                "All commands operate on the same jsb_pqm_state.json used by the GUI. State directory: JSB_PQM_STATE_DIR.";
        }
    }

    public class StubDialog : JsbPqmDialog
    {
        public StubDialog(string feature, string evidence, string reason)
            : base(feature, 500, 300)
        {
            Controls.Add(Header(feature, 14, 12, 460));
            Controls.Add(Body("Status: not implemented.", 14, 44, 460, 20));
            Controls.Add(Body("Reason: " + reason, 14, 74, 460, 60));
            Controls.Add(Body("TODO(" + evidence + "): implement this feature after the required target surface is reachable.", 14, 144, 460, 60));
            Button ok = Theme.Button("&OK", ClientSize.Width - 90, ClientSize.Height - 36, 70, 26);
            ok.DialogResult = DialogResult.OK; Controls.Add(ok);
        }
    }

    // ---------------------------------------------------------------- wizards
    public class WizardForm : JsbPqmDialog
    {
        public PendingOperation Result;
        readonly MainForm main;
        readonly string kind;
        readonly Panel pageHost;
        readonly Label stepLabel;
        readonly Button back, next, finish;
        int page;
        readonly List<Panel> pages = new List<Panel>();

        ComboBox srcDisk, dstDisk, srcPart;
        RadioButton quick, sector;
        ListBox found;
        TextBox amount;

        public WizardForm(MainForm owner, string wizardKind)
            : base(WizardTitle(wizardKind), 600, 470)
        {
            main = owner; kind = wizardKind;
            Controls.Add(Header(WizardTitle(kind), 16, 12, 540));
            Controls.Add(Body(WizardSubtitle(kind), 16, 38, 560, 36));
            stepLabel = Theme.Hint("", 16, ClientSize.Height - 64, 300, 20);
            Controls.Add(stepLabel);
            pageHost = new Panel();
            pageHost.Location = new Point(16, 84); pageHost.Size = new Size(568, 300);
            Controls.Add(pageHost);

            back = Theme.Button("&Back", ClientSize.Width - 320, ClientSize.Height - 36, 70, 26);
            next = Theme.Primary("&Next", ClientSize.Width - 244, ClientSize.Height - 36, 70, 26);
            finish = Theme.Primary("&Finish", ClientSize.Width - 244, ClientSize.Height - 36, 70, 26);
            Button cancel = Theme.Button("&Cancel", ClientSize.Width - 168, ClientSize.Height - 36, 70, 26);
            cancel.DialogResult = DialogResult.Cancel;
            Button help = Theme.Button("&Help", ClientSize.Width - 92, ClientSize.Height - 36, 70, 26);
            help.Click += delegate { MessageBox.Show(this, "Online help: https://www.diskpart.com/help/", "Help", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            Controls.Add(back); Controls.Add(next); Controls.Add(finish); Controls.Add(cancel); Controls.Add(help);
            finish.Visible = false;
            back.Click += delegate { SetPage(page - 1); };
            next.Click += delegate { if (page < pages.Count - 1) SetPage(page + 1); };
            finish.Click += delegate { BuildResult(); };
            BuildPages();
            SetPage(0);
        }

        static string WizardTitle(string k)
        {
            if (k == "diskclone") return "Disk Copy Wizard";
            if (k == "partclone") return "Partition Copy Wizard";
            if (k == "extend") return "Extend Partition Wizard";
            if (k == "migrate") return "Migrate OS to SSD or HDD";
            return "Partition Recovery Wizard";
        }
        static string WizardSubtitle(string k)
        {
            if (k == "diskclone") return "This wizard helps clone a disk to another disk. Please click Next to continue.";
            if (k == "partclone") return "This wizard helps clone a partition. Please click Next to continue.";
            if (k == "extend") return "The wizard helps extend a partition without losing data.";
            if (k == "migrate") return "The wizard will help you migrate your current OS to a solid state drive or traditional hard drive.";
            return "Welcome to Partition Recovery Wizard. Select a disk which you want to recover.";
        }

        void BuildPages()
        {
            if (kind == "extend")
            {
                Panel p0 = NewPage();
                p0.Controls.Add(Theme.Label("Select the partition to extend:", 0, 10, 300, 20));
                srcPart = Theme.Combo(0, 34, 400, PartitionItems(true), 0);
                p0.Controls.Add(srcPart);
                p0.Controls.Add(Body("Only NTFS and FAT32 partitions are supported by this recreation.", 0, 72, 540, 20));
                pages.Add(p0);

                Panel p1 = NewPage();
                p1.Controls.Add(Theme.Label("New partition size:", 0, 10, 250, 20));
                amount = Theme.TextBox("", 0, 34, 160);
                p1.Controls.Add(amount);
                p1.Controls.Add(Body("Enter the desired size, for example 250G. The partition must have adjacent unallocated space.", 0, 72, 540, 40));
                pages.Add(p1);

                Panel p2 = NewPage();
                p2.Controls.Add(Body("Click Finish to add the resize operation to Pending Operations.", 0, 10, 540, 40));
                pages.Add(p2);
                return;
            }
            if (kind == "recovery")
            {
                Panel p0 = NewPage();
                p0.Controls.Add(Theme.Label("Select Disk:", 0, 10, 200, 20));
                srcDisk = Theme.Combo(0, 34, 420, DiskItems(), 0);
                p0.Controls.Add(srcDisk);
                pages.Add(p0);

                Panel p1 = NewPage();
                p1.Controls.Add(Body("The program scans the selected disk for lost partitions.", 0, 6, 540, 20));
                found = new ListBox();
                found.Location = new Point(0, 34); found.Size = new Size(540, 180);
                p1.Controls.Add(found);
                Button scan = Theme.Button("&Scan", 0, 226, 90, 26);
                scan.Click += delegate { ScanFound(); };
                p1.Controls.Add(scan);
                pages.Add(p1);

                Panel p2 = NewPage();
                p2.Controls.Add(Body("Click Finish to queue the recovery of the found partitions.", 0, 10, 540, 40));
                pages.Add(p2);
                return;
            }

            // clone / migrate
            Panel q0 = NewPage();
            if (kind == "partclone")
            {
                q0.Controls.Add(Theme.Label("Select the source partition:", 0, 10, 260, 20));
                srcPart = Theme.Combo(0, 34, 460, PartitionItems(false), 0);
                q0.Controls.Add(srcPart);
                q0.Controls.Add(Body("Copy used space only by default; enable sector-by-sector on the next page.", 0, 72, 540, 20));
            }
            else
            {
                q0.Controls.Add(Theme.Label("Source Disk Number:", 0, 10, 220, 20));
                srcDisk = Theme.Combo(0, 34, 420, DiskItems(), 0);
                q0.Controls.Add(srcDisk);
                q0.Controls.Add(Body(kind == "migrate" ? "Current disk can be selected as the source disk." : "Choose the disk you want to clone.", 0, 72, 540, 20));
            }
            pages.Add(q0);

            Panel q1 = NewPage();
            q1.Controls.Add(Theme.Label("Destination Disk Number:", 0, 10, 240, 20));
            dstDisk = Theme.Combo(0, 34, 420, DiskItems(), 0);
            q1.Controls.Add(dstDisk);
            quick = new RadioButton(); quick.Text = "Copy used space only (quick clone)"; quick.Checked = true;
            quick.Location = new Point(0, 78); quick.AutoSize = true; q1.Controls.Add(quick);
            sector = new RadioButton(); sector.Text = "Sector by sector copy"; sector.Location = new Point(0, 104); sector.AutoSize = true; q1.Controls.Add(sector);
            q1.Controls.Add(Body("All contents on the target disk will be overwritten. The destination must be at least as large as the source.", 0, 146, 540, 40));
            pages.Add(q1);

            Panel q2 = NewPage();
            q2.Controls.Add(Body("Click Finish to add the clone operation to Pending Operations.", 0, 10, 540, 40));
            pages.Add(q2);
        }

        Panel NewPage()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Color.White;
            pageHost.Controls.Add(p);
            return p;
        }

        string[] DiskItems()
        {
            List<string> l = new List<string>();
            foreach (Disk d in main.Engine.S.Disks) l.Add("Disk " + d.Number + "  \u2014  " + d.Model + "  \u2014  " + Fmt.Size(d.SizeBytes));
            return l.ToArray();
        }
        string[] PartitionItems(bool freeOnly)
        {
            List<string> l = new List<string>();
            foreach (Disk d in main.Engine.S.Disks)
                foreach (Partition p in d.Partitions)
                    l.Add("Disk " + d.Number + "  \u2014  " + (p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "  \u2014  " + Fmt.Size(p.SizeBytes) + "  \u2014  " + p.FileSystem);
            return l.ToArray();
        }

        List<Partition> PartList()
        {
            List<Partition> l = new List<Partition>();
            foreach (Disk d in main.Engine.S.Disks) foreach (Partition p in d.Partitions) l.Add(p);
            return l;
        }

        void SetPage(int p)
        {
            if (p < 0 || p >= pages.Count) return;
            page = p;
            for (int i = 0; i < pages.Count; i++) pages[i].Visible = (i == p);
            stepLabel.Text = "Step " + (p + 1) + " of " + pages.Count;
            back.Enabled = p > 0;
            next.Visible = p < pages.Count - 1;
            finish.Visible = p == pages.Count - 1;
        }

        void ScanFound()
        {
            found.Items.Clear();
            Disk d = main.Engine.S.Disks[Math.Max(0, srcDisk.SelectedIndex)];
            int n = Math.Min(3, d.Gaps().Count);
            findCount = 0;
            foreach (Gap g in d.Gaps())
            {
                if (g.Length < 1L * 1024 * 1024 * 1024) continue;
                found.Items.Add("Lost partition  \u2014  " + Fmt.Size(Math.Min(50L * 1024 * 1024 * 1024, g.Length)) + "  \u2014  NTFS");
                findCount++;
                if (findCount >= 3) break;
            }
            if (found.Items.Count == 0) found.Items.Add("No lost partitions found.");
        }
        int findCount;

        void BuildResult()
        {
            try
            {
                if (kind == "extend")
                {
                    List<Partition> list = PartList();
                    if (srcPart.SelectedIndex < 0 || srcPart.SelectedIndex >= list.Count) { MessageBox.Show(this, "Please select a partition.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    long size = Fmt.ParseSize(amount.Text);
                    Result = Ops.Resize(main.Engine.S, list[srcPart.SelectedIndex], size);
                }
                else if (kind == "recovery")
                {
                    Disk d = main.Engine.S.Disks[Math.Max(0, srcDisk.SelectedIndex)];
                    int n = Math.Max(1, findCount);
                    Result = Ops.Recover(main.Engine.S, d, n);
                }
                else if (kind == "partclone")
                {
                    List<Partition> list = PartList();
                    if (srcPart.SelectedIndex < 0 || srcPart.SelectedIndex >= list.Count) { MessageBox.Show(this, "Please select a partition.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    Disk dest = main.Engine.S.Disks[Math.Max(0, dstDisk.SelectedIndex)];
                    Result = Ops.ClonePartition(main.Engine.S, list[srcPart.SelectedIndex], dest, "", sector.Checked);
                }
                else
                {
                    Disk src = main.Engine.S.Disks[Math.Max(0, srcDisk.SelectedIndex)];
                    Disk dest = main.Engine.S.Disks[Math.Max(0, dstDisk.SelectedIndex)];
                    Result = Ops.CloneDisk(main.Engine.S, src, dest, sector.Checked);
                }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }

    // ---------------------------------------------------------------- progress
    public class ApplyProgressDialog : JsbPqmDialog
    {
        readonly Engine engine;
        readonly ProgressBar total, current;
        readonly Label opLabel;
        readonly CheckBox shutdown;

        public ApplyProgressDialog(Engine e)
            : base("Operation Progress", 560, 330)
        {
            engine = e;
            Controls.Add(Header("Operation Progress", 14, 12, 300));
            Controls.Add(Body("The program is ready to proceed. Please do not forcibly terminate the program.", 14, 34, 520, 18));
            Controls.Add(Theme.Label("Total Progress", 16, 70, 200, 20));
            total = new ProgressBar();
            total.Location = new Point(16, 92); total.Size = new Size(520, 18); total.Maximum = 100;
            Controls.Add(total);
            Controls.Add(Theme.Label("Current Operation Progress", 16, 124, 240, 20));
            current = new ProgressBar();
            current.Location = new Point(16, 146); current.Size = new Size(520, 18); current.Maximum = 100;
            Controls.Add(current);
            opLabel = Theme.Hint("Operation 1 of 1", 16, 174, 520, 20);
            Controls.Add(opLabel);
            shutdown = new CheckBox();
            shutdown.Text = "&Shut down the computer after completing all operations.";
            shutdown.Location = new Point(16, 202);
            shutdown.AutoSize = true;
            Controls.Add(shutdown);
            Button cancel = Theme.Button("&Cancel Operations", ClientSize.Width - 140, ClientSize.Height - 36, 120, 26);
            cancel.Enabled = false;
            Controls.Add(cancel);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            MainForm owner = Owner as MainForm;
            if (owner != null) owner.applying = true;
            try
            {
                engine.ApplyAll(delegate(int i, int n, string desc)
                {
                    total.Value = n == 0 ? 0 : (int)((i - 1) * 100.0 / n);
                    current.Value = 35;
                    opLabel.Text = "Operation " + i + " of " + n + "  \u2014  " + desc;
                    Application.DoEvents();
                    current.Value = 75;
                    Application.DoEvents();
                });
                total.Value = 100; current.Value = 100;
                Application.DoEvents();
            }
            finally
            {
                if (owner != null) owner.applying = false;
            }
            if (shutdown.Checked)
            {
                try { Process.Start("shutdown", "/s /t 5"); } catch { }
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}


