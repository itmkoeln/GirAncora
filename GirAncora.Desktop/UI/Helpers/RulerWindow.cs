using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class RulerWindow : Window
    {
        private readonly TextBlock _sizeText;

        public RulerWindow()
        {
            Title = "GirAncora — " + L.T("HelperRuler");
            Width = 500;
            Height = 72;
            Topmost = true;
            Background = new SolidColorBrush(Color.FromArgb(210, 250, 224, 92));
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            _sizeText = new TextBlock
            {
                Foreground = Brushes.Black,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            Content = _sizeText;

            PropertyChanged += (_, e) =>
            {
                if (e.Property == BoundsProperty)
                    _sizeText.Text = $"{(int)Bounds.Width} × {(int)Bounds.Height} px  (Esc to close)";
            };
            KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }
    }
}
