using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GirAncora.Platform
{
    public sealed class InstalledApp
    {
        public string Name { get; set; } = "";
        public string Target { get; set; } = "";
        public string Arguments { get; set; } = "";
        public string IconPath { get; set; } = "";
        public string Category { get; set; } = "";
        public string Keywords { get; set; } = "";
    }

    public sealed class AppWindowInfo
    {
        public IntPtr Handle { get; set; }
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string ProcessName { get; set; } = "";
        public string ExecutablePath { get; set; } = "";
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsMinimized { get; set; }
        public bool IsMaximized { get; set; }
        public bool IsActive { get; set; }
        public int MonitorIndex { get; set; }
        public int UnreadCount { get; set; }
        public bool DemandsAttention { get; set; }
    }

    public sealed class MonitorInfo
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public int Index { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int WorkX { get; set; }
        public int WorkY { get; set; }
        public int WorkWidth { get; set; }
        public int WorkHeight { get; set; }
        public double Scale { get; set; } = 1.0;
        public bool IsPrimary { get; set; }
    }

    public sealed class MediaInfo
    {
        public bool IsPlaying { get; set; }
        public bool HasSession { get; set; }
        public string Title { get; set; } = "";
        public string Artist { get; set; } = "";
        public string AppName { get; set; } = "";
    }

    public sealed class SystemStatusInfo
    {
        public bool HasBattery { get; set; }
        public int BatteryPercent { get; set; } = 100;
        public bool IsCharging { get; set; }
        public bool IsOnBattery { get; set; }
        public bool IsOnline { get; set; } = true;
        public bool IsWifi { get; set; }
        public string NetworkName { get; set; } = "";
        public int VolumePercent { get; set; } = 50;
        public bool IsMuted { get; set; }
        public bool IsRemoteSession { get; set; }
        public bool IsFullscreenActive { get; set; }
    }

    public sealed class RecentFileEntry
    {
        public string Path { get; set; } = "";
        public string Name { get; set; } = "";
        public string AppHint { get; set; } = "";
        public DateTime Modified { get; set; }
    }

    public interface IPlatformServices : IDisposable
    {
        string PlatformName { get; }
        bool IsWayland { get; }

        // App discovery & launching
        IReadOnlyList<InstalledApp> DiscoverApps();
        void Launch(string target, string arguments = null, string workingDirectory = null, bool runAsAdmin = false);
        void OpenUrl(string url);
        void RevealInFileManager(string path);
        byte[] LoadIconPng(string targetOrIconPath, int size);

        // Window management
        IReadOnlyList<AppWindowInfo> GetOpenWindows();
        string GetForegroundProcessName();
        void ActivateWindow(AppWindowInfo window);
        void MoveWindow(AppWindowInfo window, int x, int y, int width, int height, bool maximize = false);
        void MoveActiveWindowToNextMonitor();

        // Monitors
        IReadOnlyList<MonitorInfo> GetMonitors();

        // Global hotkeys
        bool RegisterHotkey(int id, int modifiers, int key, Action callback);
        void UnregisterHotkey(int id);
        void UnregisterAllHotkeys();

        // System actions & status
        void ExecuteSystemAction(string action);
        SystemStatusInfo GetSystemStatus();
        IReadOnlyList<string> GetConnectedNetworks();
        MediaInfo GetCurrentMedia();
        void MediaPlayPause();
        void MediaNext();
        void MediaPrevious();

        // Recent files
        IReadOnlyList<RecentFileEntry> GetRecentFiles(string appFilter = null, int maxCount = 20);

        // Autostart
        bool IsAutostartEnabled();
        void SetAutostart(bool enabled);

        // Secrets (Keychain / Secret Service)
        string ProtectSecret(string plainText, string scopeKey);
        string UnprotectSecret(string protectedText, string scopeKey);

        // Theme & system appearance
        bool IsDarkTheme();
        uint GetAccentColorRgb();

        // Data & policy paths
        string GetDefaultDataDirectory();
        string GetLocalStateDirectory();
        string GetSystemPolicyFilePath();

        // Sound feedback
        void PlayAlertSound();
    }
}
