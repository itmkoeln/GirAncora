using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>
    /// Lizenztexte, die der Bau einbettet (siehe Ziel "LizenzhinweiseEinbetten" in der Projektdatei).
    /// Sie stammen aus genau den Paketen, die in dieser EXE stecken, und sind dadurch immer aktuell.
    /// </summary>
    internal static class Licenses
    {
        private const string Prefix = "Lizenzen/";

        /// <summary>Titel und Text je Komponente.</summary>
        public static List<KeyValuePair<string, string>> All()
        {
            Assembly assembly = typeof(Licenses).Assembly;
            var result = new List<KeyValuePair<string, string>>();
            foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
                using (Stream stream = assembly.GetManifestResourceStream(name))
                    result.Add(KeyValuePair.Create(name.Substring(Prefix.Length + 2), Read(stream))); // "1-" am Anfang dient nur der Reihenfolge

            // Der Installer legt hier die Lizenz von Inno Setup ab.
            string folder = Path.Combine(AppContext.BaseDirectory, "Licenses");
            if (Directory.Exists(folder))
                foreach (string file in Directory.GetFiles(folder, "*.txt").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    using (Stream stream = File.OpenRead(file))
                        result.Add(KeyValuePair.Create(Path.GetFileNameWithoutExtension(file), Read(stream)));
            return result;
        }

        private static string Read(Stream stream)
        {
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd().Replace("\r\n", "\n").Trim().Replace("\n", Environment.NewLine);
        }

        public static string ReadAll()
        {
            var text = new StringBuilder();
            string line = new string('=', 78);
            foreach (KeyValuePair<string, string> part in All())
                text.AppendLine(line).AppendLine(part.Key).AppendLine(line).AppendLine().AppendLine(part.Value).AppendLine();
            return text.ToString();
        }
    }

    internal sealed class AboutForm : Form
    {
        private const string Website = "https://github.com/itmkoeln/GirAncora";
        private readonly List<KeyValuePair<string, string>> _licenses = Licenses.All();
        private readonly TextBox _text = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical,
            MaxLength = 0, Font = new Font(FontFamily.GenericMonospace, 8.5f)
        };
        private readonly ListBox _list = new ListBox { Dock = DockStyle.Left, Width = 250, IntegralHeight = false, HorizontalScrollbar = true };

        public AboutForm()
        {
            Dialogs.Setup(this, L.T("AboutTitle"));
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(560, 420);
            SuspendLayout();
            Assembly assembly = typeof(AboutForm).Assembly;
            string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            string copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "";

            var picture = new PictureBox { Size = new Size(88, 88), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 14, 0) };
            using (Stream stream = assembly.GetManifestResourceStream("GirAncora.png")) picture.Image = new Bitmap(stream);
            var name = new Label { Text = "GirAncora", AutoSize = true, Font = new Font(Font.FontFamily, 18f, FontStyle.Bold), Margin = new Padding(0) };
            var details = new Label { AutoSize = true, Margin = new Padding(3, 0, 0, 0), Text = L.T("AboutVersion", version.Split('+')[0], RuntimeInformation.FrameworkDescription) + "\n" + copyright };
            var link = new LinkLabel { Text = Website, AutoSize = true, Margin = new Padding(3, 2, 0, 0), LinkColor = ThemedControls.Current.Accent, ActiveLinkColor = ThemedControls.Current.Text };
            link.LinkClicked += (s, e) => { using (Process.Start(new ProcessStartInfo(Website) { UseShellExecute = true })) { } };
            var lines = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            lines.Controls.AddRange(new Control[] { name, details, link });
            var head = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false, Padding = new Padding(12, 12, 12, 4) };
            head.Controls.Add(picture);
            head.Controls.Add(lines);
            var hint = new Label { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 6, 12, 8), Text = L.T("AboutLicense") };

            _list.Items.AddRange(_licenses.Select(l => (object)l.Key).ToArray());
            _list.SelectedIndexChanged += (s, e) => _text.Text = _list.SelectedIndex < 0 ? "" : _licenses[_list.SelectedIndex].Value;
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
            body.Controls.Add(_text);
            body.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 8 });
            body.Controls.Add(_list);

            var close = new Button { Text = L.T("Close"), DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(90, 28) };
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
            buttons.Controls.Add(close);
            Controls.Add(body);
            Controls.Add(hint);
            Controls.Add(head);
            Controls.Add(buttons);
            AcceptButton = CancelButton = close;
            ActiveControl = close;
            ClientSize = new Size(880, 580);
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _list.SelectedIndex = 0;
        }
    }
}
