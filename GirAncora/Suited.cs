using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Unter welchen Umständen etwas gestartet wurde. Nur Kürzel, keine Namen von Netzwerken, Programmen oder Terminen.</summary>
    public class SuitedStart
    {
        [XmlAttribute] public DateTime At { get; set; }
        /// <summary>Programm davor, Netzwerk und Zahl der Monitore, Termin in der Nähe; je als Prüfsumme, leer = nichts.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue("")] public string Front { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue("")] public string Place { get; set; } = "";
        [XmlAttribute, System.ComponentModel.DefaultValue("")] public string Event { get; set; } = "";
    }

    public class SuitedItem
    {
        public DockItem Item { get; set; }
        [XmlElement("Start")] public List<SuitedStart> Starts { get; set; } = new List<SuitedStart>();
    }

    /// <summary>
    /// Ring "Jetzt passend": lernt aus den eigenen Starts, was zu Uhrzeit, Programm, Ort und nächstem Termin gehört.
    /// Alles bleibt in Local.xml auf diesem PC. Gelernt wird nur, solange das Symbol in einem Dock liegt.
    /// </summary>
    internal static class Suited
    {
        public const string Action = "Suited";
        private const int Shown = 8, Items1 = 40, Each = 25;
        public static Func<bool> Wanted = () => false;
        private static List<SuitedItem> List => LocalState.Current.SuitedItems;
        private static string KeyOf(DockItem i) { return (i.ExpandedTarget + "|" + i.Arguments).ToLowerInvariant(); }

        internal static readonly Gadget[] Gadgets = { new Gadget { Action = Action, Feature = Features.Rings, Name = () => L.T("Suited"), Rgb = 0x3F7D58, Group = 1, Ring = Read, Empty = () => L.T("SuitedEmpty"),
            Draw = (g, pen, brush) => { g.DrawEllipse(pen, -24, -24, 48, 48); g.DrawLine(pen, 0, 0, 0, -14); g.DrawLine(pen, 0, 0, 10, 6); g.FillEllipse(brush, 13, 13, 14, 14); } } };

        private static string Short(string text) { return string.IsNullOrEmpty(text) ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("GirAncora" + text.ToLowerInvariant())), 0, 5); }

        /// <summary>program: zuletzt benutztes Programm vor dem Dock.</summary>
        internal static SuitedStart Around(string program)
        {
            CalendarEvent next = Agenda.On ? Agenda.Next() : null;
            bool soon = next != null && next.Start - DateTime.Now < TimeSpan.FromMinutes(20);
            return new SuitedStart
            {
                At = DateTime.Now, Front = Short(program == null ? null : System.IO.Path.GetFileName(program)),
                Place = Short(string.Join(";", Networks.Connected().OrderBy(n => n, StringComparer.OrdinalIgnoreCase)) + "|" + System.Windows.Forms.Screen.AllScreens.Length),
                Event = soon ? Short(next.Title.Length > 0 ? next.Title : "Termin") : ""
            };
        }

        public static void Count(DockItem item, string program)
        {
            if (item.Kind != ItemKind.Shortcut || item.OpenWith != null || string.IsNullOrWhiteSpace(item.Target) || !Features.On(Features.Rings) || !Wanted()) return;
            string key = KeyOf(item);
            SuitedStart now = Around(program);
            SuitedItem u = List.Find(x => x.Item != null && KeyOf(x.Item) == key);
            if (u == null) List.Add(u = new SuitedItem());
            u.Item = item.Copy(); u.Item.Children = new List<DockItem>(); u.Item.Rules = null; u.Item.Uid = null; u.Item.Note = null; u.Item.Mini = u.Item.ForGuests = false;
            u.Starts.Add(now);
            if (u.Starts.Count > Each) u.Starts.RemoveAt(0);
            while (List.Count > Items1) List.Remove(List.OrderBy(x => x.Starts.Count == 0 ? DateTime.MinValue : x.Starts[x.Starts.Count - 1].At).First());
            LocalState.Current.Save();
        }

        /// <summary>
        /// Jeder frühere Start zählt umso mehr, je ähnlicher die Umstände waren: Uhrzeit auf etwa anderthalb Stunden, gleicher Wochentag oder gleiche Art von Tag,
        /// dasselbe Programm davor, derselbe Ort, derselbe Termin. Ältere verlieren an Gewicht.
        /// </summary>
        internal static double Score(IEnumerable<SuitedStart> starts, SuitedStart now)
        {
            bool Free(DateTime d) => d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;
            double sum = 0;
            foreach (SuitedStart s in starts)
            {
                double apart = Math.Abs((s.At.TimeOfDay - now.At.TimeOfDay).TotalHours);
                if (apart > 12) apart = 24 - apart;
                double hour = Math.Exp(-apart * apart / (2 * 1.5 * 1.5)), day = s.At.DayOfWeek == now.At.DayOfWeek ? 1 : Free(s.At) == Free(now.At) ? 0.7 : 0.25;
                double fits = hour * day + (s.Front.Length > 0 && s.Front == now.Front ? 0.8 : 0) + (s.Event.Length > 0 && s.Event == now.Event ? 2.5 : 0);
                if (s.Place.Length > 0 && s.Place != now.Place) fits *= 0.5;
                sum += fits * Math.Pow(0.5, Math.Max(0, (now.At - s.At).TotalDays) / 30);
            }
            return sum;
        }

        private static string _program;
        /// <summary>Vor dem Öffnen des Rings im UI-Thread: Was war vorn?</summary>
        public static void Ask(string program) { _program = program; }

        private static List<DockItem> Read()
        {
            SuitedStart now = Around(_program);
            return List.ToArray().Where(u => u.Item != null).Select(u => (u.Item, Points: Score(u.Starts, now))).Where(x => x.Points > 0.15).OrderByDescending(x => x.Points).Take(Shown).Select(x => x.Item.Copy()).ToList();
        }

        public static void Clear() { List.Clear(); LocalState.Current.Save(); }
        public static void Forget(DockItem item) { string key = KeyOf(item); List.RemoveAll(u => u.Item == null || KeyOf(u.Item) == key); LocalState.Current.Save(); }
    }
}
