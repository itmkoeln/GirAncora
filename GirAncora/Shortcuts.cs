using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace GirAncora
{
    /// <summary>Alles, was sich mit einer Tastenkombination auslösen lässt.</summary>
    public enum DockAction { ToggleDock, RotateLeft, RotateRight, NextIcon, PreviousIcon, Start, StartAsAdmin, Back, EditItem, RemoveItem, OpenSettings, NextDock, PreviousDock, Search, NewTask, NextMonitor, PutAside, PictureInPicture, Snapshot }

    /// <summary>Eine vom Standard abweichende Belegung in der Konfigurationsdatei.</summary>
    public class ShortcutBinding
    {
        [XmlAttribute] public DockAction Action { get; set; }
        /// <summary>Tastencode einschließlich Strg/Alt/Umschalt wie bei <see cref="Keys"/>; 0 = keine Taste.</summary>
        [XmlAttribute] public int Keys { get; set; }
        /// <summary>Nur für die systemweite Kombination.</summary>
        [XmlAttribute, System.ComponentModel.DefaultValue(false)] public bool Win { get; set; }
    }

    internal struct Shortcut : IEquatable<Shortcut>
    {
        public Keys Keys;
        public bool Win;

        public Shortcut(Keys keys, bool win = false) { Keys = keys; Win = win; }
        public Keys Key => Keys & Keys.KeyCode;
        public bool IsEmpty => Key == Keys.None;
        public bool HasModifier => Win || (Keys & Keys.Modifiers) != 0;
        public bool Equals(Shortcut other) { return Keys == other.Keys && Win == other.Win; }

        public override string ToString()
        {
            if (IsEmpty) return "–";
            var parts = new List<string>();
            if (Win) parts.Add("Win");
            if ((Keys & Keys.Control) != 0) parts.Add(L.T("KeyCtrl"));
            if ((Keys & Keys.Alt) != 0) parts.Add("Alt");
            if ((Keys & Keys.Shift) != 0) parts.Add(L.T("KeyShift"));
            parts.Add(KeyName(Key));
            return string.Join("+", parts);
        }

        private static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)(key - Keys.D0)).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "Num " + (int)(key - Keys.NumPad0);
            switch (key)
            {
                case Keys.Space: return L.T("KeySpace");
                case Keys.Left: return "←";
                case Keys.Right: return "→";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.Return: return L.T("KeyEnter");
                case Keys.Escape: return "Esc";
                case Keys.Delete: return L.T("KeyDelete");
                case Keys.Back: return "⌫";
                case Keys.Prior: return L.T("KeyPageUp");
                case Keys.Next: return L.T("KeyPageDown");
            }
            // Satzzeichen so anzeigen, wie sie auf der aktuellen Tastatur stehen
            int c = Native.MapVirtualKey((int)key, 2) & 0x7FFF;
            return c > 32 ? char.ToUpper((char)c).ToString() : key.ToString();
        }

        /// <summary>Tasten, die beim Tippen ein Zeichen ergeben und im Dock für die Suche gebraucht werden.</summary>
        public bool TypesText
        {
            get
            {
                if (Win || (Keys & (Keys.Control | Keys.Alt)) != 0) return false;
                int c = Native.MapVirtualKey((int)Key, 2) & 0x7FFF;
                return c >= 32 && Key != Keys.Delete;
            }
        }
    }

    /// <summary>Aktuelle Belegung: Standard plus Abweichungen aus der Konfiguration.</summary>
    internal sealed class ShortcutMap
    {
        public static readonly DockAction[] Actions = (DockAction[])Enum.GetValues(typeof(DockAction));
        private readonly Dictionary<DockAction, Shortcut> _map = new Dictionary<DockAction, Shortcut>();

        public ShortcutMap(IEnumerable<ShortcutBinding> bindings)
        {
            foreach (DockAction action in Actions) _map[action] = Default(action);
            foreach (ShortcutBinding b in bindings ?? Enumerable.Empty<ShortcutBinding>())
                _map[b.Action] = new Shortcut((Keys)b.Keys, b.Win);
        }

        public Shortcut this[DockAction action] { get => _map[action]; set => _map[action] = value; }

        public static Shortcut Default(DockAction action)
        {
            switch (action)
            {
                case DockAction.ToggleDock: return new Shortcut(Keys.Control | Keys.Alt | Keys.Space);
                case DockAction.RotateLeft: return new Shortcut(Keys.Left);
                case DockAction.RotateRight: return new Shortcut(Keys.Right);
                case DockAction.NextIcon: return new Shortcut(Keys.Tab);
                case DockAction.PreviousIcon: return new Shortcut(Keys.Shift | Keys.Tab);
                case DockAction.Start: return new Shortcut(Keys.Return);
                case DockAction.StartAsAdmin: return new Shortcut(Keys.Control | Keys.Shift | Keys.Return);
                case DockAction.Back: return new Shortcut(Keys.Escape);
                case DockAction.EditItem: return new Shortcut(Keys.Control | Keys.Shift | Keys.E);
                case DockAction.RemoveItem: return new Shortcut(Keys.Control | Keys.Shift | Keys.Delete);
                case DockAction.NextDock: return new Shortcut(Keys.Control | Keys.PageDown);
                case DockAction.PreviousDock: return new Shortcut(Keys.Control | Keys.PageUp);
                case DockAction.NextMonitor: return new Shortcut(Keys.Control | Keys.Alt | Keys.Shift | Keys.M);
                case DockAction.PutAside: return new Shortcut(Keys.Control | Keys.Alt | Keys.Shift | Keys.B);
                case DockAction.PictureInPicture: return new Shortcut(Keys.Control | Keys.Alt | Keys.Shift | Keys.P);
                case DockAction.Snapshot: return new Shortcut(Keys.Control | Keys.Alt | Keys.Shift | Keys.S);
                case DockAction.NewTask: return new Shortcut(Keys.Control | Keys.Alt | Keys.Shift | Keys.T);
                case DockAction.Search: return new Shortcut(Keys.Control | Keys.Shift | Keys.F);
                default: return new Shortcut(Keys.Control | Keys.Shift | Keys.Oemcomma);
            }
        }

        /// <summary>Gilt systemweit, nicht nur im Dock.</summary>
        public static bool Global(DockAction action) { return action == DockAction.ToggleDock || action == DockAction.NewTask || action == DockAction.NextMonitor || action == DockAction.PutAside || action == DockAction.PictureInPicture || action == DockAction.Snapshot; }

        public DockAction? Find(Keys keys)
        {
            foreach (DockAction action in Actions)
                if (!Global(action) && !_map[action].IsEmpty && _map[action].Keys == keys) return action;
            return null;
        }

        /// <summary>Nur was vom Standard abweicht, damit spätere Standardänderungen ankommen.</summary>
        public List<ShortcutBinding> ToBindings()
        {
            return Actions.Where(a => !_map[a].Equals(Default(a)))
                .Select(a => new ShortcutBinding { Action = a, Keys = (int)_map[a].Keys, Win = _map[a].Win }).ToList();
        }

        public static string Name(DockAction action)
        {
            switch (action)
            {
                case DockAction.ToggleDock: return L.T("ActionToggleDock");
                case DockAction.RotateLeft: return L.T("ActionRotateLeft");
                case DockAction.RotateRight: return L.T("ActionRotateRight");
                case DockAction.NextIcon: return L.T("ActionNextIcon");
                case DockAction.PreviousIcon: return L.T("ActionPreviousIcon");
                case DockAction.Start: return L.T("ActionStart");
                case DockAction.StartAsAdmin: return L.T("ActionStartAsAdmin");
                case DockAction.Back: return L.T("ActionBack");
                case DockAction.EditItem: return L.T("ActionEdit");
                case DockAction.RemoveItem: return L.T("ActionRemove");
                case DockAction.NextDock: return L.T("ActionNextDock");
                case DockAction.PreviousDock: return L.T("ActionPreviousDock");
                case DockAction.Search: return L.T("ActionSearch");
                case DockAction.NewTask: return L.T("ActionNewTask");
                case DockAction.PutAside: return L.T("ActionAside");
                case DockAction.PictureInPicture: return L.T("ActionPip");
                case DockAction.Snapshot: return L.T("Snapshot");
                case DockAction.NextMonitor: return L.T("ActionNextMonitor");
                default: return L.T("ActionSettings");
            }
        }
    }

    /// <summary>Eingabefeld, das die nächste gedrückte Tastenkombination übernimmt.</summary>
    internal sealed class ShortcutBox : TextBox
    {
        private readonly bool _global;
        private Shortcut _value;

        public ShortcutBox(bool global)
        {
            _global = global;
            ReadOnly = true;
            ShortcutsEnabled = false;
            TextAlign = HorizontalAlignment.Center;
            Cursor = Cursors.Hand;
        }

        public Shortcut GetShortcut() { return _value; }
        public void SetShortcut(Shortcut value) { _value = value; Text = value.ToString(); }

        protected override void OnEnter(EventArgs e) { base.OnEnter(e); Text = L.T("PressKeys"); }
        protected override void OnLeave(EventArgs e) { base.OnLeave(e); Text = _value.ToString(); }
        protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); Text = L.T("PressKeys"); }

        protected override bool IsInputKey(Keys keyData) { return true; }

        // Auch Tab, Enter und Esc sollen belegbar sein, deshalb vor der Dialogsteuerung abfangen.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin) return true;
            bool win = _global && (Native.IsKeyDown((int)Keys.LWin) || Native.IsKeyDown((int)Keys.RWin));
            SetShortcut(new Shortcut(keyData, win));
            return true;
        }
    }
}
