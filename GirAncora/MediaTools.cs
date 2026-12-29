using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using static GirAncora.Gadgets;

namespace GirAncora
{
    /// <summary>Spiele, Internetradio, Einschlaf-Timer, Sprachmemo und OBS Studio.</summary>
    internal static class MediaTools
    {
        public const string Game = "Games", Radio = "Radio", Sleep = "SleepTimer", Memo = "VoiceMemo", Obs = "Obs";
        internal static readonly Gadget[] Gadgets =
        {
            new Gadget { Action = Game, Feature = Features.Media, Name = () => L.T("Games"), Rgb = 0x6A3FA0, Group = 1, Ring = Games.Read, Empty = () => L.T("GamesEmpty"),
                Draw = (g, pen, brush) => { g.DrawBezier(pen, -18, -14, -30, -14, -32, 20, -22, 20); g.DrawBezier(pen, -22, 20, -15, 20, -14, 8, 0, 8); g.DrawBezier(pen, 0, 8, 14, 8, 15, 20, 22, 20); g.DrawBezier(pen, 22, 20, 32, 20, 30, -14, 18, -14); g.DrawLine(pen, -18, -14, 18, -14); g.DrawLine(pen, -18, -3, -8, -3); g.DrawLine(pen, -13, -8, -13, 2); g.FillEllipse(brush, 8, -8, 7, 7); g.FillEllipse(brush, 15, -2, 7, 7); } },
            new Gadget { Action = Radio, Feature = Features.Media, Name = () => L.T("Radio"), Rgb = 0xB5482A, Group = 1, Ring = RadioPlayer.Ring, Setup = RadioPlayer.Setup, Ready = () => RadioPlayer.Stations().Count > 0, Live = () => RadioPlayer.Now,
                Draw = (g, pen, brush) => { g.DrawRectangle(pen, -28, -12, 56, 36); g.DrawLine(pen, -18, -12, 16, -28); g.DrawEllipse(pen, 4, -4, 18, 18); g.DrawLine(pen, -20, 0, -4, 0); g.DrawLine(pen, -20, 10, -4, 10); } },
            new Gadget { Action = Sleep, Feature = Features.Media, Name = () => L.T("SleepTimer"), Rgb = 0x3F4C8C, Group = 0, Ring = SleepTimer.Ring, Live = () => SleepTimer.Live,
                Draw = (g, pen, brush) => { g.DrawArc(pen, -26, -22, 46, 46, 40, 250); g.DrawArc(pen, -10, -26, 36, 36, 70, 150); g.DrawLines(pen, new[] { P(6, -24), P(20, -24), P(6, -8), P(20, -8) }); } },
            new Gadget { Action = Memo, Feature = Features.Media, Name = () => L.T("VoiceMemo"), Rgb = 0xA83246, Group = 1, Open = VoiceMemo.Toggle, Live = () => VoiceMemo.Live,
                Draw = (g, pen, brush) => { g.DrawArc(pen, -10, -28, 20, 20, 180, 180); g.DrawArc(pen, -10, -12, 20, 20, 0, 180); g.DrawLine(pen, -10, -18, -10, -2); g.DrawLine(pen, 10, -18, 10, -2); g.DrawArc(pen, -19, -20, 38, 38, 10, 160); g.DrawLine(pen, 0, 18, 0, 27); g.DrawLine(pen, -11, 27, 11, 27); } },
            new Gadget { Action = Obs, Feature = Features.Media, Name = () => "OBS Studio", Rgb = 0x30323A, Group = 7, Ring = ObsRemote.Ring, Setup = ObsRemote.Setup, Empty = () => L.T("ObsEmpty"),
                Draw = (g, pen, brush) => { g.DrawEllipse(pen, -26, -26, 52, 52); foreach (double a in new[] { -90.0, 30, 150 }) g.DrawEllipse(pen, (float)Math.Cos(a * Math.PI / 180) * 12 - 8, (float)Math.Sin(a * Math.PI / 180) * 12 - 8, 16, 16); } }
        };
    }

    // ---------------------------------------------------------------------- Spiele

    /// <summary>Installierte Spiele aus Steam, Epic Games und GOG; gelesen werden nur deren eigene Listen auf diesem PC.</summary>
    internal static class Games
    {
        public static List<DockItem> Read()
        {
            var list = new List<DockItem>();
            foreach (Func<IEnumerable<DockItem>> source in new Func<IEnumerable<DockItem>>[] { Steam, Epic, Gog })
                try { list.AddRange(source()); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is System.Security.SecurityException || ex is InvalidOperationException || ex is KeyNotFoundException) { ErrorLog.Write(ex); }
            return list.GroupBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).Select(g => g.First()).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).Take(48).ToList();
        }

        private static IEnumerable<DockItem> Steam()
        {
            string home; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) home = (k?.GetValue("SteamPath") as string)?.Replace('/', '\\');
            string index = home == null ? null : Path.Combine(home, @"steamapps\libraryfolders.vdf");
            if (index == null || !File.Exists(index)) yield break;
            foreach (string library in Regex.Matches(File.ReadAllText(index), "\"path\"\\s+\"([^\"]+)\"").Select(m => m.Groups[1].Value.Replace("\\\\", "\\")).Append(home).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string folder = Path.Combine(library, "steamapps");
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.EnumerateFiles(folder, "appmanifest_*.acf"))
                {
                    string text = File.ReadAllText(file);
                    Match id = Regex.Match(text, "\"appid\"\\s+\"(\\d+)\""), name = Regex.Match(text, "\"name\"\\s+\"([^\"]+)\"");
                    if (!id.Success || !name.Success || id.Groups[1].Value == "228980") continue; // gemeinsame Laufzeitdateien
                    string icon = new[] { "_icon.jpg", "_library_600x900.jpg" }.Select(e => Path.Combine(home, @"appcache\librarycache", id.Groups[1].Value + e)).FirstOrDefault(File.Exists);
                    yield return new DockItem { Name = name.Groups[1].Value, Target = "steam://rungameid/" + id.Groups[1].Value, IconPath = icon, ForceNew = true };
                }
            }
        }

        private static IEnumerable<DockItem> Epic()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
            if (!Directory.Exists(folder)) yield break;
            foreach (string file in Directory.EnumerateFiles(folder, "*.item"))
                using (JsonDocument d = JsonDocument.Parse(File.ReadAllText(file)))
                {
                    string Of(string key) { return d.RootElement.TryGetProperty(key, out JsonElement e) && e.ValueKind == JsonValueKind.String ? e.GetString() : ""; }
                    if (Of("DisplayName").Length == 0 || !Regex.IsMatch(Of("AppName"), @"^[\w-]+$") || Of("MainGameAppName").Length > 0 && Of("MainGameAppName") != Of("AppName")) continue;
                    string exe = Path.Combine(Of("InstallLocation"), Of("LaunchExecutable"));
                    yield return new DockItem { Name = Of("DisplayName"), Target = "com.epicgames.launcher://apps/" + Of("AppName") + "?action=launch&silent=true", IconPath = File.Exists(exe) ? exe + ",0" : null, ForceNew = true };
                }
        }

        private static IEnumerable<DockItem> Gog()
        {
            using (RegistryKey games = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games"))
                foreach (string id in games?.GetSubKeyNames() ?? Array.Empty<string>())
                    using (RegistryKey k = games.OpenSubKey(id))
                        if (k?.GetValue("gameName") is string name && k.GetValue("exe") is string exe && File.Exists(exe) && string.IsNullOrEmpty(k.GetValue("dependsOn") as string))
                            yield return new DockItem { Name = name, Target = exe, WorkingDirectory = k.GetValue("workingDir") as string, ForceNew = true };
        }
    }

    // ---------------------------------------------------------------------- Radio

    /// <summary>Spielt eine Senderadresse über den Medienspieler von Windows; dadurch steht der Sender auch in dessen Mediensteuerung.</summary>
    internal static unsafe class RadioPlayer
    {
        private static IntPtr _player;
        private static readonly object Gate = new object();
        public static string Now { get; private set; }
        private static string Standard => L.Culture.TwoLetterISOLanguageName is "de" or "ksh" ? "Deutschlandfunk = https://st01.sslstream.dlf.de/dlf/01/128/mp3/stream.mp3\nDeutschlandfunk Kultur = https://st02.sslstream.dlf.de/dlf/02/128/mp3/stream.mp3\nDeutschlandfunk Nova = https://st03.sslstream.dlf.de/dlf/03/128/mp3/stream.mp3" : "";
        public static void Setup() { LinesForm.Edit(MediaTools.Radio, L.T("Radio"), L.T("RadioHint"), Standard); }

        public static List<(string Name, string Url)> Stations()
        {
            var list = new List<(string, string)>();
            foreach (string line in (ToolBox.Read(MediaTools.Radio) ?? Standard).Split('\n'))
            {
                int cut = line.IndexOf('=');
                if (cut > 0 && Uri.TryCreate(line.Substring(cut + 1).Trim(), UriKind.Absolute, out Uri u) && (u.Scheme == "https" || u.Scheme == "http")) list.Add((line.Substring(0, cut).Trim(), u.AbsoluteUri));
            }
            return list;
        }

        public static List<DockItem> Ring()
        {
            List<DockItem> list = Stations().Take(36).Select(s => Entry((s.Name == Now ? "● " : "") + s.Name, MediaTools.Radio, _ => { Play(s.Name, s.Url); return s.Name; }, true)).ToList();
            if (Now != null) list.Insert(0, Entry(L.T("RadioStop"), "Minus", _ => { Stop(); return null; }, true));
            return list;
        }

        private static void Play(string name, string url)
        {
            Now = name;
            Run(() =>
            {
                Drop();
                IntPtr factory = IntPtr.Zero, made = IntPtr.Zero, uris = IntPtr.Zero, uri = IntPtr.Zero, text = IntPtr.Zero;
                try
                {
                    factory = WinRt.Factory("Windows.Media.Playback.MediaPlayer", new Guid("00000035-0000-0000-C000-000000000046")); // IActivationFactory
                    made = WinRt.Call(factory, 6);
                    var iid = new Guid("381A83CB-6FFF-499B-8D64-2885DFC1249E"); // IMediaPlayer
                    WinRt.Check(Marshal.QueryInterface(made, in iid, out _player));
                    uris = WinRt.Factory("Windows.Foundation.Uri", new Guid("44A9796F-723E-4FDF-A218-033E75B0C084"));
                    WinRt.Check(WindowsCreateString(url, url.Length, out text));
                    IntPtr made2; WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr*, int>)WinRt.Slot(uris, 6))(uris, text, &made2)); uri = made2;
                    WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)WinRt.Slot(_player, 47))(_player, uri)); // SetUriSource
                    WinRt.Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_player, 45))(_player)); // Play
                }
                finally { if (text != IntPtr.Zero) WindowsDeleteString(text); WinRt.Release(ref uri); WinRt.Release(ref uris); WinRt.Release(ref made); WinRt.Release(ref factory); }
            });
        }

        public static void Stop() { Now = null; Run(Drop); }

        private static void Drop()
        {
            if (_player == IntPtr.Zero) return;
            ((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(_player, 46))(_player); // Pause
            var iid = new Guid("30D5A829-7FA4-4026-83BB-D75BAE4EA99E"); // IClosable
            if (Marshal.QueryInterface(_player, in iid, out IntPtr closable) >= 0) { ((delegate* unmanaged[Stdcall]<IntPtr, int>)WinRt.Slot(closable, 6))(closable); Marshal.Release(closable); }
            WinRt.Release(ref _player);
        }

        private static void Run(Action act)
        {
            Task.Run(() =>
            {
                lock (Gate)
                    try { act(); }
                    catch (Exception ex) when (ex is COMException || ex is DllNotFoundException || ex is EntryPointNotFoundException) { ErrorLog.Write(ex); Now = null; Helpers.Ui.Post(_ => Helpers.Say(L.T("RadioFailed"), 4), null); }
            });
        }
        [DllImport("combase.dll", CharSet = CharSet.Unicode)] private static extern int WindowsCreateString(string text, int length, out IntPtr result);
        [DllImport("combase.dll")] private static extern int WindowsDeleteString(IntPtr s);
    }

    /// <summary>Hält Radio und Medien nach einiger Zeit an; der PC bleibt an.</summary>
    internal static class SleepTimer
    {
        private static DateTime? _due;
        private static readonly System.Windows.Forms.Timer Clock = new System.Windows.Forms.Timer { Interval = 1000 };
        static SleepTimer() { Clock.Tick += (s, e) => { if (_due is DateTime d && DateTime.UtcNow < d) return; Clock.Stop(); if (_due == null) return; _due = null; RadioPlayer.Stop(); Native.keybd_event(0xB2, 0, 0, IntPtr.Zero); Native.keybd_event(0xB2, 0, 2, IntPtr.Zero); }; } // Medientaste Stopp
        public static string Live => _due is DateTime d ? Alarms.Format(d - DateTime.UtcNow) : null;
        public static List<DockItem> Ring()
        {
            List<DockItem> list = new[] { 15, 30, 45, 60, 90 }.Select(m => Entry(L.T("SleepMinutes", m), MediaTools.Sleep, _ => { Helpers.Ui.Send(x => { _due = DateTime.UtcNow.AddMinutes(m); Clock.Start(); }, null); return L.T("SleepSet", m); })).ToList();
            if (_due != null) list.Insert(0, Entry(L.T("SpaceStop"), "Minus", _ => { _due = null; return null; }));
            return list;
        }
    }

    // ---------------------------------------------------------------------- Sprachmemo

    /// <summary>Erster Klick nimmt auf, zweiter speichert als WAV unter Dokumente\Sprachmemos.</summary>
    internal static class VoiceMemo
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern int mciSendStringW(string command, StringBuilder answer, int length, IntPtr window);
        private static DateTime? _since;
        public static string Live => _since is DateTime s ? "● " + Alarms.Format(TimeSpan.FromSeconds(Math.Floor((DateTime.UtcNow - s).TotalSeconds))) : null;

        public static void Toggle()
        {
            if (_since == null)
            {
                bool ok = mciSendStringW("open new type waveaudio alias girmemo", null, 0, IntPtr.Zero) == 0;
                if (ok) mciSendStringW("set girmemo time format ms bitspersample 16 channels 1 samplespersec 44100 bytespersec 88200 alignment 2", null, 0, IntPtr.Zero);
                if (!ok || mciSendStringW("record girmemo", null, 0, IntPtr.Zero) != 0) { mciSendStringW("close girmemo", null, 0, IntPtr.Zero); Helpers.Say(L.T("MemoFailed"), 5); return; }
                _since = DateTime.UtcNow;
                Helpers.Say(L.T("MemoOn"), 3);
                return;
            }
            _since = null;
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), L.T("MemoFolder")), file = Path.Combine(folder, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + ".wav");
            mciSendStringW("stop girmemo", null, 0, IntPtr.Zero);
            bool saved = false;
            try { Directory.CreateDirectory(folder); saved = mciSendStringW("save girmemo \"" + file + "\"", null, 0, IntPtr.Zero) == 0; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { ErrorLog.Write(ex); }
            mciSendStringW("close girmemo", null, 0, IntPtr.Zero);
            if (saved) Launcher.ShowInExplorer(file); else Helpers.Say(L.T("MemoFailed"), 5);
        }
    }

    // ---------------------------------------------------------------------- OBS Studio

    /// <summary>Szenen, Aufnahme und Stream über obs-websocket 5 (in OBS ab Version 28 enthalten).</summary>
    internal static class ObsRemote
    {
        public static void Setup()
        {
            using (var form = new LinesForm("OBS Studio", L.T("ObsHint"), ToolBox.Read(MediaTools.Obs) ?? "127.0.0.1:4455", L.T("ObsPassword"), L.T("ObsPasswordHint"), ToolBox.Read("Obs.Key") != null))
            {
                if (form.ShowDialog() != DialogResult.OK) return;
                string at = form.Value.Trim();
                ToolBox.Write(MediaTools.Obs, Regex.IsMatch(at, @"^[\w.-]+:\d{2,5}$") ? at : null);
                if (form.Secret.Trim() == "-") ToolBox.Write("Obs.Key", null); else if (form.Secret.Length > 0) ToolBox.Write("Obs.Key", Protector.Lock(form.Secret));
            }
        }

        private static JsonElement[] Talk(params (string Type, object Data)[] requests)
        {
            using (var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5))) using (var socket = new ClientWebSocket())
            {
                async Task<JsonElement> Get(int op)
                {
                    var buffer = new byte[64 << 10];
                    while (true)
                    {
                        using (var all = new MemoryStream())
                        {
                            WebSocketReceiveResult r;
                            do { r = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), stop.Token).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close || all.Length > 4 << 20) throw new WebSocketException(L.T("GitHubDenied")); all.Write(buffer, 0, r.Count); } while (!r.EndOfMessage);
                            using (JsonDocument d = JsonDocument.Parse(all.ToArray())) if (d.RootElement.GetProperty("op").GetInt32() == op) return d.RootElement.GetProperty("d").Clone();
                        }
                    }
                }
                Task Send(int op, object data) { return socket.SendAsync(new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object> { ["op"] = op, ["d"] = data })), WebSocketMessageType.Text, true, stop.Token); }
                async Task<JsonElement[]> All()
                {
                    await socket.ConnectAsync(new Uri("ws://" + (ToolBox.Read(MediaTools.Obs) ?? "127.0.0.1:4455")), stop.Token).ConfigureAwait(false);
                    JsonElement hello = await Get(0).ConfigureAwait(false);
                    var identify = new Dictionary<string, object> { ["rpcVersion"] = 1, ["eventSubscriptions"] = 0 };
                    if (hello.TryGetProperty("authentication", out JsonElement a))
                    {
                        string Hash(string t) { return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(t))); }
                        identify["authentication"] = Hash(Hash((Protector.Open(ToolBox.Read("Obs.Key")) ?? "") + a.GetProperty("salt").GetString()) + a.GetProperty("challenge").GetString());
                    }
                    await Send(1, identify).ConfigureAwait(false);
                    await Get(2).ConfigureAwait(false);
                    var answers = new List<JsonElement>();
                    foreach ((string type, object data) in requests)
                    {
                        await Send(6, new Dictionary<string, object> { ["requestType"] = type, ["requestId"] = "1", ["requestData"] = data ?? new Dictionary<string, object>() }).ConfigureAwait(false);
                        JsonElement r = await Get(7).ConfigureAwait(false);
                        answers.Add(r.TryGetProperty("responseData", out JsonElement x) ? x : default);
                    }
                    return answers.ToArray();
                }
                return Task.Run(All).GetAwaiter().GetResult();
            }
        }

        public static List<DockItem> Ring()
        {
            var list = new List<DockItem>();
            try
            {
                JsonElement[] a = Talk(("GetSceneList", null), ("GetRecordStatus", null), ("GetStreamStatus", null));
                bool Active(JsonElement e) { return e.ValueKind == JsonValueKind.Object && e.GetProperty("outputActive").GetBoolean(); }
                list.Add(Do((Active(a[1]) ? "● " : "○ ") + L.T("ObsRecord"), "ToggleRecord", null)); list.Add(Do((Active(a[2]) ? "● " : "○ ") + L.T("ObsStream"), "ToggleStream", null));
                string now = a[0].GetProperty("currentProgramSceneName").GetString();
                foreach (string scene in a[0].GetProperty("scenes").EnumerateArray().Select(s => s.GetProperty("sceneName").GetString()).Reverse().Take(30)) list.Add(Do((scene == now ? "● " : "") + scene, "SetCurrentProgramScene", new Dictionary<string, object> { ["sceneName"] = scene }));
            }
            catch (Exception ex) when (Broken(ex)) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            return list;
        }
        private static bool Broken(Exception ex) { return ex is WebSocketException || ex is OperationCanceledException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is IOException; }
        private static DockItem Do(string name, string request, object data) { return Entry(name, MediaTools.Obs, _ => { Task.Run(() => { try { Talk((request, data)); } catch (Exception ex) when (Broken(ex)) { Helpers.Ui.Post(x => Helpers.Say(L.T("ObsEmpty"), 4), null); } }); return null; }, true); }
    }

    /// <summary>Aktueller Pegel des Ausgabegeräts, 0 bis 1; nichts wird aufgenommen.</summary>
    internal static class Loudness
    {
        private static long _at;
        private static float _last;
        private static readonly float[] Past = new float[48];
        private static int _next;

        /// <summary>Verlauf der letzten Messungen, die neueste zuerst.</summary>
        public static float Back(int i) { return Past[((_next - 1 - i) % 48 + 48) % 48]; }
        public static void Measure()
        {
            if (Environment.TickCount64 - _at < 40) return;
            _at = Environment.TickCount64;
            float now = SoundTools.Peak();
            _last = now > _last ? now : _last * .82f; // schnell hoch, langsam herunter
            Past[_next] = _last; _next = (_next + 1) % 48;
        }
    }
}
