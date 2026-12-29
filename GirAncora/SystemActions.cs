using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Aktionen von Windows, die sich als Einträge ins Dock legen lassen. Ab Werk ist keine enthalten.</summary>
    internal static class SystemActions
    {
        public const string Lock = "Lock", SignOut = "SignOut", Restart = "Restart", Shutdown = "Shutdown", VolumeUp = "VolumeUp", VolumeDown = "VolumeDown",
            Mute = "Mute", PlayPause = "PlayPause", NextTrack = "NextTrack", PreviousTrack = "PreviousTrack", RecycleBin = "RecycleBin", Screenshot = "Screenshot";

        public static readonly string[] All = { Lock, SignOut, Restart, Shutdown, VolumeUp, VolumeDown, Mute, PlayPause, NextTrack, PreviousTrack, RecycleBin, Screenshot };

        public static string Name(string action)
        {
            if (Gadgets.Of(action) is Gadget gadget) return gadget.Name();
            if (Layouts.Is(action)) return Layouts.Of(action)?.Name ?? L.T("LayoutsTitle");
            switch (action)
            {
                case Helpers.Timer: return L.T("HelperTimer");
                case Helpers.Notes: return L.T("HelperNotes");
                case Helpers.Picker: return L.T("HelperPicker");
                case Helpers.Ruler: return L.T("HelperRuler");
                case Helpers.Weather: return L.T("HelperWeather");
                case Helpers.Calendar: return L.T("HelperCalendar");
                case Helpers.Tasks: return L.T("HelperTasks");
                case Helpers.Drives: return L.T("Drives");
                case Helpers.ServerView: return L.T("ServerView");
                case Shelf.Action: return L.T("Shelf");
                case DownloadList.Action: return L.T("Downloads");
                case MostUsed.Action: return L.T("MostUsed");
                case Projects.Action: return L.T("Projects");
                case Bookmarks.Action: return L.T("Bookmarks");
                case Printers.Default: return L.T("Printer");
                case string printer when Printers.Is(printer): return Printers.NameOf(printer);
                case string count when Countdown.Is(count): return L.T("Countdown");
                case SysLoad.Action: return L.T("LoadTitle");
                case Batteries.Action: return L.T("Batteries");
                case WorldClock.Action: return L.T("WorldClock");
                case Quiet.Action: return L.T("Quiet");
                case Pomodoro.Action: return L.T("Pomodoro");
                case WindowSwap.Action: return L.T("SwapWindows");
                case ScreenDimmer.Action: return L.T("DimOthers");
                case Brightness.Action: return L.T("Brightness");
                case Lock: return L.T("SysLock");
                case SignOut: return L.T("SysSignOut");
                case Restart: return L.T("SysRestart");
                case Shutdown: return L.T("SysShutdown");
                case VolumeUp: return L.T("SysVolumeUp");
                case VolumeDown: return L.T("SysVolumeDown");
                case Mute: return L.T("SysMute");
                case PlayPause: return L.T("SysPlayPause");
                case NextTrack: return L.T("SysNextTrack");
                case PreviousTrack: return L.T("SysPreviousTrack");
                case RecycleBin: return L.T("SysRecycleBin");
                default: return L.T("SysScreenshot");
            }
        }

        public static DockItem Item(string action) { return new DockItem { Kind = ItemKind.System, Name = Name(action), Target = action }; }

        /// <summary>Beendet die Sitzung; ungespeicherte Arbeit könnte verloren gehen, deshalb immer fragen.</summary>
        public static bool NeedsQuestion(string action) { return action == SignOut || action == Restart || action == Shutdown; }

        /// <summary>Lautstärke und Medien: Das Dock bleibt danach offen, weil man meist mehrmals klickt.</summary>
        public static bool Repeats(string action) { return action.StartsWith("Volume", StringComparison.Ordinal) || action == Mute || action.EndsWith("Track", StringComparison.Ordinal) || action == PlayPause; }

        /// <summary>confirm fragt vor Abmelden, Neustart und Herunterfahren; ohne Rückfrage (Ablauf) werden diese drei nie ausgeführt.</summary>
        public static void Run(string action, Func<string, bool> confirm)
        {
            if (Policy.Current.IsOff(Policy.SystemPrefix + action)) throw new IOException(L.T("Managed"));
            if (Layouts.Is(action)) { Layouts.Apply(Layouts.Of(action) ?? throw new IOException(L.T("LayoutMissing")), true, null); return; } // aus einem Ablauf
            if (Helpers.Has(action)) { Helpers.Open(action); return; }
            if (action.StartsWith(WindowsSettings.Prefix, StringComparison.Ordinal)) { Open("ms-settings:" + action.Substring(WindowsSettings.Prefix.Length)); return; }
            if (NeedsQuestion(action) && (confirm == null || !confirm(action))) return;
            switch (action)
            {
                case Lock: Native.LockWorkStation(); break;
                case SignOut: Tool("shutdown.exe", "/l"); break;
                case Restart: Tool("shutdown.exe", "/r /t 0"); break;
                case Shutdown: Tool("shutdown.exe", "/s /t 0"); break;
                case VolumeUp: Key(0xAF); break;
                case VolumeDown: Key(0xAE); break;
                case Mute: Key(0xAD); break;
                case PlayPause: Key(0xB3); break;
                case NextTrack: Key(0xB0); break;
                case PreviousTrack: Key(0xB1); break;
                case RecycleBin: Open("shell:RecycleBinFolder"); break;
                case Screenshot: Snip(); break;
            }
        }

        private static void Snip()
        {
            // Ausschneiden mit Rahmen gibt es ab Windows 10 1809; davor und auf manchen Servern nur das Programm.
            if (Environment.OSVersion.Version.Build >= 17763)
                try { Open("ms-screenclip:"); return; }
                catch (System.ComponentModel.Win32Exception) { }
            string tool = Path.Combine(Environment.SystemDirectory, "SnippingTool.exe");
            if (File.Exists(tool)) Open(tool);
        }

        public static void EmptyRecycleBin(IntPtr owner) { Native.SHEmptyRecycleBin(owner, null, 0); } // Windows fragt selbst nach

        private static void Open(string target) { using (Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })) { } }
        private static void Tool(string file, string args) { using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, file), args) { UseShellExecute = false, CreateNoWindow = true })) { } }
        private static void Key(byte key) { Native.keybd_event(key, 0, 1, IntPtr.Zero); Native.keybd_event(key, 0, 3, IntPtr.Zero); }
    }

    /// <summary>Auswahl der Systemaktionen, die ins Dock sollen.</summary>
    internal sealed class SystemActionsForm : Form
    {
        private readonly CheckedListBox _list = new CheckedListBox { Width = 380, Height = 268, CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly List<string> _actions;
        private readonly Dictionary<string, CheckBox> _boxes;
        public List<DockItem> Chosen => _boxes != null ? _actions.Where(a => _boxes.TryGetValue(a, out CheckBox b) && b.Checked).Select(SystemActions.Item).ToList() : _list.CheckedIndices.Cast<int>().Select(i => SystemActions.Item(_actions[i])).ToList();

        /// <summary>Mini-Helfer nach Aufgabe geordnet; was hier fehlt, käme unter die letzte Gruppe.</summary>
        private static (string Title, string[] Actions)[] Groups()
        {
            return new[]
            {
                (L.T("GroupTime"), new[] { Helpers.Timer, Helpers.Calendar, Helpers.Tasks, Countdown.Empty, WorldClock.Action, Pomodoro.Action, Quiet.Action }),
                (L.T("GroupFiles"), new[] { Helpers.Notes, Shelf.Action, DownloadList.Action, Projects.Action, Bookmarks.Action, MostUsed.Action, Printers.Default, Helpers.Drives }),
                (L.T("GroupScreen"), new[] { Helpers.Picker, Helpers.Ruler, WindowSwap.Action, ScreenDimmer.Action, Brightness.Action }),
                (L.T("GroupDisplays"), new[] { Helpers.Weather, SysLoad.Action, Batteries.Action, Helpers.ServerView }),
                (L.T("GroupTech"), new string[0]),
                (L.T("GroupTools"), new string[0]),
                (L.T("GroupDay"), new string[0]),
                (L.T("GroupPresent"), new string[0])
            };
        }

        private Control GroupedList()
        {
            var page = new Panel { Width = 400, Height = 400, AutoScroll = true };
            var rows = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Location = System.Drawing.Point.Empty };
            (string Title, string[] Actions)[] groups = Groups().Select((g, i) => (g.Item1, g.Item2.Concat(Gadgets.All.Where(x => x.Group == i).Select(x => x.Action)).ToArray())).ToArray();
            var placed = new HashSet<string>(groups.SelectMany(g => g.Actions));
            foreach ((string title, string[] actions) in groups)
            {
                List<string> here = _actions.Where(a => actions.Contains(a) || title == groups[^1].Title && !placed.Contains(a)).OrderBy(a => { int i = Array.IndexOf(actions, a); return i < 0 ? 99 : i; }).ToList();
                if (here.Count == 0) continue;
                rows.Controls.Add(Dialogs.Heading(title));
                foreach (string a in here) rows.Controls.Add(_boxes[a] = new Toggle { Text = SystemActions.Name(a), AutoSize = true, Margin = new Padding(6, 2, 3, 2) });
            }
            page.Controls.Add(rows);
            return page;
        }


        public SystemActionsForm(ICollection<string> existing, bool helpers = false)
        {
            Dialogs.Setup(this, helpers ? L.T("HelpersTitle") : L.T("SystemTitle"));
            SuspendLayout();
            _actions = (helpers ? Helpers.All : SystemActions.All).Where(a => !existing.Contains(a) && !Policy.Current.IsOff(Policy.SystemPrefix + a) && !Features.Hides(new DockItem { Kind = ItemKind.System, Target = a }) && !(a == Helpers.Weather && Policy.Current.IsOff(Policy.Weather)) && !(a == Helpers.Calendar && Policy.Current.IsOff(Policy.Calendar)) && !(a == Helpers.Tasks && Policy.Current.IsOff(Policy.Tasks))).ToList();
            if (helpers) _boxes = new Dictionary<string, CheckBox>();
            else foreach (string action in _actions) _list.Items.Add(SystemActions.Name(action));
            TableLayoutPanel table = Dialogs.Table(1);
            table.Controls.Add(new Label { Text = helpers ? L.T("HelpersHint") : L.T("SystemHint"), AutoSize = true, MaximumSize = new System.Drawing.Size(380, 0), Margin = new Padding(3, 2, 3, 8) });
            table.Controls.Add(helpers ? GroupedList() : _list);
            Controls.Add(table);
            Controls.Add(Dialogs.OkCancel(this, L.T("Add")));
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ThemedControls.Apply(this);
            ResumeLayout(true);
        }
    }
}
