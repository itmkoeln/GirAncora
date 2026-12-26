using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Dialogs
{
    /// <summary>Verwaltung mehrerer Docks inkl. Auto-Switch-Regeln (Zeit, Programm, Netzwerk, Monitore, Akku, Datei).</summary>
    public sealed class DocksWindow : Window
    {
        public DocksWindow(App app)
        {
            Title = "GirAncora — " + L.T("DocksTitle");
            Width = 640;
            Height = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var dockList = new ListBox { Width = 220 };
            var rulesList = new ListBox { Height = 160 };
            var allRulesCheck = new CheckBox { Content = "All rules must match (AND)" };
            var designBox = new ComboBox
            {
                ItemsSource = new[] { "(Default)" }.Concat(DesignEngine.AllDesigns.Select(DesignEngine.Name)).ToList(),
                Width = 200
            };

            DockPage SelectedPage()
            {
                var ids = app.Config.DockIds();
                if (dockList.SelectedIndex <= 0 || dockList.SelectedIndex >= ids.Count) return null;
                string id = ids[dockList.SelectedIndex];
                return app.Config.Docks.FirstOrDefault(d => d.Id == id);
            }

            void RefreshDocks()
            {
                var ids = app.Config.DockIds();
                dockList.ItemsSource = ids.Select(id => $"{app.Config.NameOf(id)}{(string.IsNullOrEmpty(id) ? " *" : "")}").ToList();
            }

            void RefreshRules()
            {
                DockPage p = SelectedPage();
                if (p == null)
                {
                    rulesList.ItemsSource = new[] { "Default dock (fallback when no rule matches)" };
                    allRulesCheck.IsEnabled = false;
                    designBox.IsEnabled = false;
                    return;
                }
                allRulesCheck.IsEnabled = true;
                allRulesCheck.IsChecked = p.All;
                designBox.IsEnabled = true;
                designBox.SelectedIndex = p.Design.HasValue ? Array.IndexOf(DesignEngine.AllDesigns, p.Design.Value) + 1 : 0;
                rulesList.ItemsSource = p.Rules.Select(r => $"{(r.Not ? "NOT " : "")}{r.Kind}: {r.Value}").ToList();
            }

            dockList.SelectionChanged += (_, _) => RefreshRules();
            allRulesCheck.IsCheckedChanged += (_, _) =>
            {
                DockPage p = SelectedPage();
                if (p != null) { p.All = allRulesCheck.IsChecked == true; app.SaveConfig(); }
            };
            designBox.SelectionChanged += (_, _) =>
            {
                DockPage p = SelectedPage();
                if (p == null || designBox.SelectedIndex < 0) return;
                p.Design = designBox.SelectedIndex == 0 ? null : DesignEngine.AllDesigns[designBox.SelectedIndex - 1];
                app.SaveConfig();
            };

            // Add / Switch / Delete dock
            var newName = new TextBox { Watermark = "New dock...", Width = 140 };
            var addDockBtn = new Button { Content = "+" };
            addDockBtn.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(newName.Text)) return;
                app.Config.Docks.Add(new DockPage { Root = new DockItem { Kind = ItemKind.Group, Name = newName.Text.Trim() } });
                newName.Text = "";
                app.SaveConfig();
                RefreshDocks();
            };
            var switchBtn = new Button { Content = "Show" };
            switchBtn.Click += (_, _) =>
            {
                var ids = app.Config.DockIds();
                if (dockList.SelectedIndex >= 0 && dockList.SelectedIndex < ids.Count)
                    app.MainDock.SwitchDock(ids[dockList.SelectedIndex]);
            };
            var delDockBtn = new Button { Content = "Delete" };
            delDockBtn.Click += (_, _) =>
            {
                DockPage p = SelectedPage();
                if (p != null) { app.Config.Docks.Remove(p); app.SaveConfig(); RefreshDocks(); RefreshRules(); }
            };

            // Add / Delete rule
            var ruleKindBox = new ComboBox { ItemsSource = Enum.GetValues(typeof(RuleKind)), SelectedIndex = 0, Width = 130 };
            var ruleNotCheck = new CheckBox { Content = "NOT" };
            var ruleValBox = new TextBox { Watermark = "08:00-17:00 / app / SSID", Width = 160 };
            var addRuleBtn = new Button { Content = "Add Rule" };
            addRuleBtn.Click += (_, _) =>
            {
                DockPage p = SelectedPage();
                if (p == null || ruleKindBox.SelectedItem is not RuleKind k) return;
                p.Rules.Add(new DockRule { Kind = k, Not = ruleNotCheck.IsChecked == true, Value = ruleValBox.Text?.Trim() ?? "" });
                ruleValBox.Text = "";
                app.SaveConfig();
                RefreshRules();
            };
            var delRuleBtn = new Button { Content = "Remove Rule" };
            delRuleBtn.Click += (_, _) =>
            {
                DockPage p = SelectedPage();
                if (p != null && rulesList.SelectedIndex >= 0 && rulesList.SelectedIndex < p.Rules.Count)
                {
                    p.Rules.RemoveAt(rulesList.SelectedIndex);
                    app.SaveConfig();
                    RefreshRules();
                }
            };

            var leftBottom = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            leftBottom.Children.Add(newName); leftBottom.Children.Add(addDockBtn);
            var leftActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            leftActions.Children.Add(switchBtn); leftActions.Children.Add(delDockBtn);

            var left = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
            left.Children.Add(new TextBlock { Text = "Docks", FontWeight = Avalonia.Media.FontWeight.Bold });
            left.Children.Add(dockList);
            left.Children.Add(leftBottom);
            left.Children.Add(leftActions);

            var ruleAddRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            ruleAddRow.Children.Add(ruleKindBox); ruleAddRow.Children.Add(ruleNotCheck); ruleAddRow.Children.Add(ruleValBox);

            var ruleBtnRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            ruleBtnRow.Children.Add(addRuleBtn); ruleBtnRow.Children.Add(delRuleBtn);

            var right = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
            right.Children.Add(new TextBlock { Text = "Auto-Switch Rules & Dock Design", FontWeight = Avalonia.Media.FontWeight.Bold });
            right.Children.Add(designBox);
            right.Children.Add(allRulesCheck);
            right.Children.Add(rulesList);
            right.Children.Add(ruleAddRow);
            right.Children.Add(ruleBtnRow);

            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("240,*") };
            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            grid.Children.Add(left);
            grid.Children.Add(right);
            Content = grid;

            RefreshDocks();
            dockList.SelectedIndex = 0;
        }
    }
}
