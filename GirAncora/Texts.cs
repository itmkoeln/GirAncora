using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace GirAncora
{
    /// <summary>
    /// Übersetzte Texte aus Texte\Strings*.resx. Strings.resx ist Englisch und gilt für alle nicht
    /// übersetzten Sprachen. Neue Sprache: Strings.xx.resx anlegen, hier und in der Projektdatei eintragen.
    /// </summary>
    internal static class L
    {
        private static readonly ResourceManager Resources = new ResourceManager("GirAncora.Strings", typeof(L).Assembly);
        private static readonly CultureInfo WindowsCulture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "nb" or "nn" ? CultureInfo.GetCultureInfo("no") : CultureInfo.CurrentUICulture;

        /// <summary>Kürzel und Eigenname der verfügbaren Sprachen.</summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> Languages = new[]
        {
            KeyValuePair.Create("da", "Dansk"),
            KeyValuePair.Create("de", "Deutsch"),
            KeyValuePair.Create("en", "English"),
            KeyValuePair.Create("es", "Español"),
            KeyValuePair.Create("fr", "Français"),
            KeyValuePair.Create("it", "Italiano"),
            KeyValuePair.Create("ksh", "Kölsch"),
            KeyValuePair.Create("nl", "Nederlands"),
            KeyValuePair.Create("no", "Norsk"),
            KeyValuePair.Create("pl", "Polski"),
            KeyValuePair.Create("pt", "Português"),
            KeyValuePair.Create("sv", "Svenska"),
            KeyValuePair.Create("tr", "Türkçe"),
            KeyValuePair.Create("uk", "Українська")
        };

        public static bool IsSupported(string language) { return Languages.Any(l => l.Key == language); }

        /// <summary>
        /// Selbst gemerkt: CurrentUICulture gehört zum Ausführungskontext und fällt nach einem
        /// Aufruf über SynchronizationContext.Post oder BeginInvoke auf den alten Wert zurück.
        /// </summary>
        public static CultureInfo Culture { get; private set; } = WindowsCulture;

        /// <summary>Stellt die Sprache um; leer = wie Windows.</summary>
        public static void Apply(string language)
        {
            CultureInfo culture = IsSupported(language) ? CultureInfo.GetCultureInfo(language) : WindowsCulture;
            Culture = culture;
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        /// <summary>Derselbe Text in einer anderen Sprache, etwa für eine Nachricht an andere.</summary>
        public static string In(string language, string key) { return (Resources.GetString(key, CultureInfo.GetCultureInfo(language)) ?? key).Replace("\\n", "\n"); }

        /// <summary>"\n" im Text ist ein Zeilenumbruch (nicht in \\nas). Er wird ersetzt, bevor etwas eingesetzt wird, sonst träfe es auch Pfade wie C:\neu.</summary>
        public static string T(string key)
        {
            string text = Resources.GetString(key, Culture) ?? key;
            for (int at = 0; (at = text.IndexOf("\\n", at, StringComparison.Ordinal)) >= 0; at++) if (at == 0 || text[at - 1] != '\\') text = text.Substring(0, at) + "\n" + text.Substring(at + 2);
            return text;
        }
        public static string T(string key, params object[] args) { return string.Format(T(key), args); }
    }
}
