using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Ablagefach, Downloads und Drucker im Dock, Dateien hinausziehen, Symbole nur bei Bedarf.</summary>
    internal sealed partial class DockForm
    {
        private const string ShelfList = "shelf", DownloadRing = "downloads";
        private bool InShelf => Current.Kind == ItemKind.InfoList && Current.Data as string == ShelfList;

        private void OpenShelf()
        {
            if (SharedShelf.Folder == null) { ShowShelf(); return; }
            DockItem here = Current;
            bool shown = false;
            void Once() { if (shown || IsDisposed || !Visible || Current != here) return; shown = true; ShowShelf(); }
            SharedShelf.Refresh(true, Once);
            Task.Delay(1500).ContinueWith(_ => Post(Once)); // ein schlafendes Netzlaufwerk soll das Fach nicht aufhalten
        }

        private void ShowShelf()
        {
            List<DockItem> items = Shelf.Files().Select(Shelf.Item).ToList();
            if (items.Count == 0) { ShowHint(L.T("ShelfEmpty"), 4); return; }
            ShowRing(items, L.T("Shelf"), ShelfList);
        }

        private void ShowRing(List<DockItem> items, string name, string kind)
        {
            bool byKey = _keyboardFocus;
            var list = new DockItem { Kind = ItemKind.InfoList, Name = name, Data = kind };
            list.Children.AddRange(items);
            Navigate(list);
            if (byKey) MoveSelection(1);
        }

        private void OpenDownloads()
        {
            DockItem here = Current;
            Task.Run(() =>
            {
                List<DockItem> items;
                try { items = DownloadList.Read(); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { ErrorLog.Write(ex); items = new List<DockItem>(); }
                Post(() =>
                {
                    if (!Visible || Current != here) return;
                    if (items.Count == 0) { ShowHint(L.T("DownloadsEmpty"), 3); return; }
                    ShowRing(items, L.T("Downloads"), DownloadRing);
                });
            });
        }

        /// <summary>false, wenn es kein Eintrag von hier ist.</summary>
        private bool ActivateFileTool(DockItem item)
        {
            if (item.Kind != ItemKind.System) return false;
            if (item.Target == Shelf.Action) { OpenShelf(); return true; }
            if (item.Target == DownloadList.Action) { OpenDownloads(); return true; }
            if (!Printers.Is(item)) return false;
            Task.Run(() => Printers.OpenQueue(item.Target, ShowError));
            AfterLaunch(null);
            return true;
        }

        private static bool TakesFilesHere(DockItem item) { return item.Kind == ItemKind.System && (item.Target == Shelf.Action || Printers.Is(item) || Gadgets.Of(item.Target)?.Take != null); }

        private bool GiveToFileTool(DockItem taker, string[] files)
        {
            if (taker.Kind != ItemKind.System) return false;
            if (taker.Target == Shelf.Action)
            {
                if (SharedShelf.Folder != null)
                {
                    ShowHint(L.T("ShelfCopying"), 3);
                    SharedShelf.Add(files, wrong =>
                    {
                        if (wrong != null) { Shelf.Add(files); Quiet.Notice(L.T("Shelf"), L.T("ShelfOnlyHere") + " " + wrong, null, true); }
                        else if (!IsDisposed) ShowHint(files.Length == 1 ? L.T("ShelfTookOne", Path.GetFileName(files[0].TrimEnd('\\'))) : L.T("ShelfTook", files.Length), 2.5);
                    });
                    return true;
                }
                Shelf.Add(files);
                ShowHint(files.Length == 1 ? L.T("ShelfTookOne", Path.GetFileName(files[0].TrimEnd('\\'))) : L.T("ShelfTook", files.Length), 2.5);
                return true;
            }
            if (Gadgets.Of(taker.Target)?.Take is Action<string[]> take) { take(files); return true; }
            if (!Printers.Is(taker)) return false;
            ShowHint(L.T("Printing"), 3);
            Printers.Print(taker.Target, files, ShowError, n => Post(() => ShowHint(L.T("PrintSent", n), 3)));
            return true;
        }

        private void AddFileToolEntries(DockItem item)
        {
            if (InShelf)
            {
                AddEntry(L.T("ShelfRemove"), () => { if (SharedShelf.Has(item.Target) && !SureShared(1)) return; Shelf.Remove(item.Target); Current.Children.Remove(item); if (Current.Children.Count == 0) GoBack(); else { Rebuild(); StartAnimation(); } });
                AddEntry(L.T("ShelfCopyAll"), CopyShelf);
                AddEntry(L.T("ShelfClear"), ClearShelf);
            }
            if (item.Kind == ItemKind.LiveFolder && Features.On(Features.FileTools)) AddEntry(L.T("SpaceMenu"), () => SpaceForm.Open(item.ExpandedTarget));
            if (item.Kind != ItemKind.System) return;
            if (item.Target == Shelf.Action && Shelf.Count > 0) { AddEntry(L.T("ShelfCopyAll"), CopyShelf); AddEntry(L.T("ShelfClear"), ClearShelf); }
            if (item.Target == DownloadList.Action) AddEntry(L.T("DownloadsFolder"), () => { Launcher.Start(new DockItem { Name = L.T("Downloads"), Target = DownloadList.Folder }, false, ShowError); AfterLaunch(null); });
            if (!Printers.Is(item) || IsManaged(item) || !InDock(item)) return;
            ToolStripMenuItem which = AddSubmenu(L.T("PrinterChoose"));
            void Choose(string text, string target, string name) => which.DropDownItems.Add(Entry(text, () => { bool own = item.Name != SystemActions.Name(item.Target); item.Target = target; if (!own) item.Name = name; SaveConfig(); Render(); }, item.Target == target));
            Choose(L.T("PrinterDefault"), Printers.Default, L.T("Printer"));
            foreach (string p in Printers.Installed().Take(40)) Choose(p, Printers.Prefix + p, p);
        }

        private void CopyShelf()
        {
            List<string> files = Shelf.Files();
            if (files.Count == 0) return;
            var list = new System.Collections.Specialized.StringCollection();
            list.AddRange(files.ToArray());
            try { Clipboard.SetFileDropList(list); ShowHint(L.T("ShelfCopied", files.Count), 3); }
            catch (System.Runtime.InteropServices.ExternalException) { }
        }

        /// <summary>In der gemeinsamen Ablage liegen Kopien; ihr Löschen trifft alle PCs.</summary>
        private bool SureShared(int count)
        {
            int answer = -1;
            RunDialog(() => answer = ChoiceForm.Ask(Visible ? this : null, L.T("Shelf"), count == 1 ? L.T("ShelfSureOne") : L.T("ShelfSure", count), L.T("Remove"), L.T("Cancel")));
            return answer == 0;
        }

        private void ClearShelf() { if (SharedShelf.Known.Count > 0 && !SureShared(SharedShelf.Known.Count)) return; Shelf.Clear(); if (InShelf) GoBack(); else Render(); }

        /// <summary>Dateien aus Ablagefach, Downloads und Ordnern lassen sich in andere Programme ziehen.</summary>
        private string FileOf(DockItem item)
        {
            if (!InLiveFolder && !(Current.Kind == ItemKind.InfoList && Current.Data is string)) return null;
            return item.Kind == ItemKind.LiveFolder || item.Kind == ItemKind.Shortcut && !item.IsUrl ? item.ExpandedTarget : null;
        }

        private Cell _outgoing; // eigenes Symbol, das gerade außerhalb unterwegs ist

        /// <summary>Was ein Symbol außerhalb des Docks ist: die Datei, der Ordner oder die Verknüpfung dahinter; null, wenn es dort nichts gibt (Store-Apps, Systemaktionen).</summary>
        private DataObject OutgoingData(DockItem item)
        {
            if (item.Kind != ItemKind.Shortcut && item.Kind != ItemKind.LiveFolder) return null;
            string file = item.ExpandedTarget;
            var data = new DataObject();
            if (item.IsUrl)
            {
                data.SetText(file);
                try
                {
                    string folder = Path.Combine(Path.GetTempPath(), "GirAncora");
                    Directory.CreateDirectory(folder);
                    string name = new string(item.Name.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).Take(80).ToArray()).Trim(' ', '.');
                    File.WriteAllText(file = Path.Combine(folder, (name.Length == 0 ? "Link" : name) + ".url"), "[InternetShortcut]\r\nURL=" + new string(item.ExpandedTarget.Where(c => !char.IsControl(c)).ToArray()) + "\r\n");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return data; }
            }
            else if (!Path.IsPathRooted(file) || !Paths.ExistsOrNetwork(file)) return null;
            data.SetData(DataFormats.FileDrop, new[] { file });
            // Programme als Verknüpfung ablegen, alles andere als Kopie. Verschieben gibt es nicht: Das Original bleibt, wo es ist.
            data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(Path.GetExtension(file).Equals(".exe", StringComparison.OrdinalIgnoreCase) ? 4 : 1)));
            return data;
        }

        private void DragItemOut(Cell cell, DataObject data)
        {
            CancelDrag();
            Capture = false;
            _outgoing = cell;
            Render();
            try { DoDragDrop(data, DragDropEffects.Copy | DragDropEffects.Link); }
            catch (System.Runtime.InteropServices.ExternalException ex) { Debug.WriteLine(ex.Message); }
            if (IsDisposed) return;
            _outgoing = null;
            CancelDrag();
            Render();
            StartAnimation();
        }

        private void DragOut(string file)
        {
            DockItem from = Current;
            CancelDrag();
            Capture = false;
            DragDropEffects done = DoDragDrop(new DataObject(DataFormats.FileDrop, new[] { file }), DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
            if (IsDisposed) return;
            if (done != DragDropEffects.None && from == Current && InShelf && !Paths.ExistsOrNetwork(file)) // verschoben: hat seinen Platz gefunden
            {
                Shelf.Remove(file);
                Current.Children.RemoveAll(c => c.Target == file);
                if (Current.Children.Count == 0) { GoBack(); return; }
                Rebuild();
            }
            StartAnimation();
        }

        private void EditCountdown(DockItem item)
        {
            if (IsManaged(item)) return;
            bool ok = false;
            RunDialog(() => { using (var form = new CountdownForm(item)) { ok = form.ShowDialog(Visible ? this : null) == DialogResult.OK; if (ok) { item.Name = form.ItemName; item.Target = form.Target; } } });
            if (!ok) return;
            SaveConfig();
            Render();
        }

        // ------------------------------------------------------------------ Symbole nur bei Bedarf

        private void ItemRulesChanged() { Post(() => { if (Visible && !_dragging && !Searching && !InLiveFolder) { Rebuild(); StartAnimation(); } }); }

        private void EditItemRules(DockItem item)
        {
            bool ok = false;
            RunDialog(() => { using (var form = new ItemRulesForm(item)) ok = form.ShowDialog(Visible ? this : null) == DialogResult.OK; });
            if (!ok) return;
            SaveConfig();
            ItemRules.Refresh?.Invoke();
        }

        /// <summary>Was gerade nicht zu sehen ist, muss trotzdem erreichbar bleiben.</summary>
        private void AddHiddenItemEntries()
        {
            List<DockItem> hidden = AllItems(Root).Where(ItemRules.Hides).ToList();
            if (hidden.Count == 0) return;
            ToolStripMenuItem menu = AddSubmenu(L.T("ItemsHidden", hidden.Count));
            foreach (DockItem i in hidden.Take(40)) menu.DropDownItems.Add(Entry(i.Name, () => EditItemRules(i)));
        }

        // ------------------------------------------------------------------ Ablauf beim Einstecken

        private void AddArrivalEntries(Volume v)
        {
            if (!v.CanEject || Managed) return;
            int days = Drives.RuleOf(v.Id, S)?.BackupDays ?? 0;
            ToolStripMenuItem backup = AddSubmenu(L.T("BackupRemind"));
            foreach (int n in new[] { 0, 3, 7, 14, 30 }) backup.DropDownItems.Add(Entry(n == 0 ? L.T("Never") : L.T("BackupAfter", n), () => { Drives.Change(S, v, r => r.BackupDays = n); SaveConfig(); }, days == n));
            List<DockItem> all = _config.Roots.SelectMany(AllItems).Where(i => i.Kind == ItemKind.Sequence).ToList();
            if (all.Count == 0) return;
            string now = Drives.RuleOf(v.Id, S)?.Run;
            ToolStripMenuItem menu = AddSubmenu(L.T("DriveRun"));
            menu.DropDownItems.Add(Entry(L.T("DriveRunNone"), () => { Drives.Change(S, v, r => r.Run = null); SaveConfig(); }, now == null));
            foreach (DockItem i in all)
                menu.DropDownItems.Add(Entry(i.Name, () => { i.Uid = i.Uid ?? Guid.NewGuid().ToString("N").Substring(0, 10); Drives.Change(S, v, r => r.Run = i.Uid); SaveConfig(); }, now != null && now == i.Uid));
        }

        /// <summary>Von TrayApp, einmal je eingestecktem Laufwerk.</summary>
        public void RunOnArrival(string volume)
        {
            string uid = Drives.RuleOf(volume, S)?.Run;
            DockItem item = uid == null ? null : _config.Roots.SelectMany(AllItems).FirstOrDefault(i => i.Uid == uid && i.Kind == ItemKind.Sequence);
            if (item != null && !_runner.Running) StartAll(item.Children, !item.StartAgain, item.Name);
        }
    }
}
