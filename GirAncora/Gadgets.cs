using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace GirAncora
{
    /// <summary>
    /// Ein Mini-Helfer mit allem, was Dock, Menüs und Einstellungen über ihn wissen müssen. Neue Helfer stehen nur noch hier;
    /// Name, Zeichen, Farbe und Zuordnung kommen aus dem Eintrag.
    /// </summary>
    internal sealed class Gadget
    {
        public string Action, Feature;
        public Func<string> Name;
        public int Rgb;
        /// <summary>0 Zeit, 1 Dateien, 2 Bildschirm, 3 Anzeigen, 4 Technik, 5 Werkzeuge, 6 Alltag, 7 Vorführen und Bedienen.</summary>
        public int Group;
        /// <summary>Zeichen um den Nullpunkt, etwa -27 bis 27.</summary>
        public Action<GlyphInk, Pen, SolidBrush> Draw;
        /// <summary>Öffnet ein Fenster oder tut etwas; im UI-Thread.</summary>
        public Action Open;
        /// <summary>Nimmt Dateien, die auf das Symbol gezogen werden; ein Klick fragt danach.</summary>
        public Action<string[]> Take;
        /// <summary>Oder: füllt einen Ring; läuft im Hintergrund.</summary>
        public Func<List<DockItem>> Ring;
        /// <summary>Hinweis, wenn der Ring leer ist.</summary>
        public Func<string> Empty;
        /// <summary>Einrichten: im Menü des Symbols und beim ersten Klick, solange Ready falsch ist.</summary>
        public Action Setup;
        public Func<bool> Ready;
        /// <summary>Zusätzliche Zeile unter der Maus.</summary>
        public Func<string> Live;
        /// <summary>Zahl oder Zeichen oben rechts am Symbol und kurzer Text darunter; läuft bei jedem Zeichnen, also nur Fertiges liefern.</summary>
        public Func<string> Badge, Under;
    }

    internal static class Gadgets
    {
        public static readonly Gadget[] All = SoundTools.Gadgets.Concat(DesktopTools.Gadgets).Concat(Snapshot.Gadgets).Concat(PlanTools.Gadgets).Concat(PaperTools.Gadgets).Concat(NewsTools.Gadgets).Concat(CareTools.Gadgets).Concat(PlayTools.Gadgets).Concat(TechTools.Gadgets).Concat(SmallTools.Gadgets).Concat(DayTools.Gadgets).Concat(PresentTools.Gadgets).Concat(RingTools.Gadgets).Concat(Suited.Gadgets).Concat(Aside.Gadgets).Concat(Recorder.Gadgets).Concat(DisplayTools.Gadgets).Concat(MediaTools.Gadgets).Concat(SafeTools.Gadgets).Concat(PlaceTools.Gadgets).Concat(DeskTools.Gadgets).Concat(Extensions.Gadgets).ToArray();
        private static readonly Dictionary<string, Gadget> ByAction = All.ToDictionary(g => g.Action);

        public static Gadget Of(string action) { return action != null && ByAction.TryGetValue(action, out Gadget g) ? g : null; }

        /// <summary>Eintrag in einem Ring. again: danach denselben Ring neu füllen, statt das Dock zu verlassen.</summary>
        public static DockItem Entry(string name, string glyph, Func<DockForm, string> run, bool again = false)
        {
            return new DockItem { Kind = ItemKind.Answer, Name = name, Data = new SearchAction { Glyph = glyph, Run = run, Again = again } };
        }

        internal static PointF P(float x, float y) { return new PointF(x, y); }
    }
}
