using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using GirAncora.Desktop.Models;
using GirAncora.Desktop.Services;

namespace GirAncora.Desktop.UI.Helpers
{
    public sealed class WeatherWindow : Window
    {
        public WeatherWindow(App app)
        {
            Title = "GirAncora — " + L.T("HelperWeather");
            Width = 500;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = App.LoadEmbeddedIcon();

            var summary = new TextBlock { FontSize = 18, FontWeight = Avalonia.Media.FontWeight.Bold };
            var forecast = new ListBox { Height = 170 };
            var searchBox = new TextBox { Watermark = "Search city (e.g. Berlin, Köln, Vienna)...", Width = 280 };
            var resultsBox = new ListBox { Height = 90 };
            IReadOnlyList<WeatherPlace> matches = Array.Empty<WeatherPlace>();

            void UpdateView()
            {
                WeatherSnapshot w = WeatherService.Current;
                if (w == null) { summary.Text = "Select a city to load MET Norway weather"; forecast.ItemsSource = Array.Empty<string>(); return; }
                summary.Text = $"{w.PlaceName}: {w.Temperature:0.0}°C  (Wind {w.WindSpeed:0.0} m/s, {w.Humidity:0}%)";
                forecast.ItemsSource = w.Days.Select(d => $"{d.Date:ddd dd.MM}: {d.MinTemp:0}° / {d.MaxTemp:0}°  ({d.RainMm:0.0} mm)").ToList();
            }

            searchBox.TextChanged += (_, _) =>
            {
                matches = WeatherService.SearchPlaces(searchBox.Text, 15);
                resultsBox.ItemsSource = matches.Select(p => $"{p.Name}, {p.Country}").ToList();
            };

            resultsBox.DoubleTapped += async (_, _) =>
            {
                if (resultsBox.SelectedIndex >= 0 && resultsBox.SelectedIndex < matches.Count)
                {
                    LocalState.Current.WeatherOn = true;
                    LocalState.Current.Place = matches[resultsBox.SelectedIndex];
                    LocalState.Current.Save();
                    await WeatherService.RefreshAsync(force: true);
                    UpdateView();
                    app.MainDock?.RefreshVisuals();
                }
            };

            var panel = new StackPanel { Spacing = 8, Margin = new Thickness(14) };
            panel.Children.Add(summary);
            panel.Children.Add(forecast);
            panel.Children.Add(searchBox);
            panel.Children.Add(resultsBox);
            Content = panel;
            UpdateView();
        }
    }
}
