using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GirAncora.Desktop.Models;
using GirAncora.Platform;

namespace GirAncora.Desktop.Services
{
    /// <summary>Liest CalDAV-Kalender über GirAncora.Core (DavClient + IcsParser) und erkennt Meeting-Links.</summary>
    internal static class CalendarService
    {
        public static List<CalendarEvent> Events { get; private set; } = new List<CalendarEvent>();

        public static async Task RefreshAsync(IPlatformServices platform, int days)
        {
            var all = new List<CalendarEvent>();
            DateTime from = DateTime.Today;
            DateTime to = from.AddDays(Math.Clamp(days, 1, 7) + 1);

            foreach (CalendarSource src in LocalState.Current.Calendars.Where(c => c.Enabled && !string.IsNullOrWhiteSpace(c.Url)))
            {
                try
                {
                    string pwd = platform.UnprotectSecret(src.Secret, "cal:" + src.Id);
                    using var client = new DavClient(src.Url, src.User ?? "", pwd ?? "", src.TrustedCert);
                    var resources = await client.Events(from, to);
                    foreach (DavResource res in resources)
                    {
                        if (string.IsNullOrWhiteSpace(res.Data)) continue;
                        all.AddRange(IcsParser.Read(res.Data, from, to));
                    }
                }
                catch { }
            }

            Events = all.OrderBy(e => e.Start).ToList();
        }

        public static CalendarEvent NextUpcoming()
        {
            DateTime now = DateTime.Now;
            return Events.FirstOrDefault(e => e.End > now && !e.AllDay) ?? Events.FirstOrDefault(e => e.End > now);
        }
    }
}
