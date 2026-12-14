using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JsbPqm
{
    public class DiskMapPanel : Panel
    {
        public List<Disk> Disks = new List<Disk>();
        public event Action<Partition, Disk> SegmentClick;
        readonly ToolTip tip = new ToolTip();
        const int RowHeight = 80;

        public DiskMapPanel()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = Color.White;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            if (Disks == null || Disks.Count == 0)
            {
                using (Font f = Theme.Ui(10f))
                using (SolidBrush b = new SolidBrush(Theme.Muted))
                    g.DrawString("Sorry, no disks found.", f, b, 20, 24);
                return;
            }
            int width = Math.Max(240, ClientSize.Width - 36);
            for (int i = 0; i < Disks.Count; i++)
            {
                Disk d = Disks[i];
                int top = 8 + i * RowHeight - AutoScrollPosition.Y;
                using (Font hf = Theme.Ui(9.5f, FontStyle.Bold))
                using (Font sf = Theme.Ui(8.5f))
                using (SolidBrush tb = new SolidBrush(Theme.Text))
                using (SolidBrush mb = new SolidBrush(Theme.Muted))
                {
                    g.DrawString("Disk " + d.Number + (d.Style == DiskStyle.GPT ? " (GPT)" : ""), hf, tb, 18, top);
                    string meta = d.Model + "   \u00B7   " + Fmt.Size(d.SizeBytes) + "   \u00B7   " + d.BusType + (d.Removable ? "   \u00B7   Removable" : "");
                    g.DrawString(meta, sf, mb, 18, top + 18);
                }
                Rectangle bar = new Rectangle(18, top + 36, width, 34);
                using (GraphicsPath rp = Round(bar, 4))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(240, 242, 245)))
                    g.FillPath(bg, rp);
                d.Sort();
                long total = d.SizeBytes <= 0 ? 1 : d.SizeBytes;
                foreach (Gap gap in d.Gaps())
                    DrawSeg(g, bar, gap.Start, gap.Length, total, null, d, true);
                foreach (Partition p in d.Partitions)
                    DrawSeg(g, bar, p.Offset, p.SizeBytes, total, p, d, false);
                using (Pen pen = new Pen(Theme.Border))
                using (GraphicsPath rp = Round(bar, 4))
                    g.DrawPath(pen, rp);
            }
            int height = 8 + Disks.Count * RowHeight + 10;
            if (AutoScrollMinSize.Height != height) AutoScrollMinSize = new Size(0, height);
        }

        void DrawSeg(Graphics g, Rectangle bar, long offset, long size, long total, Partition p, Disk d, bool gap)
        {
            int x = bar.X + (int)((offset / (double)total) * bar.Width);
            int w = (int)Math.Round((size / (double)total) * bar.Width);
            if (w < 3) w = 3;
            if (x + w > bar.Right) w = bar.Right - x;
            if (w <= 0) return;
            Rectangle r = new Rectangle(x, bar.Y + 2, Math.Max(1, w - 1), bar.Height - 4);
            Color fill = Theme.Unallocated;
            if (!gap && p != null)
            {
                if (p.Hidden) fill = Color.FromArgb(190, 195, 202);
                else if (p.System || p.Boot) fill = Theme.Accent;
                else if (p.Kind == PartKind.Logical) fill = Theme.Logical;
                else fill = Color.FromArgb(150, 196, 245);
            }
            using (SolidBrush b = new SolidBrush(fill)) g.FillRectangle(b, r);
            if (gap)
            {
                using (HatchBrush hb = new HatchBrush(HatchStyle.LightUpwardDiagonal, Color.FromArgb(215, 219, 225), Color.FromArgb(246, 247, 249)))
                    g.FillRectangle(hb, r);
            }
            using (Pen pen = new Pen(Color.White)) g.DrawRectangle(pen, r);
            if (w > 46)
            {
                string line1 = gap ? "Unallocated" : (p.Letter.Length > 0 ? "(" + p.Letter + ":)" : (string.IsNullOrEmpty(p.Label) ? "Partition" : p.Label));
                string line2 = Fmt.Size(size);
                using (Font f1 = Theme.Ui(7.8f, FontStyle.Bold))
                using (Font f2 = Theme.Ui(7.4f))
                using (SolidBrush tb = new SolidBrush(gap ? Theme.Muted : (p.System || p.Boot ? Color.White : Theme.Text)))
                using (SolidBrush tb2 = new SolidBrush(gap ? Theme.Muted : (p.System || p.Boot ? Color.FromArgb(225, 240, 255) : Theme.Muted)))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    g.DrawString(line1, f1, tb, new RectangleF(r.X + 5, r.Y + 3, r.Width - 8, 15), sf);
                    g.DrawString(line2, f2, tb2, new RectangleF(r.X + 5, r.Y + 18, r.Width - 8, 14), sf);
                }
            }
        }

        static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (Disks == null) return;
            int y = e.Y + AutoScrollPosition.Y;
            int idx = (y - 36) / RowHeight;
            if (idx < 0 || idx >= Disks.Count) return;
            Disk d = Disks[idx];
            int top = 8 + idx * RowHeight;
            Rectangle bar = new Rectangle(18, top + 36, Math.Max(240, ClientSize.Width - 36), 34);
            if (e.X < bar.X || e.X > bar.Right || e.Y + AutoScrollPosition.Y < bar.Y || e.Y + AutoScrollPosition.Y > bar.Bottom)
            {
                if (SegmentClick != null) SegmentClick(null, d);
                return;
            }
            long offset = (long)(((e.X - bar.X) / (double)bar.Width) * d.SizeBytes);
            foreach (Partition p in d.Partitions)
                if (offset >= p.Offset && offset < p.Offset + p.SizeBytes)
                {
                    if (SegmentClick != null) SegmentClick(p, d);
                    return;
                }
            if (SegmentClick != null) SegmentClick(null, d);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Disks == null) return;
            int y = e.Y + AutoScrollPosition.Y;
            int idx = (y - 36) / RowHeight;
            if (idx < 0 || idx >= Disks.Count) { tip.SetToolTip(this, ""); return; }
            Disk d = Disks[idx];
            int top = 8 + idx * RowHeight;
            Rectangle bar = new Rectangle(18, top + 36, Math.Max(240, ClientSize.Width - 36), 34);
            if (e.X < bar.X || e.X > bar.Right || y < bar.Y || y > bar.Bottom) { tip.SetToolTip(this, "Disk " + d.Number + " \u2014 " + Fmt.Size(d.SizeBytes)); return; }
            long offset = (long)(((e.X - bar.X) / (double)bar.Width) * d.SizeBytes);
            foreach (Partition p in d.Partitions)
                if (offset >= p.Offset && offset < p.Offset + p.SizeBytes)
                {
                    tip.SetToolTip(this, "Disk " + d.Number + " \u2014 " + (p.Letter.Length > 0 ? "(" + p.Letter + ":) " : "") + p.Label + "\r\n" + p.FileSystem + "  " + Fmt.Size(p.SizeBytes) + "  Used " + Fmt.Size(p.UsedBytes) + "  Free " + Fmt.Size(p.FreeBytes));
                    return;
                }
            tip.SetToolTip(this, "Unallocated space on disk " + d.Number);
        }
    }
}

