using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class ColorPickerWindow : Window
    {
        public ColorPickerWindow()
        {
            Title = "GirAncora — " + L.T("HelperPicker");
            Width = 360;
            Height = 260;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var r = new Slider { Minimum = 0, Maximum = 255, Value = 76 };
            var g = new Slider { Minimum = 0, Maximum = 255, Value = 194 };
            var b = new Slider { Minimum = 0, Maximum = 255, Value = 255 };
            var preview = new Border { Height = 56, CornerRadius = new CornerRadius(8) };
            var hexBox = new TextBox { IsReadOnly = true, Width = 140 };
            var copyBtn = new Button { Content = "Copy HEX" };

            void Update()
            {
                byte rv = (byte)r.Value, gv = (byte)g.Value, bv = (byte)b.Value;
                preview.Background = new SolidColorBrush(Color.FromRgb(rv, gv, bv));
                hexBox.Text = $"#{rv:X2}{gv:X2}{bv:X2}";
            }

            r.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) Update(); };
            g.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) Update(); };
            b.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) Update(); };
            copyBtn.Click += async (_, _) => { if (Clipboard != null) await Clipboard.SetTextAsync(hexBox.Text); };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(hexBox);
            row.Children.Add(copyBtn);

            var panel = new StackPanel { Spacing = 8, Margin = new Thickness(14) };
            panel.Children.Add(preview);
            panel.Children.Add(r);
            panel.Children.Add(g);
            panel.Children.Add(b);
            panel.Children.Add(row);
            Content = panel;
            Update();
        }
    }
}
