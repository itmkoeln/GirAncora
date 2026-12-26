using System;
using Avalonia;

namespace GirAncora.Desktop
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (OperatingSystem.IsWindows())
            {
                Console.Error.WriteLine("GirAncora.Desktop is built for Linux and macOS only. Please run GirAncora.exe (Windows Forms) on Windows.");
                return 1;
            }

            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();
    }
}
