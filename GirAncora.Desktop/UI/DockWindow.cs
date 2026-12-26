using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;
using GirAncora.Desktop.UI.Dialogs;
using GirAncora.Platform;

namespace GirAncora.Desktop.UI
{
    /// <summary>Rahmenloses, transparentes Dock-Fenster mit Inline-Suche, Drag&Drop und Kontextmenü.</summary>
    public sealed class DockWindow : Window
    {
        private readonly App _app;
        private readonly DockCanvasControl _canvas;
        private readonly Border _searchPanel;
        private readonly TextBox _searchBox;
        private readonly ListBox _searchList;
        private readonly DispatcherTimer _statusTimer;
        private IReadOnlyList<SearchResult> _searchResults = Array.Empty<SearchResult>();

        public DockWindow(App app)
        {
            _app = app;
            Title = "GirAncora";
            SystemDecorations = SystemDecorations.None;
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            CanResize = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Topmost = _app.Config.Settings.Layer == DockLayer.Front;
            Icon = App.LoadEmbeddedIcon();

            _canvas = new DockCanvasControl(_app);
            _canvas.ItemActivated += OnItemActivated;
            _canvas.HubClicked += () => OpenSearch();
            _canvas.HubWheelDockSwitch += SwitchDockByOffset;
            _canvas.ItemContextMenuRequested += ShowItemContextMenu;
            _canvas.HubContextMenuRequested += ShowHubContextMenu;
            _canvas.DragMoveRequested += delta =>
            {
                Position = new PixelPoint(Position.X + (int)delta.X, Position.Y + (int)delta.Y);
                LocalState.Current.LastX = Position.X;
                LocalState.Current.LastY = Position.Y;
                LocalState.Current.Save();
            };

            // Inline Search Overlay
            _searchBox = new TextBox
            {
                Watermark = L.T("SearchComponents"),
                Width = 280,
                Background = new SolidColorBrush(Color.FromArgb(235, 22, 28, 38)),
                Foreground = Brushes.White
            };
            _searchBox.TextChanged += (_, _) => UpdateSearchResults();
            _searchBox.KeyDown += OnSearchKeyDown;

            _searchList = new ListBox
            {
                MaxHeight = 220,
                Width = 280,
                Background = new SolidColorBrush(Color.FromArgb(235, 18, 22, 32)),
                Foreground = Brushes.White
            };
            _searchList.DoubleTapped += (_, _) => ExecuteSelectedSearchResult();

            var searchStack = new StackPanel { Spacing = 4 };
            searchStack.Children.Add(_searchBox);
            searchStack.Children.Add(_searchList);

            _searchPanel = new Border
            {
                Child = searchStack,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8),
                Background = new SolidColorBrush(Color.FromArgb(240, 16, 20, 30)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 120, 180, 255)),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsVisible = false
            };

            var root = new Grid();
            root.Children.Add(_canvas);
            root.Children.Add(_searchPanel);
            Content = root;

            // Drag & drop files/URLs onto the dock
            DragDrop.SetAllowDrop(this, true);
            AddHandler(DragDrop.DropEvent, OnFilesDropped);

            Deactivated += (_, _) =>
            {
                _searchPanel.IsVisible = false;
                if (_app.Config.Settings.HideOnFocusLoss) Hide();
            };

            RestorePosition();
            if (!string.IsNullOrEmpty(LocalState.Current.ActiveDock))
                _canvas.SetActiveDock(LocalState.Current.ActiveDock);

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _statusTimer.Tick += (_, _) => PollLiveState();
            _statusTimer.Start();
            PollLiveState();
        }

        private void RestorePosition()
        {
            if (LocalState.Current.LastX.HasValue && LocalState.Current.LastY.HasValue)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = new PixelPoint(LocalState.Current.LastX.Value, LocalState.Current.LastY.Value);
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
        }

        private void PollLiveState()
        {
            if (!IsVisible) return;
            var wins = _app.Platform.GetOpenWindows();
            var status = _app.Platform.GetSystemStatus();
            var media = _app.Platform.GetCurrentMedia();
            _canvas.UpdateLiveState(wins, status, media);
        }

        public void ToggleVisibility()
        {
            if (IsVisible) Hide();
            else { Show(); Activate(); _canvas.Focus(); }
        }

        public void RefreshVisuals()
        {
            Topmost = _app.Config.Settings.Layer == DockLayer.Front;
            _canvas.Rebuild();
        }

        public void ReloadAll()
        {
            _canvas.SetActiveDock(_app.Config.DefaultId);
            RefreshVisuals();
        }

        public void SwitchDock(string dockId)
        {
            LocalState.Current.ActiveDock = dockId ?? "";
            LocalState.Current.Save();
            _canvas.SetActiveDock(dockId);
        }

        private void SwitchDockByOffset(int offset)
        {
            var ids = _app.Config.DockIds();
            if (ids.Count <= 1) return;
            int idx = ids.IndexOf(_canvas.ActiveDockId);
            if (idx < 0) idx = 0;
            SwitchDock(ids[(idx + offset + ids.Count) % ids.Count]);
        }

        // -------------------- Keyboard & Search --------------------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                if (_searchPanel.IsVisible) { _searchPanel.IsVisible = false; _canvas.Focus(); e.Handled = true; return; }
                if (_canvas.NavigateUp()) { e.Handled = true; return; }
                Hide();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                OpenSearch();
                e.Handled = true;
                return;
            }
            if (_searchPanel.IsVisible) return;

            if (e.Key == Key.Left || e.Key == Key.Up) { _canvas.RotateBy(-1); e.Handled = true; }
            else if (e.Key == Key.Right || e.Key == Key.Down) { _canvas.RotateBy(1); e.Handled = true; }
            else if (e.Key == Key.Tab) { _canvas.MoveSelection(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1); e.Handled = true; }
            else if (e.Key == Key.Enter) { _canvas.ActivateSelected(); e.Handled = true; }
            else if (e.Key == Key.PageDown && e.KeyModifiers.HasFlag(KeyModifiers.Control)) { SwitchDockByOffset(1); e.Handled = true; }
            else if (e.Key == Key.PageUp && e.KeyModifiers.HasFlag(KeyModifiers.Control)) { SwitchDockByOffset(-1); e.Handled = true; }
        }

        public void OpenSearch(string initialText = "")
        {
            if (!IsVisible) { Show(); Activate(); }
            _searchPanel.IsVisible = true;
            _searchBox.Text = initialText;
            _searchBox.Focus();
            _searchBox.CaretIndex = initialText.Length;
            UpdateSearchResults();
        }

        private void UpdateSearchResults()
        {
            _searchResults = SearchEngine.Query(_searchBox.Text, _app.Config, _app.InstalledApps);
            _searchList.ItemsSource = _searchResults.Select(r => string.IsNullOrEmpty(r.Subtitle) ? r.Title : $"{r.Title}  —  {r.Subtitle}").ToList();
            if (_searchResults.Count > 0) _searchList.SelectedIndex = 0;
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down && _searchList.ItemCount > 0)
            {
                _searchList.SelectedIndex = Math.Min(_searchList.ItemCount - 1, _searchList.SelectedIndex + 1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up && _searchList.ItemCount > 0)
            {
                _searchList.SelectedIndex = Math.Max(0, _searchList.SelectedIndex - 1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                ExecuteSelectedSearchResult();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _searchPanel.IsVisible = false;
                _canvas.Focus();
                e.Handled = true;
            }
        }

        private void ExecuteSelectedSearchResult()
        {
            int idx = _searchList.SelectedIndex;
            if (idx < 0 || idx >= _searchResults.Count) return;
            SearchResult res = _searchResults[idx];
            _searchPanel.IsVisible = false;

            if (res.IsQuickTask)
            {
                TaskService.QuickAdd(res.Title);
                _canvas.Rebuild();
                return;
            }
            if (!string.IsNullOrEmpty(res.Answer))
            {
                _ = Clipboard?.SetTextAsync(res.Answer);
                return;
            }
            if (res.Layout != null)
            {
                _ = LayoutManagerService.ApplyAsync(res.Layout, _app.Platform);
                return;
            }
            if (res.App != null)
            {
                SearchEngine.RecordUse(res.App.Target);
                _app.Platform.Launch(res.App.Target, res.App.Arguments);
                if (_app.Config.Settings.HideAfterLaunch) Hide();
            }
        }

        // -------------------- Item Activation & Drag/Drop --------------------

        private void OnItemActivated(DockItem item, bool middleClick)
        {
            if (item == null) return;

            if (item.Kind == ItemKind.Group)
            {
                if (middleClick)
                {
                    foreach (DockItem child in item.Children.Where(c => c.Kind == ItemKind.Shortcut))
                        _app.Platform.Launch(child.ExpandedTarget, child.Arguments, child.WorkingDirectory, child.RunAsAdmin);
                }
                else
                {
                    _canvas.EnterGroup(item);
                }
                return;
            }

            if (item.Kind == ItemKind.LiveFolder)
            {
                if (middleClick) _app.Platform.RevealInFileManager(item.ExpandedTarget);
                else _canvas.EnterGroup(item);
                return;
            }

            if (item.Kind == ItemKind.Sequence)
            {
                _ = SequenceRunner.RunAsync(item, _app.Platform);
                if (_app.Config.Settings.HideAfterLaunch) Hide();
                return;
            }

            if (item.Kind == ItemKind.System)
            {
                if ((item.Target ?? "").StartsWith("Helper.", StringComparison.Ordinal))
                    _app.OpenHelper(item.Target);
                else
                    _app.Platform.ExecuteSystemAction(item.Target);
                return;
            }

            // Shortcut: switch to running window unless middle-clicked or SwitchToWindow is off
            if (!middleClick && _app.Config.Settings.SwitchToWindow && !item.ForceNew)
            {
                AppWindowInfo running = _app.Platform.GetOpenWindows().FirstOrDefault(w =>
                    !string.IsNullOrEmpty(w.ProcessName) &&
                    (item.Name.Contains(w.ProcessName, StringComparison.OrdinalIgnoreCase) ||
                     (item.Target ?? "").Contains(w.ProcessName, StringComparison.OrdinalIgnoreCase)));
                if (running != null)
                {
                    _app.Platform.ActivateWindow(running);
                    if (_app.Config.Settings.HideAfterLaunch) Hide();
                    return;
                }
            }

            _app.Platform.Launch(item.ExpandedTarget, item.Arguments, item.WorkingDirectory, item.RunAsAdmin);
            if (_app.Config.Settings.HideAfterLaunch) Hide();
        }

        private void OnFilesDropped(object sender, DragEventArgs e)
        {
            var files = e.Data.GetFiles();
            if (files == null) return;
            foreach (var f in files)
            {
                string path = f.Path.LocalPath;
                if (string.IsNullOrWhiteSpace(path)) continue;
                bool isDir = System.IO.Directory.Exists(path);
                _canvas.CurrentGroup.Children.Add(new DockItem
                {
                    Kind = isDir ? ItemKind.LiveFolder : ItemKind.Shortcut,
                    Name = System.IO.Path.GetFileNameWithoutExtension(path),
                    Target = path
                });
            }
            _app.SaveConfig();
        }

        // -------------------- Context Menus --------------------

        private void ShowItemContextMenu(DockItem item, Avalonia.Point pt)
        {
            var menu = new ContextMenu();
            AddMenuItem(menu, L.T("PropertiesMenu"), () => new ItemEditorWindow(_app, item, _ => _app.SaveConfig()).ShowDialog(this));
            AddMenuItem(menu, L.T("Remove"), () =>
            {
                _canvas.CurrentGroup.Children.Remove(item);
                _app.SaveConfig();
            });
            if (item.Kind == ItemKind.Shortcut)
            {
                menu.Items.Add(new Separator());
                AddMenuItem(menu, L.T("NewWindow"), () => _app.Platform.Launch(item.ExpandedTarget, item.Arguments, item.WorkingDirectory, item.RunAsAdmin));
                AddMenuItem(menu, L.T("OpenDataFolder"), () => _app.Platform.RevealInFileManager(item.ExpandedTarget));
            }
            menu.Open(_canvas);
        }

        private void ShowHubContextMenu(Avalonia.Point pt)
        {
            var menu = new ContextMenu();
            AddMenuItem(menu, L.T("AddFileMenu"), () =>
            {
                var fresh = new DockItem { Kind = ItemKind.Shortcut, Name = "New App" };
                new ItemEditorWindow(_app, fresh, saved =>
                {
                    _canvas.CurrentGroup.Children.Add(saved);
                    _app.SaveConfig();
                }).ShowDialog(this);
            });
            AddMenuItem(menu, L.T("NewGroupMenu"), () =>
            {
                var grp = new DockItem { Kind = ItemKind.Group, Name = L.T("NewGroup") };
                new ItemEditorWindow(_app, grp, saved =>
                {
                    _canvas.CurrentGroup.Children.Add(saved);
                    _app.SaveConfig();
                }).ShowDialog(this);
            });
            menu.Items.Add(new Separator());

            AddMenuItem(menu, L.T("DocksMenu"), () => _app.OpenDocksManager());
            AddMenuItem(menu, L.T("LayoutsTitle"), () => _app.OpenLayoutsManager());

            var layerLabel = _app.Config.Settings.Layer == DockLayer.Front ? L.T("LayerDesktop") : L.T("LayerFront");
            AddMenuItem(menu, layerLabel, () =>
            {
                _app.Config.Settings.Layer = _app.Config.Settings.Layer == DockLayer.Front ? DockLayer.Desktop : DockLayer.Front;
                _app.SaveConfig();
            });

            menu.Items.Add(new Separator());
            AddMenuItem(menu, L.T("HelperNotes"), () => _app.OpenHelper("Helper.Notes"));
            AddMenuItem(menu, L.T("HelperTasks"), () => _app.OpenHelper("Helper.Tasks"));
            AddMenuItem(menu, L.T("HelperCalendar"), () => _app.OpenHelper("Helper.Calendar"));
            AddMenuItem(menu, L.T("HelperWeather"), () => _app.OpenHelper("Helper.Weather"));
            AddMenuItem(menu, L.T("HelperTimer"), () => _app.OpenHelper("Helper.Timer"));
            AddMenuItem(menu, L.T("HelperPicker"), () => _app.OpenHelper("Helper.Picker"));
            AddMenuItem(menu, L.T("HelperRuler"), () => _app.OpenHelper("Helper.Ruler"));

            menu.Items.Add(new Separator());
            AddMenuItem(menu, L.T("SettingsMenu"), () => _app.OpenSettings());
            AddMenuItem(menu, L.T("DataMenu"), () => _app.OpenDataBackup());
            AddMenuItem(menu, L.T("AboutMenu"), () => _app.OpenAbout());
            menu.Items.Add(new Separator());
            AddMenuItem(menu, L.T("Hide"), () => Hide());
            menu.Open(_canvas);
        }

        private static void AddMenuItem(ContextMenu menu, string header, Action click)
        {
            var mi = new MenuItem { Header = header };
            mi.Click += (_, _) => click();
            menu.Items.Add(mi);
        }
    }
}
