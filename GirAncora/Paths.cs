using System;
using System.IO;

namespace GirAncora
{
    /// <summary>Unterscheidet, was auf diesem PC liegt und was übers Netz kommt. Fasst dabei nichts an, was hängen könnte.</summary>
    internal static class Paths
    {
        /// <summary>\\server\freigabe, auch als \\?\UNC\server oder //server.</summary>
        public static bool IsUnc(string path)
        {
            string p = Environment.ExpandEnvironmentVariables(path ?? "").Trim().Trim('"').Replace('/', '\\');
            if (!p.StartsWith(@"\\", StringComparison.Ordinal)) return false;
            return !(p.StartsWith(@"\\?\", StringComparison.Ordinal) || p.StartsWith(@"\\.\", StringComparison.Ordinal)) || p.Length > 7 && p.Substring(4, 4).Equals(@"UNC\", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Freigabe oder verbundenes Netzlaufwerk.</summary>
        public static bool IsNetwork(string path)
        {
            if (IsUnc(path)) return true;
            string p = Environment.ExpandEnvironmentVariables(path ?? "").Trim().Trim('"');
            return p.Length > 1 && p[1] == ':' && Disk.GetDriveType(p.Substring(0, 2) + "\\") == 4;
        }

        /// <summary>Für Menüs: Auf dem PC wird nachgesehen, im Netz angenommen, dass es da ist, statt das Dock warten zu lassen.</summary>
        public static bool ExistsOrNetwork(string path) { return IsNetwork(path) || File.Exists(path) || Directory.Exists(path); }

        /// <summary>
        /// Einträge aus fremden Dateien: keine Administratorrechte und keine Symbole von fremden Servern. Schon das Laden eines Symbols
        /// von dort meldet Windows mit dem eigenen Konto an. Foreign hält das auch für Ziele fest, bis der Eintrag bewusst gestartet wird.
        /// </summary>
        public static void Clean(DockItem item)
        {
            item.RunAsAdmin = item.AsUser = false;
            item.CtrlTarget = item.MiddleTarget = item.Browser = null; // zweite Ziele aus fremden Docks sähe man dem Symbol nicht an
            if (IsUnc(item.IconPath)) item.IconPath = null;
            item.Foreign = (item.Kind == ItemKind.Shortcut || item.Kind == ItemKind.LiveFolder) && !item.IsUrl;
            item.Rules?.RemoveAll(r => r == null || r.Kind == RuleKind.FileExists && IsUnc(r.Value));
            foreach (DockItem c in item.Children) Clean(c);
        }

        /// <summary>Ein ganzes Dock samt Einstellungen aus einer Datei. mine: aktuelle Einstellungen, deren Freigaben schon bekannt sind.</summary>
        public static void Clean(DockConfig config, Settings mine)
        {
            foreach (DockItem root in config.Roots) Clean(root);
            if (IsUnc(config.Settings.BackgroundImage)) config.Settings.BackgroundImage = null;
            if (IsUnc(config.Settings.HubImage)) config.Settings.HubImage = null;
            if (IsUnc(config.Settings.SoundFolder)) config.Settings.SoundFolder = null;
            config.Settings.NetShares = mine.NetShares;
            foreach (DriveRule r in config.Settings.DriveRules) r.Run = null; // nichts Fremdes startet beim Einstecken von selbst
            foreach (OwnDesign d in config.Settings.OwnDesignList) d.Tidy();
        }
    }
}
