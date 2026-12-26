using System;
using System.Reflection;

namespace GirAncora
{
    /// <summary>Versionsnummer der Anwendung für User-Agent und Update-Prüfung.</summary>
    internal static class AppInfo
    {
        public static Version Version { get; } = Trim((Assembly.GetEntryAssembly() ?? typeof(AppInfo).Assembly).GetName().Version ?? new Version(1, 0, 0));

        public static Version Trim(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }
    }

    /// <summary>Kompatibilitäts-Shim für das eingebundene CalDav.cs (Updates.Installed).</summary>
    internal static class Updates
    {
        public static Version Installed => AppInfo.Version;
    }
}
