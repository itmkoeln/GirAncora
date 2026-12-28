using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    public class ClockPlace
    {
        [XmlAttribute] public string Name { get; set; } = "";
        /// <summary>Kennung der Zeitzone von Windows, etwa "Tokyo Standard Time".</summary>
        [XmlAttribute] public string Zone { get; set; } = "";
    }

    internal static class WorldClock
    {
        public const string Action = "WorldClock";
        public static List<ClockPlace> Places => Features.Settings().Clocks;

        public static DateTime? At(ClockPlace p) { return At(p, DateTime.UtcNow); }
        internal static DateTime? At(ClockPlace p, DateTime utc)
        {
            try { return TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById(p.Zone)); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException || ex is ArgumentException || ex is System.Security.SecurityException) { return null; }
        }

        public static bool IsDay(DateTime t) { return t.Hour >= 6 && t.Hour < 18; }

        /// <summary>"Tokio  09:15  morgen"</summary>
        public static string Line(ClockPlace p)
        {
            if (!(At(p) is DateTime t)) return p.Name + "  –";
            int days = (t.Date - DateTime.Today).Days;
            return (IsDay(t) ? "☀ " : "☾ ") + p.Name + "  " + t.ToString("t", L.Culture) + (days == 0 ? "" : days > 0 ? "  " + L.T("ClockTomorrow") : "  " + L.T("ClockYesterday"));
        }
        public static string Text() { return Places.Count == 0 ? L.T("ClockNone") : string.Join("\n", Places.Select(Line)); }

        /// <summary>Zifferblatt des ersten Ortes, tags hell und nachts dunkel; außen ein 24-Stunden-Ring mit einem Punkt je Ort, Mitternacht unten.</summary>
        public static void Draw(Graphics g, RectangleF box, float opacity, Color accent)
        {
            int a = (int)(255 * opacity);
            float s = box.Width, cx = box.X + s / 2, cy = box.Y + s / 2, ring = s * 0.46f;
            Color A(int rgb) => Color.FromArgb(a, Palette.Rgb(rgb));
            using (var night = new Pen(A(0x2B3A66), s * 0.075f)) g.DrawEllipse(night, cx - ring, cy - ring, ring * 2, ring * 2);
            using (var day = new Pen(A(0xF2C14A), s * 0.075f)) g.DrawArc(day, cx - ring, cy - ring, ring * 2, ring * 2, 180, 180);
            DateTime first = (Places.Count > 0 ? At(Places[0]) : null) ?? DateTime.Now;
            bool light = IsDay(first);
            float r = s * 0.36f;
            using (var face = new SolidBrush(A(light ? 0xF7F7F4 : 0x1B2238))) g.FillEllipse(face, cx - r, cy - r, r * 2, r * 2);
            Color ink = A(light ? 0x20242C : 0xEDEFF5);
            using (var tick = new Pen(Color.FromArgb(a * 6 / 10, ink), s * 0.018f))
                for (int i = 0; i < 12; i++) { double w = i * Math.PI / 6; float x = (float)Math.Sin(w), y = -(float)Math.Cos(w); g.DrawLine(tick, cx + x * r * 0.82f, cy + y * r * 0.82f, cx + x * r * 0.93f, cy + y * r * 0.93f); }
            void Hand(double turn, float length, float width) { using (var pen = new Pen(ink, s * width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, cx, cy, cx + (float)Math.Sin(turn * 2 * Math.PI) * r * length, cy - (float)Math.Cos(turn * 2 * Math.PI) * r * length); }
            Hand((first.Hour % 12 + first.Minute / 60.0) / 12, 0.52f, 0.045f); Hand(first.Minute / 60.0, 0.78f, 0.032f);
            foreach (ClockPlace p in Places.Take(8))
                if (At(p) is DateTime t)
                {
                    double w = (t.TimeOfDay.TotalHours / 24 + 0.5) * 2 * Math.PI; // 12 Uhr oben
                    float x = cx + (float)Math.Sin(w) * ring, y = cy - (float)Math.Cos(w) * ring, d = s * (p == Places[0] ? 0.12f : 0.09f);
                    using (var edge = new SolidBrush(Color.FromArgb(a, Color.White))) g.FillEllipse(edge, x - d * 0.68f, y - d * 0.68f, d * 1.36f, d * 1.36f);
                    using (var dot = new SolidBrush(Color.FromArgb(a, accent))) g.FillEllipse(dot, x - d / 2, y - d / 2, d, d);
                }
        }

        /// <summary>Vorschläge zum Eintippen; jede andere Zeitzone lässt sich aus der Liste von Windows wählen.</summary>
        public static readonly string[] Cities =
        {
            "Amsterdam|W. Europe Standard Time", "Athen|GTB Standard Time", "Auckland|New Zealand Standard Time", "Bangkok|SE Asia Standard Time", "Berlin|W. Europe Standard Time", "Bogotá|SA Pacific Standard Time",
            "Brüssel|Romance Standard Time", "Buenos Aires|Argentina Standard Time", "Chicago|Central Standard Time", "Delhi|India Standard Time", "Denver|Mountain Standard Time", "Dubai|Arabian Standard Time",
            "Dublin|GMT Standard Time", "Helsinki|FLE Standard Time", "Hongkong|China Standard Time", "Honolulu|Hawaiian Standard Time", "Istanbul|Turkey Standard Time", "Jakarta|SE Asia Standard Time",
            "Johannesburg|South Africa Standard Time", "Kairo|Egypt Standard Time", "Karatschi|Pakistan Standard Time", "Kiew|FLE Standard Time", "Lagos|W. Central Africa Standard Time", "Lima|SA Pacific Standard Time",
            "Lissabon|GMT Standard Time", "London|GMT Standard Time", "Los Angeles|Pacific Standard Time", "Madrid|Romance Standard Time", "Melbourne|AUS Eastern Standard Time", "Mexiko-Stadt|Central Standard Time (Mexico)",
            "Moskau|Russian Standard Time", "Mumbai|India Standard Time", "Nairobi|E. Africa Standard Time", "New York|Eastern Standard Time", "Paris|Romance Standard Time", "Perth|W. Australia Standard Time",
            "Prag|Central Europe Standard Time", "Riad|Arab Standard Time", "Rio de Janeiro|E. South America Standard Time", "Rom|W. Europe Standard Time", "San Francisco|Pacific Standard Time", "Santiago|Pacific SA Standard Time",
            "São Paulo|E. South America Standard Time", "Seoul|Korea Standard Time", "Shanghai|China Standard Time", "Singapur|Singapore Standard Time", "Stockholm|W. Europe Standard Time", "Sydney|AUS Eastern Standard Time",
            "Taipeh|Taipei Standard Time", "Teheran|Iran Standard Time", "Tel Aviv|Israel Standard Time", "Tokio|Tokyo Standard Time", "Toronto|Eastern Standard Time", "Vancouver|Pacific Standard Time",
            "Warschau|Central European Standard Time", "Washington|Eastern Standard Time", "Wien|W. Europe Standard Time", "Zürich|W. Europe Standard Time"
        };
    }

    /// <summary>Orte der Weltuhr ansehen, hinzufügen, umbenennen und sortieren. Der oberste steht auf dem Symbol.</summary>
    internal sealed class WorldClockForm : Form
    {
        private static WorldClockForm _open;
        private readonly ListView _list = new ListView { View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.None, MultiSelect = false, HideSelection = false, LabelEdit = true, Size = new Size(430, 170) };
        private readonly ComboBox _city = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        private readonly Button _up, _remove;
        private readonly Timer _timer = new Timer { Interval = 5000 };
        private static List<ClockPlace> Places => WorldClock.Places;

        public static void Open()
        {
            if (_open == null) { _open = new WorldClockForm(); _open.FormClosed += (s, e) => _open = null; _open.Show(); }
            _open.Activate();
        }

        private WorldClockForm()
        {
            Dialogs.Setup(this, L.T("WorldClock"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _list.Columns.Add("", 210); _list.Columns.Add("", 210);
            t.Controls.Add(_list);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 6) };
            Button Small(FlowLayoutPanel to, string text, Action click) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 28) }; b.Click += (s, e) => click(); to.Controls.Add(b); return b; }
            _up = Small(row, L.T("ClockFirst"), () => { ClockPlace p = Places[Selected]; Places.Remove(p); Places.Insert(0, p); Store(0); });
            _remove = Small(row, L.T("Remove"), () => { int i = Selected; Places.RemoveAt(i); Store(Math.Min(i, Places.Count - 1)); });
            t.Controls.Add(row);
            var add = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
            _city.Items.AddRange(WorldClock.Cities.Select(c => new Pick { Text = c.Split('|')[0], Value = c.Split('|')[1] }).Concat(TimeZoneInfo.GetSystemTimeZones().Select(z => new Pick { Text = z.DisplayName, Value = z.Id })).ToArray<object>());
            _city.AccessibleName = L.T("ClockCity");
            add.Controls.Add(_city);
            Button plus = Small(add, L.T("Add"), AddCity);
            t.Controls.Add(Dialogs.Caption(L.T("ClockCity"))); t.Controls.Add(add);
            t.Controls.Add(new Label { Text = L.T("ClockHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(430, 0), Margin = new Padding(3, 4, 3, 8) });
            Controls.Add(t);
            AcceptButton = plus;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _list.SelectedIndexChanged += (s, e) => Enable();
            _list.AfterLabelEdit += (s, e) => { if (string.IsNullOrWhiteSpace(e.Label)) { e.CancelEdit = true; return; } Places[e.Item].Name = e.Label.Trim(); Helpers.SaveConfig(); };
            Fill(0);
            ThemedControls.Apply(this);
            ResumeLayout(true);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); if (e.KeyCode == Keys.F2 && Selected >= 0) _list.Items[Selected].BeginEdit(); if (e.KeyCode == Keys.Delete && _list.Focused && Selected >= 0) _remove.PerformClick(); };
            Load += (s, e) => Helpers.Place(this);
            Shown += (s, e) => _city.Select();
            _timer.Tick += (s, e) => { for (int i = 0; i < _list.Items.Count && i < Places.Count; i++) { string now = TimeOf(Places[i]); if (_list.Items[i].SubItems[1].Text != now) _list.Items[i].SubItems[1].Text = now; } };
            _timer.Start();
        }

        protected override void Dispose(bool disposing) { if (disposing) _timer.Dispose(); base.Dispose(disposing); }

        private int Selected => _list.SelectedIndices.Count == 0 ? -1 : _list.SelectedIndices[0];
        private void Enable() { _up.Enabled = Selected > 0; _remove.Enabled = Selected >= 0; }
        private static string TimeOf(ClockPlace p) { return WorldClock.At(p) is DateTime t ? (WorldClock.IsDay(t) ? "☀  " : "☾  ") + t.ToString("ddd", L.Culture) + "  " + t.ToString("t", L.Culture) : "–"; }

        private void Fill(int select)
        {
            _list.Items.Clear();
            foreach (ClockPlace p in Places) _list.Items.Add(new ListViewItem(new[] { p.Name, TimeOf(p) }));
            if (select >= 0 && select < _list.Items.Count) _list.Items[select].Selected = true;
            Enable();
        }

        private void Store(int select) { Helpers.SaveConfig(); Fill(select); }

        private void AddCity()
        {
            string text = _city.Text.Trim();
            var pick = _city.SelectedItem as Pick ?? _city.Items.Cast<Pick>().FirstOrDefault(p => p.Text.Equals(text, StringComparison.CurrentCultureIgnoreCase)) ?? (text.Length < 2 ? null : _city.Items.Cast<Pick>().FirstOrDefault(p => p.Text.Contains(text, StringComparison.CurrentCultureIgnoreCase)));
            if (pick == null) { Dialogs.Error(this, L.T("ClockUnknown")); return; }
            if (Places.Count >= 12) return;
            string name = pick.Text.StartsWith("(", StringComparison.Ordinal) && pick.Text.IndexOf(')') is int at && at > 0 ? pick.Text.Substring(at + 1).Split(',')[0].Trim() : pick.Text;
            Places.Add(new ClockPlace { Name = name, Zone = (string)pick.Value });
            _city.SelectedIndex = -1; _city.Text = "";
            Store(Places.Count - 1);
        }
    }
}
