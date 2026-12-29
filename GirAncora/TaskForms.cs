using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    internal sealed class TaskForm : Form
    {
        private static TaskForm _open;
        private const int W = 420;
        private readonly ComboBox _lists = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270, Margin = new Padding(3, 3, 6, 3) };
        private readonly TextBox _new = new TextBox { Width = 270, Margin = new Padding(3, 4, 6, 3), PlaceholderText = L.T("TaskNew") };
        private readonly FlowLayoutPanel _rows = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Size = new Size(W, 330), Margin = new Padding(3, 6, 3, 3) };
        private readonly CheckBox _done = new Toggle { Text = L.T("TaskShowDone"), AutoSize = true, Margin = new Padding(3, 6, 12, 3) };
        private readonly Label _note = new Label { AutoSize = true, Tag = "hinweis", MaximumSize = new Size(W, 0), Margin = new Padding(3, 2, 3, 2) };
        private List<TaskList> _shown = new List<TaskList>();
        private bool _filling;

        /// <summary>write: gleich in das Eingabefeld, z. B. über die Tastenkombination.</summary>
        public static void Open(bool write = false)
        {
            if (!TaskStore.Allowed) return;
            if (_open == null) { _open = new TaskForm(); _open.Show(); }
            if (write) Native.ForceForeground(_open.Handle);
            _open.Activate();
            _open._new.Focus();
        }

        private TaskForm()
        {
            Dialogs.Setup(this, L.T("HelperTasks"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            var manage = Small(L.T("TaskLists"), 130);
            var top = Line(_lists, manage);
            t.Controls.Add(top);
            var add = Small(L.T("TaskAdd"), 130);
            t.Controls.Add(Line(_new, add));
            t.Controls.Add(new Label { Text = L.T("TaskHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(W, 0), Margin = new Padding(3, 0, 3, 2) });
            t.Controls.Add(_rows);
            t.Controls.Add(_note);
            var remind = new Toggle { Text = L.T("TaskReminders"), AutoSize = true, Checked = LocalState.Current.TaskReminders, Margin = new Padding(3, 6, 3, 3) };
            t.Controls.Add(Line(_done, remind));
            var fresh = Small(L.T("CalendarRefresh"), 110); var close = Small(L.T("Close"), 100);
            t.Controls.Add(Line(fresh, close));
            Controls.Add(t);
            CancelButton = close;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FillLists();
            ThemedControls.Apply(this);
            ResumeLayout(true);

            add.Click += (s, e) => AddTask();
            _new.KeyDown += (s, e) => { if (e.KeyCode != Keys.Return) return; e.SuppressKeyPress = true; AddTask(); };
            _lists.SelectedIndexChanged += (s, e) => { if (_filling) return; if (List != null) TaskStore.Use(List); Fill(); };
            _done.CheckedChanged += (s, e) => Fill();
            remind.CheckedChanged += (s, e) => { LocalState.Current.TaskReminders = remind.Checked; LocalState.Current.Save(); };
            fresh.Click += async (s, e) => { fresh.Enabled = false; await TaskStore.Tick(true); if (!IsDisposed) fresh.Enabled = true; };
            close.Click += (s, e) => Close();
            manage.Click += (s, e) => Menu2().Show(manage, new Point(0, manage.Height));
            TaskStore.Changed += Refill;
            Load += (s, e) => Helpers.Place(this);
            FormClosed += (s, e) => { TaskStore.Changed -= Refill; _open = null; Dispose(); };
        }

        private static Button Small(string text, int width) { return new Button { Text = text, AutoSize = true, MinimumSize = new Size(width, 28), Margin = new Padding(3, 1, 3, 3) }; }
        private static FlowLayoutPanel Line(params Control[] c) { var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty }; p.Controls.AddRange(c); return p; }

        /// <summary>null = alle Listen.</summary>
        private TaskList List => _lists.SelectedIndex > 0 ? _shown[_lists.SelectedIndex - 1] : null;

        private void Refill() { if (IsDisposed) return; FillLists(); }

        private void FillLists()
        {
            _filling = true;
            string keep = _shown.Count == 0 && _lists.Items.Count == 0 ? null : List?.Id;
            _shown = TaskStore.Lists;
            _lists.BeginUpdate();
            _lists.Items.Clear();
            _lists.Items.Add(L.T("TaskAll"));
            foreach (TaskList l in _shown) _lists.Items.Add(l.Name + "  (" + Where(l) + ")");
            _lists.SelectedIndex = 1 + _shown.FindIndex(l => l.Id == keep);
            _lists.EndUpdate();
            _filling = false;
            Fill();
        }

        private static string Where(TaskList l) { return l.Place == TaskPlace.Local ? L.T("TaskOnPc") : l.Place == TaskPlace.Shared ? L.T("TaskInFolder") : new Uri(l.Address).Host; }

        private void Fill()
        {
            int scrolled = -_rows.AutoScrollPosition.Y;
            _rows.SuspendLayout();
            foreach (Control c in _rows.Controls.Cast<Control>().ToList()) c.Dispose();
            _rows.Controls.Clear();
            List<TaskItem> items = TaskStore.Sort((List == null ? _shown : new List<TaskList> { List }).SelectMany(TaskStore.Items)).Where(t => !t.Done || _done.Checked).Take(300).ToList();
            string last = null;
            foreach (TaskItem t in items)
            {
                string part = Part(t);
                if (part != last) _rows.Controls.Add(Dialogs.Heading(last = part));
                _rows.Controls.Add(Row(t));
            }
            if (items.Count == 0) _rows.Controls.Add(new Label { Text = L.T("TaskNone"), AutoSize = true, Margin = new Padding(3, 8, 3, 8) });
            ThemedControls.Apply(this);
            _rows.ResumeLayout();
            _rows.AutoScrollPosition = new Point(0, scrolled); // nach dem Abhaken an derselben Stelle bleiben
            _note.Text = string.Join("\n", _shown.Where(l => l.Problem != null).Select(l => l.Name + ": " + l.Problem));
            _note.Visible = _note.Text.Length > 0;
        }

        private static string Part(TaskItem t)
        {
            if (t.Done) return L.T("TaskPartDone");
            if (t.Overdue) return L.T("TaskPartOverdue");
            if (!(t.Due is DateTime d)) return L.T("TaskPartNone");
            int days = (d.Date - DateTime.Today).Days;
            return days <= 0 ? L.T("Today") : days == 1 ? L.T("Tomorrow") : days < 7 ? L.T("TaskPartWeek") : L.T("TaskPartLater");
        }

        /// <summary>Rechtsklick: Termin verschieben, ohne die Aufgabe zu öffnen.</summary>
        private ContextMenuStrip MoveMenu(TaskItem t)
        {
            var m = new ContextMenuStrip();
            ThemedControls.Style(m);
            void To(string text, DateTime day) { m.Items.Add(text, null, async (s, e) => { TaskItem c = t.Copy(); c.Due = day.Date + (t.HasTime && t.Due is DateTime d ? d.TimeOfDay : TimeSpan.Zero); Report(await TaskStore.Store(TaskStore.ListOf(t), c)); }); }
            To(L.T("TaskMoveToday"), DateTime.Today);
            To(L.T("TaskMoveTomorrow"), DateTime.Today.AddDays(1));
            To(L.T("TaskMoveWeek"), DateTime.Today.AddDays(((int)DayOfWeek.Monday - (int)DateTime.Today.DayOfWeek + 6) % 7 + 1));
            return m;
        }

        private Control Row(TaskItem t)
        {
            string due = TaskStore.When(t) + (string.IsNullOrEmpty(t.Rule) ? "" : " ↻");
            string steps = t.Steps;
            int color = TaskStore.ListOf(t)?.Color ?? 0;
            var check = new Toggle { Checked = t.Done, AutoSize = false, Size = new Size(22, 30), Margin = new Padding(3, 0, 0, 0), AccessibleName = t.Title };
            var title = new Button { Text = (t.Priority > 0 && t.Priority < 5 ? "‼ " : t.Priority == 5 ? "! " : "") + t.Title + (steps.Length > 0 ? "  (" + steps + ")" : ""), TextAlign = ContentAlignment.MiddleLeft, Size = new Size(due.Length > 0 ? 236 : 362, 30), Margin = Padding.Empty, UseMnemonic = false, AutoEllipsis = true, AccessibleName = L.T("TaskEdit") + ": " + t.Title + (due.Length > 0 ? ", " + due : "") };
            if (t.Done) title.Font = new Font(Font, FontStyle.Strikeout);
            var stripe = new Panel { Size = new Size(4, 22), Margin = new Padding(0, 4, 2, 0), BackColor = color == 0 ? System.Drawing.Color.Transparent : Palette.Rgb(color), Tag = "farbe" };
            check.Click += async (s, e) => { check.Enabled = false; Report(await TaskStore.Toggle(t)); };
            title.Click += (s, e) => Edit(t);
            if (!t.Done && string.IsNullOrEmpty(t.Rule)) title.MouseUp += (s, e) => { if (e.Button != MouseButtons.Right) return; ContextMenuStrip m = MoveMenu(t); m.Closed += (a, b) => BeginInvoke(new Action(m.Dispose)); m.Show(title, e.Location); };
            FlowLayoutPanel row = Line(stripe, check, title);
            if (due.Length > 0) row.Controls.Add(new Label { Text = due, AutoSize = false, Size = new Size(126, 30), TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(4, 0, 0, 0), Font = t.Overdue ? new Font(Font, FontStyle.Bold) : Font });
            return row;
        }

        private void Report(string error) { if (error != null && !IsDisposed) Dialogs.Error(this, error); }

        private async void AddTask()
        {
            string text = _new.Text.Trim();
            if (text.Length == 0) return;
            _new.Clear();
            QuickTask q = TaskStore.Quick(text);
            Report(await TaskStore.Add(List ?? TaskStore.DefaultList(), q.Title, q.Due, q.HasTime));
        }

        private async void Edit(TaskItem t)
        {
            using (var form = new TaskEditForm(t.Copy()))
            {
                DialogResult answer = form.ShowDialog(this);
                if (answer == DialogResult.OK) Report(await TaskStore.Store(TaskStore.ListOf(t), form.Item));
                else if (answer == DialogResult.Abort) Report(await TaskStore.Delete(t));
            }
        }

        private ContextMenuStrip Menu2()
        {
            var m = new ContextMenuStrip();
            ThemedControls.Style(m);
            void Item(string text, Action click, bool enabled = true) { m.Items.Add(text, null, (s, e) => click()).Enabled = enabled; }
            void New(TaskPlace place) { string name = NameForm.Ask(this, L.T("TaskListName"), ""); if (name != null) { TaskList l = TaskStore.AddList(name, place); _lists.SelectedIndex = 1 + _shown.FindIndex(x => x.Id == l.Id); } }
            Item(L.T("TaskListPc"), () => New(TaskPlace.Local));
            Item(L.T("TaskListFolder"), () => New(TaskPlace.Shared));
            Item(L.T("TaskListDav"), () =>
            {
                using (var form = new DavForm())
                {
                    if (form.ShowDialog(this) != DialogResult.OK) return;
                    DavForm.Merge(LocalState.Current.TaskLists, form.TaskLists);
                    DavForm.Merge(LocalState.Current.Calendars, form.Calendars);
                    LocalState.Current.Save();
                    _ = TaskStore.Tick(true);
                    if (form.Calendars.Count > 0) _ = Agenda.Refresh(true);
                }
            });
            TaskList list = List;
            if (list != null)
            {
                m.Items.Add(new ToolStripSeparator());
                Item(L.T("TaskListColor"), () => { using (var d = new ColorDialog { FullOpen = true, Color = list.Color == 0 ? System.Drawing.Color.SteelBlue : Palette.Rgb(list.Color) }) if (d.ShowDialog(this) == DialogResult.OK) TaskStore.Paint(list, Math.Max(1, d.Color.ToArgb() & 0xFFFFFF)); });
                if (list.Color != 0) Item(L.T("TaskListNoColor"), () => TaskStore.Paint(list, 0));
                Item(L.T("TaskListRename"), () => { string name = NameForm.Ask(this, L.T("TaskListName"), list.Name); if (name != null) TaskStore.Rename(list, name); });
                Item(list.Place == TaskPlace.Dav ? L.T("TaskListDetach") : L.T("TaskListDelete"), () => { if (MessageForm.Ask(this, L.T("HelperTasks"), list.Place == TaskPlace.Dav ? L.T("TaskListDetachQuestion", list.Name) : L.T("TaskListDeleteQuestion", list.Name))) TaskStore.RemoveList(list); });
            }
            m.Closed += (s, e) => BeginInvoke(new Action(m.Dispose));
            return m;
        }
    }

    /// <summary>Einzeiliges Eingabefeld.</summary>
    internal sealed class NameForm : Form
    {
        private readonly TextBox _text = new TextBox { Width = 300 };
        private NameForm(string caption, string value)
        {
            Dialogs.Setup(this, caption);
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _text.Text = value;
            t.Controls.Add(_text);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }
        public static string Ask(IWin32Window owner, string caption, string value)
        {
            using (var f = new NameForm(caption, value)) return f.ShowDialog(owner) == DialogResult.OK && f._text.Text.Trim().Length > 0 ? f._text.Text.Trim() : null;
        }
    }

    internal sealed class TaskEditForm : Form
    {
        private static readonly string[] Rules = { null, "FREQ=DAILY", "FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR", "FREQ=WEEKLY", "FREQ=WEEKLY;INTERVAL=2", "FREQ=MONTHLY", "FREQ=YEARLY" };
        private readonly TextBox _title = new TextBox { Width = 320 };
        private readonly CheckBox _due = new Toggle { Text = L.T("TaskDue"), AutoSize = true }, _time = new Toggle { Text = L.T("TaskTime"), AutoSize = true, Margin = new Padding(12, 3, 3, 3) };
        private readonly DateTimePicker _date = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly NumericUpDown _hour = new NumericUpDown { Maximum = 23, Width = 46 }, _minute = new NumericUpDown { Maximum = 59, Increment = 5, Width = 46 };
        private readonly ComboBox _repeat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        private IButtonControl _ok;
        private readonly ComboBox _rank = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        private readonly CheckedListBox _steps = new CheckedListBox { Width = 320, Height = 96, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle, AccessibleName = L.T("TaskSteps") };
        private readonly TextBox _step = new TextBox { Width = 230, PlaceholderText = L.T("TaskStepNew") };
        private readonly TextBox _notes = new TextBox { Width = 320, Height = 60, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, AccessibleName = L.T("TaskNotes") };
        public TaskItem Item { get; }

        public TaskEditForm(TaskItem item)
        {
            Item = item;
            Dialogs.Setup(this, L.T("TaskEdit"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            _title.Text = item.Title;
            t.Controls.Add(_title);
            DateTime d = item.Due ?? DateTime.Today.AddDays(1);
            _due.Checked = item.Due != null; _date.Value = d < _date.MinDate ? DateTime.Today : d.Date;
            _time.Checked = item.HasTime; _hour.Value = item.HasTime ? d.Hour : 9; _minute.Value = item.HasTime ? d.Minute : 0;
            t.Controls.Add(Line(_due, _date, _time, _hour, new Label { Text = ":", AutoSize = true, Margin = new Padding(0, 6, 0, 0) }, _minute));
            string[] names = L.T("TaskRules").Split(';');
            _repeat.Items.AddRange(names);
            int at = Array.FindIndex(Rules, r => string.Equals(r ?? "", item.Rule ?? "", StringComparison.OrdinalIgnoreCase));
            if (at < 0) { _repeat.Items.Add(L.T("TaskRuleOther")); at = _repeat.Items.Count - 1; } // vom Server, wird unverändert behalten
            _repeat.SelectedIndex = at;
            t.Controls.Add(Line(Dialogs.Caption(L.T("TaskRepeat")), _repeat));
            _rank.Items.AddRange(L.T("TaskRanks").Split(';'));
            _rank.SelectedIndex = item.Priority == 0 ? 0 : item.Priority < 5 ? 1 : item.Priority == 5 ? 2 : 3;
            t.Controls.Add(Line(Dialogs.Caption(L.T("TaskRank")), _rank));
            t.Controls.Add(Dialogs.Caption(L.T("TaskSteps")));
            var rest = new List<string>();
            foreach (string l in (item.Notes ?? "").Split('\n')) if (TaskItem.IsStep(l.Trim())) _steps.Items.Add(l.Trim().Substring(5).Trim(), l.Trim()[3] != ' '); else rest.Add(l.TrimEnd());
            _notes.Text = string.Join("\r\n", rest).Trim();
            var more = new Button { Text = L.T("TaskAdd"), AutoSize = true, MinimumSize = new Size(80, 28) };
            void AddStep() { if (_step.Text.Trim().Length == 0) return; _steps.Items.Add(_step.Text.Trim(), false); _step.Clear(); _step.Focus(); }
            more.Click += (s, e) => AddStep();
            _step.KeyDown += (s, e) => { if (e.KeyCode != Keys.Return) return; e.SuppressKeyPress = true; AddStep(); };
            _step.Enter += (s, e) => AcceptButton = null;
            _step.Leave += (s, e) => AcceptButton = _ok;
            _steps.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete && _steps.SelectedIndex >= 0) _steps.Items.RemoveAt(_steps.SelectedIndex); };
            t.Controls.Add(_steps);
            t.Controls.Add(Line(_step, more));
            t.Controls.Add(new Label { Text = L.T("TaskStepHint"), AutoSize = true, Tag = "hinweis", MaximumSize = new Size(320, 0), Margin = new Padding(3, 0, 3, 4) });
            t.Controls.Add(Dialogs.Caption(L.T("TaskNotes")));
            t.Controls.Add(_notes);
            var delete = new Button { Text = L.T("TaskDelete"), AutoSize = true, MinimumSize = new Size(110, 28), DialogResult = DialogResult.Abort, Margin = new Padding(3, 8, 3, 3) };
            t.Controls.Add(delete);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            _ok = AcceptButton;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            void Update2() { _date.Enabled = _time.Enabled = _repeat.Enabled = _due.Checked; _hour.Enabled = _minute.Enabled = _due.Checked && _time.Checked; }
            _due.CheckedChanged += (s, e) => Update2(); _time.CheckedChanged += (s, e) => Update2();
            Update2();
        }

        private static FlowLayoutPanel Line(params Control[] c) { var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 4, 0, 4) }; p.Controls.AddRange(c); return p; }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            if (_title.Text.Trim().Length == 0) { e.Cancel = true; _title.Focus(); return; }
            Item.Title = _title.Text.Trim();
            int rank = _rank.SelectedIndex;
            if (rank != (Item.Priority == 0 ? 0 : Item.Priority < 5 ? 1 : Item.Priority == 5 ? 2 : 3)) Item.Priority = rank == 0 ? 0 : rank == 1 ? 1 : rank == 2 ? 5 : 9;
            if (_step.Text.Trim().Length > 0) _steps.Items.Add(_step.Text.Trim(), false); // noch nicht mit "Hinzufügen" bestätigt
            string notes = (string.Join("\n", Enumerable.Range(0, _steps.Items.Count).Select(i => "- [" + (_steps.GetItemChecked(i) ? "x" : " ") + "] " + _steps.Items[i])) + "\n" + _notes.Text.Replace("\r", "").Trim()).Trim();
            // Stimmt nur die Reihenfolge nicht mit der vom Server überein, bleibt der Text, wie er war.
            string Same(string x) => string.Join("\n", (x ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).OrderBy(l => l, StringComparer.Ordinal));
            if (Same(notes) != Same(Item.Notes)) Item.Notes = notes.Length == 0 ? null : notes;
            Item.HasTime = _due.Checked && _time.Checked;
            Item.Due = _due.Checked ? _date.Value.Date + (Item.HasTime ? new TimeSpan((int)_hour.Value, (int)_minute.Value, 0) : TimeSpan.Zero) : (DateTime?)null;
            if (Item.Due == null) Item.Rule = null;
            else if (_repeat.SelectedIndex < Rules.Length) Item.Rule = Rules[_repeat.SelectedIndex];
        }
    }

    /// <summary>Fällige Aufgabe; der Titel erscheint wie bei Terminen erst unter der Maus.</summary>
    internal sealed class TaskReminderForm : Form
    {
        protected override bool ShowWithoutActivation => true;
        public static void Show(TaskItem t) { new TaskReminderForm(t).Show(); }

        private TaskReminderForm(TaskItem task)
        {
            Dialogs.Setup(this, L.T("TaskDueTitle"));
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("TaskDueTitle"), AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold), Margin = new Padding(3, 4, 3, 8) });
            t.Controls.Add(new EventRow(new CalendarEvent { Start = task.Due ?? DateTime.Now, End = task.Due ?? DateTime.Now, AllDay = !task.HasTime, Title = task.Title }, TaskStore.When(task)));
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 0) };
            Button Add(string text) { var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 32) }; row.Controls.Add(b); return b; }
            Button done = Add(L.T("TaskDone")), later = Add(L.T("TaskLater")), close = Add(L.T("Close"));
            done.Click += async (s, e) => { Close(); string error = await TaskStore.Toggle(task); if (error != null) Dialogs.Error(null, error); };
            later.Click += (s, e) => { TaskStore.Later(task, TimeSpan.FromHours(1)); Close(); };
            close.Click += (s, e) => Close();
            t.Controls.Add(row);
            Controls.Add(t);
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            ActiveControl = close;
            Load += (s, e) => Helpers.Place(this);
            Shown += (s, e) => { Native.KeepOnTop(Handle); Native.MessageBeep(0x40); };
            FormClosed += (s, e) => Dispose();
        }
    }

    /// <summary>CalDAV-Konto verbinden: suchen, dann Kalender und Aufgabenlisten auswählen.</summary>
    internal sealed class DavForm : Form
    {
        private readonly TextBox _address = new TextBox { Width = 360 }, _user = new TextBox { Width = 360 }, _password = new TextBox { Width = 360, UseSystemPasswordChar = true };
        private readonly CheckedListBox _found = new CheckedListBox { Width = 360, Height = 130, CheckOnClick = true, IntegralHeight = false };
        private readonly Button _search = new Button { Text = L.T("DavSearch"), AutoSize = true, MinimumSize = new Size(130, 28) };
        private readonly Label _state = new Label { AutoSize = true, MaximumSize = new Size(360, 0), Margin = new Padding(3, 4, 3, 4) };
        private List<DavCollection> _collections = new List<DavCollection>();
        private string _trusted;

        public List<CalendarSource> Calendars { get; } = new List<CalendarSource>();
        public List<TaskList> TaskLists { get; } = new List<TaskList>();

        public DavForm()
        {
            Dialogs.Setup(this, L.T("DavTitle"));
            StartPosition = FormStartPosition.CenterParent;
            SuspendLayout();
            TableLayoutPanel t = Dialogs.Table(1);
            t.Controls.Add(new Label { Text = L.T("DavHint"), AutoSize = true, MaximumSize = new Size(360, 0), Margin = new Padding(3, 0, 3, 6) });
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            foreach (string[] p in new[] { new[] { "Nextcloud", "https://" }, new[] { "iCloud", "https://caldav.icloud.com" }, new[] { "Synology", "https://nas:5001/caldav/" } })
            {
                var b = new Button { Text = p[0], AutoSize = true, MinimumSize = new Size(100, 28) };
                b.Click += (s, e) => { _address.Text = p[1]; _address.Focus(); _address.SelectionStart = _address.TextLength; };
                row.Controls.Add(b);
            }
            t.Controls.Add(row);
            t.Controls.Add(Dialogs.Caption(L.T("DavServer"))); t.Controls.Add(_address);
            t.Controls.Add(Dialogs.Caption(L.T("DavUser"))); t.Controls.Add(_user);
            t.Controls.Add(Dialogs.Caption(L.T("DavPassword"))); t.Controls.Add(_password);
            t.Controls.Add(_search); t.Controls.Add(_state); t.Controls.Add(_found);
            Controls.Add(t);
            Controls.Add(Dialogs.OkCancel(this));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
            _search.Click += (s, e) => Search();
        }

        private async void Search()
        {
            _search.Enabled = false; _state.Text = L.T("DavSearching"); _found.Items.Clear(); _collections = new List<DavCollection>();
            try
            {
                using (var client = new DavClient(_address.Text, _user.Text.Trim(), _password.Text, _trusted)) _collections = await client.Discover();
                if (IsDisposed) return;
                // Apple zeigt hier nur Erinnerungslisten aus der Zeit vor iOS 13, die mit der Erinnerungen-App nichts mehr zu tun haben.
                bool apple = Uri.TryCreate(_address.Text.Trim(), UriKind.Absolute, out Uri u) && u.Host.EndsWith("icloud.com", StringComparison.OrdinalIgnoreCase);
                if (apple) { _collections = _collections.Where(c => c.Events).ToList(); foreach (DavCollection c in _collections) c.Tasks = false; }
                _state.Text = _collections.Count > 0 && apple ? L.T("DavChoose") + " " + L.T("DavApple") : _collections.Count == 0 ? L.T("DavNothing") : L.T("DavChoose");
                foreach (DavCollection c in _collections) _found.Items.Add(c.Name + "  –  " + (c.Events && c.Tasks ? L.T("HelperCalendar") + ", " + L.T("HelperTasks") : c.Tasks ? L.T("HelperTasks") : L.T("HelperCalendar")), true);
            }
            catch (DavException ex)
            {
                if (IsDisposed) return;
                _state.Text = ex.Message;
                if (ex.Login) { _password.Focus(); _password.SelectAll(); }
                if (ex.Certificate != null && MessageForm.Ask(this, L.T("DavTitle"), L.T("DavTrustQuestion", Fingerprint(ex.Certificate)))) { _trusted = ex.Certificate; _search.Enabled = true; Search(); return; }
            }
            catch (Exception ex) when (ex is UriFormatException || ex is InvalidOperationException) { _state.Text = L.T("DavBadAddress"); }
            _search.Enabled = true;
        }

        /// <summary>Schon Verbundenes nur auffrischen, z. B. nach einem neuen App-Kennwort.</summary>
        public static void Merge(List<TaskList> lists, List<TaskList> add)
        {
            foreach (TaskList n in add)
            {
                TaskList old = lists.Find(l => l.Address == n.Address && l.User == n.User);
                if (old == null) lists.Add(n);
                else { old.Secret = n.Secret; old.Trusted = n.Trusted; old.ReadOnly = n.ReadOnly; }
            }
        }

        public static void Merge(List<CalendarSource> sources, List<CalendarSource> add)
        {
            foreach (CalendarSource n in add)
            {
                CalendarSource old = sources.Find(c => c.Kind == CalendarKind.Dav && c.Address == n.Address && c.User == n.User);
                if (old == null) sources.Add(n);
                else { old.Key = n.Key; old.Trusted = n.Trusted; }
            }
        }

        internal static string Fingerprint(string hex) { return string.Join(":", Enumerable.Range(0, hex.Length / 2).Select(i => hex.Substring(i * 2, 2))); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (DialogResult != DialogResult.OK) return;
            if (_found.CheckedIndices.Count == 0) { e.Cancel = true; if (_collections.Count == 0 && _search.Enabled) Search(); return; }
            string secret = Protector.Lock(_password.Text), user = _user.Text.Trim();
            foreach (int i in _found.CheckedIndices)
            {
                DavCollection c = _collections[i];
                if (c.Events) Calendars.Add(new CalendarSource { Kind = CalendarKind.Dav, Name = c.Name, Address = c.Address.AbsoluteUri, User = user, Key = secret, Trusted = _trusted });
                if (c.Tasks) TaskLists.Add(new TaskList { Id = Guid.NewGuid().ToString("N"), Place = TaskPlace.Dav, Name = c.Name, Address = c.Address.AbsoluteUri, User = user, Secret = secret, Trusted = _trusted, ReadOnly = !c.Writable });
            }
        }
    }
}
