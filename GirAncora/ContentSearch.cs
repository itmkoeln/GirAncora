using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace GirAncora
{
    /// <summary>
    /// "?" vor der Eingabe sucht zusätzlich in Dateien: im Index, den Windows für die Suche im Startmenü ohnehin führt. GirAncora liest selbst keine Datei.
    /// </summary>
    internal static class ContentSearch
    {
        public const string Sign = "?";
        private static int _asked;

        public static bool Is(string search) { return search.TrimStart().StartsWith(Sign, StringComparison.Ordinal); }
        public static string Text(string search) { string t = search.TrimStart(); return Is(t) ? t.Substring(1).TrimStart() : search; }

        /// <summary>Nur Buchstaben und Ziffern gelangen in die Abfrage; mit Stern, damit angefangene Wörter treffen.</summary>
        internal static string Query(string text, int most)
        {
            string[] words = new string(text.Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(8).ToArray();
            if (words.Length == 0 || words.Sum(w => w.Length) < 3) return null;
            return "SELECT TOP " + most + " System.ItemPathDisplay FROM SystemIndex WHERE SCOPE='file:' AND CONTAINS(*, '" + string.Join(" AND ", words.Select(w => "\"" + w + "*\"")) + "') ORDER BY System.Search.Rank DESC";
        }

        /// <summary>done kommt aus einem Hintergrund-Thread und nur für die letzte Frage; null = der Index von Windows ist nicht da.</summary>
        public static void Find(string text, Action<List<string>> done)
        {
            int mine = Interlocked.Increment(ref _asked);
            string query = Query(text, 24);
            if (query == null) { done(new List<string>()); return; }
            var thread = new Thread(() =>
            {
                Thread.Sleep(280); // erst fertig tippen lassen
                if (mine != Volatile.Read(ref _asked)) return;
                List<string> found = null;
                object connection = null, set = null;
                try
                {
                    connection = Activator.CreateInstance(Type.GetTypeFromProgID("ADODB.Connection", true));
                    Set(connection, "ConnectionTimeout", 5); Set(connection, "CommandTimeout", 8);
                    Call(connection, "Open", "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';");
                    set = Call(connection, "Execute", query);
                    found = new List<string>();
                    if (!(bool)Get(set, "EOF"))
                    {
                        var rows = (object[,])Call(set, "GetRows");
                        for (int i = 0; i <= rows.GetUpperBound(1); i++) if (rows[0, i] is string path && path.Length > 0) found.Add(path);
                    }
                }
                catch (Exception ex) when (ex is COMException || ex is TargetInvocationException || ex is TypeLoadException || ex is InvalidCastException || ex is UnauthorizedAccessException) { Debug.WriteLine(ex.InnerException?.Message ?? ex.Message); }
                finally
                {
                    try { if (connection != null && Convert.ToInt32(Get(connection, "State")) != 0) Call(connection, "Close"); } catch (Exception ex) when (ex is COMException || ex is TargetInvocationException) { }
                    if (set != null) Marshal.FinalReleaseComObject(set);
                    if (connection != null) Marshal.FinalReleaseComObject(connection);
                }
                if (mine == Volatile.Read(ref _asked)) done(found);
            }) { IsBackground = true, Name = "Dateisuche" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private static object Call(object o, string name, params object[] args) { return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args); }
        private static object Get(object o, string name) { return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null); }
        private static void Set(object o, string name, object value) { o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new[] { value }); }
    }

    internal sealed partial class DockForm
    {
        private string _foundFor;
        private List<string> _found;

        /// <summary>Treffer aus Dateien, hinter Apps und Befehlen; beim ersten Mal noch leer, sie kommen nach.</summary>
        private List<DockItem> FileHits(string text)
        {
            if (text != _foundFor)
            {
                _foundFor = text; _found = new List<string>();
                ContentSearch.Find(text, list => Post(() =>
                {
                    if (_foundFor != text || !Searching) return;
                    if (list == null) { ShowHint(L.T("ContentOff"), 5); return; }
                    _found = list;
                    if (list.Count > 0) { DockItem was = _hot?.Item; SetSearch(_search); if (was != null && _cells.Find(c => c.Item.Name == was.Name && c.Item.Target == was.Target) is Cell again) { _hot = again; Turn(again, true); Render(); } }
                }));
            }
            return _found.Select(f => new DockItem { Kind = ItemKind.Shortcut, Name = Path.GetFileName(f.TrimEnd('\\')), Target = f }).ToList();
        }
    }
}
