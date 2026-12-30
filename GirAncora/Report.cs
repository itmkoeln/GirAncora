using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Fehlerprotokoll auf diesem PC. Es wird nie von selbst irgendwohin geschickt.</summary>
    internal static class ErrorLog
    {
        private static string FilePath => Path.Combine(LocalState.Folder, "Fehler.log");

        public static void Write(Exception error)
        {
            try
            {
                Directory.CreateDirectory(LocalState.Folder);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 200000) File.Delete(FilePath);
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + error + Environment.NewLine + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        /// <summary>Die letzten Einträge ohne Benutzer- und PC-Namen.</summary>
        public static string Recent()
        {
            try
            {
                if (!File.Exists(FilePath)) return "";
                string text = File.ReadAllText(FilePath);
                if (text.Length > 6000) text = "…" + text.Substring(text.Length - 6000);
                return Anonymous(text).Trim();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ""; }
        }

        /// <summary>Wie viele Fehler in den letzten Tagen aufgeschrieben wurden.</summary>
        public static int Days(int days)
        {
            try
            {
                string from = DateTime.Now.AddDays(-days).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                return !File.Exists(FilePath) ? 0 : File.ReadLines(FilePath).Count(l => l.Length > 20 && l[4] == '-' && l[13] == ':' && l[16] == ':' && string.CompareOrdinal(l, 0, from, 0, 19) >= 0);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return 0; }
        }

        public static string Anonymous(string text)
        {
            text = text.Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
            if (Environment.UserName.Length > 2) text = text.Replace(Environment.UserName, "<user>", StringComparison.OrdinalIgnoreCase);
            if (Environment.MachineName.Length > 2) text = text.Replace(Environment.MachineName, "<PC>", StringComparison.OrdinalIgnoreCase);
            return text;
        }
    }

    /// <summary>"Fehler melden": zeigt, was im Bericht steht; der Benutzer kopiert und sendet selbst.</summary>
    internal sealed class ReportForm : Form
    {
        private const string NewIssue = "https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml";
        private readonly TextBox _text = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, WordWrap = true, Font = new Font(FontFamily.GenericMonospace, 8.5f) };

        public ReportForm(Settings s)
        {
            Dialogs.Setup(this, L.T("ReportTitle"));
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(480, 360);
            SuspendLayout();
            _text.Text = Describe(s).Replace("\n", Environment.NewLine);
            var hint = new Label { Text = L.T("ReportHint"), Dock = DockStyle.Top, AutoSize = true, MaximumSize = new Size(600, 0), Padding = new Padding(12, 12, 12, 8) };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
            body.Controls.Add(_text);
            FlowLayoutPanel buttons = Dialogs.OkCancel(this, L.T("ReportSend"));
            Controls.Add(body);
            Controls.Add(hint);
            Controls.Add(buttons);
            ClientSize = new Size(620, 460);
            _text.Select(0, 0);
            ActiveControl = AcceptButton as Control;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }

        private static string Describe(Settings s)
        {
            string version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            var t = new StringBuilder();
            t.Append("GirAncora ").Append(version).Append(LocalState.Portable ? " (portable)" : "").Append('\n');
            t.Append(RuntimeInformation.OSDescription).Append(", ").Append(RuntimeInformation.OSArchitecture).Append('\n');
            t.Append(RuntimeInformation.FrameworkDescription).Append(", ").Append(RuntimeInformation.ProcessArchitecture).Append('\n');
            t.Append("UI: ").Append(L.Culture.Name).Append(", ").Append(s.Theme).Append(", ").Append(s.Shape).Append(", ").Append(s.Design).Append(", ").Append(s.AlwaysOpen ? s.Layer.ToString() : "AutoHide").Append('\n');
            t.Append("Monitors: ").Append(string.Join("; ", Screen.AllScreens.Select(m => m.Bounds.Width + "x" + m.Bounds.Height + " @" + (int)Math.Round(Native.ScaleAt(new Point(m.Bounds.X + m.Bounds.Width / 2, m.Bounds.Y + m.Bounds.Height / 2)) * 100) + "%"))).Append('\n');
            if (Policy.Current.Active) t.Append("Policy: ").Append(string.Join("; ", Policy.Current.Sources)).Append('\n');
            t.Append("Frame: ").Append(DockForm.FrameTime.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms\n");
            t.Append("Start: ").Append(StartClock.Text).Append(" ms\n");
            if (SystemInformation.TerminalServerSession) t.Append("Remote Desktop\n");
            string log = ErrorLog.Recent();
            if (log.Length > 0) t.Append('\n').Append(log.Replace("\r\n", "\n")).Append('\n');
            string flow = Journal.Recent();
            if (flow.Length > 0) t.Append('\n').Append(flow.Replace("\r\n", "\n")).Append('\n');
            return t.ToString();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            try { if (_text.TextLength > 0) Clipboard.SetText(_text.Text); }
            catch (ExternalException) { }
            using (Process.Start(new ProcessStartInfo(NewIssue) { UseShellExecute = true })) { } // Inhalt nur über die Zwischenablage, nie in der Adresse
        }
    }

    /// <summary>Hält fest, wenn Windows das Dock auf der Desktop-Ebene ungefragt anhebt; höchstens 200 Zeilen je Start.</summary>
    internal static class LayerLog
    {
        private static int _lines;

        public static void Write(string line)
        {
            if (_lines++ >= 200) return;
            string path = Path.Combine(LocalState.Folder, "Ebene.log");
            try
            {
                if (_lines == 1 && File.Exists(path) && new FileInfo(path).Length > 200000) File.Delete(path);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {line}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }
    }
}
