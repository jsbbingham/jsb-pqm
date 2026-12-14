using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace JsbPqm
{
    public class MainForm : Form
    {
        public Engine Engine;
        ListView grid;
        ListView pendingList;
        DiskMapPanel map;
        StatusStrip status;
        ToolStripStatusLabel statusText;
        ToolStripStatusLabel statusSelection;
        CheckBox checkBefore;
        ToolStripButton undoBtn, redoBtn, applyBtn, discardBtn;
        FlowLayoutPanel opsFlow;
        Label diskHeader;
        bool suppressSelection;

        public Partition CurrentPartition;
        public Disk CurrentDisk;

        public MainForm(Engine engine)
        {
            Engine = engine;
            Text = "JSB-PQM";
            Font = Theme.Ui(9f);
            BackColor = Theme.Surface;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1080, 720);
            Size = new Size(1280, 800);
            try { Icon = Brand.AppIcon(32); } catch { }
            KeyPreview = true;

            BuildMenu();
            BuildToolbar();
            BuildBody();
            BuildStatus();
            RefreshView();
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.Z) { DoUndo(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.Y) { DoRedo(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.Enter) { DoApply(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.D) { DoDiscard(); e.Handled = true; }
                else if (e.KeyCode == Keys.F5) { DoReload(); e.Handled = true; }
            };
        }

        // ---------------- shell ----------------
        void BuildMenu()
        {
            MenuStrip menu = new MenuStrip();
            menu.Font = Theme.Ui(9f);
            menu.BackColor = Color.White;
            menu.RenderMode = ToolStripRenderMode.System;

            ToolStripMenuItem system = new ToolStripMenuItem("&System");
            system.DropDownItems.Add(Item("&Undo", Keys.Control | Keys.Z, delegate(object o, EventArgs e) { DoUndo(); }));
            system.DropDownItems.Add(Item("&Redo", Keys.Control | Keys.Y, delegate(object o, EventArgs e) { DoRedo(); }));
            system.DropDownItems.Add(Item("&Apply", Keys.Control | Keys.Enter, delegate(object o, EventArgs e) { DoApply(); }));
            system.DropDownItems.Add(Item("&Discard", Keys.Control | Keys.D, delegate(object o, EventArgs e) { DoDiscard(); }));
            system.DropDownItems.Add(Item("Re&load Disk", Keys.F5, delegate(object o, EventArgs e) { DoReload(); }));
            system.DropDownItems.Add(new ToolStripSeparator());
            system.DropDownItems.Add(Item("E&xit", Keys.None, delegate { CloseWithPendingCheck(); }));
            menu.Items.Add(system);

            ToolStripMenuItem disk = new ToolStripMenuItem("&Disk");
            disk.DropDownItems.Add(Item("&Copy Disk...", Keys.None, delegate { StartWizard("diskclone"); }));
            disk.DropDownItems.Add(Item("&Initialize Disk...", Keys.None, delegate { DoInitialize(); }));
            disk.DropDownItems.Add(Item("&Wipe Hard Drive...", Keys.None, delegate { DoWipeHardDrive(); }));
            disk.DropDownItems.Add(Item("&Surface Test...", Keys.None, delegate { DoSurfaceTest(); }));
            disk.DropDownItems.Add(Item("&Rebuild MBR...", Keys.None, delegate { DoRebuildMbr(); }));
            disk.DropDownItems.Add(Item("&Delete all Partitions...", Keys.None, delegate { DoDeleteAll(); }));
            disk.DropDownItems.Add(Item("Convert &MBR/GPT...", Keys.None, delegate { DoConvertDisk(); }));
            disk.DropDownItems.Add(new ToolStripSeparator());
            disk.DropDownItems.Add(Item("Co&mmand Line Partitioning...", Keys.None, delegate { ShowCommandLine(); }));
            disk.DropDownItems.Add(Item("D&ynamic Disk Converter...", Keys.None, delegate { Stub("Dynamic Disk Converter", "JSB-PQM-G-004", "Requires the separate AOMEI Dynamic Disk Manager component."); }));
            disk.DropDownItems.Add(Item("Dy&namic Volume Management...", Keys.None, delegate { Stub("Dynamic Volume Management", "JSB-PQM-G-004", "Dynamic disk management was not reachable in the inspected surface."); }));
            disk.DropDownItems.Add(new ToolStripSeparator());
            disk.DropDownItems.Add(Item("&Properties", Keys.None, delegate { DoDiskProperties(); }));
            menu.Items.Add(disk);

            ToolStripMenuItem part = new ToolStripMenuItem("&Partition");
            part.DropDownItems.Add(Item("&Resize Partition...", Keys.None, delegate { DoResize(); }));
            part.DropDownItems.Add(Item("&Move Partition...", Keys.None, delegate { DoMove(); }));
            part.DropDownItems.Add(Item("&Merge Partition...", Keys.None, delegate { DoMerge(); }));
            part.DropDownItems.Add(Item("&Split Partition...", Keys.None, delegate { DoSplit(); }));
            part.DropDownItems.Add(Item("&Allocate Free Space...", Keys.None, delegate { DoAllocate(); }));
            part.DropDownItems.Add(Item("C&opy Partition...", Keys.None, delegate { StartWizard("partclone"); }));
            part.DropDownItems.Add(Item("&Create Partition...", Keys.None, delegate { DoCreate(); }));
            part.DropDownItems.Add(Item("&Delete Partition...", Keys.None, delegate { DoDelete(); }));
            part.DropDownItems.Add(Item("&Format Partition...", Keys.None, delegate { DoFormat(); }));
            part.DropDownItems.Add(Item("Change &Label...", Keys.None, delegate { DoLabel(); }));
            part.DropDownItems.Add(Item("&Wipe Partition...", Keys.None, delegate { DoWipePartition(); }));
            part.DropDownItems.Add(Item("Partition Backup", Keys.None, delegate { Stub("Partition Backup", "JSB-PQM-G-004", "Backup is delegated to AOMEI Backupper in the original."); }));

            ToolStripMenuItem adv = new ToolStripMenuItem("&Advanced");
            adv.DropDownItems.Add(Item("Change Drive Lette&r...", Keys.None, delegate { DoLetter(); }));
            adv.DropDownItems.Add(Item("&Hide Partition...", Keys.None, delegate { DoHide(true); }));
            adv.DropDownItems.Add(Item("&Set Active Partition...", Keys.None, delegate { DoSetActive(); }));
            adv.DropDownItems.Add(Item("C&onvert to NTFS...", Keys.None, delegate { DoConvertNtfs(); }));
            ToolStripMenuItem conv = new ToolStripMenuItem("Co&nvert");
            conv.DropDownItems.Add(Item("Convert to &Primary", Keys.None, delegate { DoConvertKind(true); }));
            conv.DropDownItems.Add(Item("Convert to &Logical", Keys.None, delegate { DoConvertKind(false); }));
            adv.DropDownItems.Add(conv);
            adv.DropDownItems.Add(Item("Chec&k Partition...", Keys.None, delegate { DoCheck(); }));
            adv.DropDownItems.Add(Item("&Wipe Data...", Keys.None, delegate { DoWipePartition(); }));
            adv.DropDownItems.Add(Item("Change Partition &Type ID...", Keys.None, delegate { DoTypeId(); }));
            adv.DropDownItems.Add(Item("Change Serial Nu&mber...", Keys.None, delegate { DoSerial(); }));
            adv.DropDownItems.Add(Item("&Partition Alignment...", Keys.None, delegate { DoAlignment(); }));
            part.DropDownItems.Add(adv);
            part.DropDownItems.Add(new ToolStripSeparator());
            part.DropDownItems.Add(Item("&Properties", Keys.None, delegate { DoPartitionProperties(); }));
            menu.Items.Add(part);

            ToolStripMenuItem wiz = new ToolStripMenuItem("&Wizard");
            wiz.DropDownItems.Add(Item("&Disk Copy Wizard", Keys.None, delegate { StartWizard("diskclone"); }));
            wiz.DropDownItems.Add(Item("&Partition Copy Wizard", Keys.None, delegate { StartWizard("partclone"); }));
            wiz.DropDownItems.Add(Item("&Extend Partition Wizard", Keys.None, delegate { StartWizard("extend"); }));
            wiz.DropDownItems.Add(Item("&Migrate OS to SSD or HDD", Keys.None, delegate { StartWizard("migrate"); }));
            wiz.DropDownItems.Add(Item("Partition &Recovery Wizard", Keys.None, delegate { StartWizard("recovery"); }));
            wiz.DropDownItems.Add(Item("&Backup/Restore Wizard", Keys.None, delegate { Stub("Backup/Restore Wizard", "JSB-PQM-G-004", "Delegated to AOMEI Backupper in the original."); }));
            wiz.DropDownItems.Add(Item("M&ake Bootable CD Wizard", Keys.None, delegate { Stub("Make Bootable Media Wizard", "JSB-PQM-G-005", "Requires Windows AIK/ADK and WIM tooling; not reachable in this environment."); }));
            wiz.DropDownItems.Add(Item("Windows To Go Creator", Keys.None, delegate { Stub("Windows To Go Creator", "JSB-PQM-G-005", "Requires a Windows installation image and USB drive."); }));
            wiz.DropDownItems.Add(Item("Integrate to Recovery Env", Keys.None, delegate { Stub("Integrate to Recovery Env", "JSB-PQM-G-005", "Requires a recovery environment."); }));
            wiz.DropDownItems.Add(Item("&SSD Secure Erase Wizard...", Keys.None, delegate { Stub("SSD Secure Erase Wizard", "JSB-PQM-G-006", "Requires a physical SSD and vendor erase support."); }));
            menu.Items.Add(wiz);

            ToolStripMenuItem settings = new ToolStripMenuItem("&Settings");
            settings.DropDownItems.Add(Item("&Language", Keys.None, delegate { DoLanguage(); }));
            ToolStripMenuItem ux = new ToolStripMenuItem("&User experience improvement");
            ux.CheckOnClick = true;
            ux.Checked = Engine.S.UxImprovement;
            ux.CheckedChanged += delegate { Engine.S.UxImprovement = ux.Checked; Store.Save(Engine.S); };
            settings.DropDownItems.Add(ux);
            menu.Items.Add(settings);

            ToolStripMenuItem help = new ToolStripMenuItem("&Help");
            help.DropDownItems.Add(Item("&Contents", Keys.F1, delegate { ShowHelp(); }));
            help.DropDownItems.Add(Item("&Register", Keys.None, delegate { DoRegister(); }));
            help.DropDownItems.Add(Item("&Manual (PDF)", Keys.None, delegate { OpenUrl("https://www.diskpart.com/manual.html"); }));
            help.DropDownItems.Add(Item("Check for &update...", Keys.None, delegate { MessageBox.Show(this, "The current version is the latest.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); }));
            help.DropDownItems.Add(Item("&License upgrade", Keys.None, delegate { OpenUrl("https://www.diskpart.com/home-upgrade.html?pa"); }));
            help.DropDownItems.Add(Item("&Tell your friends", Keys.None, delegate { OpenUrl("mailto:?subject=Recommendation:%20JSB-PQM"); }));
            help.DropDownItems.Add(Item("Online tutorials", Keys.None, delegate { OpenUrl("https://www.diskpart.com/resource.html?pa"); }));
            help.DropDownItems.Add(Item("Feedback", Keys.None, delegate { OpenUrl("mailto:partition_assistant@aomeitech.com"); }));
            help.DropDownItems.Add(new ToolStripSeparator());
            help.DropDownItems.Add(Item("&About...", Keys.None, delegate { ShowAbout(); }));
            menu.Items.Add(help);

            ToolStripMenuItem register = new ToolStripMenuItem("&Register");
            register.DropDownItems.Add(Item("Register &Now", Keys.None, delegate { DoRegister(); }));
            menu.Items.Add(register);

            MainMenuStrip = menu;
            Controls.Add(menu);
        }

        ToolStripMenuItem Item(string text, Keys shortcut, EventHandler handler)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text, null, handler);
            if (shortcut != Keys.None) it.ShortcutKeys = shortcut;
            return it;
        }

        void BuildToolbar()
        {
            ToolStrip bar = new ToolStrip();
            bar.GripStyle = ToolStripGripStyle.Hidden;
            bar.BackColor = Color.White;
            bar.Padding = new Padding(6, 3, 6, 3);
            bar.RenderMode = ToolStripRenderMode.System;
            bar.Font = Theme.Ui(9f);

            undoBtn = TButton("Undo", delegate { DoUndo(); });
            redoBtn = TButton("Redo", delegate { DoRedo(); });
            applyBtn = TButton("Apply", delegate { DoApply(); });
            discardBtn = TButton("Discard", delegate { DoDiscard(); });
            bar.Items.Add(undoBtn);
            bar.Items.Add(redoBtn);
            bar.Items.Add(new ToolStripSeparator());
            bar.Items.Add(applyBtn);
            bar.Items.Add(discardBtn);
            bar.Items.Add(TButton("Reload Disk", delegate { DoReload(); }));
            Controls.Add(bar);
        }

        ToolStripButton TButton(string text, EventHandler handler)
        {
            ToolStripButton b = new ToolStripButton(text);
            b.DisplayStyle = ToolStripItemDisplayStyle.Text;
            b.Padding = new Padding(6, 2, 6, 2);
            b.Click += handler;
            return b;
        }

        void BuildBody()
        {
            Panel right = new Panel();
            right.Dock = DockStyle.Right;
            right.Width = 286;
            right.BackColor = Color.White;
            right.Padding = new Padding(10, 8, 10, 8);

            Label title = Theme.Label("Partition Operations", 10, 8, 240, 22);
            title.Font = Theme.Ui(10f, FontStyle.Bold);
            title.Dock = DockStyle.Top;
            title.Height = 30;

            opsFlow = new FlowLayoutPanel();
            opsFlow.Dock = DockStyle.Fill;
            opsFlow.FlowDirection = FlowDirection.TopDown;
            opsFlow.WrapContents = false;
            opsFlow.AutoScroll = true;
            opsFlow.BackColor = Color.White;
            opsFlow.Padding = new Padding(0, 4, 0, 8);

            right.Controls.Add(opsFlow);
            right.Controls.Add(title);
            BuildOps(opsFlow);
            Controls.Add(right);

            Panel left = new Panel();
            left.Dock = DockStyle.Fill;
            left.BackColor = Theme.Surface;
            left.Padding = new Padding(10, 8, 10, 8);

            GroupBox pendingBox = new GroupBox();
            pendingBox.Text = "Pending Operations";
            pendingBox.Dock = DockStyle.Bottom;
            pendingBox.Height = 186;
            pendingBox.ForeColor = Theme.Text;
            pendingBox.BackColor = Color.White;

            pendingList = new ListView();
            pendingList.View = View.Details;
            pendingList.FullRowSelect = true;
            pendingList.GridLines = false;
            pendingList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            pendingList.BorderStyle = BorderStyle.FixedSingle;
            pendingList.Columns.Add("#", 34);
            pendingList.Columns.Add("Operation", 640);
            pendingList.Columns.Add("Reboot required", 110);
            pendingList.Location = new Point(10, 20);
            pendingList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pendingList.Height = 100;

            CheckBox check = new CheckBox();
            check.Text = "Check partitions before execution";
            check.Checked = Engine.S.CheckBeforeExecution;
            check.Location = new Point(12, 126);
            check.AutoSize = true;
            check.CheckedChanged += delegate { Engine.S.CheckBeforeExecution = check.Checked; };
            checkBefore = check;

            Button proceed = Theme.Primary("Proceed", 12, 150, 100, 26);
            proceed.Click += delegate { DoApply(); };
            Button undo = Theme.Button("Undo", 118, 150, 70, 26);
            undo.Click += delegate { DoUndo(); };
            Button redo = Theme.Button("Redo", 194, 150, 70, 26);
            redo.Click += delegate { DoRedo(); };
            Button discard = Theme.Button("Discard", 270, 150, 80, 26);
            discard.Click += delegate { DoDiscard(); };

            pendingBox.Controls.Add(pendingList);
            pendingBox.Controls.Add(check);
            pendingBox.Controls.Add(proceed);
            pendingBox.Controls.Add(undo);
            pendingBox.Controls.Add(redo);
            pendingBox.Controls.Add(discard);
            pendingList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.SplitterWidth = 8;
            split.BackColor = Theme.Surface;

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            top.BackColor = Color.White;
            diskHeader = Theme.Label("Disk and Drivers", 8, 4, 400, 22);
            diskHeader.Font = Theme.Ui(10f, FontStyle.Bold);
            diskHeader.Dock = DockStyle.Top;
            diskHeader.Height = 28;

            grid = new ListView();
            grid.View = View.Details;
            grid.FullRowSelect = true;
            grid.HideSelection = false;
            grid.GridLines = false;
            grid.MultiSelect = false;
            grid.BorderStyle = BorderStyle.None;
            grid.BackColor = Color.White;
            grid.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            grid.Dock = DockStyle.Fill;
            grid.Columns.Add("Disk", 70);
            grid.Columns.Add("Partition", 180);
            grid.Columns.Add("File System", 90);
            grid.Columns.Add("Capacity", 105);
            grid.Columns.Add("Used Space", 100);
            grid.Columns.Add("Free Space", 100);
            grid.Columns.Add("Status", 88);
            grid.Columns.Add("Flag", 130);
            grid.SelectedIndexChanged += delegate { GridSelectionChanged(); };
            grid.DoubleClick += delegate { DoPartitionProperties(); };
            grid.MouseUp += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Right) ShowGridContext(e.Location); };

            top.Controls.Add(grid);
            top.Controls.Add(diskHeader);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.BackColor = Color.White;
            map = new DiskMapPanel();
            map.Dock = DockStyle.Fill;
            map.BackColor = Color.White;
            map.SegmentClick += delegate(Partition p, Disk d) { SelectPartition(p, d); };
            bottom.Controls.Add(map);

            split.Panel1.Controls.Add(top);
            split.Panel2.Controls.Add(bottom);
            split.Panel1.BackColor = Color.White;
            split.Panel2.BackColor = Color.White;

            left.Controls.Add(split);
            left.Controls.Add(pendingBox);
            Controls.Add(left);
            left.BringToFront();

            this.Load += delegate { try { split.SplitterDistance = Math.Max(180, (split.Height * 55) / 100); } catch { } };
            split.Resize += delegate
            {
                try { if (split.Height > 300) split.SplitterDistance = Math.Max(180, (split.Height * 55) / 100); }
                catch { }
            };
        }

        void BuildStatus()
        {
            status = new StatusStrip();
            status.BackColor = Color.White;
            status.Font = Theme.Ui(9f);
            statusText = new ToolStripStatusLabel("Ready");
            statusText.Spring = true;
            statusText.TextAlign = ContentAlignment.MiddleLeft;
            statusSelection = new ToolStripStatusLabel("");
            status.Items.Add(statusText);
            status.Items.Add(statusSelection);
            Controls.Add(status);
        }

        void AddSection(FlowLayoutPanel flow, string text)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Theme.Ui(9f, FontStyle.Bold);
            l.ForeColor = Theme.AccentDark;
            l.Margin = new Padding(2, 10, 2, 3);
            l.AutoSize = true;
            flow.Controls.Add(l);
        }

        void AddOp(FlowLayoutPanel flow, string text, EventHandler handler)
        {
            Button b = new Button();
            b.Text = "\u25B8  " + text;
            b.Width = 240;
            Theme.StyleToolButton(b);
            b.Margin = new Padding(2, 1, 2, 1);
            b.Click += handler;
            flow.Controls.Add(b);
        }

        void BuildOps(FlowLayoutPanel flow)
        {
            AddSection(flow, "Partition Operations");
            AddOp(flow, "Resize/Move Partition", delegate { DoResize(); });
            AddOp(flow, "Allocate Free Space", delegate { DoAllocate(); });
            AddOp(flow, "Merge Partitions", delegate { DoMerge(); });
            AddOp(flow, "Split Partition", delegate { DoSplit(); });
            AddOp(flow, "Copy Partition", delegate { StartWizard("partclone"); });
            AddOp(flow, "Create Partition", delegate { DoCreate(); });
            AddOp(flow, "Delete Partition", delegate { DoDelete(); });
            AddOp(flow, "Format Partition", delegate { DoFormat(); });
            AddOp(flow, "Wipe Partition", delegate { DoWipePartition(); });
            AddOp(flow, "Check Partition", delegate { DoCheck(); });
            AddSection(flow, "Disk Operations");
            AddOp(flow, "Clone Disk", delegate { StartWizard("diskclone"); });
            AddOp(flow, "Quick Partition", delegate { DoQuickPartition(); });
            AddOp(flow, "Initialize Disk", delegate { DoInitialize(); });
            AddOp(flow, "Convert MBR/GPT", delegate { DoConvertDisk(); });
            AddOp(flow, "Rebuild MBR", delegate { DoRebuildMbr(); });
            AddOp(flow, "Delete All Partitions", delegate { DoDeleteAll(); });
            AddOp(flow, "Surface Test", delegate { DoSurfaceTest(); });
            AddOp(flow, "Wipe Hard Drive", delegate { DoWipeHardDrive(); });
            AddSection(flow, "Wizards");
            AddOp(flow, "Disk Copy Wizard", delegate { StartWizard("diskclone"); });
            AddOp(flow, "Partition Copy Wizard", delegate { StartWizard("partclone"); });
            AddOp(flow, "Extend Partition Wizard", delegate { StartWizard("extend"); });
            AddOp(flow, "Migrate OS to SSD", delegate { StartWizard("migrate"); });
            AddOp(flow, "Partition Recovery Wizard", delegate { StartWizard("recovery"); });
            AddSection(flow, "Tools");
            AddOp(flow, "Properties", delegate { DoProperties(); });
            AddOp(flow, "Command Line", delegate { ShowCommandLine(); });
            AddOp(flow, "Settings", delegate { DoSettings(); });
        }

        // ---------------- view ----------------
        public void RefreshView()
        {
            suppressSelection = true;
            grid.BeginUpdate();
            grid.Items.Clear();
            grid.Groups.Clear();
            foreach (Disk d in Engine.S.Disks)
            {
                ListViewGroup g = new ListViewGroup("Disk " + d.Number + (d.Style == DiskStyle.GPT ? " (GPT)" : "") + "  \u2014  " + d.Model + "  \u2014  " + Fmt.Size(d.SizeBytes));
                grid.Groups.Add(g);
                d.Sort();
                foreach (Partition p in d.Partitions)
                {
                    ListViewItem it = new ListViewItem("Disk " + d.Number);
                    it.SubItems.Add(PartitionName(p));
                    it.SubItems.Add(p.FileSystem);
                    it.SubItems.Add(Fmt.Size(p.SizeBytes));
                    it.SubItems.Add(Fmt.Size(p.UsedBytes));
                    it.SubItems.Add(Fmt.Size(p.FreeBytes));
                    it.SubItems.Add(p.Status);
                    it.SubItems.Add(Flags(p));
                    it.Tag = p;
                    it.Group = g;
                    grid.Items.Add(it);
                }
                foreach (Gap gap in d.Gaps())
                {
                    if (gap.Length < 16L * 1024 * 1024) continue;
                    ListViewItem it = new ListViewItem("Disk " + d.Number);
                    it.SubItems.Add("Unallocated");
                    it.SubItems.Add("-");
                    it.SubItems.Add(Fmt.Size(gap.Length));
                    it.SubItems.Add("-");
                    it.SubItems.Add(Fmt.Size(gap.Length));
                    it.SubItems.Add("-");
                    it.SubItems.Add(d.Style == DiskStyle.GPT ? "GPT" : "MBR");
                    it.Tag = new GapRef { Disk = d, Gap = gap };
                    it.Group = g;
                    it.ForeColor = Theme.Muted;
                    grid.Items.Add(it);
                }
            }
            grid.EndUpdate();
            map.Disks = Engine.S.Disks;
            map.Invalidate();
            pendingList.BeginUpdate();
            pendingList.Items.Clear();
            for (int i = 0; i < Engine.S.PendingIndex; i++)
            {
                PendingOperation op = Engine.S.Pending[i];
                ListViewItem it = new ListViewItem((i + 1).ToString());
                it.SubItems.Add(op.Description);
                it.SubItems.Add(op.RebootRequired ? "Yes" : "No");
                pendingList.Items.Add(it);
            }
            pendingList.EndUpdate();
            undoBtn.Enabled = Engine.S.PendingIndex > 0;
            redoBtn.Enabled = Engine.S.PendingIndex < Engine.S.Pending.Count;
            applyBtn.Enabled = Engine.S.PendingIndex > 0;
            discardBtn.Enabled = Engine.S.PendingIndex > 0;
            statusSelection.Text = Engine.S.Disks.Count + " disk(s)  \u00B7  " + CountPartitions() + " partition(s)";
            suppressSelection = false;
            if (CurrentPartition != null)
            {
                Partition live = Engine.S.FindPartition(CurrentPartition.Id);
                if (live != null) SelectPartition(live, Engine.S.FindDisk(live.DiskNumber));
            }
            else if (CurrentDisk == null && Engine.S.Disks.Count > 0)
            {
                CurrentDisk = Engine.S.Disks[0];
                if (CurrentDisk.Partitions.Count > 0) SelectPartition(CurrentDisk.Partitions[0], CurrentDisk);
                else statusText.Text = "Selected: Disk " + CurrentDisk.Number;
            }
        }

        string PartitionName(Partition p)
        {
            string s = "";
            if (p.Letter.Length > 0) s += "(" + p.Letter + ":) ";
            s += string.IsNullOrEmpty(p.Label) ? "Local Disk" : p.Label;
            return s;
        }

        string Flags(Partition p)
        {
            List<string> f = new List<string>();
            if (p.System) f.Add("System");
            if (p.Boot) f.Add("Boot");
            if (p.Active) f.Add("Active");
            if (p.Hidden) f.Add("Hidden");
            f.Add(p.Kind == PartKind.Primary ? "Primary" : "Logical");
            return string.Join(", ", f.ToArray());
        }

        int CountPartitions()
        {
            int n = 0; foreach (Disk d in Engine.S.Disks) n += d.Partitions.Count; return n;
        }

        class GapRef { public Disk Disk; public Gap Gap; }

        void GridSelectionChanged()
        {
            if (suppressSelection) return;
            if (grid.SelectedItems.Count == 0) return;
            object tag = grid.SelectedItems[0].Tag;
            if (tag is Partition) { Partition p = (Partition)tag; SelectPartition(p, Engine.S.FindDisk(p.DiskNumber)); }
            else if (tag is GapRef) { GapRef g = (GapRef)tag; CurrentPartition = null; CurrentDisk = g.Disk; statusText.Text = "Disk " + g.Disk.Number + " unallocated space " + Fmt.Size(g.Gap.Length); }
        }

        void SelectPartition(Partition p, Disk d)
        {
            CurrentPartition = p; CurrentDisk = d;
            if (d == null) return;
            bool old = suppressSelection;
            suppressSelection = true;
            try
            {
                statusText.Text = "Selected: " + (p != null ? PartitionName(p) + "  \u00B7  " + Fmt.Size(p.SizeBytes) : "Disk " + d.Number);
                foreach (ListViewItem it in grid.Items)
                {
                    object tag = it.Tag;
                    if (tag is Partition && ((Partition)tag).Id == (p != null ? p.Id : -1)) { it.Selected = true; it.Focused = true; break; }
                }
            }
            finally { suppressSelection = old; }
        }

        void ShowGridContext(Point pt)
        {
            ListViewItem hit = grid.GetItemAt(pt.X, pt.Y);
            if (hit != null) hit.Selected = true;
            ContextMenuStrip cm = new ContextMenuStrip();
            cm.Font = Theme.Ui(9f);
            if (CurrentPartition != null)
            {
                cm.Items.Add(MenuItem("&Resize Partition...", delegate { DoResize(); }));
                cm.Items.Add(MenuItem("&Extend Partition", delegate { StartWizard("extend"); }));
                cm.Items.Add(MenuItem("&Split Partition...", delegate { DoSplit(); }));
                cm.Items.Add(MenuItem("Clone Partition", delegate { StartWizard("partclone"); }));
                cm.Items.Add(MenuItem("&Create Partition...", delegate { DoCreate(); }));
                ToolStripMenuItem bit = new ToolStripMenuItem("Bitlocker");
                bit.DropDownItems.Add(MenuItem("OnBitlocker", delegate { Stub("BitLocker On", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle and the target's encryption provider."); }));
                bit.DropDownItems.Add(MenuItem("Unlock", delegate { Stub("BitLocker Unlock", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle."); }));
                bit.DropDownItems.Add(MenuItem("Lock", delegate { Stub("BitLocker Lock", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle."); }));
                bit.DropDownItems.Add(MenuItem("ChangePassword", delegate { Stub("BitLocker Change Password", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle."); }));
                bit.DropDownItems.Add(MenuItem("BackupRecoverKey", delegate { Stub("BitLocker Backup Recovery Key", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle."); }));
                bit.DropDownItems.Add(MenuItem("OffBitlocker", delegate { Stub("BitLocker Off", "JSB-PQM-G-004", "BitLocker control needs an elevated volume handle."); }));
                cm.Items.Add(bit);
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add(MenuItem("&Allocate Free Space...", delegate { DoAllocate(); }));
                cm.Items.Add(MenuItem("&Format Partition...", delegate { DoFormat(); }));
                cm.Items.Add(MenuItem("&Delete Partition...", delegate { DoDelete(); }));
                cm.Items.Add(MenuItem("Wipe Partition", delegate { DoWipePartition(); }));
                cm.Items.Add(MenuItem("AppMover", delegate { Stub("AppMover", "JSB-PQM-G-004", "Application migration needs the target's AppMover component."); }));
                cm.Items.Add(MenuItem("Changing the cluster size", delegate { Stub("Changing the cluster size", "JSB-PQM-G-004", "Cluster-size change needs physical file-system rewriting."); }));
                cm.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem adv = new ToolStripMenuItem("&Advanced");
                adv.DropDownItems.Add(MenuItem("M&erge Partition...", delegate { DoMerge(); }));
                adv.DropDownItems.Add(MenuItem("Change Drive Lette&r...", delegate { DoLetter(); }));
                adv.DropDownItems.Add(MenuItem("Change &Label...", delegate { DoLabel(); }));
                adv.DropDownItems.Add(MenuItem("Change Partition &Type ID...", delegate { DoTypeId(); }));
                adv.DropDownItems.Add(MenuItem("Change Serial Nu&mber...", delegate { DoSerial(); }));
                adv.DropDownItems.Add(MenuItem("&Set Active Partition...", delegate { DoSetActive(); }));
                adv.DropDownItems.Add(MenuItem("C&onvert to NTFS...", delegate { DoConvertNtfs(); }));
                adv.DropDownItems.Add(MenuItem("Co&nvert...", delegate { DoConvertKind(true); }));
                adv.DropDownItems.Add(MenuItem("&Hide Partition...", delegate { DoHide(true); }));
                adv.DropDownItems.Add(MenuItem("&Partition Alignment...", delegate { DoAlignment(); }));
                adv.DropDownItems.Add(MenuItem("Chec&k Partition...", delegate { DoCheck(); }));
                adv.DropDownItems.Add(MenuItem("Partition Defragmenter", delegate { Stub("Partition Defragmenter", "JSB-PQM-G-004", "Defragmentation needs the target's Defrager.exe component."); }));
                cm.Items.Add(adv);
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add(MenuItem("&Properties", delegate { DoPartitionProperties(); }));
            }
            else if (CurrentDisk != null)
            {
                cm.Items.Add(MenuItem("Clone Disk", delegate { StartWizard("diskclone"); }));
                cm.Items.Add(MenuItem("&Quick Partition...", delegate { DoQuickPartition(); }));
                cm.Items.Add(MenuItem("&Initialize Disk...", delegate { DoInitialize(); }));
                cm.Items.Add(MenuItem("C&onvert MBR/GPT...", delegate { DoConvertDisk(); }));
                cm.Items.Add(MenuItem("&Rebuild MBR...", delegate { DoRebuildMbr(); }));
                cm.Items.Add(MenuItem("&Delete all Partitions...", delegate { DoDeleteAll(); }));
                cm.Items.Add(MenuItem("Wipe Hard Drive", delegate { DoWipeHardDrive(); }));
                cm.Items.Add(MenuItem("Dynamic Disk Manager", delegate { Stub("Dynamic Disk Manager", "JSB-PQM-G-004", "Requires AOMEI Dynamic Disk Manager."); }));
                cm.Items.Add(MenuItem("Disk Defragmenter", delegate { Stub("Disk Defragmenter", "JSB-PQM-G-004", "Requires AOMEI Defrager.exe."); }));
                cm.Items.Add(MenuItem("DeTaching a VHD", delegate { Stub("DeTaching a VHD", "JSB-PQM-G-004", "VHD attach/detach needs a virtual disk service handle."); }));
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add(MenuItem("Properties", delegate { DoDiskProperties(); }));
            }
            if (cm.Items.Count > 0) cm.Show(grid, pt);
        }

        ToolStripMenuItem MenuItem(string text, EventHandler h) { return new ToolStripMenuItem(text, null, h); }

        // ---------------- operations ----------------
        bool RequirePartition()
        {
            if (CurrentPartition == null || Engine.S.FindPartition(CurrentPartition.Id) == null)
            {
                MessageBox.Show(this, "Please select a partition first.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            CurrentPartition = Engine.S.FindPartition(CurrentPartition.Id);
            CurrentDisk = Engine.S.FindDisk(CurrentPartition.DiskNumber);
            return true;
        }
        bool RequireDisk()
        {
            if (CurrentDisk == null && CurrentPartition != null) CurrentDisk = Engine.S.FindDisk(CurrentPartition.DiskNumber);
            if (CurrentDisk == null)
            {
                MessageBox.Show(this, "Please select a disk first.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            CurrentDisk = Engine.S.FindDisk(CurrentDisk.Number);
            return true;
        }

        public void Enqueue(PendingOperation op)
        {
            if (op == null) return;
            string err = Engine.Add(op);
            if (err != null) { MessageBox.Show(this, err, "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            statusText.Text = "Pending: " + op.Description;
            RefreshView();
        }

        void DoCreate()
        {
            if (!RequireDisk()) return;
            using (CreatePartitionDialog dlg = new CreatePartitionDialog(this, CurrentDisk))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoResize()
        {
            if (!RequirePartition()) return;
            using (ResizeMoveDialog dlg = new ResizeMoveDialog(this, CurrentPartition, false))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoMove()
        {
            if (!RequirePartition()) return;
            using (ResizeMoveDialog dlg = new ResizeMoveDialog(this, CurrentPartition, true))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoFormat()
        {
            if (!RequirePartition()) return;
            using (FormatDialog dlg = new FormatDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoDelete()
        {
            if (!RequirePartition()) return;
            using (DeleteDialog dlg = new DeleteDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoLabel()
        {
            if (!RequirePartition()) return;
            using (InputDialog dlg = new InputDialog("Change Label", "&Partition Label:", "Setting the label of the partition you selected.", CurrentPartition.Label, 32))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Label(Engine.S, CurrentPartition, dlg.Value));
        }
        void DoLetter()
        {
            if (!RequirePartition()) return;
            using (LetterDialog dlg = new LetterDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Letter(Engine.S, CurrentPartition, dlg.Value));
        }
        void DoTypeId()
        {
            if (!RequirePartition()) return;
            using (InputDialog dlg = new InputDialog("Change Partition Type ID", "&New Partition Type ID:", "Change type of the partition.", Fmt.Hex(CurrentPartition.TypeId), 8))
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        int v = Convert.ToInt32(dlg.Value.Replace("0x", ""), 16);
                        Enqueue(Ops.TypeId(Engine.S, CurrentPartition, v));
                    }
                    catch { MessageBox.Show(this, "The parameter you entered is incorrect.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
        }
        void DoSerial()
        {
            if (!RequirePartition()) return;
            using (InputDialog dlg = new InputDialog("Change Serial Number", "&New Serial Number (in hexadecimal digit):", "Change serial number of the partition.", CurrentPartition.Serial, 16))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Serial(Engine.S, CurrentPartition, dlg.Value));
        }
        void DoHide(bool hide)
        {
            if (!RequirePartition()) return;
            if (hide) Enqueue(Ops.Hide(Engine.S, CurrentPartition)); else Enqueue(Ops.Unhide(Engine.S, CurrentPartition));
        }
        void DoSetActive()
        {
            if (!RequirePartition()) return;
            Enqueue(Ops.Active(Engine.S, CurrentPartition));
        }
        void DoConvertNtfs()
        {
            if (!RequirePartition()) return;
            Enqueue(Ops.ToNtfs(Engine.S, CurrentPartition));
        }
        void DoConvertKind(bool primary)
        {
            if (!RequirePartition()) return;
            Enqueue(primary ? Ops.ToPrimary(Engine.S, CurrentPartition) : Ops.ToLogical(Engine.S, CurrentPartition));
        }
        void DoMerge()
        {
            if (!RequirePartition()) return;
            using (MergeDialog dlg = new MergeDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Merge(Engine.S, CurrentPartition, dlg.Source));
        }
        void DoSplit()
        {
            if (!RequirePartition()) return;
            using (SplitDialog dlg = new SplitDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Split(Engine.S, CurrentPartition, dlg.NewSize, dlg.Letter, dlg.Label, CurrentPartition.FileSystem));
        }
        void DoAllocate()
        {
            if (!RequirePartition()) return;
            using (AllocateDialog dlg = new AllocateDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Allocate(Engine.S, dlg.Source, CurrentPartition, dlg.Amount));
        }
        void DoWipePartition()
        {
            if (!RequirePartition()) return;
            using (WipeDialog dlg = new WipeDialog("Wipe Partition", "\u0026Specify the number of times to wipe the partition:", "Delete the partition and Erase all data on the partition."))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.WipePartition(Engine.S, CurrentPartition, dlg.Passes));
        }
        void DoWipeHardDrive()
        {
            if (!RequireDisk()) return;
            using (WipeDiskDialog dlg = new WipeDiskDialog(CurrentDisk))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.WipeDisk(Engine.S, CurrentDisk, dlg.Passes, dlg.DeleteAll));
        }
        void DoInitialize()
        {
            if (!RequireDisk()) return;
            using (StyleDialog dlg = new StyleDialog("Initialize Disk", "Initialize this disk to:", CurrentDisk.Style == DiskStyle.GPT ? "GPT" : "MBR", "Initialize disk to MBR or GPT style."))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Initialize(Engine.S, CurrentDisk, dlg.Style));
        }
        void DoConvertDisk()
        {
            if (!RequireDisk()) return;
            string target = CurrentDisk.Style == DiskStyle.GPT ? "MBR" : "GPT";
            string msg = "Are you sure to convert the selected disk from " + (CurrentDisk.Style == DiskStyle.GPT ? "GPT" : "MBR") + " to " + target + " disk?";
            if (MessageBox.Show(this, msg, "Convert MBR/GPT", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                Enqueue(Ops.ConvertDisk(Engine.S, CurrentDisk, target));
        }
        void DoRebuildMbr()
        {
            if (!RequireDisk()) return;
            using (StyleDialog dlg = new StyleDialog("Rebuild MBR", "Set the type of MBR for the current OS:", "Windows 7/8/10/11", "Rebuild MBR to repair or add boot code.", new string[] { "Windows 7/8/10/11", "Windows Vista", "Windows XP" }))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.RebuildMbr(Engine.S, CurrentDisk, dlg.Style));
        }
        void DoDeleteAll()
        {
            if (!RequireDisk()) return;
            using (DeleteAllDialog dlg = new DeleteAllDialog(CurrentDisk))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.DeleteAll(Engine.S, CurrentDisk, dlg.Wipe));
        }
        void DoCheck()
        {
            if (!RequirePartition()) return;
            using (CheckDialog dlg = new CheckDialog(this, CurrentPartition))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(dlg.Result);
        }
        void DoSurfaceTest()
        {
            if (!RequirePartition()) return;
            using (SurfaceTestDialog dlg = new SurfaceTestDialog(this, CurrentPartition))
                dlg.ShowDialog(this);
        }
        void DoQuickPartition()
        {
            if (!RequireDisk()) return;
            using (QuickPartitionDialog dlg = new QuickPartitionDialog(this, CurrentDisk))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.QuickPartition(Engine.S, CurrentDisk, dlg.Count, CurrentDisk.Style == DiskStyle.GPT ? "GPT" : "MBR", dlg.FileSystem));
        }
        void DoAlignment()
        {
            if (!RequirePartition()) return;
            using (StyleDialog dlg = new StyleDialog("Partition Alignment", "Set Partition Alignment to:", "4096", "Make partition alignment optimize SSD or HDD.", new string[] { "4096", "2048", "1024", "512" }))
                if (dlg.ShowDialog(this) == DialogResult.OK) Enqueue(Ops.Align(Engine.S, CurrentPartition, dlg.Style));
        }

        void DoProperties()
        {
            if (CurrentPartition != null) DoPartitionProperties(); else DoDiskProperties();
        }
        void DoPartitionProperties()
        {
            if (CurrentPartition == null && grid.SelectedItems.Count > 0 && grid.SelectedItems[0].Tag is Partition) SelectPartition((Partition)grid.SelectedItems[0].Tag, Engine.S.FindDisk(((Partition)grid.SelectedItems[0].Tag).DiskNumber));
            if (CurrentPartition == null) { DoDiskProperties(); return; }
            using (PropertiesDialog dlg = new PropertiesDialog(Engine.S, CurrentPartition)) dlg.ShowDialog(this);
        }
        void DoDiskProperties()
        {
            if (!RequireDisk()) return;
            using (DiskPropertiesDialog dlg = new DiskPropertiesDialog(CurrentDisk)) dlg.ShowDialog(this);
        }

        // ---------------- commands ----------------
        public void DoUndo()
        {
            if (Engine.S.PendingIndex == 0) return;
            Engine.Undo();
            RefreshView();
            statusText.Text = "Undo";
        }
        public void DoRedo()
        {
            if (Engine.S.PendingIndex >= Engine.S.Pending.Count) return;
            Engine.Redo();
            RefreshView();
            statusText.Text = "Redo";
        }
        public void DoDiscard()
        {
            if (Engine.S.PendingIndex == 0) return;
            if (MessageBox.Show(this, "Reloading will discard these pending operations!\nWould you like to do?", "JSB-PQM", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Engine.Discard();
            RefreshView();
            statusText.Text = "Pending operations discarded.";
        }
        public void DoApply()
        {
            if (Engine.S.PendingIndex == 0)
            {
                MessageBox.Show(this, "There are no pending operations.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (ApplyProgressDialog dlg = new ApplyProgressDialog(Engine))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshView();
                    statusText.Text = "All operations have been completed successfully.";
                    MessageBox.Show(this, "All operations have been completed successfully.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else statusText.Text = "Operation canceled.";
                RefreshView();
            }
        }
        public void DoReload()
        {
            if (Engine.S.PendingIndex > 0 && MessageBox.Show(this, "Reloading will discard these pending operations!\nWould you like to do?", "JSB-PQM", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            State fresh = Seeder.Host();
            fresh.CheckBeforeExecution = Engine.S.CheckBeforeExecution;
            fresh.AutoFixErrors = Engine.S.AutoFixErrors;
            fresh.UxImprovement = Engine.S.UxImprovement;
            fresh.Language = Engine.S.Language;
            Engine.Reset(fresh);
            Store.Save(Engine.S);
            CurrentPartition = null; CurrentDisk = null;
            RefreshView();
            statusText.Text = "Disk reloaded.";
        }
        void CloseWithPendingCheck()
        {
            if (Engine.S.PendingIndex > 0)
            {
                DialogResult r = MessageBox.Show(this, "You have pending operations! Do you want to commit all of them before exit?", "JSB-PQM", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.Yes) { DoApply(); if (Engine.S.PendingIndex > 0) return; }
                else Engine.Discard();
            }
            Store.Save(Engine.S);
            Close();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (Engine.S.PendingIndex > 0 && e.CloseReason == CloseReason.UserClosing && !applying)
            {
                DialogResult r = MessageBox.Show(this, "You have pending operations! Do you want to commit all of them before exit?", "JSB-PQM", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) { e.Cancel = true; return; }
                if (r == DialogResult.Yes) { DoApply(); if (Engine.S.PendingIndex > 0) { e.Cancel = true; return; } }
                else Engine.Discard();
            }
            Store.Save(Engine.S);
            base.OnFormClosing(e);
        }
        internal bool applying = false;

        // ---------------- wizards / dialogs ----------------
        void StartWizard(string kind)
        {
            if ((kind == "partclone" || kind == "extend") && !RequirePartition()) return;
            if (kind != "partclone" && kind != "extend" && !RequireDisk()) return;
            using (WizardForm dlg = new WizardForm(this, kind))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Result != null) Enqueue(dlg.Result);
            }
        }
        void DoLanguage()
        {
            using (SettingsDialog dlg = new SettingsDialog(Engine.S)) { if (dlg.ShowDialog(this) == DialogResult.OK) { Store.Save(Engine.S); MessageBox.Show(this, "The language setting will be applied to newly opened windows.", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Information); } }
        }
        void DoSettings()
        {
            using (SettingsDialog dlg = new SettingsDialog(Engine.S)) if (dlg.ShowDialog(this) == DialogResult.OK) Store.Save(Engine.S);
        }
        void DoRegister()
        {
            using (RegisterDialog dlg = new RegisterDialog()) dlg.ShowDialog(this);
        }
        void ShowAbout()
        {
            using (AboutDialog dlg = new AboutDialog()) dlg.ShowDialog(this);
        }
        void ShowHelp()
        {
            using (HelpDialog dlg = new HelpDialog()) dlg.ShowDialog(this);
        }
        void ShowCommandLine()
        {
            using (HelpDialog dlg = new HelpDialog(true)) dlg.ShowDialog(this);
        }
        void Stub(string feature, string evidence, string reason)
        {
            using (StubDialog dlg = new StubDialog(feature, evidence, reason)) dlg.ShowDialog(this);
        }
        void OpenUrl(string url)
        {
            try { Process.Start(url); } catch { MessageBox.Show(this, "Open help failed!", "JSB-PQM", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }

    public class GapRef { public Disk Disk; public Gap Gap; }
}





