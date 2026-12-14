using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JsbPqm
{
    public static class Theme
    {
        public static readonly Color Accent = Color.FromArgb(46, 141, 230);
        public static readonly Color AccentDark = Color.FromArgb(28, 110, 190);
        public static readonly Color AccentSoft = Color.FromArgb(232, 242, 253);
        public static readonly Color Surface = Color.FromArgb(246, 247, 249);
        public static readonly Color Panel = Color.White;
        public static readonly Color Border = Color.FromArgb(214, 219, 226);
        public static readonly Color Text = Color.FromArgb(45, 50, 58);
        public static readonly Color Muted = Color.FromArgb(112, 120, 132);
        public static readonly Color Green = Color.FromArgb(40, 160, 100);
        public static readonly Color Amber = Color.FromArgb(214, 150, 40);
        public static readonly Color Danger = Color.FromArgb(200, 60, 60);
        public static readonly Color Unallocated = Color.FromArgb(229, 232, 236);
        public static readonly Color Logical = Color.FromArgb(168, 200, 240);

        public static Font Ui(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }
        public static Font Ui(float size) { return Ui(size, FontStyle.Regular); }

        public static Label Label(string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.ForeColor = Text;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }
        public static Label Hint(string text, int x, int y, int w, int h)
        {
            Label l = Label(text, x, y, w, h);
            l.ForeColor = Muted;
            return l;
        }
        public static TextBox TextBox(string text, int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.Text = text;
            t.Location = new Point(x, y);
            t.Width = w;
            t.BorderStyle = BorderStyle.FixedSingle;
            return t;
        }
        public static ComboBox Combo(int x, int y, int w, string[] items, int selected)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Location = new Point(x, y);
            c.Width = w;
            c.Items.AddRange(items);
            if (items.Length > 0) c.SelectedIndex = Math.Max(0, Math.Min(selected, items.Length - 1));
            return c;
        }
        public static Button Button(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.System;
            b.UseVisualStyleBackColor = true;
            return b;
        }
        public static Button Primary(string text, int x, int y, int w, int h)
        {
            Button b = Button(text, x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Accent;
            b.ForeColor = Color.White;
            b.Font = Ui(9f, FontStyle.Bold);
            return b;
        }
        public static GroupBox Group(string text, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = text;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            g.ForeColor = Text;
            return g;
        }
        public static void StyleToolButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = AccentSoft;
            b.BackColor = Color.White;
            b.ForeColor = Text;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Padding = new Padding(10, 0, 0, 0);
            b.Height = 32;
        }
    }

    public static class Brand
    {
        public static Bitmap Bitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Rectangle r = new Rectangle(1, 1, size - 2, size - 2);
                using (GraphicsPath path = Round(r, Math.Max(4, size / 6)))
                using (LinearGradientBrush b = new LinearGradientBrush(r, Theme.Accent, Theme.AccentDark, 45f))
                {
                    g.FillPath(b, path);
                }
                int pad = Math.Max(3, size / 7);
                int barH = Math.Max(2, size / 6);
                int y = pad;
                int[] widths = new int[] { 60, 38, 72, 50 };
                for (int i = 0; i < widths.Length && y + barH < size - pad; i++)
                {
                    int w = (size - pad * 2) * widths[i] / 100;
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                        g.FillRectangle(sb, pad, y, w, barH);
                    y += barH + Math.Max(2, size / 14);
                }
            }
            return bmp;
        }

        public static Icon AppIcon(int size)
        {
            using (Bitmap bmp = Bitmap(size))
            {
                IntPtr h = bmp.GetHicon();
                try { return Icon.FromHandle(h); }
                finally { }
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
    }
}
