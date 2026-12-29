using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Ringe, die sich selbst füllen: Meistbenutzt, Projektordner und Lesezeichen.</summary>
    internal sealed partial class DockForm
    {
        private void ShowList(string name, List<DockItem> items, string kind = null)
        {
            bool byKey = _keyboardFocus;
            Navigate(new DockItem { Kind = ItemKind.WindowList, Name = name, Data = kind, Children = items });
            if (byKey) MoveSelection(1);
        }

        /// <summary>Im Hintergrund lesen und zeigen, falls inzwischen niemand weitergegangen ist.</summary>
        private void ReadRing(Func<List<DockItem>> read, Action<List<DockItem>> show)
        {
            DockItem here = Current;
            Task<List<DockItem>> task = Task.Run(read);
            task.ContinueWith(t => Post(() =>
            {
                if (t.IsFaulted) ErrorLog.Write(t.Exception.InnerException ?? t.Exception);
                if (Visible && Current == here) show(t.IsFaulted ? new List<DockItem>() : t.Result);
            }));
        }

        private bool ActivateRing(DockItem item)
        {
            if (item.Kind == ItemKind.WindowList && item.Data as string == Projects.Action)
            {
                ReadRing(() => Projects.Ways(item.Target), ways => ShowList(item.Name, ways));
                return true;
            }
            if (item.Kind != ItemKind.System) return false;
            if (Gadgets.Of(item.Target) is Gadget gadget && gadget.Ring != null)
            {
                if (gadget.Action == Aside.Action) Aside.Ask(_workWindow);
                if (gadget.Action == Suited.Action) Suited.Ask(AppWindows.ProgramOf(_workWindow));
                if (gadget.Ready?.Invoke() == false) { RunDialog(gadget.Setup); if (gadget.Ready() == false) return true; }
                ReadRing(gadget.Ring, found => { if (found.Count == 0) Helpers.Say(gadget.Empty?.Invoke() ?? L.T("RingEmpty"), 5); else ShowList(item.Name, found, gadget.Action); });
                return true;
            }
            switch (item.Target)
            {
                case MostUsed.Action:
                    List<DockItem> most = MostUsed.Items();
                    if (most.Count == 0) ShowHint(L.T("MostUsedEmpty"), 5); else ShowList(item.Name, most, MostUsed.Action);
                    return true;
                case Projects.Action:
                    if (Projects.Folders.Count == 0) { AddProjectFolder(); return true; }
                    string[] folders = Projects.Folders.ToArray();
                    ReadRing(() => Projects.Read(folders), found => { if (found.Count == 0) ShowHint(L.T("ProjectsEmpty"), 5); else ShowList(item.Name, found); });
                    return true;
                case Bookmarks.Action:
                    bool failed = false;
                    ReadRing(() => Bookmarks.Read(out failed), found => { if (found.Count == 0) ShowHint(failed ? L.T("BookmarksFailed") : L.T("BookmarksEmpty"), 5); else ShowList(item.Name, found); });
                    return true;
                default: return false;
            }
        }

        /// <summary>Dienste und Container brauchen ein paar Sekunden, bis sie wirklich umgeschaltet sind.</summary>
        private void RefreshLater(int seconds)
        {
            DockItem here = Current;
            var timer = new System.Windows.Forms.Timer { Interval = seconds * 1000 };
            timer.Tick += (s, e) => { timer.Dispose(); if (!IsDisposed && Current == here) RefreshRing(); };
            timer.Start();
        }

        /// <summary>Denselben Ring noch einmal füllen, etwa nachdem ein Dienst umgeschaltet wurde.</summary>
        private void RefreshRing()
        {
            if (Current.Kind != ItemKind.WindowList || !(Gadgets.Of(Current.Data as string) is Gadget gadget)) return;
            DockItem here = Current;
            ReadRing(gadget.Ring, found => { if (found.Count == 0) { GoBack(); return; } here.Children = found; Rebuild(); StartAnimation(); });
        }

        private void AddProjectFolder()
        {
            RunDialog(() =>
            {
                using (var dialog = new FolderBrowserDialog { Description = L.T("ProjectsChoose"), UseDescriptionForTitle = true })
                {
                    if (dialog.ShowDialog(Visible ? this : null) != DialogResult.OK) return;
                    if (!Projects.Folders.Contains(dialog.SelectedPath, StringComparer.OrdinalIgnoreCase)) Projects.Folders.Add(dialog.SelectedPath);
                    Local.Save();
                }
            });
        }

        private void AddRingEntries(DockItem item)
        {
            if (Current.Kind == ItemKind.WindowList && Current.Data as string == MostUsed.Action)
                AddEntry(L.T("MostUsedForget"), () => { MostUsed.Forget(item); Current.Children.Remove(item); if (Current.Children.Count == 0) GoBack(); else { Rebuild(); StartAnimation(); } });
            if (Current.Kind == ItemKind.WindowList && Current.Data as string == Suited.Action) AddEntry(L.T("SuitedForget"), () => { Suited.Forget(item); Current.Children.Remove(item); if (Current.Children.Count == 0) GoBack(); else { Rebuild(); StartAnimation(); } });
            if (item.Kind != ItemKind.System) return;
            if (Gadgets.Of(item.Target)?.Setup is Action setup) AddEntry(L.T("GadgetSetup"), () => RunDialog(setup));
            if (item.Target == Suited.Action && Local.SuitedItems.Count > 0) AddEntry(L.T("MostUsedClear"), () => { Suited.Clear(); ShowHint(L.T("MostUsedCleared"), 2.5); });
            if (item.Target == MostUsed.Action && Local.ItemUses.Count > 0) AddEntry(L.T("MostUsedClear"), () => { MostUsed.Clear(); ShowHint(L.T("MostUsedCleared"), 2.5); });
            if (item.Target == Projects.Action)
            {
                AddEntry(L.T("ProjectsAdd"), AddProjectFolder);
                if (Projects.Folders.Count > 0)
                {
                    ToolStripMenuItem less = AddSubmenu(L.T("ProjectsRemove"));
                    foreach (string f in Projects.Folders) less.DropDownItems.Add(Entry(f, () => { Projects.Folders.Remove(f); Local.Save(); }));
                }
            }
            if (item.Target == Bookmarks.Action)
            {
                List<Bookmarks.Source> all = Bookmarks.Sources();
                if (all.Count == 0) return;
                ToolStripMenuItem from = AddSubmenu(L.T("BookmarksFrom"));
                foreach (Bookmarks.Source s in all) from.DropDownItems.Add(Entry(s.Name, () => Bookmarks.Hide(s, !Bookmarks.Hidden(s)), !Bookmarks.Hidden(s)));
            }
        }
    }
}
