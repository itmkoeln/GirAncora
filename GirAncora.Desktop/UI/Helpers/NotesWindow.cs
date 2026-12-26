using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class NotesWindow : Window
    {
        public NotesWindow(App app)
        {
            Title = "GirAncora — " + L.T("HelperNotes");
            Width = 540;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var list = new ListBox { Width = 180 };
            var editor = new TextBox { AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
            var placeBox = new ComboBox { ItemsSource = new[] { GirAncora.NotePlace.Local, GirAncora.NotePlace.Shared, GirAncora.NotePlace.Cloud }, Width = 120 };

            void Refresh() => list.ItemsSource = NoteService.Notes.Select(n => string.IsNullOrWhiteSpace(n.Text) ? "(Empty)" : n.Text.Split('\n')[0]).ToList();

            list.SelectionChanged += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < NoteService.Notes.Count)
                {
                    Note n = NoteService.Notes[list.SelectedIndex];
                    editor.Text = n.Text;
                    placeBox.SelectedItem = n.Place;
                }
            };

            editor.TextChanged += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < NoteService.Notes.Count)
                {
                    NoteService.Notes[list.SelectedIndex].Text = editor.Text ?? "";
                    NoteService.Save();
                }
            };

            placeBox.SelectionChanged += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < NoteService.Notes.Count && placeBox.SelectedItem is GirAncora.NotePlace p)
                {
                    NoteService.Notes[list.SelectedIndex].Place = p;
                    NoteService.Save();
                }
            };

            var addBtn = new Button { Content = "+ Note" };
            addBtn.Click += (_, _) => { NoteService.AddNote(""); Refresh(); list.SelectedIndex = 0; };

            var delBtn = new Button { Content = "Delete" };
            delBtn.Click += (_, _) =>
            {
                if (list.SelectedIndex >= 0 && list.SelectedIndex < NoteService.Notes.Count)
                {
                    NoteService.RemoveNote(NoteService.Notes[list.SelectedIndex]);
                    Refresh();
                }
            };

            var syncBtn = new Button { Content = "Sync Nextcloud" };
            syncBtn.Click += async (_, _) => { await NoteService.SyncNextcloudAsync(app.Platform); Refresh(); };

            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8) };
            bar.Children.Add(addBtn);
            bar.Children.Add(delBtn);
            bar.Children.Add(placeBox);
            bar.Children.Add(syncBtn);

            var grid = new DockPanel();
            DockPanel.SetDock(bar, Dock.Top);
            DockPanel.SetDock(list, Dock.Left);
            grid.Children.Add(bar);
            grid.Children.Add(list);
            grid.Children.Add(editor);
            Content = grid;
            Refresh();
            if (NoteService.Notes.Count > 0) list.SelectedIndex = 0;
        }
    }
}
