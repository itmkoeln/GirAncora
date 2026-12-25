using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Wie oft ein Treffer aus der Suche gewählt wurde. Bleibt auf diesem PC.</summary>
    public class SearchUse
    {
        [XmlAttribute] public string Key { get; set; } = "";
        [XmlAttribute] public int Count { get; set; }
        [XmlAttribute] public DateTime Last { get; set; }
    }

    /// <summary>Wie gut passt ein Eintrag zur Eingabe? Kleiner ist besser, -1 = gar nicht.</summary>
    internal static class SearchRank
    {
        private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace; // "ubersicht" findet "Übersicht"
        private const int Keep = 60;

        public static int Of(string name, string file, string search)
        {
            name = name ?? "";
            string text = search.Trim();
            if (text.Length == 0) return -1;
            CompareInfo c = CultureInfo.CurrentCulture.CompareInfo;
            if (c.IsPrefix(name, text, Loose)) return 0;
            if (AtWord(c, name, text)) return 1;
            string[] terms = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length > 1 && terms.All(t => AtWord(c, name, t))) return 2;
            if (text.Length > 1 && terms.Length == 1 && c.IsPrefix(Initials(name), text, Loose)) return 3;
            if (terms.All(t => c.IndexOf(name, t, Loose) >= 0)) return 4;
            return file != null && file.Contains(text, StringComparison.OrdinalIgnoreCase) ? 5 : -1;
        }

        private static bool AtWord(CompareInfo c, string name, string term)
        {
            for (int at = c.IndexOf(name, term, Loose); at >= 0; at = at + 1 < name.Length ? c.IndexOf(name, term, at + 1, Loose) : -1)
                if (at == 0 || !char.IsLetterOrDigit(name[at - 1]) || char.IsUpper(name[at]) && char.IsLower(name[at - 1])) return true;
            return false;
        }

        /// <summary>"Visual Studio Code" wird "VSC", "OneNote" wird "ON".</summary>
        internal static string Initials(string name)
        {
            var s = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
                if (char.IsLetterOrDigit(name[i]) && (i == 0 || !char.IsLetterOrDigit(name[i - 1]) || char.IsUpper(name[i]) && char.IsLower(name[i - 1]))) s.Append(name[i]);
            return s.ToString();
        }

        private static string KeyOf(DockItem item) { return string.IsNullOrEmpty(item.Target) ? item.Name ?? "" : item.Target; }

        /// <summary>Häufigkeit, die mit der Zeit verblasst: Was seit Monaten niemand wählt, drängt sich nicht mehr vor.</summary>
        public static double Habit(DockItem item)
        {
            string key = KeyOf(item);
            SearchUse u = LocalState.Current.SearchUses.Find(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            return u == null ? 0 : u.Count / (1 + Math.Max(0, (DateTime.UtcNow - u.Last).TotalDays) / 30);
        }

        public static void Chosen(DockItem item)
        {
            if (item.Kind == ItemKind.Answer || item.Kind == ItemKind.Info || item.Kind == ItemKind.Window) return;
            string key = KeyOf(item);
            if (key.Length == 0) return;
            List<SearchUse> uses = LocalState.Current.SearchUses;
            SearchUse u = uses.Find(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            if (u == null) uses.Add(u = new SearchUse { Key = key });
            u.Count = Math.Min(u.Count + 1, 1000);
            u.Last = DateTime.UtcNow;
            if (uses.Count > Keep) uses.Remove(uses.OrderBy(x => x.Last).First());
            LocalState.Current.Save();
        }
    }
}
