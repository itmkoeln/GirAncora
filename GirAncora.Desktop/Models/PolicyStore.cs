using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace GirAncora.Desktop.Models
{
    /// <summary>Unternehmensrichtlinien aus policy.xml (Linux: /etc/girancora/policy.xml, macOS: /Library/Application Support/GirAncora/policy.xml).</summary>
    public sealed class PolicyStore
    {
        public const string SystemPrefix = "System.";
        public const string DataFolder = "DataFolder";
        public const string UpdatesKey = "Updates";

        public bool OwnDocks { get; private set; } = true;
        public string FixedDataFolder { get; private set; }
        public DockItem StartDock { get; private set; }
        public List<DockPage> Docks { get; } = new List<DockPage>();
        private readonly HashSet<string> _disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static PolicyStore Current { get; private set; } = new PolicyStore();

        public bool IsOff(string feature) => _disabled.Contains(feature);

        public static void LoadFrom(string systemPolicyPath)
        {
            var store = new PolicyStore();
            string portablePath = Path.Combine(AppContext.BaseDirectory, "policy.xml");
            string path = File.Exists(portablePath) ? portablePath : systemPolicyPath;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    var doc = XDocument.Load(path);
                    XElement root = doc.Root;
                    if (root != null)
                    {
                        if (bool.TryParse((string)root.Attribute("OwnDocks"), out bool own)) store.OwnDocks = own;
                        string fixedDir = (string)root.Element("DataFolder");
                        if (!string.IsNullOrWhiteSpace(fixedDir)) store.FixedDataFolder = fixedDir.Trim();
                        foreach (XElement off in root.Elements("Disable"))
                        {
                            string key = (string)off.Attribute("Feature") ?? off.Value;
                            if (!string.IsNullOrWhiteSpace(key)) store._disabled.Add(key.Trim());
                        }
                    }
                }
                catch { }
            }
            Current = store;
        }
    }
}
