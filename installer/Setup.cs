using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JsbPqmSetup
{
    static class Program
    {
        const string Product = "JSB-PQM";
        const string Version = "11.0.0.0";
        const string Publisher = "JSB";

        [STAThread]
        static int Main(string[] args)
        {
            bool silent = Has(args, "--silent") || Has(args, "/s");
            bool uninstall = Has(args, "--uninstall") || Has(args, "/uninstall");
            bool noRegistry = Has(args, "--no-registry");
            bool noShortcuts = Has(args, "--no-shortcuts");
            bool desktop = Has(args, "--desktop");
            bool launch = Has(args, "--launch");
            string dir = ArgValue(args, "--dir=");
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir();
            try
            {
                if (uninstall) return Uninstall(dir, silent, noRegistry, noShortcuts);
                if (silent) { InstallCore(dir, noRegistry, noShortcuts, desktop, launch, null); return 0; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new SetupForm(dir));
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show(ex.Message, Product + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        public static string DefaultDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\JSB-PQM");
        }

        static bool Has(string[] args, string v)
        {
            foreach (string a in args) if (string.Equals(a, v, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        static string ArgValue(string[] args, string prefix)
        {
            foreach (string a in args) if (a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return a.Substring(prefix.Length).Trim('"');
            return null;
        }

        public static void InstallCore(string dir, bool noRegistry, bool noShortcuts, bool desktop, bool launch, Action<int, string> progress)
        {
            Directory.CreateDirectory(dir);
            Step(progress, 8, "Extracting application...");
            Extract("app.exe", Path.Combine(dir, "jsb-pqm.exe"));
            Extract("cli.exe", Path.Combine(dir, "jsb-pqm-cli.exe"));
            Extract("readme.txt", Path.Combine(dir, "README.txt"));

            Step(progress, 38, "Installing uninstaller...");
            File.Copy(Application.ExecutablePath, Path.Combine(dir, "uninstall.exe"), true);

            if (!noShortcuts)
            {
                Step(progress, 55, "Creating shortcuts...");
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product + ".lnk"), Path.Combine(dir, "jsb-pqm.exe"), dir);
                if (desktop) CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Product + ".lnk"), Path.Combine(dir, "jsb-pqm.exe"), dir);
            }

            if (!noRegistry)
            {
                Step(progress, 75, "Registering application...");
                WriteUninstallKey(dir);
            }
            Step(progress, 100, "Installation complete.");
            if (launch) { try { Process.Start(Path.Combine(dir, "jsb-pqm.exe")); } catch { } }
        }

        static void Step(Action<int, string> p, int pct, string text)
        {
            if (p != null) p(pct, text);
        }

        static void Extract(string name, string target)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("Installer payload missing: " + name);
                using (FileStream f = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
                    s.CopyTo(f);
            }
        }

        static void CreateShortcut(string shortcutPath, string target, string workingDir)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { workingDir });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { Product });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch { /* shortcuts are optional; installation still succeeds */ }
        }

        static void WriteUninstallKey(string dir)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\JSB-PQM"))
            {
                k.SetValue("DisplayName", Product);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", Publisher);
                k.SetValue("InstallLocation", dir);
                k.SetValue("DisplayIcon", Path.Combine(dir, "jsb-pqm.exe") + ",0");
                k.SetValue("UninstallString", "\"" + Path.Combine(dir, "uninstall.exe") + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + Path.Combine(dir, "uninstall.exe") + "\" --uninstall --silent");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        static void RemoveUninstallKey()
        {
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\JSB-PQM", false); } catch { }
        }

        static int Uninstall(string dir, bool silent, bool noRegistry, bool noShortcuts)
        {
            if (!silent && MessageBox.Show("Remove " + Product + " from this computer?", Product + " Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
            if (!noShortcuts)
            {
                TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product + ".lnk"));
                TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Product + ".lnk"));
            }
            if (!noRegistry) RemoveUninstallKey();
            foreach (string f in new string[] { "jsb-pqm.exe", "jsb-pqm-cli.exe", "README.txt", "uninstall.exe" })
                TryDelete(Path.Combine(dir, f));
            try { Directory.Delete(dir, true); } catch { }
            if (Directory.Exists(dir)) ScheduleDelete(dir);
            if (!silent) MessageBox.Show(Product + " has been removed.", Product + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        static void ScheduleDelete(string dir)
        {
            try
            {
                string bat = Path.Combine(Path.GetTempPath(), "jsb-pqm-uninstall-" + Guid.NewGuid().ToString("N") + ".cmd");
                string body = "@echo off\r\ntimeout /t 2 /nobreak >nul\r\nrmdir /s /q \"" + dir + "\"\r\ndel \"%~f0\"\r\n";
                File.WriteAllText(bat, body, Encoding.Default);
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }

    public class SetupForm : Form
    {
        readonly TextBox path;
        readonly CheckBox desktop;
        readonly CheckBox startMenu;
        readonly CheckBox run;
        readonly Button install;
        readonly Button browse;
        readonly Button cancel;
        readonly ProgressBar progress;
        readonly Label status;
        bool done;

        public SetupForm(string defaultDir)
        {
            Text = "JSB-PQM Setup";
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 360);
            BackColor = Color.White;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label();
            title.Text = "JSB-PQM";
            title.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            title.Location = new Point(20, 18);
            title.Size = new Size(500, 36);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Partition Assistant \u2014 per-user installation";
            sub.ForeColor = Color.FromArgb(100, 108, 120);
            sub.Location = new Point(22, 54);
            sub.Size = new Size(500, 22);
            Controls.Add(sub);

            Label info = new Label();
            info.Text = "Setup installs the application for the current user. No administrator rights are required.";
            info.Location = new Point(22, 88);
            info.Size = new Size(500, 22);
            Controls.Add(info);

            Label where = new Label();
            where.Text = "Install folder:";
            where.Location = new Point(22, 124);
            where.Size = new Size(100, 20);
            Controls.Add(where);

            path = new TextBox();
            path.Text = defaultDir;
            path.Location = new Point(126, 122);
            path.Width = 320;
            path.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(path);

            browse = new Button();
            browse.Text = "Browse...";
            browse.Location = new Point(454, 120);
            browse.Size = new Size(84, 26);
            browse.Click += delegate
            {
                using (FolderBrowserDialog f = new FolderBrowserDialog())
                {
                    f.Description = "Select the install folder";
                    if (Directory.Exists(path.Text)) f.SelectedPath = path.Text;
                    if (f.ShowDialog(this) == DialogResult.OK) path.Text = f.SelectedPath;
                }
            };
            Controls.Add(browse);

            startMenu = new CheckBox();
            startMenu.Text = "Create a Start Menu shortcut";
            startMenu.Checked = true;
            startMenu.Location = new Point(22, 162);
            startMenu.AutoSize = true;
            Controls.Add(startMenu);

            desktop = new CheckBox();
            desktop.Text = "Create a Desktop shortcut";
            desktop.Location = new Point(22, 186);
            desktop.AutoSize = true;
            Controls.Add(desktop);

            run = new CheckBox();
            run.Text = "Launch JSB-PQM after installation";
            run.Checked = true;
            run.Location = new Point(22, 210);
            run.AutoSize = true;
            Controls.Add(run);

            progress = new ProgressBar();
            progress.Location = new Point(22, 250);
            progress.Size = new Size(516, 16);
            progress.Minimum = 0;
            progress.Maximum = 100;
            Controls.Add(progress);

            status = new Label();
            status.Text = "Ready to install.";
            status.ForeColor = Color.FromArgb(100, 108, 120);
            status.Location = new Point(22, 272);
            status.Size = new Size(500, 20);
            Controls.Add(status);

            install = new Button();
            install.Text = "Install";
            install.Location = new Point(346, 312);
            install.Size = new Size(92, 30);
            install.FlatStyle = FlatStyle.Flat;
            install.BackColor = Color.FromArgb(46, 141, 230);
            install.ForeColor = Color.White;
            install.FlatAppearance.BorderSize = 0;
            install.Click += delegate { if (done) { Close(); } else { DoInstall(); } };
            Controls.Add(install);

            cancel = new Button();
            cancel.Text = "Cancel";
            cancel.Location = new Point(446, 312);
            cancel.Size = new Size(92, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            AcceptButton = install;
            CancelButton = cancel;
        }

        void DoInstall()
        {
            install.Enabled = false;
            browse.Enabled = false;
            path.Enabled = false;
            desktop.Enabled = false;
            startMenu.Enabled = false;
            run.Enabled = false;
            try
            {
                Program.InstallCore(path.Text.Trim(), false, !startMenu.Checked, desktop.Checked, false,
                    delegate(int pct, string text) { progress.Value = pct; status.Text = text; Application.DoEvents(); });
                done = true;
                status.Text = "Installation complete.";
                install.Text = "Finish";
                install.Enabled = true;
                if (run.Checked) { try { Process.Start(Path.Combine(path.Text.Trim(), "jsb-pqm.exe")); } catch { } }
            }
            catch (Exception ex)
            {
                done = false;
                install.Enabled = true;
                browse.Enabled = true;
                path.Enabled = true;
                status.Text = "Installation failed.";
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
