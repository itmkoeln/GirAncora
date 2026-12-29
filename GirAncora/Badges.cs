using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GirAncora
{
    /// <summary>Was über die Fenster eines Eintrags bekannt ist.</summary>
    internal sealed class RunInfo
    {
        public int Count, Unread;
        public readonly List<IntPtr> Windows = new List<IntPtr>();

        public bool SameAs(RunInfo other) { return Count == other.Count && Unread == other.Unread && new HashSet<IntPtr>(Windows).SetEquals(other.Windows); }

        /// <summary>Zahl der ungelesenen Nachrichten aus dem Fenstertitel; 0 = keine Angabe. "Bericht (2).docx" zählt nicht.</summary>
        public static int UnreadIn(string title)
        {
            Match m = Regex.Match(title ?? "", @"^\s*[\(\[](\d{1,4})\+?[\)\]]\s*\S", RegexOptions.CultureInvariant);
            if (!m.Success) m = Regex.Match(title ?? "", @"\b(?:Posteingang|Inbox|Posta in arrivo|Bandeja de entrada|A receber|Caixa de Entrada|Gelen Kutusu|Boîte de réception|Postvak IN|Inkorgen|Indbakke|Innboks|Skrzynka odbiorcza|Вхідні)\s*[\(\[](\d{1,4})\+?[\)\]]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return m.Success ? int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        }
    }

    /// <summary>Merkt sich, welche Fenster in der Taskleiste blinken, bis sie aktiviert werden.</summary>
    internal sealed class AttentionWatcher : NativeWindow, IDisposable
    {
        private readonly int _message;
        private readonly HashSet<IntPtr> _flashing = new HashSet<IntPtr>();
        public event Action Changed;

        public AttentionWatcher()
        {
            CreateHandle(new CreateParams { Caption = "GirAncora Hinweise" });
            _message = Native.RegisterWindowMessage("SHELLHOOK");
            Native.RegisterShellHookWindow(Handle);
        }

        public bool IsFlashing(IntPtr window) { return _flashing.Contains(window); }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == _message && _message != 0)
            {
                bool changed = false;
                switch ((int)m.WParam)
                {
                    case 0x8006: changed = Native.GetForegroundWindow() != m.LParam && _flashing.Add(m.LParam); break; // HSHELL_FLASH
                    case 4: case 0x8004: case 2: changed = _flashing.Remove(m.LParam); break; // aktiviert oder geschlossen
                }
                if (changed) Changed?.Invoke();
            }
            base.WndProc(ref m);
        }

        public void Dispose() { Native.DeregisterShellHookWindow(Handle); DestroyHandle(); }
    }
}
