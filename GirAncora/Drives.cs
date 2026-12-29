using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.Serialization;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace GirAncora
{
    public enum DriveShow { Auto, Yes, No }
    public enum DriveClick { Explorer, Ring }

    /// <summary>Was zu einem Laufwerk gemerkt ist: eigener Name nur fürs Dock und ob es erscheint.</summary>
    public class DriveRule
    {
        [XmlAttribute] public string Id { get; set; } = "";
        [XmlAttribute] public string Name { get; set; }
        [XmlAttribute, DefaultValue(DriveShow.Auto)] public DriveShow Show { get; set; }
        /// <summary>Kennung des Ablaufs, der beim Einstecken startet.</summary>
        [XmlAttribute] public string Run { get; set; }
        /// <summary>Nach so vielen Tagen ohne dieses Laufwerk an die Datensicherung erinnern; 0 = nicht.</summary>
        [XmlAttribute, DefaultValue(0)] public int BackupDays { get; set; }
        /// <summary>Zuletzt gesehener Name, damit die Liste auch Abgestecktes nennen kann.</summary>
        [XmlAttribute] public string Seen { get; set; }
    }

    internal enum VolumeKind { Fixed, Usb, Card, Optical, Floppy, Network }

    /// <summary>Ein Laufwerk oder eine Freigabe, wie sie der letzte Blick auf Windows ergeben hat.</summary>
    internal sealed class Volume
    {
        /// <summary>Kennung des Geräts bzw. der Freigabe, unabhängig vom Buchstaben.</summary>
        public string Id;
        /// <summary>"E:\" oder "\\nas\daten".</summary>
        public string Root;
        public string Label = "", Remote;
        public VolumeKind Kind;
        /// <summary>Datenträger eingelegt bzw. Freigabe erreichbar.</summary>
        public bool Ready;
        /// <summary>Eingehängte Abbilddatei (VHD): Auswerfen heißt aushängen.</summary>
        public bool Image;
        public long Total, Free;

        public string Letter => Root.Length == 3 && Root[1] == ':' ? Root.Substring(0, 2) : null;
        public bool CanEject => Ready && Letter != null && (Kind == VolumeKind.Usb || Kind == VolumeKind.Card || Kind == VolumeKind.Optical);
        public double FreeShare => Total <= 0 ? 1 : (double)Free / Total;
        public bool SameAs(Volume v) { return v != null && Id == v.Id && Root == v.Root && Label == v.Label && Kind == v.Kind && Ready == v.Ready && Total == v.Total && Free == v.Free; }
    }

    /// <summary>Blickt im Hintergrund auf die Laufwerke, aber nur, solange ein Dock sie zeigt.</summary>
    internal static class DriveWatch
    {
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, int> Misses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Task<(bool Ok, long Total, long Free, string Label)>> Asking = new Dictionary<string, Task<(bool, long, long, string)>>(StringComparer.OrdinalIgnoreCase);
        private static readonly System.Threading.Timer Later = new System.Threading.Timer(_ => { _next = DateTime.MinValue; if (_wanted) Want(); });
        private static volatile List<Volume> _now = new List<Volume>();
        private static DateTime _next;
        private static int _busy;
        private static bool _wanted;

        /// <summary>Beide kommen aus einem Hintergrund-Thread.</summary>
        public static event Action Changed;
        public static event Action<string> Arrived;

        public static IReadOnlyList<Volume> Now => _now;
        public static bool Ready { get; private set; }
        public static Volume Find(string id) { return _now.FirstOrDefault(v => string.Equals(v.Id, id, StringComparison.OrdinalIgnoreCase)); }

        /// <summary>Windows hat ein Gerät gemeldet; kurz warten, bis es ganz da ist.</summary>
        public static void Touch() { if (_wanted) Later.Change(700, Timeout.Infinite); }

        /// <summary>Neu nachsehen, wenn der letzte Blick alt genug ist.</summary>
        public static void Want()
        {
            _wanted = true;
            if (DateTime.UtcNow < _next || Ready && Native.IdleSeconds() > 600) return;
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;
            _next = DateTime.UtcNow.AddSeconds(30);
            Task.Run(() => { try { Look(); } catch (Exception ex) { ErrorLog.Write(ex); } finally { _busy = 0; } });
        }

        /// <summary>Gleich jetzt, etwa für die Liste in den Einstellungen. Nicht im UI-Thread aufrufen.</summary>
        public static void Look()
        {
            lock (Gate)
            {
                List<Volume> old = _now, fresh = Scan();
                bool first = !Ready;
                _now = fresh;
                Ready = true;
                if (fresh.Any(v => v.Kind == VolumeKind.Network && Misses.TryGetValue(v.Id, out int m) && m == 1)) Later.Change(4000, Timeout.Infinite);
                if (!first)
                    foreach (Volume v in fresh.Where(v => v.CanEject && !old.Any(o => o.Id == v.Id && o.Ready))) Arrived?.Invoke(v.Id);
                if (first || old.Count != fresh.Count || old.Where((v, i) => !v.SameAs(fresh[i])).Any()) Changed?.Invoke();
            }
        }

        /// <summary>Während des Auswerfens darf GirAncora selbst nichts offen halten.</summary>
        public static T Paused<T>(Func<T> action) { lock (Gate) return action(); }

        private static List<Volume> Scan()
        {
            Disk.QuietErrors(); // sonst fragt Windows bei leeren Laufwerken nach einem Datenträger
            var result = new List<Volume>();
            var network = new List<Volume>();
            Dictionary<string, string> remembered = Remembered();
            uint letters = Disk.GetLogicalDrives();
            for (int i = 0; i < 26; i++)
            {
                string letter = (char)('A' + i) + ":";
                int type = (letters & 1u << i) == 0 ? 0 : Disk.GetDriveType(letter + "\\");
                if (remembered.TryGetValue(letter, out string remote) || type == 4)
                {
                    remote = Disk.RemoteOf(letter) ?? remote ?? letter;
                    network.Add(new Volume { Id = "net:" + remote.TrimEnd('\\').ToLowerInvariant(), Root = letter + "\\", Remote = remote, Kind = VolumeKind.Network });
                }
                else if (type == 2 || type == 3 || type == 5) result.Add(Local(letter, type));
            }
            foreach (string share in Drives.SharesOf(Drives.S.NetShares))
                if (network.All(n => !string.Equals(n.Remote, share, StringComparison.OrdinalIgnoreCase)))
                    network.Add(new Volume { Id = "net:" + share.ToLowerInvariant(), Root = share, Remote = share, Kind = VolumeKind.Network });
            Ask(network);
            result.AddRange(network);
            foreach (IGrouping<string, Volume> twins in result.GroupBy(v => v.Id).Where(g => g.Count() > 1).ToList())
                foreach (Volume v in twins.Skip(1)) v.Id += "@" + (v.Letter ?? v.Root); // zwei baugleiche Geräte ohne eigene Nummer
            return result;
        }

        private static Volume Local(string letter, int type)
        {
            var v = new Volume { Root = letter + "\\", Kind = type == 5 ? VolumeKind.Optical : VolumeKind.Fixed };
            bool floppy = type == 2 && Disk.DeviceOf(letter).IndexOf("Floppy", StringComparison.OrdinalIgnoreCase) >= 0;
            Disk.Identity id = floppy ? null : Disk.Identify(letter);
            bool asked = !floppy; // eine Diskette nie anlaufen lassen
            if (asked)
            {
                v.Ready = Disk.Space(v.Root, out v.Total, out v.Free, out int error);
                if (!v.Ready && error != 21 && error != 1112 && error != 3 && error != 2) v.Ready = true; // etwa mit BitLocker gesperrt: da, nur ohne Zahlen
                if (v.Ready) v.Label = Disk.LabelOf(v.Root);
            }
            if (floppy) v.Kind = VolumeKind.Floppy;
            else if (id != null && type != 5)
            {
                v.Image = id.Bus == 15;
                if (id.Bus == 12 || id.Bus == 13) v.Kind = VolumeKind.Card;
                else if (id.Bus == 7 || id.Bus == 4 || v.Image) v.Kind = type == 2 && !v.Ready ? VolumeKind.Card : VolumeKind.Usb;
                else if (type == 2) v.Kind = v.Ready ? VolumeKind.Usb : VolumeKind.Card;
            }
            else if (type == 2) v.Kind = v.Ready ? VolumeKind.Usb : VolumeKind.Card;
            string own = id != null && !v.Image && (v.Kind == VolumeKind.Usb || v.Kind == VolumeKind.Card) ? id.Text : null;
            v.Id = own != null ? "usb:" + own : v.Kind == VolumeKind.Optical || floppy ? "drive:" + letter : "vol:" + (Disk.GuidOf(v.Root) ?? letter);
            return v;
        }

        /// <summary>Netzlaufwerke, die Windows sich gemerkt hat, auch wenn sie gerade getrennt sind.</summary>
        private static Dictionary<string, string> Remembered()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (RegistryKey net = Registry.CurrentUser.OpenSubKey("Network"))
                    foreach (string name in net?.GetSubKeyNames() ?? new string[0])
                        using (RegistryKey key = net.OpenSubKey(name))
                            if (name.Length == 1 && key?.GetValue("RemotePath") is string path && path.Length > 2) result[name.ToUpperInvariant() + ":"] = path;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { }
            return result;
        }

        /// <summary>Alle Freigaben gleichzeitig fragen; eine nicht erreichbare kann in Windows sehr lange hängen und hält dann niemanden auf.</summary>
        private static void Ask(List<Volume> network)
        {
            foreach (Volume v in network)
                if (!Asking.TryGetValue(v.Root, out var running) || running.IsCompleted)
                {
                    string root = v.Root;
                    Asking[root] = Task.Factory.StartNew(() =>
                    {
                        Disk.QuietErrors();
                        bool ok = Disk.Space(root, out long total, out long free, out int error) || error == 5; // Zugriff verweigert heißt: erreichbar
                        return (ok, total, free, "");
                    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                }
            DateTime until = DateTime.UtcNow.AddSeconds(3);
            foreach (Volume v in network)
            {
                var task = Asking[v.Root];
                bool ok = false;
                try
                {
                    if (task.Wait(Math.Max(0, (int)(until - DateTime.UtcNow).TotalMilliseconds))) { ok = task.Result.Ok; v.Total = task.Result.Total; v.Free = task.Result.Free; }
                }
                catch (AggregateException) { }
                Volume before = Find(v.Id);
                Misses.TryGetValue(v.Id, out int misses);
                Misses[v.Id] = misses = ok ? 0 : misses + 1;
                v.Ready = ok || misses < 2 && before != null && before.Ready; // ein einzelner Aussetzer zählt nicht
                if (!ok && v.Ready) { v.Total = before.Total; v.Free = before.Free; }
            }
        }
    }

    /// <summary>Regeln und Namen: Was erscheint, wie heißt es, was passiert beim Klick.</summary>
    internal static class Drives
    {
        /// <summary>Symbol, das den Ring öffnet, und Vorsatz für ein einzelnes Laufwerk.</summary>
        public const string Ring = "Drives", Prefix = "Drive:";
        public static bool Is(string action) { return action != null && action.StartsWith(Prefix, StringComparison.Ordinal); }
        public static bool Is(DockItem item) { return item.Kind == ItemKind.System && Is(item.Target); }
        public static Settings S => Features.Settings();
        public static Volume Of(DockItem item) { return Is(item) ? DriveWatch.Find(item.Target.Substring(Prefix.Length)) : null; }

        public static List<string> SharesOf(string text)
        {
            return (text ?? "").Split(';', '\n').Select(s => s.Trim().TrimEnd('\\')).Where(s => s.StartsWith(@"\\", StringComparison.Ordinal) && s.Trim('\\').Contains('\\')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Von der Organisation ausgeblendet, etwa "C:;S:;\\nas\intern".</summary>
        public static bool Forbidden(Volume v, Settings s)
        {
            return (s.HiddenDrives ?? "").Split(';').Select(h => h.Trim().TrimEnd('\\')).Any(h => h.Length > 0 && (h.Equals(v.Letter, StringComparison.OrdinalIgnoreCase) || h.TrimEnd(':').Equals(v.Letter?.TrimEnd(':'), StringComparison.OrdinalIgnoreCase) || h.Equals(v.Remote?.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)));
        }

        public static DriveRule RuleOf(string id, Settings s) { return s.DriveRules.Find(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase)); }

        public static bool HiddenByKind(Volume v, Settings s)
        {
            switch (v.Kind)
            {
                case VolumeKind.Fixed: return s.HideFixedDrives;
                case VolumeKind.Card: return !v.Ready && s.HideEmptyCards;
                case VolumeKind.Optical: return !v.Ready && s.HideEmptyDiscs;
                case VolumeKind.Floppy: return s.HideFloppy;
                case VolumeKind.Network: return !v.Ready && s.HideDisconnected;
                default: return false;
            }
        }

        public static bool Shown(Volume v, Settings s)
        {
            if (Forbidden(v, s)) return false;
            DriveShow show = RuleOf(v.Id, s)?.Show ?? DriveShow.Auto;
            return show == DriveShow.Yes || show == DriveShow.Auto && !HiddenByKind(v, s);
        }

        /// <summary>Erscheint von selbst: eingesteckte Laufwerke mit Datenträger.</summary>
        public static bool Pops(Volume v, Settings s) { return v.Ready && (v.Kind == VolumeKind.Usb || v.Kind == VolumeKind.Card) && Shown(v, s); }

        /// <summary>Eigener Name oder wie im Explorer, zum Beispiel "Backup (E:)".</summary>
        public static string Name(Volume v)
        {
            string own = RuleOf(v.Id, S)?.Name;
            string name = !string.IsNullOrWhiteSpace(own) ? own : v.Label.Length > 0 ? v.Label : v.Kind == VolumeKind.Network ? ShareName(v.Remote) : KindName(v.Kind);
            return v.Letter == null ? name : name + " (" + v.Letter + ")";
        }

        private static string ShareName(string remote)
        {
            string[] p = remote.Trim('\\').Split('\\');
            return p.Length < 2 ? remote : p[p.Length - 1] + " – " + p[0];
        }

        public static string KindName(VolumeKind kind)
        {
            switch (kind)
            {
                case VolumeKind.Usb: return L.T("DriveUsb");
                case VolumeKind.Card: return L.T("DriveCard");
                case VolumeKind.Optical: return L.T("DriveOptical");
                case VolumeKind.Floppy: return L.T("DriveFloppy");
                case VolumeKind.Network: return L.T("DriveNetwork");
                default: return L.T("DriveFixed");
            }
        }

        public static string State(Volume v)
        {
            if (v == null) return L.T("DriveAway");
            if (!v.Ready) return v.Kind == VolumeKind.Network ? L.T("DriveOffline") : L.T("DriveEmpty");
            return v.Total <= 0 ? "" : L.T("DriveFree", Bytes(v.Free), Bytes(v.Total));
        }

        public static string Bytes(long b)
        {
            string[] units = L.Culture.TwoLetterISOLanguageName == "fr" ? new[] { "Ko", "Mo", "Go", "To", "Po" } : new[] { "KB", "MB", "GB", "TB", "PB" };
            double n = b / 1024.0; int u = 0;
            while (n >= 1000 && u < units.Length - 1) { n /= 1024; u++; }
            return n.ToString(n < 10 ? "0.#" : "0", L.Culture) + " " + units[u];
        }

        public static DockItem Item(Volume v) { return new DockItem { Kind = ItemKind.System, Name = Name(v), Target = Prefix + v.Id }; }

        /// <summary>Kennung der Zeichnung in SystemIcons.</summary>
        public static string Glyph(DockItem item)
        {
            VolumeKind kind = Of(item)?.Kind ?? (item.Target.StartsWith(Prefix + "net:", StringComparison.Ordinal) ? VolumeKind.Network : item.Target.StartsWith(Prefix + "usb:", StringComparison.Ordinal) ? VolumeKind.Usb : VolumeKind.Fixed);
            return "DriveKind:" + kind;
        }

        /// <summary>Ändert die Regel eines Laufwerks; leere Regeln fallen weg.</summary>
        public static void Change(Settings s, Volume v, Action<DriveRule> change)
        {
            DriveRule rule = RuleOf(v.Id, s);
            if (rule == null) s.DriveRules.Add(rule = new DriveRule { Id = v.Id });
            rule.Seen = v.Label.Length > 0 ? v.Label : v.Kind == VolumeKind.Network ? v.Remote : KindName(v.Kind);
            change(rule);
            if (string.IsNullOrWhiteSpace(rule.Name)) rule.Name = null;
            if (rule.Name == null && rule.Show == DriveShow.Auto && rule.Run == null && rule.BackupDays == 0) s.DriveRules.Remove(rule);
        }

        /// <summary>Getrenntes Netzlaufwerk wieder verbinden; Windows fragt bei Bedarf selbst nach dem Kennwort. null = gelungen.</summary>
        public static string Reconnect(Volume v, IntPtr owner)
        {
            var target = new Disk.NETRESOURCE { Type = 1, LocalName = v.Letter, RemoteName = v.Remote };
            int result = Disk.WNetAddConnection3(owner, ref target, null, null, 8); // CONNECT_INTERACTIVE
            return result == 0 || result == 85 || result == 1202 ? null : new Win32Exception(result).Message;
        }

        /// <summary>null = kann entfernt werden, sonst der Name des Programms, das es verhindert, oder "" wenn Windows ihn nicht nennt.</summary>
        public static string Eject(Volume v)
        {
            return DriveWatch.Paused(() =>
            {
                DateTime start = DateTime.UtcNow.AddSeconds(-1);
                if (v.Kind == VolumeKind.Optical) return Disk.EjectMedia(v.Letter) ? null : "";
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    if (v.Image ? Disk.Release(v.Letter) && (Disk.EjectDevice(v.Letter, true) && Disk.Gone(v) || EjectByShell(v.Letter) && Disk.Gone(v)) : Disk.EjectDevice(v.Letter, false) && Disk.Gone(v)) return null;
                    if (Disk.Gone(v, 0)) return null;
                    Thread.Sleep(400);
                }
                return Blocker(start) ?? "";
            });
        }

        /// <summary>"Auswerfen" des Explorers; so werden Abbilder ausgehängt.</summary>
        private static bool EjectByShell(string letter)
        {
            bool done = false;
            var thread = new Thread(() =>
            {
                try
                {
                    dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true));
                    shell.NameSpace(17).ParseName(letter + "\\").InvokeVerb("Eject");
                    Thread.Sleep(1500); // der Aufruf kehrt sofort zurück und braucht diesen Thread noch
                    done = true;
                }
                catch (Exception ex) when (ex is COMException || ex is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException || ex is TypeLoadException) { Debug.WriteLine(ex.Message); }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join(8000);
            return done;
        }

        /// <summary>Windows schreibt ins Systemprotokoll, welches Programm das Entfernen verhindert hat (Kernel-PnP, Ereignis 225).</summary>
        private static string Blocker(DateTime since)
        {
            try
            {
                Thread.Sleep(300);
                string from = since.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", System.Globalization.CultureInfo.InvariantCulture);
                var tool = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "wevtutil.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
                foreach (string a in new[] { "qe", "System", "/q:*[System[Provider[@Name='Microsoft-Windows-Kernel-PnP'] and (EventID=225) and TimeCreated[@SystemTime>='" + from + "']]]", "/rd:true", "/c:5", "/f:xml", "/uni:false", "/e:Events" }) tool.ArgumentList.Add(a);
                string xml;
                using (Process p = Process.Start(tool)) { xml = p.StandardOutput.ReadToEnd(); p.WaitForExit(3000); }
                foreach (XElement one in XDocument.Parse(xml).Root.Elements())
                {
                    List<string> data = one.Descendants().Where(x => x.Name.LocalName == "Data").Select(x => x.Value.Trim()).ToList();
                    foreach (string id in data)
                        if (int.TryParse(id, out int process) && process > 4)
                            try { using (Process p = Process.GetProcessById(process)) { string title = p.MainModule?.FileVersionInfo.FileDescription; return string.IsNullOrWhiteSpace(title) ? p.ProcessName : title.Trim(); } }
                            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) { }
                    if (data.Find(d => d.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) is string file) return Path.GetFileName(file);
                }
            }
            catch (Exception ex) when (ex is Win32Exception || ex is IOException || ex is InvalidOperationException || ex is System.Xml.XmlException) { Debug.WriteLine(ex.Message); }
            return null;
        }
    }

    /// <summary>Aufrufe von Windows rund um Datenträger.</summary>
    internal static class Disk
    {
        public sealed class Identity { public int Bus; public string Text; }

        [DllImport("kernel32.dll")] public static extern uint GetLogicalDrives();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetDriveTypeW")] public static extern int GetDriveType(string root);
        [DllImport("kernel32.dll")] private static extern bool SetThreadErrorMode(uint mode, out uint old);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetDiskFreeSpaceExW")] private static extern bool GetDiskFreeSpaceEx(string root, out long available, out long total, out long free);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetVolumeInformationW")] private static extern bool GetVolumeInformation(string root, StringBuilder name, int size, IntPtr serial, IntPtr max, IntPtr flags, IntPtr system, int systemSize);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetVolumeNameForVolumeMountPointW")] private static extern bool GetVolumeName(string root, StringBuilder name, int size);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "QueryDosDeviceW")] private static extern int QueryDosDevice(string device, StringBuilder target, int size);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")] private static extern SafeFileHandle CreateFile(string file, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, byte[] output, int outputSize, out int returned, IntPtr overlapped);
        [DllImport("mpr.dll", CharSet = CharSet.Unicode, EntryPoint = "WNetGetConnectionW")] private static extern int WNetGetConnection(string local, StringBuilder remote, ref int size);
        [DllImport("mpr.dll", CharSet = CharSet.Unicode, EntryPoint = "WNetAddConnection3W")] public static extern int WNetAddConnection3(IntPtr owner, ref NETRESOURCE target, string password, string user, int flags);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct NETRESOURCE { public int Scope, Type, DisplayType, Usage; public string LocalName, RemoteName, Comment, Provider; }

        [StructLayout(LayoutKind.Sequential)] private struct SP_DEVINFO_DATA { public int Size; public Guid Class; public uint DevInst; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] private struct SP_INTERFACE { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")] private static extern IntPtr SetupDiGetClassDevs(ref Guid type, IntPtr enumerator, IntPtr owner, int flags);
        [DllImport("setupapi.dll", SetLastError = true)] private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid type, int index, ref SP_INTERFACE data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceInterfaceDetailW")] private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_INTERFACE data, IntPtr detail, int size, out int needed, ref SP_DEVINFO_DATA info);
        [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("cfgmgr32.dll")] private static extern int CM_Get_Parent(out uint parent, uint node, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] private static extern int CM_Request_Device_EjectW(uint node, out int veto, StringBuilder name, int length, int flags);

        public static void QuietErrors() { SetThreadErrorMode(1, out _); }

        public static bool Space(string root, out long total, out long free, out int error)
        {
            bool ok = GetDiskFreeSpaceEx(root.EndsWith("\\", StringComparison.Ordinal) ? root : root + "\\", out free, out total, out _);
            error = ok ? 0 : Marshal.GetLastWin32Error();
            if (!ok) total = free = 0;
            return ok;
        }

        public static string LabelOf(string root) { var name = new StringBuilder(261); return GetVolumeInformation(root, name, name.Capacity, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0) ? name.ToString().Trim() : ""; }
        public static string GuidOf(string root) { var name = new StringBuilder(64); return GetVolumeName(root, name, name.Capacity) ? name.ToString().Trim('\\', '?').ToLowerInvariant() : null; }
        public static string DeviceOf(string letter) { var name = new StringBuilder(512); return QueryDosDevice(letter, name, name.Capacity) > 0 ? name.ToString() : ""; }

        public static string RemoteOf(string letter)
        {
            int size = 1024; var name = new StringBuilder(size);
            int result = WNetGetConnection(letter, name, ref size);
            return (result == 0 || result == 1201) && name.Length > 0 ? name.ToString() : null; // 1201: gemerkt, aber getrennt
        }

        private static SafeFileHandle Open(string letter, uint access) { return CreateFile(@"\\.\" + letter, access, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); }

        /// <summary>Hersteller, Modell und Seriennummer des Geräts, dazu Partition und Steckplatz. Weckt nichts auf und braucht keine Rechte.</summary>
        public static Identity Identify(string letter)
        {
            using (SafeFileHandle h = Open(letter, 0))
            {
                if (h.IsInvalid) return null;
                var b = new byte[1024];
                if (!DeviceIoControl(h, 0x2D1400, new byte[12], 12, b, b.Length, out int length, IntPtr.Zero) || length < 36) return null; // IOCTL_STORAGE_QUERY_PROPERTY
                string Text(int at) { int from = BitConverter.ToInt32(b, at); if (from <= 0 || from >= length) return ""; int to = Array.IndexOf(b, (byte)0, from); return Encoding.ASCII.GetString(b, from, (to < 0 ? length : to) - from).Trim(); }
                var id = new Identity { Bus = BitConverter.ToInt32(b, 28) };
                string serial = Text(24), partition = "", slot = "";
                if (DeviceIoControl(h, 0x2D1080, null, 0, b = new byte[12], 12, out _, IntPtr.Zero)) partition = BitConverter.ToInt32(b, 8).ToString(); // IOCTL_STORAGE_GET_DEVICE_NUMBER
                var s = new byte[8];
                if (DeviceIoControl(h, 0x41018, null, 0, s, 8, out _, IntPtr.Zero)) slot = s[7].ToString(); // IOCTL_SCSI_GET_ADDRESS: LUN
                b = new byte[1024];
                DeviceIoControl(h, 0x2D1400, new byte[12], 12, b, b.Length, out length, IntPtr.Zero);
                string model = (Text(12) + " " + Text(16)).Trim();
                if (serial.Length == 0 && model.Length == 0) return id;
                id.Text = (model + "/" + serial + "/" + (partition == "0" || partition == "-1" ? "1" : partition) + "/" + slot).ToLowerInvariant();
                return id;
            }
        }

        private static bool NumberOf(SafeFileHandle h, out int type, out int number)
        {
            var b = new byte[12];
            bool ok = DeviceIoControl(h, 0x2D1080, null, 0, b, 12, out _, IntPtr.Zero);
            type = BitConverter.ToInt32(b, 0); number = BitConverter.ToInt32(b, 4);
            return ok;
        }

        /// <summary>Ist das Laufwerk wirklich weg? Erst dann heißt es "kann entfernt werden".</summary>
        public static bool Gone(Volume v, int wait = 3000)
        {
            for (int waited = 0; ; waited += 200)
            {
                if (GetDriveType(v.Root) == 1 || GuidOf(v.Root) == null) return true;
                if (waited >= wait) return false;
                Thread.Sleep(200);
            }
        }

        /// <summary>Wie "Hardware sicher entfernen": meldet das ganze Gerät ab. diskOnly: nur den Datenträger, nicht das, woran er hängt.</summary>
        public static bool EjectDevice(string letter, bool diskOnly)
        {
            int type, number;
            using (SafeFileHandle h = Open(letter, 0)) if (h.IsInvalid || !NumberOf(h, out type, out number)) return false;
            uint? node = NodeOf(type, number);
            uint parent = 0;
            if (node == null || !diskOnly && CM_Get_Parent(out parent, node.Value, 0) != 0) return false;
            if (diskOnly) parent = node.Value;
            var name = new StringBuilder(260);
            return CM_Request_Device_EjectW(parent, out int veto, name, name.Capacity, 0) == 0 && veto == 0;
        }

        private static uint? NodeOf(int type, int number)
        {
            Guid disks = new Guid("53F56307-B6BF-11D0-94F2-00A0C91EFB8B");
            IntPtr set = SetupDiGetClassDevs(ref disks, IntPtr.Zero, IntPtr.Zero, 0x12); // vorhandene, mit Schnittstelle
            if (set == new IntPtr(-1)) return null;
            try
            {
                var data = new SP_INTERFACE { Size = Marshal.SizeOf<SP_INTERFACE>() };
                for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref disks, i, ref data); i++)
                {
                    var info = new SP_DEVINFO_DATA { Size = Marshal.SizeOf<SP_DEVINFO_DATA>() };
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out int needed, ref info);
                    if (needed <= 0) continue;
                    IntPtr detail = Marshal.AllocHGlobal(needed);
                    try
                    {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref data, detail, needed, out _, ref info)) continue;
                        using (SafeFileHandle h = CreateFile(Marshal.PtrToStringUni(detail + 4), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                            if (!h.IsInvalid && NumberOf(h, out int t, out int n) && t == type && n == number) return info.DevInst;
                    }
                    finally { Marshal.FreeHGlobal(detail); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return null;
        }

        /// <summary>Alles geschrieben und nichts mehr offen? Sperrt kurz und meldet das Dateisystem ab.</summary>
        public static bool Release(string letter)
        {
            using (SafeFileHandle h = Open(letter, 0xC0000000))
                return h.IsInvalid ? Marshal.GetLastWin32Error() == 5 // ohne Rechte prüft es Windows beim Auswerfen selbst
                    : DeviceIoControl(h, 0x90018, null, 0, null, 0, out _, IntPtr.Zero) && DeviceIoControl(h, 0x90020, null, 0, null, 0, out _, IntPtr.Zero); // FSCTL_LOCK_VOLUME, FSCTL_DISMOUNT_VOLUME
        }

        /// <summary>Schublade öffnen.</summary>
        public static bool EjectMedia(string letter)
        {
            using (SafeFileHandle h = Open(letter, 0x80000000)) return !h.IsInvalid && DeviceIoControl(h, 0x2D4808, null, 0, null, 0, out _, IntPtr.Zero); // IOCTL_STORAGE_EJECT_MEDIA
        }
    }
}
