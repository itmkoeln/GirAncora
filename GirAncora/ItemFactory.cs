using System;
using System.IO;

namespace GirAncora
{
    /// <summary>Erzeugt Dockeinträge aus Dateien, Ordnern und Webadressen.</summary>
    internal static class ItemFactory
    {
        public static DockItem FromFile(string path)
        {
            if (Directory.Exists(path))
            {
                string name = new DirectoryInfo(path).Name;
                return new DockItem { Kind = ItemKind.LiveFolder, Name = name, Target = path };
            }
            string ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            if (ext == ".lnk" || ext == ".url")
                // Kopie, damit der Eintrag bleibt, wenn die Verknüpfung auf dem Desktop gelöscht wird.
                return new DockItem { Name = Path.GetFileNameWithoutExtension(path), Target = CopyLink(path) };
            return new DockItem { Name = DisplayName(path, ext), Target = path };
        }

        public static DockItem FromUrl(string url)
        {
            string name = url;
            if (Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
                name = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host.Substring(4) : uri.Host;
            return new DockItem { Name = name, Target = url };
        }

        private static string DisplayName(string path, string ext)
        {
            if (ext == ".exe")
            {
                string description = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription;
                if (!string.IsNullOrWhiteSpace(description) && description.Length <= 40) return description.Trim();
                return Path.GetFileNameWithoutExtension(path);
            }
            return Path.GetFileName(path);
        }

        private static string CopyLink(string path)
        {
            Directory.CreateDirectory(ConfigStore.LinksDir);
            if (IsCopiedLink(path)) return path;
            string name = Path.GetFileNameWithoutExtension(path), ext = Path.GetExtension(path);
            string copy = Path.Combine(ConfigStore.LinksDir, name + ext);
            for (int i = 2; File.Exists(copy); i++) copy = Path.Combine(ConfigStore.LinksDir, name + " (" + i + ")" + ext);
            File.Copy(path, copy);
            File.SetAttributes(copy, FileAttributes.Normal);
            return copy;
        }

        private static bool IsCopiedLink(string path)
        {
            // Ganzer Datenordner statt nur "Links": In 1.0.0 hieß der Unterordner je nach Sprache anders.
            string ext = Path.GetExtension(path);
            return path.StartsWith(ConfigStore.DataDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && (ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || ext.Equals(".url", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Räumt die eigenen Verknüpfungskopien eines entfernten Eintrags auf; Originale bleiben unberührt.</summary>
        public static void DeleteCopiedLinks(DockItem item)
        {
            foreach (DockItem child in item.Children) DeleteCopiedLinks(child);
            if (item.Kind != ItemKind.Shortcut || !IsCopiedLink(item.ExpandedTarget)) return;
            try { File.Delete(item.ExpandedTarget); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
