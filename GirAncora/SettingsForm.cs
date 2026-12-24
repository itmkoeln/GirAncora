using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    internal sealed class SettingsForm : Form
    {
        public Settings Result { get; }
        /// <summary>Meldet jede Reglerbewegung in Prozent für die Vorschau am Dock.</summary>
        public event Action<int> TransparencyChanged;
        private readonly List<Action> _apply = new List<Action>();
        private readonly CheckBox _autostart = new CheckBox { Text = "Mit Windows starten", AutoSize = true };

        private sealed class Choice
        {
            public object Value; public string Text;
            public override string ToString() { return Text; }
        }

        public SettingsForm(Settings settings)
        {
            Result = settings;
            Dialogs.Setup(this, "GirAncora – Einstellungen");
            SuspendLayout();
            // Seitennavigation wie in den Windows-11-Einstellungen; TabControl kennt keinen Dunkelmodus.
            var nav = new FlowLayoutPanel { Location = new Point(10, 12), Size = new Size(124, 390), FlowDirection = FlowDirection.TopDown };
            Controls.Add(nav);
            AddPage(nav, "Aussehen", FillLook);
            AddPage(nav, "Anordnung", FillShape);
            AddPage(nav, "Bedienung", FillControl);
            Controls.Add(Dialogs.OkCancel(this));
            ClientSize = new Size(580, 465);
            ThemedControls.Apply(this);
            ShowPage(0);
            ResumeLayout(true);
        }

        private readonly List<Panel> _pages = new List<Panel>();
        private readonly List<Button> _nav = new List<Button>();

        private void AddPage(Control nav, string title, Action<TableLayoutPanel> fill)
        {
            var page = new Panel { Location = new Point(144, 10), Size = new Size(426, 396), AutoScroll = true, Visible = false };
            TableLayoutPanel table = Dialogs.Table(2);
            table.Dock = DockStyle.Top;
            fill(table);
            page.Controls.Add(table);
            Controls.Add(page);
            int index = _pages.Count;
            _pages.Add(page);
            var button = new Button { Text = title, Size = new Size(118, 32), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 4) };
            button.Click += (s, e) => ShowPage(index);
            _nav.Add(button);
            nav.Controls.Add(button);
        }

        private void ShowPage(int index)
        {
            Palette p = ThemedControls.Current;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == index;
                if (p.HighContrast) continue;
                _nav[i].BackColor = i == index ? p.Accent : p.Back;
                _nav[i].ForeColor = i == index ? p.OnAccent : p.Text;
                _nav[i].FlatAppearance.BorderColor = i == index ? p.Accent : p.Back;
            }
        }

        private void FillShape(TableLayoutPanel t)
        {
            Combo(t, "Anordnung", Result.Shape, v => Result.Shape = (DockShape)v,
                new Choice { Value = DockShape.Circle, Text = "Kreis" }, new Choice { Value = DockShape.Ellipse, Text = "Oval" }, new Choice { Value = DockShape.Spiral, Text = "Spirale" });
            Number(t, "Symbolgröße (px)", Result.IconSize, 24, 160, v => Result.IconSize = v);
            Number(t, "Innerer Radius (px)", Result.InnerRadius, 60, 500, v => Result.InnerRadius = v);
            Number(t, "Abstand der Symbole (px)", Result.IconSpacing, 0, 100, v => Result.IconSpacing = v);
            Number(t, "Abstand der Ringe (px)", Result.RingSpacing, 0, 100, v => Result.RingSpacing = v);
            Number(t, "Breite des Ovals (%)", Result.EllipsePercent, 105, 300, v => Result.EllipsePercent = v);
            Check(t, "Ringe abwechselnd gegenläufig drehen", Result.CounterRotate, v => Result.CounterRotate = v);
        }

        private void FillLook(TableLayoutPanel t)
        {
            Combo(t, "Farben", Result.Theme, v => Result.Theme = (ThemeMode)v,
                new Choice { Value = ThemeMode.System, Text = "Wie Windows" }, new Choice { Value = ThemeMode.Dark, Text = "Dunkel" },
                new Choice { Value = ThemeMode.Light, Text = "Hell" }, new Choice { Value = ThemeMode.Custom, Text = "Eigene Farben" });
            ColorRow(t, "   Eigener Hintergrund", Result.BackColorRgb, v => Result.BackColorRgb = v);
            ColorRow(t, "   Eigener Akzent", Result.AccentColorRgb, v => Result.AccentColorRgb = v);
            var slider = new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, SmallChange = 1, LargeChange = 10, Value = 100 - Result.BackOpacity, Width = 190, AutoSize = false, Height = 28, Margin = new Padding(0, 4, 0, 0) };
            var percent = new Label { AutoSize = true, Text = slider.Value + " %", Margin = new Padding(4, 7, 0, 0) };
            slider.ValueChanged += (s, e) => { percent.Text = slider.Value + " %"; TransparencyChanged?.Invoke(slider.Value); };
            var transparency = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            transparency.Controls.Add(slider); transparency.Controls.Add(percent);
            Row(t, "Transparenz", transparency);
            _apply.Add(() => Result.BackOpacity = 100 - slider.Value);

            var image = new TextBox { Text = Result.BackgroundImage, Width = 170 };
            var browse = new Button { Text = "…", Width = 34, Height = image.PreferredSize.Height + 2 };
            browse.Click += (s, e) =>
            {
                using (var dialog = new OpenFileDialog { Filter = "Bilder|*.png;*.jpg;*.jpeg;*.bmp;*.gif" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) image.Text = dialog.FileName;
            };
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.Add(image); row.Controls.Add(browse);
            Row(t, "Hintergrundbild", row);
            _apply.Add(() => Result.BackgroundImage = image.Text.Trim().Trim('"').Length == 0 ? null : image.Text.Trim().Trim('"'));

            Combo(t, "Beschriftung", Result.Labels, v => Result.Labels = (LabelMode)v,
                new Choice { Value = LabelMode.Hover, Text = "Unter dem Mauszeiger" }, new Choice { Value = LabelMode.Always, Text = "Immer" }, new Choice { Value = LabelMode.Never, Text = "Nie" });
            Check(t, "Erkennbarkeit vor dem Hintergrund prüfen", Result.CheckContrast, v => Result.CheckContrast = v);
            Check(t, "Animationen (bei Remotedesktop immer aus)", Result.Animations, v => Result.Animations = v);
        }

        private void FillControl(TableLayoutPanel t)
        {
            var mods = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            CheckBox ctrl = Mod("Strg", Result.HotkeyCtrl), alt = Mod("Alt", Result.HotkeyAlt), shift = Mod("Umschalt", Result.HotkeyShift), win = Mod("Win", Result.HotkeyWin);
            mods.Controls.AddRange(new Control[] { ctrl, alt, shift, win });
            Row(t, "Tastenkombination", mods);
            _apply.Add(() => { Result.HotkeyCtrl = ctrl.Checked; Result.HotkeyAlt = alt.Checked; Result.HotkeyShift = shift.Checked; Result.HotkeyWin = win.Checked; });

            var keys = new List<Keys> { Keys.Space, Keys.Oem5, Keys.Insert, Keys.Home, Keys.End, Keys.Pause };
            for (Keys k = Keys.A; k <= Keys.Z; k++) keys.Add(k);
            for (Keys k = Keys.D0; k <= Keys.D9; k++) keys.Add(k);
            for (Keys k = Keys.F1; k <= Keys.F11; k++) keys.Add(k); // F12 ist für Debugger reserviert
            if (!keys.Contains(Result.HotkeyKey)) keys.Add(Result.HotkeyKey);
            Combo(t, "   mit Taste", Result.HotkeyKey, v => Result.HotkeyKey = (Keys)v, keys.Select(k => new Choice { Value = k, Text = Settings.KeyName(k) }).ToArray());

            Combo(t, "Mittlere Maustaste", Result.MiddleMouse, v => Result.MiddleMouse = (MiddleMouseMode)v,
                new Choice { Value = MiddleMouseMode.Off, Text = "Nicht benutzen" }, new Choice { Value = MiddleMouseMode.Plain, Text = "Öffnet das Dock" }, new Choice { Value = MiddleMouseMode.WithCtrl, Text = "Mit Strg öffnet das Dock" });
            Combo(t, "Bildschirmrand", Result.Edge, v => Result.Edge = (EdgeMode)v,
                new Choice { Value = EdgeMode.Off, Text = "Nicht benutzen" }, new Choice { Value = EdgeMode.Left, Text = "Links" }, new Choice { Value = EdgeMode.Right, Text = "Rechts" },
                new Choice { Value = EdgeMode.Top, Text = "Oben" }, new Choice { Value = EdgeMode.Bottom, Text = "Unten" }, new Choice { Value = EdgeMode.Any, Text = "Jeder Rand" });
            Check(t, "Nach dem Start eines Programms ausblenden", Result.HideAfterLaunch, v => Result.HideAfterLaunch = v);
            Check(t, "Beim Klick daneben ausblenden", Result.HideOnFocusLoss, v => Result.HideOnFocusLoss = v);
            Check(t, "Immer ganz auf dem Bildschirm halten", Result.KeepOnScreen, v => Result.KeepOnScreen = v);
            _autostart.Checked = Autostart.Enabled;
            Wide(t, _autostart);
        }

        private static CheckBox Mod(string text, bool on) { return new CheckBox { Text = text, Checked = on, AutoSize = true }; }

        private static void Row(TableLayoutPanel t, string caption, Control input)
        {
            t.Controls.Add(Dialogs.Caption(caption), 0, t.RowCount);
            t.Controls.Add(input, 1, t.RowCount);
            t.RowCount++;
        }

        private static void Wide(TableLayoutPanel t, Control c)
        {
            t.Controls.Add(c, 0, t.RowCount);
            t.SetColumnSpan(c, 2);
            t.RowCount++;
        }

        private void Number(TableLayoutPanel t, string caption, int value, int min, int max, Action<int> set)
        {
            var box = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)), Width = 80 };
            Row(t, caption, box);
            _apply.Add(() => set((int)box.Value));
        }

        private void Check(TableLayoutPanel t, string caption, bool value, Action<bool> set)
        {
            var box = new CheckBox { Text = caption, Checked = value, AutoSize = true };
            Wide(t, box);
            _apply.Add(() => set(box.Checked));
        }

        private void Combo(TableLayoutPanel t, string caption, object value, Action<object> set, params Choice[] choices)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
            box.Items.AddRange(choices);
            box.SelectedIndex = Math.Max(0, Array.FindIndex(choices, c => c.Value.Equals(value)));
            Row(t, caption, box);
            _apply.Add(() => set(((Choice)box.SelectedItem).Value));
        }

        private void ColorRow(TableLayoutPanel t, string caption, int rgb, Action<int> set)
        {
            var button = new Button { Tag = "farbe", Width = 80, Height = 26, BackColor = Color.FromArgb(255, Color.FromArgb(rgb)), FlatStyle = FlatStyle.Flat };
            button.Click += (s, e) =>
            {
                using (var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) button.BackColor = dialog.Color;
            };
            Row(t, caption, button);
            _apply.Add(() => set(button.BackColor.ToArgb() & 0xFFFFFF));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            foreach (Action apply in _apply) apply();
            bool hasModifier = Result.HotkeyCtrl || Result.HotkeyAlt || Result.HotkeyShift || Result.HotkeyWin;
            bool functionKey = Result.HotkeyKey >= Keys.F1 && Result.HotkeyKey <= Keys.F11;
            if (!hasModifier && !functionKey)
            {
                // Sonst ließe sich z. B. die Leertaste nirgends mehr tippen.
                Dialogs.Error(this, "Bitte mindestens Strg, Alt, Umschalt oder Win ankreuzen. Ohne Zusatztaste sind nur F1 bis F11 möglich.");
                e.Cancel = true;
                return;
            }
            try { if (_autostart.Checked != Autostart.Enabled) Autostart.Enabled = _autostart.Checked; }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is System.IO.IOException)
            {
                Dialogs.Error(this, "Der Autostart konnte nicht geändert werden:\n" + ex.Message);
            }
        }
    }
}
