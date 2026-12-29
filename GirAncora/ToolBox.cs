using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Kleiner Merkzettel eines Helfers in Local.xml.</summary>
    public class GadgetNote { [XmlAttribute] public string Key { get; set; } = ""; [XmlText] public string Text { get; set; } = ""; }

    /// <summary>Gemeinsames Werkzeug der Mini-Helfer: Angaben merken, Programme befragen, einfache Dialoge.</summary>
    internal static class ToolBox
    {
        public static string Read(string key) { return LocalState.Current.GadgetNotes.Find(n => n.Key == key)?.Text; }
        public static void Write(string key, string text)
        {
            // neue Liste statt Ändern: Ringe lesen im Hintergrund mit
            List<GadgetNote> all = LocalState.Current.GadgetNotes.Where(n => n.Key != key).ToList();
            if (!string.IsNullOrEmpty(text)) all.Add(new GadgetNote { Key = key, Text = text });
            LocalState.Current.GadgetNotes = all;
            LocalState.Current.Save();
        }
        public static List<string> Lines(string key) { return (Read(key) ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList(); }
        public static bool Flag(string key) { return Read(key) == "1"; }

        public static string Copy(string text)
        {
            try { Clipboard.SetText(text); return L.T("Copied"); }
            catch (System.Runtime.InteropServices.ExternalException) { return null; } // gerade von einem anderen Programm belegt
        }

        /// <summary>Voller Pfad aus PATH. Der aktuelle Ordner zählt nicht: Dort könnte jemand ein falsches Programm ablegen.</summary>
        public static string Find(string file)
        {
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(d => d.Trim().Trim('"')).Where(d => d.Length > 2 && Path.IsPathFullyQualified(d)).Prepend(Environment.SystemDirectory))
                try { string path = Path.Combine(dir, file); if (File.Exists(path)) return path; }
                catch (ArgumentException) { }
            return null;
        }

        /// <summary>Ausgabe eines Programms ohne Fenster; null = nicht da, Fehler oder zu langsam. Nicht im UI-Thread benutzen.</summary>
        public static string Ask(string path, int seconds, Encoding encoding, params string[] args)
        {
            if (path == null) return null;
            try
            {
                var start = new ProcessStartInfo(path) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = encoding ?? Encoding.UTF8, WorkingDirectory = Environment.SystemDirectory };
                foreach (string a in args) start.ArgumentList.Add(a);
                using (Process p = Process.Start(start))
                {
                    p.ErrorDataReceived += (s, e) => { };
                    p.BeginErrorReadLine();
                    System.Threading.Tasks.Task<string> output = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(seconds * 1000)) { try { p.Kill(true); } catch (InvalidOperationException) { } return null; }
                    return p.ExitCode == 0 && output.Wait(2000) ? output.Result : null;
                }
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is IOException || ex is InvalidOperationException || ex is AggregateException) { Debug.WriteLine(ex.Message); return null; }
        }

        /// <summary>Startet ein Programm sichtbar; Fehlertext oder null.</summary>
        public static string Start(string path, string arguments = null, bool admin = false, string folder = null, bool hidden = false)
        {
            try
            {
                var start = new ProcessStartInfo(path) { UseShellExecute = true, Arguments = arguments ?? "", WorkingDirectory = folder ?? "" };
                if (admin) start.Verb = "runas";
                if (hidden) start.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process.Start(start)) { }
                return null;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException || ex is FileNotFoundException)
            {
                return ex is System.ComponentModel.Win32Exception w && w.NativeErrorCode == 1223 ? L.T("ToolCancelled") : ex.Message;
            }
        }

        public static void Show(Form form) { Helpers.Place(form); form.Show(); form.Activate(); }
    }

    /// <summary>Grundlage kleiner Werkzeugfenster: höchstens eines je Art, Esc schließt, Platz neben dem Dock.</summary>
    internal abstract class MiniForm : Form
    {
        private static readonly Dictionary<Type, MiniForm> Opened = new Dictionary<Type, MiniForm>();
        protected readonly TableLayoutPanel T;

        /// <summary>Öffnen oder nach vorn holen.</summary>
        public static F Open<F>() where F : MiniForm, new()
        {
            if (!Opened.TryGetValue(typeof(F), out MiniForm form))
            {
                Opened[typeof(F)] = form = new F();
                form.FormClosed += (s, e) => Opened.Remove(typeof(F));
                Helpers.Place(form);
                form.Show();
            }
            form.Activate();
            return (F)form;
        }

        protected MiniForm(string title, int columns = 1) { Dialogs.Setup(this, title); SuspendLayout(); T = Dialogs.Table(columns); }

        /// <summary>Zuletzt im Konstruktor aufrufen.</summary>
        protected void Finish()
        {
            // schmale Inhalte: Die Titelzeile braucht Platz für Symbol, Namen und Kreuz
            using (var bold = new Font(Font, FontStyle.Bold)) T.MinimumSize = new Size(TextRenderer.MeasureText(Text, bold).Width * 5 / 4 + 130, 0);
            Controls.Add(T);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        }

        protected static FlowLayoutPanel Row(params Control[] all)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.AddRange(all);
            return row;
        }
        protected static Button Btn(string text, Action click)
        {
            var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 30), Margin = new Padding(3, 6, 3, 3) };
            b.Click += (s, e) => click();
            return b;
        }
        protected static Label Hint(string text, int width = 380) { return new Label { Text = text, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(width, 0), Margin = new Padding(3, 2, 3, 6) }; }
        protected static Toggle Check(string text, bool on, Action changed) { var t = new Toggle { Text = text, AutoSize = true, Checked = on }; t.CheckedChanged += (s, e) => changed(); return t; }
        protected static ComboBox Combo(int width, int index, params string[] items)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
            c.Items.AddRange(items);
            if (index >= 0 && index < items.Length) c.SelectedIndex = index;
            return c;
        }
        protected static void Copy(string text) { if (!string.IsNullOrEmpty(text) && ToolBox.Copy(text) is string done) Helpers.Say(done, 1.5); }
    }

    /// <summary>Fläche zum Zeichnen in einem Werkzeugfenster.</summary>
    internal sealed class Canvas : Control
    {
        private readonly Action<Graphics, Size> _draw;
        public Canvas(int width, int height, string name, Action<Graphics, Size> draw)
        {
            _draw = draw; Size = new Size(width, height); AccessibleName = name; TabStop = false; Margin = new Padding(3);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            _draw(e.Graphics, ClientSize);
        }
    }

    /// <summary>Mehrzeilige Angaben, eine je Zeile. secret: zusätzliches verdecktes Feld.</summary>
    internal sealed class LinesForm : Form
    {
        private readonly TextBox _text, _secret;
        public string Value => _text.Text;
        public string Secret => _secret?.Text;

        public LinesForm(string title, string hint, string value, string secretTitle = null, string secretHint = null, bool secretSet = false)
        {
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = hint, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 2, 3, 8) });
            t.Controls.Add(_text = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Width = 420, Height = 150, Text = (value ?? "").Replace("\r", "").Replace("\n", "\r\n"), AccessibleName = title });
            if (secretTitle != null)
            {
                t.Controls.Add(Dialogs.Heading(secretTitle));
                t.Controls.Add(new Label { Text = secretHint, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 0, 3, 4) });
                t.Controls.Add(_secret = new TextBox { Width = 420, UseSystemPasswordChar = true, AccessibleName = secretTitle, PlaceholderText = secretSet ? "••••••••" : "" });
            }
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            AcceptButton = null; // die Eingabetaste beginnt eine neue Zeile
        }

        /// <summary>Bearbeitet eine Liste; true, wenn übernommen.</summary>
        public static bool Edit(string key, string title, string hint, string standard = null)
        {
            using (var form = new LinesForm(title, hint, ToolBox.Read(key) ?? standard))
            {
                if (form.ShowDialog() != DialogResult.OK) return false;
                ToolBox.Write(key, form.Value.Replace("\r", "").Trim());
                return true;
            }
        }
    }

    /// <summary>Auswahl aus einer langen Liste mit Filter.</summary>
    internal sealed class ChecksForm : Form
    {
        private readonly List<(string Key, string Name)> _all;
        private readonly HashSet<string> _on;
        private readonly CheckedListBox _list = new CheckedListBox { Width = 420, Height = 300, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly TextBox _filter = new TextBox { Width = 420, PlaceholderText = L.T("SettingsFind") };
        private List<string> _shown = new List<string>();
        private bool _filling;

        private ChecksForm(string title, string hint, IEnumerable<(string, string)> all, IEnumerable<string> on)
        {
            _all = all.OrderBy(a => a.Item2, StringComparer.CurrentCultureIgnoreCase).ToList(); _on = new HashSet<string>(on, StringComparer.OrdinalIgnoreCase);
            Dialogs.Setup(this, title);
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = hint, AutoSize = true, Tag = "hinweis", MaximumSize = new Size(420, 0), Margin = new Padding(3, 2, 3, 8) });
            t.Controls.Add(_filter); t.Controls.Add(_list);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _filter.TextChanged += (s, e) => Fill();
            _list.ItemCheck += (s, e) => { if (_filling) return; if (e.NewValue == CheckState.Checked) _on.Add(_shown[e.Index]); else _on.Remove(_shown[e.Index]); };
            Fill();
        }

        private void Fill()
        {
            _filling = true;
            _list.BeginUpdate(); _list.Items.Clear();
            string f = _filter.Text.Trim();
            _shown = _all.Where(a => f.Length == 0 || a.Name.Contains(f, StringComparison.CurrentCultureIgnoreCase) || a.Key.Contains(f, StringComparison.OrdinalIgnoreCase)).OrderByDescending(a => _on.Contains(a.Key)).Select(a => a.Key).ToList();
            foreach (string key in _shown) _list.Items.Add(_all.Find(a => a.Key == key).Name, _on.Contains(key));
            _list.EndUpdate();
            _filling = false;
        }

        public static bool Edit(string key, string title, string hint, IEnumerable<(string, string)> all)
        {
            using (var form = new ChecksForm(title, hint, all, ToolBox.Lines(key)))
            {
                if (form.ShowDialog() != DialogResult.OK) return false;
                ToolBox.Write(key, string.Join("\n", form._on));
                return true;
            }
        }
    }
}
