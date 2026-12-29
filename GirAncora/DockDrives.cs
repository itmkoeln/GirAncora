using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Laufwerke im Dock: Ring, eingesteckte USB-Laufwerke, angeheftete Laufwerke.</summary>
    internal sealed partial class DockForm
    {
        private const string DriveList = "drives", DriveListAll = "drives+", DriveMore = "drives?";
        private const int ArriveMs = 3600;
        private readonly Dictionary<string, DockItem> _guests = new Dictionary<string, DockItem>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, long> _arrived = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private bool _driveDialog;

        private static bool DrivesOn => Features.On(Features.Drives);
        private bool InDriveList => Current.Kind == ItemKind.InfoList && (Current.Data as string == DriveList || Current.Data as string == DriveListAll);

        /// <summary>Zeigt dieses Dock gerade die eingesteckten Laufwerke?</summary>
        private bool TakesGuests
        {
            get
            {
                if (!DrivesOn || !S.UsbAppears || _path.Count > 1 || Searching) return false;
                string wanted = S.UsbDock ?? "";
                return _dockId == (_config.DockIds().Contains(wanted) ? wanted : _config.DefaultId);
            }
        }

        private bool NeedsDrives => DrivesOn && (S.UsbAppears || InDriveList || _cells.Any(c => Drives.Is(c.Item) || c.Item.Kind == ItemKind.System && c.Item.Target == Drives.Ring || c.Item.Kind == ItemKind.Group && AllItems(c.Item).Any(Drives.Is)));

        /// <summary>Eingesteckte Laufwerke, die hier noch nicht angeheftet sind.</summary>
        private List<DockItem> Guests()
        {
            if (!TakesGuests) return new List<DockItem>();
            var pinned = new HashSet<string>(AllItems(Root).Where(Drives.Is).Select(i => i.Target), StringComparer.OrdinalIgnoreCase);
            return DriveWatch.Now.Where(v => Drives.Pops(v, S) && !pinned.Contains(Drives.Prefix + v.Id)).Select(v =>
            {
                if (!_guests.TryGetValue(v.Id, out DockItem item)) _guests[v.Id] = item = Drives.Item(v);
                item.Name = Drives.Name(v);
                return item;
            }).ToList();
        }

        private bool IsGuestDrive(DockItem item) { return _guests.ContainsValue(item); }

        /// <summary>Was die aktuelle Ansicht zeigt: ohne abgeschaltete Funktionen, dazu die eingesteckten Laufwerke.</summary>
        private IEnumerable<DockItem> VisibleChildren() { return Current.Children.Where(c => !Features.Hides(c) && !ItemRules.Hides(c) && !GuestMode.Hides(c, _path.Count == 1)).Concat(GuestMode.On ? new List<DockItem>() : Guests()); }

        /// <summary>Platz in der gespeicherten Liste zu einem Platz im Ring; beide unterscheiden sich, wenn etwas ausgeblendet oder zu Gast ist.</summary>
        private int ListIndex(int cell)
        {
            if (cell < 0) return -1;
            for (int i = cell; i < _cells.Count; i++) { int at = Current.Children.IndexOf(_cells[i].Item); if (at >= 0) return at; }
            return Current.Children.Count;
        }

        private List<DockItem> DriveItems(bool all)
        {
            List<Volume> shown = DriveWatch.Now.Where(v => Drives.Shown(v, S)).ToList(), hidden = DriveWatch.Now.Where(v => !Drives.Shown(v, S) && !Drives.Forbidden(v, S)).ToList();
            List<DockItem> items = (all ? shown.Concat(hidden) : shown).Select(Drives.Item).ToList();
            if (!all && hidden.Count > 0) items.Add(new DockItem { Kind = ItemKind.Info, Data = DriveMore, Name = L.T("DrivesHidden", hidden.Count) });
            return items;
        }

        private void OpenDrives()
        {
            bool byKey = _keyboardFocus;
            void Show2()
            {
                List<DockItem> items = DriveItems(false);
                if (items.Count == 0) { ShowHint(L.T("DrivesNone"), 3); return; }
                var list = new DockItem { Kind = ItemKind.InfoList, Name = L.T("Drives"), Data = DriveList };
                list.Children.AddRange(items);
                Navigate(list);
                if (byKey) MoveSelection(1);
            }
            if (DriveWatch.Ready) { DriveWatch.Want(); Show2(); return; }
            ShowHint(L.T("DrivesLooking"), 4);
            DockItem here = Current;
            Task.Run(() => { try { DriveWatch.Look(); } catch (Exception ex) { ErrorLog.Write(ex); } Post(() => { _hint = null; if (Visible && Current == here) Show2(); }); });
        }

        private void ShowHiddenDrives() { Current.Data = DriveListAll; Current.Children = DriveItems(true); Rebuild(); StartAnimation(); }

        private void Post(Action action)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(action); }
            catch (InvalidOperationException) { } // das Dock schließt gerade
        }

        /// <summary>Beide Meldungen kommen aus einem Hintergrund-Thread.</summary>
        private void DrivesChanged() { Post(UpdateDrives); }
        private void DriveArrived(string id) { Post(() => { _arrived[id] = _clock.ElapsedMilliseconds; if (Visible && UseAnimation) StartAnimation(); }); }

        private void UpdateDrives()
        {
            foreach (DockItem i in AllItems(Root).Where(Drives.Is)) if (Drives.Of(i) is Volume v) i.Name = Drives.Name(v);
            foreach (string gone in _guests.Keys.Where(k => DriveWatch.Find(k) == null).ToList()) _guests.Remove(gone);
            if (!Visible || _dragging || Searching) return;
            // Der Ordner eines Laufwerks, das es nicht mehr gibt, führt ins Leere.
            int lost = _path.FindIndex(p => p.Kind == ItemKind.LiveFolder && p.Data is string id && !(DriveWatch.Find(id)?.Ready ?? false));
            if (lost > 0) { _path.RemoveRange(lost, _path.Count - lost); AfterNavigate(); return; }
            if (InDriveList)
            {
                List<DockItem> items = DriveItems(Current.Data as string == DriveListAll);
                if (!items.Select(i => i.Target).SequenceEqual(Current.Children.Select(i => i.Target))) { Current.Children = items; Rebuild(); StartAnimation(); return; }
                for (int i = 0; i < items.Count; i++) Current.Children[i].Name = items[i].Name;
            }
            else if (_path.Count == 1 && !VisibleChildren().SequenceEqual(_cells.Select(c => c.Item))) { Rebuild(); StartAnimation(); return; }
            if (!_anim.Enabled) Render();
        }

        private void OpenDrive(DockItem item, DriveClick how)
        {
            Volume v = Drives.Of(item);
            if (v == null) { ShowHint(L.T("DriveAway"), 3); return; }
            if (!v.Ready) { if (v.Kind == VolumeKind.Network) ReconnectDrive(v, how); else ShowHint(L.T("DriveEmpty"), 3); return; }
            if (how == DriveClick.Ring) { Navigate(new DockItem { Kind = ItemKind.LiveFolder, Name = item.Name, Target = v.Root, Data = v.Id }); return; }
            GoBackTo(item);
            Launcher.Start(new DockItem { Name = item.Name, Target = v.Root }, false, ShowError);
            AfterLaunch(null);
        }

        private void ReconnectDrive(Volume v, DriveClick? open)
        {
            ShowHint(L.T("DriveConnecting"), 20);
            IntPtr owner = Handle;
            var thread = new Thread(() =>
            {
                string error = Drives.Reconnect(v, owner);
                DriveWatch.Touch();
                Post(() =>
                {
                    ShowHint(error == null ? L.T("DriveConnected", Drives.Name(v)) : error, error == null ? 2 : 5);
                    if (error == null && open != null) Launcher.Start(new DockItem { Name = v.Remote, Target = v.Root }, false, ShowError);
                });
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private async void EjectDrive(Volume v)
        {
            string name = Drives.Name(v);
            int inside = _path.FindIndex(p => p.Kind == ItemKind.LiveFolder && p.Data as string == v.Id);
            if (inside > 0) { _path.RemoveRange(inside, _path.Count - inside); AfterNavigate(); }
            while (true)
            {
                ShowHint(L.T("DriveEjecting"), 20);
                string blocker = await Task.Run(() => { try { return Drives.Eject(v); } catch (Exception ex) { ErrorLog.Write(ex); return ""; } });
                if (IsDisposed) return;
                DriveWatch.Touch();
                if (blocker == null) { ShowHint(L.T("DriveSafe", name), 5); Announce(L.T("DriveSafe", name)); return; }
                _hint = null;
                if (_driveDialog) return;
                int answer = -1;
                _driveDialog = true;
                RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, L.T("DriveBusy", name), blocker.Length > 0 ? L.T("DriveBlockedBy", blocker) : L.T("DriveBlocked"), L.T("DriveRetry"), L.T("Close")));
                _driveDialog = false;
                if (answer != 0) { Render(); return; }
            }
        }

        private void AddDriveEntries(DockItem item)
        {
            Volume v = Drives.Of(item);
            bool pinned = InDock(item);
            AddEntry(L.T("Open"), () => OpenDrive(item, S.DriveClick));
            if (v != null && v.Ready) AddEntry(S.DriveClick == DriveClick.Ring ? L.T("ShowInExplorer") : L.T("AgendaAsRing"), () => OpenDrive(item, S.DriveClick == DriveClick.Ring ? DriveClick.Explorer : DriveClick.Ring));
            if (v != null && v.CanEject) AddEntry(L.T("DriveEject"), () => EjectDrive(v));
            if (v != null && v.Ready && Features.On(Features.FileTools)) AddEntry(L.T("SpaceMenu"), () => SpaceForm.Open(v.Root));
            if (v != null) AddArrivalEntries(v);
            if (v != null && v.Kind == VolumeKind.Network && !v.Ready) AddEntry(L.T("DriveReconnect"), () => ReconnectDrive(v, null));
            _menu.Items.Add(new ToolStripSeparator());
            if (v != null) AddEntry(L.T("DriveRename"), () => RenameDrive(v));
            if (!pinned && v != null)
            {
                if (Policy.Current.OwnDocks && !Policy.Current.IsOff(Policy.CustomItems)) AddEntry(L.T("DrivePin"), () => PinDrive(v));
                bool shown = Drives.Shown(v, S);
                AddEntry(shown ? L.T("DriveHide") : L.T("DriveUnhide"), () => { Drives.Change(S, v, r => r.Show = shown ? DriveShow.No : Drives.HiddenByKind(v, S) ? DriveShow.Yes : DriveShow.Auto); SaveConfig(); Group?.Each(d => d.UpdateDrives()); UpdateDrives(); });
            }
            AddEntry(L.T("DrivesSettings"), () => SettingsPageRequested?.Invoke(L.T("Drives")));
            if (!pinned || IsManaged(item)) return;
            _menu.Items.Add(new ToolStripSeparator());
            AddEntry(L.T("ChangeIcon"), () => ChangeIcon(item));
            AddEntry(L.T("Remove"), () => Remove(item));
        }

        private void RenameDrive(Volume v)
        {
            string name = null, now = Drives.RuleOf(v.Id, S)?.Name ?? (v.Label.Length > 0 ? v.Label : "");
            RunDialog(() => name = NameForm.Ask(this, L.T("DriveRename"), now.Length > 0 ? now : Drives.KindName(v.Kind)));
            if (name == null) return;
            Drives.Change(S, v, r => r.Name = name == v.Label ? null : name);
            UpdateDrives();
            SaveConfig();
        }

        /// <summary>Ins Dock, das gerade zu sehen ist; aus dem Ring heraus geht es dafür zurück.</summary>
        private void PinDrive(Volume v)
        {
            DockItem item = Drives.Item(v);
            if (Managed) { _config.Root.Children.Add(item); SaveConfig(); ShowHint(L.T("DrivePinned", _config.MainName), 2.5); return; }
            _path.RemoveRange(1, _path.Count - 1);
            AfterNavigate();
            AddItems(new List<DockItem> { item });
        }

        /// <summary>Belegter Platz als Bogen um das Symbol; unter der Warngrenze rot und kräftiger.</summary>
        private void DrawFreeSpace(Graphics g, Volume v, RectangleF box, float opacity)
        {
            bool low = v.FreeShare * 100 < S.DriveWarn;
            float line = Math.Max(2.2f, box.Width * (low ? 0.075f : 0.055f)), used = 360 * (float)Math.Max(0.01, 1 - v.FreeShare);
            RectangleF ring = RectangleF.Inflate(box, -line / 2, -line / 2);
            Color color = _colors.HighContrast ? _colors.Accent : low ? Contrast.Ensure(Color.FromArgb(0xD1, 0x34, 0x38), _colors.Back, _colors.Text, 3) : _colors.Accent;
            using (var track = new Pen(Color.FromArgb((int)(60 * opacity), TextColor), line)) g.DrawEllipse(track, ring);
            using (var pen = new Pen(Color.FromArgb((int)(255 * opacity), color), line) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, ring, -90, used);
        }

        /// <summary>Eben eingesteckt: ein paar Wellen in Akzentfarbe.</summary>
        private void DrawArrival(Graphics g, Cell c, float size)
        {
            if (!UseAnimation || !Drives.Is(c.Item) || !_arrived.TryGetValue(c.Item.Target.Substring(Drives.Prefix.Length), out long since)) return;
            float t = (_clock.ElapsedMilliseconds - since) / 1200f;
            if (t >= ArriveMs / 1200f) return;
            t -= (float)Math.Floor(t);
            float r = size * (0.5f + 0.35f * t);
            using (var pen = new Pen(Accent((int)(220 * (1 - t) * _contentOpacity)), 3 * _scale)) InsideDisc(g, () => g.DrawEllipse(pen, c.Pos.X - r, c.Pos.Y - r, r * 2, r * 2));
        }

        private bool Arriving => _arrived.Values.Any(t => _clock.ElapsedMilliseconds - t < ArriveMs);

        /// <summary>Beschriftung unter der Maus: bei Laufwerken mit freiem Platz.</summary>
        private static string LabelOf(DockItem item, bool hot)
        {
            if (hot && DisplayLabel(item) is string live) return live;
            if (!hot || !Drives.Is(item)) return item.Name;
            string state = Drives.State(Drives.Of(item));
            return state.Length == 0 ? item.Name : item.Name + "  ·  " + state;
        }

        /// <summary>Einmal nach Einrichtung oder Update: neu die Liste der Funktionen, nach einem Update die Tour durch die neuen Themen.</summary>
        public void AskFeatures() { bool first = string.IsNullOrEmpty(Local.FeaturesSeen); AskFeatures(!first || Features.Optional.Any(f => Features.IsOff(S, f)), first); }
        internal void AskFeatures(bool tour, bool first = false)
        {
            bool ok = false;
            RunDialog(() =>
            {
                using (Form form = tour ? new ThemeTour(_config, first) : new FeaturesForm(_config))
                {
                    form.Load += (s, e) => PlaceBeside(form);
                    ok = form.ShowDialog(Visible ? this : null) == DialogResult.OK;
                }
            });
            Local.FeaturesSeen = Features.Edition;
            Local.Save();
            if (!ok) return;
            SaveConfig();
            Replaced?.Invoke(); // Menüs, Tasten und alle Docks neu
        }
    }
}
