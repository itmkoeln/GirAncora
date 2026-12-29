using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace GirAncora
{
    internal sealed class DavException : Exception
    {
        public readonly bool Login, Changed;
        /// <summary>Fingerabdruck eines Zertifikats, dem Windows nicht vertraut; der Benutzer kann es bestätigen.</summary>
        public readonly string Certificate;
        public DavException(string message, bool login = false, bool changed = false, string certificate = null) : base(message) { Login = login; Changed = changed; Certificate = certificate; }
    }

    /// <summary>Kalender oder Aufgabenliste auf dem Server.</summary>
    internal sealed class DavCollection { public Uri Address; public string Name = ""; public bool Events, Tasks, Writable = true; }
    internal sealed class DavResource { public Uri Address; public string ETag, Data; }

    /// <summary>
    /// Kleiner CalDAV-Client (RFC 4791) für Nextcloud, iCloud, Synology und andere. Das Kennwort geht nur verschlüsselt
    /// und nur an den eingetragenen Server; Weiterleitungen auf fremde Server werden nicht verfolgt.
    /// </summary>
    internal sealed class DavClient : IDisposable
    {
        private static readonly XNamespace D = "DAV:", C = "urn:ietf:params:xml:ns:caldav";
        private readonly HttpClient _http;
        private readonly Uri _start;
        private string _refused;

        public DavClient(string address, string user, string password, string trusted)
        {
            _start = Check(address);
            var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate };
            handler.ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None) return true;
                string print = certificate == null ? null : certificate.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256);
                if (print != null && print == trusted) return true; // vom Benutzer bestätigt, etwa beim NAS im eigenen Netz
                _refused = print;
                return false;
            };
            _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 40 << 20 };
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password)));
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("GirAncora/" + Updates.Installed);
        }

        public void Dispose() { _http.Dispose(); }

        /// <summary>Ergänzt https:// und lehnt unverschlüsselte Adressen ab: Sonst könnte jeder im Netz das Kennwort mitlesen.</summary>
        public static Uri Check(string address)
        {
            address = (address ?? "").Trim();
            if (address.Length > 0 && address.IndexOf("://", StringComparison.Ordinal) < 0) address = "https://" + address;
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri uri) || !Allowed(uri)) throw new DavException(L.T("DavBadAddress"));
            return uri;
        }

        private static bool Allowed(Uri uri) { return uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback; }

        /// <summary>Derselbe Server; iCloud verteilt Konten auf Rechner wie p42-caldav.icloud.com.</summary>
        private bool SameServer(Uri uri)
        {
            string a = _start.IdnHost.ToLowerInvariant(), b = uri.IdnHost.ToLowerInvariant();
            return Allowed(uri) && (a == b && (uri.Port == _start.Port || uri.Scheme == Uri.UriSchemeHttps) || a.EndsWith(".icloud.com", StringComparison.Ordinal) && b.EndsWith(".icloud.com", StringComparison.Ordinal));
        }

        private async Task<(HttpStatusCode Status, string Text, string ETag, Uri Address)> Send(string method, Uri address, string body, string depth = null, string ifMatch = null, bool create = false, string type = "application/xml")
        {
            for (int hop = 0; hop < 6; hop++)
            {
                if (!SameServer(address)) throw new DavException(L.T("DavOtherServer", address.Host));
                using (var request = new HttpRequestMessage(new HttpMethod(method), address))
                {
                    if (body != null) { request.Content = new StringContent(body, Encoding.UTF8); request.Content.Headers.ContentType = new MediaTypeHeaderValue(type) { CharSet = "utf-8" }; }
                    if (depth != null) request.Headers.Add("Depth", depth);
                    if (ifMatch != null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
                    if (create) request.Headers.TryAddWithoutValidation("If-None-Match", "*");
                    try
                    {
                        using (HttpResponseMessage answer = await _http.SendAsync(request).ConfigureAwait(false))
                        {
                            int code = (int)answer.StatusCode;
                            if ((code == 301 || code == 302 || code == 307 || code == 308) && answer.Headers.Location != null) { address = Join(address, answer.Headers.Location.OriginalString); continue; }
                            if (code == 401 || code == 403 && method == "PROPFIND") throw new DavException(L.T("DavLogin"), login: true);
                            string tag = answer.Headers.TryGetValues("ETag", out IEnumerable<string> tags) ? tags.FirstOrDefault() : null;
                            return (answer.StatusCode, await answer.Content.ReadAsStringAsync().ConfigureAwait(false), tag, address);
                        }
                    }
                    catch (HttpRequestException ex)
                    {
                        if (_refused != null) throw new DavException(L.T("DavCertificate"), certificate: _refused);
                        throw new DavException(L.T("CalendarUnreachable") + (ex.InnerException == null ? "" : " (" + ex.InnerException.Message + ")"));
                    }
                    catch (Exception ex) when (ex is TaskCanceledException || ex is InvalidOperationException || ex is IOException) { throw new DavException(L.T("CalendarUnreachable")); }
                }
            }
            throw new DavException(L.T("CalendarUnreachable"));
        }

        public void WantJson() { _http.DefaultRequestHeaders.Accept.ParseAdd("application/json"); }

        /// <summary>Für die Notizen-App von Nextcloud: gleicher Schutz für Kennwort und Zertifikat.</summary>
        public async Task<(HttpStatusCode Status, string Text)> Json(string method, Uri address, string body, string ifMatch)
        {
            var a = await Send(method, address, body, ifMatch: ifMatch, type: "application/json").ConfigureAwait(false);
            return (a.Status, a.Text);
        }

        private static XElement Parse(string text)
        {
            try { using (XmlReader r = XmlReader.Create(new StringReader(text), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) return XDocument.Load(r).Root; }
            catch (XmlException) { return null; }
        }

        /// <summary>Eigenschaften mit Status 200 je Eintrag der Antwort.</summary>
        private static IEnumerable<(string Href, XElement Props)> Responses(XElement root)
        {
            foreach (XElement r in root?.Elements(D + "response") ?? Enumerable.Empty<XElement>())
            {
                var props = new XElement(D + "prop");
                foreach (XElement s in r.Elements(D + "propstat")) if (((string)s.Element(D + "status") ?? "200").Contains("200")) props.Add(s.Elements(D + "prop").Elements());
                yield return (((string)r.Element(D + "href") ?? "").Trim(), props);
            }
        }

        private const string Ns = " xmlns:d=\"DAV:\" xmlns:c=\"urn:ietf:params:xml:ns:caldav\"";

        /// <summary>Sucht Kalender und Aufgabenlisten des Benutzers; es genügt die Adresse des Servers.</summary>
        public async Task<List<DavCollection>> Discover()
        {
            var tries = new List<Uri> { _start };
            foreach (string path in new[] { "/.well-known/caldav", "/remote.php/dav/", "/caldav/", "/caldav.php/" }) { var u = new Uri(_start, path); if (!tries.Contains(u)) tries.Add(u); }
            DavException last = null;
            foreach (Uri start in tries)
            {
                (HttpStatusCode Status, string Text, string ETag, Uri Address) a;
                try { a = await Send("PROPFIND", start, "<d:propfind" + Ns + "><d:prop><d:current-user-principal/><c:calendar-home-set/><d:resourcetype/></d:prop></d:propfind>", "0").ConfigureAwait(false); }
                catch (DavException ex) when (!ex.Login && ex.Certificate == null) { last = ex; continue; } // falsches Kennwort nicht mehrfach probieren, sonst sperrt der Server
                if ((int)a.Status != 207) continue;
                (string Href, XElement Props) me = Responses(Parse(a.Text)).FirstOrDefault();
                if (me.Props == null) continue;
                string home = Href(me.Props.Element(C + "calendar-home-set")), principal = Href(me.Props.Element(D + "current-user-principal"));
                Uri at = a.Address;
                if (home == null && principal != null)
                {
                    a = await Send("PROPFIND", Join(at, principal), "<d:propfind" + Ns + "><d:prop><c:calendar-home-set/></d:prop></d:propfind>", "0").ConfigureAwait(false);
                    home = Responses(Parse(a.Text)).Select(r => Href(r.Props.Element(C + "calendar-home-set"))).FirstOrDefault(h => h != null);
                    at = a.Address;
                }
                if (home == null && IsCalendar(me.Props)) home = at.AbsolutePath; // direkt die Adresse eines Kalenders
                if (home == null) continue;
                List<DavCollection> found = await List(Join(at, home)).ConfigureAwait(false);
                if (found.Count > 0) return found;
            }
            throw last ?? new DavException(L.T("DavNothing"));
        }

        private static Uri Join(Uri from, string to) { return Uri.TryCreate(from, to, out Uri u) ? u : throw new DavException(L.T("CalendarUnreachable")); }
        private static string Href(XElement e) { string h = ((string)e?.Element(D + "href"))?.Trim(); return string.IsNullOrEmpty(h) ? null : h; }
        private static bool IsCalendar(XElement props) { return props.Element(D + "resourcetype")?.Element(C + "calendar") != null; }

        private async Task<List<DavCollection>> List(Uri home)
        {
            var a = await Send("PROPFIND", home, "<d:propfind" + Ns + "><d:prop><d:displayname/><d:resourcetype/><c:supported-calendar-component-set/><d:current-user-privilege-set/></d:prop></d:propfind>", "1").ConfigureAwait(false);
            var result = new List<DavCollection>();
            foreach ((string href, XElement p) in Responses(Parse(a.Text)))
            {
                if (!IsCalendar(p) || href.Length == 0) continue;
                Uri address = Join(a.Address, href);
                if (!SameServer(address)) continue;
                List<string> kinds = p.Element(C + "supported-calendar-component-set")?.Elements(C + "comp").Select(c => ((string)c.Attribute("name") ?? "").ToUpperInvariant()).ToList() ?? new List<string>();
                XElement rights = p.Element(D + "current-user-privilege-set");
                string name = ((string)p.Element(D + "displayname") ?? "").Trim();
                result.Add(new DavCollection
                {
                    Address = address,
                    Name = name.Length > 0 ? name : Uri.UnescapeDataString(address.Segments.Last().Trim('/')),
                    Events = kinds.Count == 0 || kinds.Contains("VEVENT"), Tasks = kinds.Count == 0 || kinds.Contains("VTODO"),
                    Writable = rights == null || rights.Descendants().Any(x => x.Name == D + "write" || x.Name == D + "write-content" || x.Name == D + "all")
                });
            }
            return result;
        }

        public Task<List<DavResource>> Events(DateTime from, DateTime to)
        {
            string Utc(DateTime t) => t.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
            return Query("<c:comp-filter name=\"VEVENT\"><c:time-range start=\"" + Utc(from) + "\" end=\"" + Utc(to) + "\"/></c:comp-filter>");
        }

        public Task<List<DavResource>> Tasks() { return Query("<c:comp-filter name=\"VTODO\"/>"); }

        private async Task<List<DavResource>> Query(string filter)
        {
            var a = await Send("REPORT", _start, "<c:calendar-query" + Ns + "><d:prop><d:getetag/><c:calendar-data/></d:prop><c:filter><c:comp-filter name=\"VCALENDAR\">" + filter + "</c:comp-filter></c:filter></c:calendar-query>", "1").ConfigureAwait(false);
            XElement root = (int)a.Status == 207 ? Parse(a.Text) : null;
            if (root == null) throw new DavException(L.T("CalendarUnreachable") + " (" + (int)a.Status + ")");
            return Responses(root).Where(r => r.Props.Element(C + "calendar-data") != null)
                .Select(r => new DavResource { Address = Join(a.Address, r.Href), ETag = ((string)r.Props.Element(D + "getetag"))?.Trim(), Data = (string)r.Props.Element(C + "calendar-data") }).ToList();
        }

        /// <summary>etag null = neu anlegen. Hat inzwischen jemand anderes geändert, wird nichts überschrieben.</summary>
        public async Task Put(Uri address, string data, string etag)
        {
            var a = await Send("PUT", address, data, ifMatch: etag, create: etag == null, type: "text/calendar").ConfigureAwait(false);
            Written(a.Status);
        }

        public async Task Delete(Uri address, string etag)
        {
            var a = await Send("DELETE", address, null, ifMatch: etag).ConfigureAwait(false);
            if (a.Status != HttpStatusCode.NotFound) Written(a.Status);
        }

        private static void Written(HttpStatusCode status)
        {
            if (status == HttpStatusCode.PreconditionFailed || status == HttpStatusCode.Conflict) throw new DavException(L.T("DavChanged"), changed: true);
            if ((int)status >= 300) throw new DavException(status == HttpStatusCode.Forbidden ? L.T("DavReadOnly") : L.T("CalendarUnreachable") + " (" + (int)status + ")");
        }
    }
}
