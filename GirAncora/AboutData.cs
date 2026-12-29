using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace GirAncora
{
    /// <summary>Ein Eintrag der Lizenzliste.</summary>
    internal sealed class Component
    {
        public string Name = "", Version = "", Author = "", Description = "", License = "", Text = "";
        public bool Main;
    }

    /// <summary>
    /// Lizenztexte, die der Bau einbettet (siehe Ziel "LizenzhinweiseEinbetten" in der Projektdatei).
    /// Sie stammen aus genau den Paketen, die in dieser EXE stecken, und sind dadurch immer aktuell.
    /// </summary>
    internal static class Licenses
    {
        private const string Prefix = "Lizenzen/";

        /// <summary>Titel und Text je Datei.</summary>
        private static List<KeyValuePair<string, string>> Files()
        {
            Assembly assembly = typeof(Licenses).Assembly;
            var result = new List<KeyValuePair<string, string>>();
            foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)).OrderBy(n => n, StringComparer.Ordinal))
                result.Add(KeyValuePair.Create(name.Substring(Prefix.Length + 2), Read(assembly.GetManifestResourceStream(name)))); // "1-" am Anfang dient nur der Reihenfolge

            // Der Installer legt hier die Lizenz von Inno Setup ab.
            string folder = Path.Combine(AppContext.BaseDirectory, "Licenses");
            if (Directory.Exists(folder))
                foreach (string file in Directory.GetFiles(folder, "*.txt").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    result.Add(KeyValuePair.Create(Path.GetFileNameWithoutExtension(file), Read(File.OpenRead(file))));
            return result;
        }

        internal static string Read(Stream stream)
        {
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd().Replace("\r\n", "\n").Trim();
        }

        public static string ReadAll()
        {
            var text = new StringBuilder();
            string line = new string('=', 78);
            foreach (KeyValuePair<string, string> part in Files())
                text.AppendLine(line).AppendLine(part.Key).AppendLine(line).AppendLine().AppendLine(part.Value.Replace("\n", Environment.NewLine)).AppendLine();
            return text.ToString();
        }

        /// <summary>Zerlegt die Hinweise in einzelne Komponenten.</summary>
        public static List<Component> Components()
        {
            var list = new List<Component>();
            var libraries = new Dictionary<string, Component>(StringComparer.OrdinalIgnoreCase);
            string dotnetLicense = "";
            foreach (KeyValuePair<string, string> file in Files())
            {
                if (file.Key == "GirAncora") continue; // eigene Lizenz ist keine Drittkomponente
                if (file.Key.StartsWith("Third-party", StringComparison.Ordinal))
                {
                    int start = file.Value.IndexOf("The MIT License", StringComparison.Ordinal);
                    dotnetLicense = start < 0 ? file.Value : file.Value.Substring(start);
                    continue;
                }
                if (file.Key.StartsWith("Inno Setup", StringComparison.Ordinal))
                {
                    list.Add(new Component { Main = true, Name = "Inno Setup", Version = Regex.Match(file.Key, @"\d+(\.\d+)+").Value, Author = "Jordan Russell, Martijn Laan", License = "Inno Setup License", Description = L.T("DescInno"), Text = file.Value });
                    continue;
                }

                // "Microsoft.NETCore.App.Runtime.win-x64 10.0.1 - LICENSE"
                Match m = Regex.Match(file.Key, @"^(\S+) (\S+) - (.+)$");
                bool runtime = file.Key.StartsWith("Microsoft.NETCore.App", StringComparison.Ordinal), desktop = file.Key.StartsWith("Microsoft.WindowsDesktop", StringComparison.Ordinal);
                string name = runtime ? ".NET Runtime" : desktop ? ".NET Windows Desktop Runtime" : m.Success ? m.Groups[1].Value : file.Key;
                string version = m.Success ? m.Groups[2].Value : "";
                if (m.Success && m.Groups[3].Value.IndexOf("NOTICE", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    foreach (Component c in Split(file.Value, (name + " " + version).Trim()))
                        if (!libraries.ContainsKey(c.Name)) libraries[c.Name] = c;
                    continue;
                }
                list.Add(new Component
                {
                    Main = true, Name = name, Version = version, Author = Author(file.Value) ?? ".NET Foundation and Contributors", License = Kind(file.Value), Text = file.Value,
                    Description = runtime ? L.T("DescRuntime") : desktop ? L.T("DescDesktop") : ""
                });
            }

            // Kleine EXE und Entwicklung: .NET ist nicht eingebettet, wird aber benutzt.
            if (!list.Any(c => c.Name.StartsWith(".NET", StringComparison.Ordinal)))
                list.Insert(0, new Component { Main = true, Name = ".NET Runtime", Version = Environment.Version.ToString(), Author = ".NET Foundation and Contributors", License = "MIT", Description = L.T("DescRuntime"), Text = dotnetLicense });

            list = list.OrderBy(c => c.Name.StartsWith("Inno", StringComparison.Ordinal) ? 1 : 0).ToList();
            list.AddRange(libraries.Values.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase));
            return list;
        }

        /// <summary>Abschnitte beginnen mit "License notice for X" und einer Linie aus Strichen.</summary>
        private static IEnumerable<Component> Split(string text, string parent)
        {
            MatchCollection heads = Regex.Matches(text, @"^(?:License(?: notice)?|Third party notice) for (?<n>.+)\n-{3,}\s*\n", RegexOptions.Multiline);
            for (int i = 0; i < heads.Count; i++)
            {
                int from = heads[i].Index + heads[i].Length, to = i + 1 < heads.Count ? heads[i + 1].Index : text.Length;
                string body = text.Substring(from, to - from).Trim();
                string name = Regex.Replace(heads[i].Groups["n"].Value.Trim(), @"\s*\(https?://[^)]*\)", "").Replace("\"", "");
                if (name.StartsWith("The ", StringComparison.Ordinal)) name = name.Substring(4);
                if (name.Contains(' ')) name = char.ToUpperInvariant(name[0]) + name.Substring(1); // "code from ...", aber nicht "zlib-ng"
                yield return new Component { Name = name, Author = Author(body) ?? "", License = Kind(body), Text = body, Description = L.T("DescLibrary", parent) };
            }
        }

        private static string Author(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < Math.Min(40, lines.Length); i++)
            {
                string raw = lines[i];
                // "The Regents of the" + nächste Zeile
                if (i + 1 < lines.Length && Regex.IsMatch(raw, @"(?i)copyright.*\b(of|the|and|,)\s*$")) raw = raw.TrimEnd() + " " + lines[i + 1].Trim();
                Match m = Regex.Match(raw, @"copyright\s*(?:\(c\)|©|&copy;)?[\s:,]*(?:\(c\)\s*)?(?:[\d][\d\s,\-–]*(?:present)?)?[\s,]*(?:by\s+)?(?<a>[^\d\s(].*)$", RegexOptions.IgnoreCase);
                if (!m.Success) continue;
                string a = Regex.Replace(m.Groups["a"].Value, @"(?i)\s*all rights reserved\.?.*$|\s*[<(][^>)]*(@|http)[^>)]*[>)]|\s*\*+/?\s*$", "").Trim(' ', ',', '-', '*').TrimEnd('.');
                a = Regex.Replace(a, @"^(?:\(c\)\s*)?[\d\s,\-–]+", "");
                if (a.Length < 2 || Regex.IsMatch(a, @"^(notice|holder|owner|and |law|statement|in |or )", RegexOptions.IgnoreCase)) continue;
                return a.Length > 70 ? a.Substring(0, 68).TrimEnd() + "…" : a;
            }
            return null;
        }

        /// <summary>Kurzname der Lizenz anhand kennzeichnender Sätze; maßgeblich bleibt der Text.</summary>
        private static string Kind(string text)
        {
            string t = Regex.Replace(text, @"[\s*/#;]+", " ");
            bool Has(string part) => t.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
            var kinds = new List<string>();
            if (Has("Unicode, Inc") || Has("UNICODE LICENSE")) return "Unicode";
            if (Has("Apache License") || Has("apache.org/licenses")) kinds.Add("Apache-2.0");
            if (Has("Permission is hereby granted, free of charge")) kinds.Add("MIT");
            if (Has("Redistribution and use in source and binary forms")) kinds.Add(Has("advertising materials mentioning") ? "BSD-4-Clause" : Has("endorse or promote") ? "BSD-3-Clause" : "BSD-2-Clause");
            if (Has("must not be misrepresented") && Has("altered")) kinds.Add("zlib");
            if (Has("Boost Software License")) kinds.Add("BSL-1.0");
            if (Has("Permission to use, copy, modify, and") && Has("with or without fee")) kinds.Add("ISC");
            if (Has("Mozilla Public License")) kinds.Add("MPL-2.0");
            if (kinds.Count == 0 && Has("MIT License")) kinds.Add("MIT");
            if (kinds.Count == 0 && (Has("public domain") || Has("CC0") || Has("unencumbered"))) kinds.Add("Public Domain");
            return kinds.Count == 0 ? "" : string.Join(" / ", kinds.Take(2));
        }
    }

    /// <summary>Eine Version aus CHANGELOG.md.</summary>
    internal sealed class Release
    {
        public bool Internal;
        public string Version = "", Date = "";
        public List<string> Changes = new List<string>();

        /// <summary>
        /// Zeilen stehen im Format "Deutsch / English"; deutsche Oberfläche zeigt den ersten Teil,
        /// alle anderen den zweiten. Überschriften lauten "## 1.1.0 (2026-12-24)".
        /// </summary>
        public static List<Release> ReadAll()
        {
            var result = new List<Release>();
            bool german = L.Culture.TwoLetterISOLanguageName is "de" or "ksh";
            using (Stream stream = typeof(Release).Assembly.GetManifestResourceStream("CHANGELOG.md"))
                foreach (string line in Licenses.Read(stream).Split('\n'))
                {
                    Match head = Regex.Match(line, @"^## (\d\S*)(?: \((.+)\))?\s*$");
                    if (head.Success) { result.Add(new Release { Version = head.Groups[1].Value, Date = head.Groups[2].Value.Split(',')[0].Trim(), Internal = head.Groups[2].Value.Contains("intern") }); continue; }
                    if (result.Count == 0 || !line.StartsWith("- ", StringComparison.Ordinal)) continue;
                    string[] parts = line.Substring(2).Split(new[] { " / " }, StringSplitOptions.None);
                    result[result.Count - 1].Changes.Add(parts.Length == 2 ? parts[german ? 0 : 1] : line.Substring(2));
                }
            return result;
        }
    }
}
