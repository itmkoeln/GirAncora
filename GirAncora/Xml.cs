using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>
    /// Speichern und Laden aller eigenen XML-Dateien. Unsichtbare Steuerzeichen, etwa aus der Zwischenablage, sind in XML verboten:
    /// Sie ließen sich zwar schreiben, die Datei danach aber nicht mehr lesen. Beim Schreiben fallen sie weg, beim Lesen stören sie nicht.
    /// </summary>
    internal static class Xml
    {
        public static void Save<T>(TextWriter to, T value)
        {
            var writer = new Clean(to) { Formatting = Formatting.Indented, Indentation = 2 };
            new XmlSerializer(typeof(T)).Serialize(writer, value);
            writer.Flush();
        }

        public static T Load<T>(System.IO.TextReader from) { using (XmlReader r = XmlReader.Create(from, Lax)) return (T)new XmlSerializer(typeof(T)).Deserialize(r); }
        public static T Load<T>(Stream from) { using (XmlReader r = XmlReader.Create(from, Lax)) return (T)new XmlSerializer(typeof(T)).Deserialize(r); }
        private static readonly XmlReaderSettings Lax = new XmlReaderSettings { CheckCharacters = false, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

        /// <summary>Text ohne Zeichen, die XML nicht kennt; ein halbes Emoji zählt dazu.</summary>
        internal static string Plain(string text)
        {
            if (text == null) return null;
            StringBuilder b = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool pair = char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
                if (pair || XmlConvert.IsXmlChar(c)) { b?.Append(c); if (pair) { i++; b?.Append(text[i]); } }
                else b ??= new StringBuilder(text, 0, i, text.Length);
            }
            return b?.ToString() ?? text;
        }

        private sealed class Clean : XmlTextWriter
        {
            public Clean(TextWriter to) : base(to) { }
            public override void WriteString(string text)
            {
                text = Plain(text);
                // Umbrüche und Tabulatoren in Attributen würden beim Lesen sonst zu Leerzeichen
                if (text == null || WriteState != WriteState.Attribute || text.IndexOfAny(Breaks) < 0) { base.WriteString(text); return; }
                int from = 0;
                for (int i; (i = text.IndexOfAny(Breaks, from)) >= 0; from = i + 1) { if (i > from) base.WriteString(text.Substring(from, i - from)); WriteCharEntity(text[i]); }
                if (from < text.Length) base.WriteString(text.Substring(from));
            }
            private static readonly char[] Breaks = { '\r', '\n', '\t' };
        }
    }
}
