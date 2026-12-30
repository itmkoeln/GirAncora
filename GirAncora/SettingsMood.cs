using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Seite "Stimmung": Tag und Nacht, Jahreszeiten, Klänge, Hintergrundbilder.</summary>
    internal sealed partial class SettingsForm
    {
        private void FillMood(TableLayoutPanel t)
        {
            LocalState local = LocalState.Current;
            Head(t, L.T("MoodDayNight"));
            Combo(t, L.T("NightBy"), Result.NightBy, v => Result.NightBy = (NightBy)v, new[] { new Choice { Value = NightBy.Sun, Text = L.T("NightBySun") }, new Choice { Value = NightBy.Time, Text = L.T("NightByTime") }, new Choice { Value = NightBy.Windows, Text = L.T("NightByWindows") } });
            if (!DockRule.TryPeriod(Result.NightTime, out TimeSpan from, out TimeSpan to)) { from = TimeSpan.FromHours(20); to = TimeSpan.FromHours(7); }
            DateTimePicker Time(TimeSpan at, string name) => new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = L.Culture.DateTimeFormat.ShortTimePattern, ShowUpDown = true, Width = 90, Value = DateTime.Today + at, AccessibleName = name };
            DateTimePicker start = Time(from, L.T("QuietFrom")), end = Time(to, L.T("QuietTo"));
            var period = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            period.Controls.Add(start); period.Controls.Add(new Label { Text = "–", AutoSize = true, Margin = new Padding(2, 6, 2, 0) }); period.Controls.Add(end);
            if (Allow("NightTime", start, end)) Row(t, "   " + L.T("NightTime"), period);
            _apply.Add(() => Result.NightTime = start.Value.ToString("HH:mm", CultureInfo.InvariantCulture) + "-" + end.Value.ToString("HH:mm", CultureInfo.InvariantCulture));
            if (local.Place == null) Hint(t, L.T("NightSunHint"));
            Check(t, L.T("NightSwitch"), Result.NightSwitch, v => Result.NightSwitch = v);
            var design = new DesignBox { Width = 190, SelectedIndex = (int)Result.NightDesign };
            if (Allow("NightDesign", design)) Row(t, "   " + L.T("NightDesign"), design);
            _apply.Add(() => { if (Result.NightDesign != design.Design) { Result.NightDesign = design.Design; Result.NightOpacity = 100 - Designs.Transparency(design.Design); } });
            _resets.Add(() => design.SelectedIndex = (int)Defaults.NightDesign);

            Head(t, L.T("Wallpapers"));
            var paper = new Toggle { Text = L.T("WallpaperOn"), AutoSize = true, Checked = local.WallpaperOn };
            Wide(t, paper);
            var rows = new List<(string Key, TextBox Day, TextBox Night)>();
            foreach (Screen s in WindowPlacer.Screens())
            {
                string key = Monitors.KeyOf(s);
                MonitorWallpaper now = local.Wallpapers.Find(w => w.Key == key);
                Wide(t, new Label { Text = Monitors.Describe(s), AutoSize = true, Margin = new Padding(3, 6, 3, 2) });
                rows.Add((key, ImageRow(t, "   " + L.T("WallpaperDay"), now?.Day), ImageRow(t, "   " + L.T("WallpaperNight"), now?.Night)));
            }
            _apply.Add(() =>
            {
                local.WallpaperOn = paper.Checked;
                foreach ((string key, TextBox day, TextBox night) in rows)
                {
                    string Clean(TextBox b) => b.Text.Trim().Trim('"').Length == 0 ? null : b.Text.Trim().Trim('"');
                    MonitorWallpaper w = local.Wallpapers.Find(x => x.Key == key);
                    if (w == null && Clean(day) == null && Clean(night) == null) continue;
                    if (w == null) local.Wallpapers.Add(w = new MonitorWallpaper { Key = key });
                    w.Day = Clean(day); w.Night = Clean(night);
                }
                local.Save();
            });

            Head(t, L.T("Sounds"));
            Check(t, L.T("SoundsOn"), Result.Sounds, v => Result.Sounds = v);
            Check(t, L.T("StartSound"), Result.StartSound, v => Result.StartSound = v);
            var volume = new TrackBar { Minimum = 5, Maximum = 100, Value = Math.Clamp(Result.SoundVolume, 5, 100), TickStyle = TickStyle.None, SmallChange = 5, LargeChange = 20, Width = 190, AutoSize = false, Height = 28, AccessibleName = L.T("SoundVolume") };
            if (Allow("SoundVolume", volume)) Row(t, "   " + L.T("SoundVolume"), volume);
            var folder = new Button { AutoSize = true, MinimumSize = new Size(150, 28) };
            void ShowFolder() { folder.Text = string.IsNullOrEmpty(Result.SoundFolder) ? L.T("SoundFolderPick") : System.IO.Path.GetFileName(Result.SoundFolder.TrimEnd('\\')) + "  ✕"; }
            folder.Click += (s, e) => { if (!string.IsNullOrEmpty(Result.SoundFolder)) { Result.SoundFolder = null; ShowFolder(); return; } using (var d = new FolderBrowserDialog { Description = L.T("SoundFolderHint"), UseDescriptionForTitle = true }) if (d.ShowDialog(this) == DialogResult.OK) { Result.SoundFolder = d.SelectedPath; ShowFolder(); } };
            ShowFolder(); Row(t, "   " + L.T("SoundFolder"), folder);
            CanReset("Result.SoundVolume", volume, v => volume.Value = (int)v);
            _apply.Add(() => Result.SoundVolume = volume.Value);
            var listen = new Button { Text = L.T("SoundTest"), AutoSize = true, MinimumSize = new Size(110, 28) };
            listen.Click += (s, e) => Sounds.Play(Sounds.Kind.Open, Sounds.GroupOf(Result.Design), volume.Value);
            Row(t, "", listen);

            Head(t, L.T("Seasons"));
            Check(t, L.T("SeasonsOn"), Result.Seasons, v => Result.Seasons = v);
            Check(t, L.T("NewYearShow"), Result.NewYearShow, v => Result.NewYearShow = v);
            var look = new Button { Text = L.T("NewYearTest"), AutoSize = true, MinimumSize = new Size(110, 28) };
            look.Click += (s, e) => NewYear.Celebrate(Screen.FromControl(this), Result.Animations, DateTime.Today.AddMonths(6).Year);
            Row(t, "", look);
            Combo(t, L.T("SeasonStrength"), Result.SeasonStrength, v => Result.SeasonStrength = (int)v, new[] { new Choice { Value = 1, Text = L.T("StrengthLow") }, new Choice { Value = 2, Text = L.T("StrengthNormal") }, new Choice { Value = 3, Text = L.T("StrengthHigh") } });
            Advanced(t);
            var off = new HashSet<string>((Result.SeasonsOff ?? "").Split(';'));
            var boxes = new Dictionary<Occasion, CheckBox>();
            foreach (Occasion o in GirAncora.Seasons.All)
            {
                boxes[o] = new Toggle { Text = GirAncora.Seasons.Name(o), AutoSize = true, Checked = !off.Contains(o.ToString()) };
                Wide(t, boxes[o]);
                _resets.Add(() => boxes[o].Checked = true);
            }
            _apply.Add(() => { string none = string.Join(";", boxes.Where(b => !b.Value.Checked).Select(b => b.Key)); Result.SeasonsOff = none.Length == 0 ? null : none; });
        }

        private TextBox ImageRow(TableLayoutPanel t, string caption, string file)
        {
            var text = new TextBox { Text = file, Width = 170, AccessibleName = caption.Trim() };
            var browse = new Button { Text = "…", Width = 34, Height = text.PreferredSize.Height + 2 };
            browse.Click += (s, e) =>
            {
                using (var dialog = new OpenFileDialog { Filter = L.T("FilterImages") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) text.Text = dialog.FileName;
            };
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(text); row.Controls.Add(browse);
            Row(t, caption, row);
            return text;
        }
    }
}
