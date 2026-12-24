using System;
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

        public static string ReadAll()
        {
            Assembly assembly = typeof(Licenses).Assembly;
            var text = new StringBuilder();
            foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
            {
                using (var reader = new StreamReader(assembly.GetManifestResourceStream(name)))
                {
                    string title = name.Substring(Prefix.Length + 2); // "1-" am Anfang dient nur der Reihenfolge
                    text.AppendLine(new string('=', 78)).AppendLine(title).AppendLine(new string('=', 78)).AppendLine();
                    text.AppendLine(reader.ReadToEnd().Replace("\r\n", "\n").Trim().Replace("\n", Environment.NewLine)).AppendLine();
                }
            }
            return text.ToString();
        }
    }

    internal sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Dialogs.Setup(this, L.T("AboutTitle"));
            FormBorderStyle = FormBorderStyle.Sizable;
            SuspendLayout();
            string version = typeof(AboutForm).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            var head = new Label
            {
                Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 10, 10, 8),
                Text = "GirAncora\n" + L.T("AboutVersion", version.Split('+')[0], RuntimeInformation.FrameworkDescription)
                    + "\n© 2026 itm, https://github.com/itmkoeln/GirAncora\n\n" + L.T("AboutLicense")
            };
            var box = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical,
                MaxLength = 0, Font = new Font(FontFamily.GenericMonospace, 8.5f), Text = Licenses.ReadAll()
            };
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 0) };
            body.Controls.Add(box);
            var close = new Button { Text = L.T("Close"), DialogResult = DialogResult.OK, AutoSize = true, MinimumSize = new Size(90, 28) };
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
            buttons.Controls.Add(close);
            Controls.Add(body);
            Controls.Add(head);
            Controls.Add(buttons);
            AcceptButton = CancelButton = close;
            ActiveControl = close;
            ClientSize = new Size(680, 520);
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }
    }
}
