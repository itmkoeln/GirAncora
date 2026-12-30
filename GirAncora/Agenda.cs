using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace GirAncora
{
    public enum CalendarKind { Link, Outlook, Dav }

    public class CalendarSource
    {
        [XmlAttribute] public CalendarKind Kind { get; set; }
        [XmlAttribute] public string Name { get; set; } = "";
        /// <summary>Geheime Adresse des Kalenders, mit dem Windows-Konto verschlüsselt: Wer sie kennt, kann den Kalender lesen.</summary>
        [XmlAttribute] public string Secret { get; set; }
        [XmlIgnore] public string Address { get => Protector.Open(Secret); set => Secret = Protector.Lock(value); }
        // nur für CalDAV; Key ist das verschlüsselte Kennwort
        [XmlAttribute] public string User { get; set; }
        [XmlAttribute] public string Key { get; set; }
        [XmlAttribute] public string Trusted { get; set; }
        public CalendarSource Copy() { return (CalendarSource)MemberwiseClone(); }

        // nur zur Laufzeit
        [XmlIgnore] internal string Raw, ETag, Problem;
        [XmlIgnore] internal List<CalendarEvent> Last;
    }

    /// <summary>Verschlüsselung von Windows, gebunden an Benutzer und PC.</summary>
    internal static class Protector
    {
        [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Size; public IntPtr Data; }
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CryptProtectData(ref Blob input, string text, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CryptUnprotectData(ref Blob input, IntPtr text, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr p);

        public static string Lock(string text) { return string.IsNullOrEmpty(text) ? null : System.Convert.ToBase64String(Run(Encoding.UTF8.GetBytes(text), true)); }

        /// <summary>null, wenn die Datei von einem anderen PC oder Benutzer stammt.</summary>
        public static string Open(string secret)
        {
            if (string.IsNullOrEmpty(secret)) return null;
            try { return Encoding.UTF8.GetString(Run(System.Convert.FromBase64String(secret), false)); }
            catch (Exception ex) when (ex is Win32Exception || ex is FormatException) { return null; }
        }

        private static byte[] Run(byte[] data, bool protect)
        {
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                var input = new Blob { Size = data.Length, Data = pin.AddrOfPinnedObject() };
                bool ok = protect ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out Blob output) : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!ok) throw new Win32Exception();
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                LocalFree(output.Data);
                return result;
            }
            finally { pin.Free(); }
        }
    }

    /// <summary>Termine aus allen Kalendern. Sie bleiben im Arbeitsspeicher; gespeichert werden nur die verschlüsselten Adressen.</summary>
    internal static class Agenda
    {
        private static readonly System.Windows.Forms.Timer Clock = new System.Windows.Forms.Timer { Interval = 20000 };
        private static readonly HashSet<string> Reminded = new HashSet<string>();
        private static Func<Settings> _settings = () => new Settings();
        private static bool _busy;
        private static DateTime _next = DateTime.MinValue;

        public static List<CalendarEvent> Events { get; private set; } = new List<CalendarEvent>();
        public static event Action Changed;
        public static bool Allowed => Features.On(Features.Calendar) && !Presenting.On;
        public static bool On => Allowed && Wanted;
        private static bool Wanted => LocalState.Current.Calendars.Count > 0 || SpecialDays.Any;
        /// <summary>Feiertage oder Geburtstage haben sich geändert.</summary>
        public static void Refreshed() { Changed?.Invoke(); }

        public static void Start(Func<Settings> settings)
        {
            _settings = settings;
            Clock.Tick += async (s, e) => { Remind(); await Weather.Refresh(); await Storms.Refresh(); await SpecialDays.Refresh(); SpecialDays.Remind(); await Refresh(false); await TaskStore.Tick(); await NoteStore.Tick(); };
            Clock.Start();
        }

        /// <summary>Was noch kommt oder gerade läuft, im eingestellten Zeitraum.</summary>
        public static List<CalendarEvent> Upcoming()
        {
            if (!On) return new List<CalendarEvent>();
            DateTime now = DateTime.Now, end = DateTime.Today.AddDays(Math.Max(1, _settings().CalendarDays));
            return Events.Where(e => e.End > now && e.Start < end).Concat(SpecialDays.Between(DateTime.Today, end)).OrderBy(e => e.Start.Date < DateTime.Today ? DateTime.Today : e.Start).ThenBy(e => !e.AllDay).ToList();
        }

        /// <summary>Nächster Termin mit Uhrzeit; ein laufender zählt noch zehn Minuten.</summary>
        public static CalendarEvent Next() { DateTime now = DateTime.Now; return Upcoming().FirstOrDefault(e => !e.AllDay && e.Start > now.AddMinutes(-10)); }

        public static async Task Refresh(bool force)
        {
            if (!Features.On(Features.Calendar) || !Wanted) { if (Events.Count > 0) { Events = new List<CalendarEvent>(); Changed?.Invoke(); } return; }
            if (_busy || !force && DateTime.UtcNow < _next) return;
            _busy = true;
            _next = DateTime.UtcNow.AddMinutes(15);
            try
            {
                Events = await Collect(DateTime.Today, DateTime.Today.AddDays(9));
                Changed?.Invoke();
                Remind();
            }
            finally { _busy = false; }
        }

        /// <summary>Alle Termine eines Zeitraums für den Monatskalender; der laufende Abgleich bleibt davon unberührt. null = gerade beschäftigt.</summary>
        public static async Task<List<CalendarEvent>> Look(DateTime from, DateTime to)
        {
            if (!Allowed) return new List<CalendarEvent>();
            if (_busy) return null;
            _busy = true;
            List<(CalendarSource Source, List<CalendarEvent> Last)> was = LocalState.Current.Calendars.Select(c => (c, c.Last)).ToList();
            try { return LocalState.Current.Calendars.Count == 0 ? new List<CalendarEvent>() : await Collect(from, to); }
            finally { foreach ((CalendarSource c, List<CalendarEvent> last) in was) c.Last = last; _busy = false; } // sonst zeigte ein Ausfall danach die Termine dieses Monats als nächste
        }

        private static async Task<List<CalendarEvent>> Collect(DateTime from, DateTime to)
        {
                List<CalendarSource> sources = LocalState.Current.Calendars.ToList();
                var all = new List<CalendarEvent>();
                for (int i = 0; i < sources.Count; i++)
                {
                    CalendarSource source = sources[i];
                    List<CalendarEvent> events = await (source.Kind == CalendarKind.Outlook ? OutlookCalendar.Read(source, from, to) : source.Kind == CalendarKind.Dav ? LoadDav(source, from, to) : Load(source, from, to));
                    foreach (CalendarEvent e in events) { e.Color = i; e.Key = i + "|" + e.Key; }
                    all.AddRange(events);
                }
                // Derselbe Termin in zwei Kalendern erscheint nur einmal.
                return all.GroupBy(e => (e.Start, e.End, e.Title)).Select(g => g.FirstOrDefault(e => e.Join != null) ?? g.First()).OrderBy(e => e.Start).ToList();
        }

        private static async Task<List<CalendarEvent>> LoadDav(CalendarSource source, DateTime from, DateTime to)
        {
            try
            {
                string address = source.Address, password = Protector.Open(source.Key);
                if (address == null || password == null) { source.Problem = L.T("CalendarOtherPc"); return new List<CalendarEvent>(); }
                using (var client = new DavClient(address, source.User, password, source.Trusted))
                {
                    List<DavResource> found = await client.Events(from, to);
                    source.Last = await Task.Run(() => found.SelectMany(r => IcsParser.Read(r.Data, from, to)).ToList());
                }
                source.Problem = null;
            }
            catch (DavException ex) { source.Problem = ex.Message; }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException) { ErrorLog.Write(ex); source.Problem = L.T("CalendarUnreachable"); }
            return source.Last?.ToList() ?? new List<CalendarEvent>(); // offline gilt der letzte Stand
        }

        private static async Task<List<CalendarEvent>> Load(CalendarSource source, DateTime from, DateTime to)
        {
            try
            {
                string address = source.Address;
                if (address == null) { source.Problem = L.T("CalendarOtherPc"); return new List<CalendarEvent>(); }
                source.Problem = null;
                if (address.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    using (var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }) { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 30 << 20 })
                    using (var request = new HttpRequestMessage(HttpMethod.Get, address))
                    {
                        request.Headers.UserAgent.ParseAdd("GirAncora/" + Updates.Installed);
                        if (source.Raw != null && source.ETag != null) request.Headers.TryAddWithoutValidation("If-None-Match", source.ETag);
                        using (HttpResponseMessage answer = await client.SendAsync(request))
                            if (answer.StatusCode != HttpStatusCode.NotModified)
                            {
                                answer.EnsureSuccessStatusCode();
                                string text = Encoding.UTF8.GetString(await answer.Content.ReadAsByteArrayAsync());
                                if (text.IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) throw new InvalidDataException();
                                source.Raw = text;
                                source.ETag = answer.Headers.ETag?.ToString();
                            }
                    }
                }
                else source.Raw = await Task.Run(() => File.ReadAllText(address, Encoding.UTF8));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is UriFormatException || ex is InvalidOperationException || ex is ArgumentException || ex is NotSupportedException) { source.Problem = L.T("CalendarUnreachable"); }
            string raw = source.Raw; // offline gilt der letzte Stand
            if (raw == null) return new List<CalendarEvent>();
            try { return await Task.Run(() => IcsParser.Read(raw, from, to)); }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is OverflowException) { ErrorLog.Write(ex); source.Problem = L.T("CalendarUnreachable"); return new List<CalendarEvent>(); }
        }

        private static void Remind()
        {
            int minutes = _settings().ReminderMinutes;
            if (minutes <= 0 || !On) return;
            DateTime now = DateTime.Now;
            foreach (CalendarEvent e in Events.Where(e => !e.AllDay && e.Start > now.AddMinutes(-2) && e.Start <= now.AddMinutes(minutes)).ToList())
                if (Reminded.Add(e.Key)) { if (Quiet.Active) Quiet.Notice(L.T("ReminderText", e.Start.ToString("t")), L.T("ReminderTitle"), () => CalendarForm.Open()); else ReminderForm.Show(e); }
        }

        public static void Join(CalendarEvent e)
        {
            if (IcsParser.FindJoin(e.Join) is string link) // noch einmal prüfen, bevor etwas geöffnet wird
                try { using (Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })) { } }
                catch (Win32Exception ex) { ErrorLog.Write(ex); }
        }

        public static string When(CalendarEvent e)
        {
            string day = e.Start.Date <= DateTime.Today ? L.T("Today") : e.Start.Date == DateTime.Today.AddDays(1) ? L.T("Tomorrow") : e.Start.ToString("ddd d. MMM", L.Culture);
            return e.AllDay ? day + ", " + L.T("AllDay") : day + ", " + e.Start.ToString("t") + (e.End > e.Start ? " – " + e.End.ToString("t") : "");
        }
    }

    /// <summary>Klassisches Outlook über seine Automatisierung. Gelesen wird nur, wenn es ohnehin läuft; gestartet wird es nie.</summary>
    internal static class OutlookCalendar
    {
        public static bool Installed => Type.GetTypeFromProgID("Outlook.Application") != null;

        public static Task<List<CalendarEvent>> Read(CalendarSource source, DateTime from, DateTime to)
        {
            var done = new TaskCompletionSource<List<CalendarEvent>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try { source.Problem = null; done.SetResult(ReadNow(source, from, to)); }
                catch (Exception ex) { source.Problem = L.T("CalendarUnreachable"); Debug.WriteLine(ex.Message); // eigener Faden: was hier durchginge, beendete das Programm
                    done.SetResult(new List<CalendarEvent>()); }
            }) { IsBackground = true, Name = "Outlook" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return done.Task;
        }

        private static List<CalendarEvent> ReadNow(CalendarSource source, DateTime from, DateTime to)
        {
            var result = new List<CalendarEvent>();
            Process[] running = Process.GetProcessesByName("OUTLOOK");
            foreach (Process p in running) p.Dispose();
            Type type = Type.GetTypeFromProgID("Outlook.Application");
            if (type == null || running.Length == 0) { source.Problem = L.T("OutlookNotRunning"); return result; }
            object app = null, session = null, folder = null, items = null;
            try
            {
                app = Activator.CreateInstance(type); // Outlook läuft nur einmal, das hier verbindet sich mit dem laufenden
                session = IconLoader.ComGet(app, "GetNamespace", BindingFlags.InvokeMethod, "MAPI");
                folder = IconLoader.ComGet(session, "GetDefaultFolder", BindingFlags.InvokeMethod, 9); // Kalender
                items = IconLoader.ComGet(folder, "Items");
                IconLoader.ComGet(items, "Sort", BindingFlags.InvokeMethod, "[Start]");
                items.GetType().InvokeMember("IncludeRecurrences", BindingFlags.SetProperty, null, items, new object[] { true });
                // Mit Serien hat die Liste kein Ende; deshalb ab "from" suchen und bei "to" aufhören. Outlook erwartet das Datumsformat des Systems.
                string filter = "[End] > '" + from.ToString("g", CultureInfo.CurrentCulture) + "' AND [Start] < '" + to.ToString("g", CultureInfo.CurrentCulture) + "'";
                object item = IconLoader.ComGet(items, "Find", BindingFlags.InvokeMethod, filter);
                for (int i = 0; item != null && i < 500; i++, item = IconLoader.ComGet(items, "FindNext", BindingFlags.InvokeMethod))
                    try
                    {
                        T Get<T>(string name, T other) => IconLoader.ComGet(item, name) is T v ? v : other;
                        int status = Get("MeetingStatus", 0);
                        if (status == 5 || status == 7) continue; // abgesagt
                        string place = Get("Location", "") ?? "";
                        result.Add(new CalendarEvent { Start = Get("Start", DateTime.MinValue), End = Get("End", DateTime.MinValue), AllDay = Get("AllDayEvent", false), Title = Get("Subject", "") ?? "", Location = place, Join = IcsParser.FindJoin(place) ?? IcsParser.FindJoin(Get("Body", "")), Key = Get("GlobalAppointmentID", "") + "|" + Get("Start", DateTime.MinValue).Ticks });
                    }
                    finally { Marshal.ReleaseComObject(item); }
                return result;
            }
            finally { foreach (object o in new[] { items, folder, session, app }) if (o != null) Marshal.ReleaseComObject(o); }
        }
    }
}
