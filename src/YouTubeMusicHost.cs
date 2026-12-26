using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RoboGuardOLED
{
    public class YouTubeTrackInfo
    {
        public string VideoId { get; set; }
        public string Title { get; set; }
        public string Channel { get; set; }
        public string Duration { get; set; }
    }

    public sealed class YouTubeMusicHost : IDisposable
    {
        private class CachedStream
        {
            public string Url;
            public DateTime ExpiresUtc;
        }

        private readonly object _sync = new object();
        private readonly Dictionary<string, CachedStream> _streamCache = new Dictionary<string, CachedStream>(StringComparer.Ordinal);
        private HttpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;
        private int _port;
        private string _token;
        private int _volumePercent = 85;
        private int _currentIndex = 0;
        private List<YouTubeTrackInfo> _playlist = new List<YouTubeTrackInfo>();
        private readonly Queue<string> _pendingCommands = new Queue<string>();
        private string _nowPlayingTitle = "";
        private bool _isPlaying = false;
        private DateTime _lastLaunchUtc = DateTime.MinValue;

        public event Action<string, bool> PlaybackStateChanged;
        public event Action<YouTubeTrackInfo> DownloadRequested;
        public event Action<YouTubeTrackInfo> SaveToLibraryRequested;

        public int Port { get { return _port; } }
        public string SessionToken { get { return _token; } }
        public bool IsPlaying { get { lock (_sync) { return _isPlaying; } } }
        public string NowPlayingTitle { get { lock (_sync) { return _nowPlayingTitle; } } }

        public YouTubeMusicHost()
        {
            _token = Guid.NewGuid().ToString("N");
        }

        public static string GetYtDlpPath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "tools", "yt-dlp.exe");
        }

        public static string EnsureYtDlpAvailable(Action<string> onStatus)
        {
            try
            {
                string localPath = GetYtDlpPath();
                if (File.Exists(localPath) && new FileInfo(localPath).Length > 1000000)
                    return localPath;

                string dir = Path.GetDirectoryName(localPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                if (onStatus != null) onStatus("⬇ Đang tải công cụ yt-dlp (lần đầu ~22MB)...");
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                using (var wc = new WebClient())
                {
                    wc.Headers["User-Agent"] = "Mozilla/5.0";
                    wc.DownloadFile("https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe", localPath + ".tmp");
                }
                if (File.Exists(localPath)) File.Delete(localPath);
                File.Move(localPath + ".tmp", localPath);
                return localPath;
            }
            catch
            {
                return null;
            }
        }

        public static bool DownloadTrackToFolder(YouTubeTrackInfo track, string targetFolder, Action<string> onStatus, out string errorMsg)
        {
            errorMsg = "";
            if (track == null || string.IsNullOrEmpty(track.VideoId))
            {
                errorMsg = "Chưa có bài hát nào để tải!";
                return false;
            }
            if (string.IsNullOrWhiteSpace(targetFolder) || !Directory.Exists(targetFolder))
            {
                errorMsg = "Thư mục lưu không hợp lệ!";
                return false;
            }

            string ytDlp = EnsureYtDlpAvailable(onStatus);
            if (string.IsNullOrEmpty(ytDlp))
            {
                errorMsg = "Không tải được công cụ tải nhạc (kiểm tra mạng)!";
                return false;
            }

            try
            {
                if (onStatus != null) onStatus("⬇ Đang tải thẳng về máy: " + track.Title + "...");
                string safePattern = Path.Combine(targetFolder.TrimEnd('\\'), "%(title).120s.%(ext)s");
                var psi = new ProcessStartInfo
                {
                    FileName = ytDlp,
                    Arguments = string.Format("--newline -f \"bestaudio[ext=m4a]/bestaudio\" --no-playlist --no-warnings -o \"{0}\" \"https://www.youtube.com/watch?v={1}\"", safePattern, track.VideoId),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                using (var p = Process.Start(psi))
                {
                    var errSb = new StringBuilder();
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (!string.IsNullOrEmpty(e.Data)) errSb.AppendLine(e.Data);
                    };
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (string.IsNullOrEmpty(e.Data) || onStatus == null) return;
                        Match m = Regex.Match(e.Data, @"\[download\]\s+(\d+(?:\.\d+)?%)");
                        if (m.Success)
                            onStatus(string.Format("⬇ Đang tải {0} — {1}", m.Groups[1].Value, track.Title));
                    };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(180000))
                    {
                        try { p.Kill(); } catch { }
                        errorMsg = "Tải quá thời gian chờ (3 phút).";
                        return false;
                    }
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                    {
                        string errTxt = errSb.ToString().Trim();
                        errorMsg = string.IsNullOrWhiteSpace(errTxt) ? ("yt-dlp exit " + p.ExitCode) : errTxt;
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        public static List<YouTubeTrackInfo> SearchTracks(string query, int maxResults = 6)
        {
            var results = new List<YouTubeTrackInfo>();
            if (string.IsNullOrWhiteSpace(query)) return results;

            try
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                string url = "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(query.Trim());
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                req.Timeout = 8500;
                req.ReadWriteTimeout = 8500;
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";
                req.Headers["Accept-Language"] = "vi-VN,vi;q=0.9,en-US;q=0.8,en;q=0.7";

                string html;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rs = resp.GetResponseStream())
                using (var sr = new StreamReader(rs, Encoding.UTF8))
                {
                    html = sr.ReadToEnd();
                }
                return ParseSearchHtml(html, maxResults);
            }
            catch
            {
                return results;
            }
        }

        public static List<YouTubeTrackInfo> ParseSearchHtml(string html, int maxResults = 6)
        {
            var list = new List<YouTubeTrackInfo>();
            if (string.IsNullOrEmpty(html)) return list;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            MatchCollection matches = Regex.Matches(
                html,
                "\"videoRenderer\"\\s*:\\s*\\{\\s*\"videoId\"\\s*:\\s*\"([a-zA-Z0-9_-]{11})\".*?\"title\"\\s*:\\s*\\{\\s*\"runs\"\\s*:\\s*\\[\\s*\\{\\s*\"text\"\\s*:\\s*\"((?:\\\\.|[^\"])*)\"",
                RegexOptions.Singleline);

            for (int i = 0; i < matches.Count && list.Count < maxResults; i++)
            {
                string vid = matches[i].Groups[1].Value;
                if (string.IsNullOrEmpty(vid) || !seen.Add(vid)) continue;
                string rawTitle = matches[i].Groups[2].Value;
                string title = DecodeJsonString(rawTitle);
                if (string.IsNullOrWhiteSpace(title)) title = "YouTube Track " + vid;

                list.Add(new YouTubeTrackInfo
                {
                    VideoId = vid,
                    Title = title.Trim(),
                    Channel = "",
                    Duration = ""
                });
            }

            if (list.Count == 0)
            {
                MatchCollection fallback = Regex.Matches(html, "\"videoId\"\\s*:\\s*\"([a-zA-Z0-9_-]{11})\"");
                for (int i = 0; i < fallback.Count && list.Count < maxResults; i++)
                {
                    string vid = fallback[i].Groups[1].Value;
                    if (!seen.Add(vid)) continue;
                    list.Add(new YouTubeTrackInfo { VideoId = vid, Title = "YouTube Track " + vid, Channel = "", Duration = "" });
                }
            }

            return list;
        }

        public YouTubeTrackInfo GetCurrentTrack()
        {
            lock (_sync)
            {
                if (_playlist.Count == 0) return null;
                int idx = Math.Max(0, Math.Min(_currentIndex, _playlist.Count - 1));
                return _playlist[idx];
            }
        }

        private static string DecodeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try
            {
                string t = Regex.Unescape(s.Replace("\\/", "/"));
                return WebUtility.HtmlDecode(t);
            }
            catch
            {
                return s.Replace("\\\"", "\"").Replace("\\/", "/");
            }
        }

        public void EnsureStarted()
        {
            lock (_sync)
            {
                if (_running && _listener != null && _listener.IsListening) return;
                _port = FindFreePort();
                _listener = new HttpListener();
                _listener.Prefixes.Add(string.Format("http://127.0.0.1:{0}/", _port));
                _listener.Start();
                _running = true;
                _acceptThread = new Thread(AcceptLoop)
                {
                    IsBackground = true,
                    Name = "RoboGuardYtMusicHttp"
                };
                _acceptThread.Start();
            }
        }

        public void SetVolumePercent(int percent)
        {
            int p = Math.Max(0, Math.Min(100, percent));
            lock (_sync)
            {
                _volumePercent = p;
                _pendingCommands.Enqueue("VOL:" + p);
            }
        }

        public void SendControlCommand(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return;
            lock (_sync)
            {
                _pendingCommands.Enqueue(cmd);
                if (cmd == "PAUSE") { _isPlaying = false; NotifyState(_nowPlayingTitle, false); }
                else if (cmd == "PLAY") { _isPlaying = true; NotifyState(_nowPlayingTitle, true); }
                else if (cmd == "STOP") { _isPlaying = false; _nowPlayingTitle = ""; NotifyState("", false); }
            }
        }

        public bool StartPlaylistAndOpenPlayer(List<YouTubeTrackInfo> tracks)
        {
            if (tracks == null || tracks.Count == 0) return false;
            EnsureStarted();
            bool shouldOpenWindow;
            string url;
            string firstTitle;
            lock (_sync)
            {
                _playlist = new List<YouTubeTrackInfo>(tracks);
                _currentIndex = 0;
                firstTitle = _playlist[0].Title;
                _nowPlayingTitle = firstTitle;
                _isPlaying = true;
                _pendingCommands.Clear();
                _pendingCommands.Enqueue("RELOAD_PLAYLIST");
                shouldOpenWindow = (DateTime.UtcNow - _lastLaunchUtc).TotalSeconds > 20 || !IsPlayerWindowAlive();
                url = GetPlayerUrl();
                if (shouldOpenWindow) _lastLaunchUtc = DateTime.UtcNow;
            }
            NotifyState(firstTitle, true);
            if (shouldOpenWindow)
                return LaunchMiniPlayerWindow(url);
            return true;
        }

        public string GetPlayerUrl()
        {
            lock (_sync)
            {
                return string.Format("http://127.0.0.1:{0}/ytmusic?token={1}", _port, Uri.EscapeDataString(_token));
            }
        }

        private static bool IsPlayerWindowAlive()
        {
            try
            {
                string[] procs = new string[] { "msedge", "chrome" };
                for (int i = 0; i < procs.Length; i++)
                {
                    Process[] list = Process.GetProcessesByName(procs[i]);
                    for (int j = 0; j < list.Length; j++)
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(list[j].MainWindowTitle) &&
                                list[j].MainWindowTitle.IndexOf("RoboGuard YouTube Music", StringComparison.OrdinalIgnoreCase) >= 0)
                                return true;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool LaunchMiniPlayerWindow(string url)
        {
            string[] browsers = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe")
            };
            string found = "";
            for (int i = 0; i < browsers.Length; i++)
            {
                if (File.Exists(browsers[i])) { found = browsers[i]; break; }
            }
            try
            {
                if (!string.IsNullOrEmpty(found))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = found,
                        Arguments = string.Format("--app=\"{0}\" --window-size=480,360 --autoplay-policy=no-user-gesture-required", url),
                        UseShellExecute = true
                    });
                    return true;
                }
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate { HandleContext(ctx); });
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private YouTubeTrackInfo PickTrackFromQuery(HttpListenerRequest req)
        {
            string idxStr = req.QueryString["idx"] ?? "-1";
            int idx;
            lock (_sync)
            {
                if (int.TryParse(idxStr, out idx) && idx >= 0 && idx < _playlist.Count)
                {
                    _currentIndex = idx;
                    return _playlist[idx];
                }
                if (_playlist.Count > 0)
                    return _playlist[Math.Max(0, Math.Min(_currentIndex, _playlist.Count - 1))];
                return null;
            }
        }

        private void HandleContext(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            try
            {
                string path = (req.Url != null ? req.Url.AbsolutePath : "/") ?? "/";
                string tok = req.QueryString["token"] ?? "";
                if (!string.Equals(tok, _token, StringComparison.Ordinal))
                {
                    WriteResp(res, 403, "application/json", "{\"ok\":false}");
                    return;
                }

                if (string.Equals(path, "/ytmusic", StringComparison.OrdinalIgnoreCase))
                {
                    WriteResp(res, 200, "text/html; charset=utf-8", BuildPlayerHtml());
                    return;
                }

                if (string.Equals(path, "/api/yt/playlist", StringComparison.OrdinalIgnoreCase))
                {
                    WriteResp(res, 200, "application/json; charset=utf-8", BuildPlaylistJson());
                    return;
                }

                if (string.Equals(path, "/api/yt/poll", StringComparison.OrdinalIgnoreCase))
                {
                    string cmd = "";
                    lock (_sync)
                    {
                        if (_pendingCommands.Count > 0) cmd = _pendingCommands.Dequeue();
                    }
                    WriteResp(res, 200, "application/json; charset=utf-8", "{\"cmd\":\"" + EscapeJson(cmd) + "\"}");
                    return;
                }

                if (string.Equals(path, "/api/yt/state", StringComparison.OrdinalIgnoreCase))
                {
                    string idxStr = req.QueryString["idx"] ?? "0";
                    string playingStr = req.QueryString["playing"] ?? "1";
                    int idx;
                    if (!int.TryParse(idxStr, out idx)) idx = 0;
                    string titleNow;
                    bool playingNow = playingStr == "1" || string.Equals(playingStr, "true", StringComparison.OrdinalIgnoreCase);
                    lock (_sync)
                    {
                        if (idx >= 0 && idx < _playlist.Count)
                        {
                            _currentIndex = idx;
                            _nowPlayingTitle = _playlist[idx].Title;
                        }
                        _isPlaying = playingNow;
                        titleNow = _nowPlayingTitle;
                    }
                    NotifyState(titleNow, playingNow);
                    WriteResp(res, 200, "application/json", "{\"ok\":true}");
                    return;
                }

                if (string.Equals(path, "/api/yt/download", StringComparison.OrdinalIgnoreCase))
                {
                    YouTubeTrackInfo chosen = PickTrackFromQuery(req);
                    Action<YouTubeTrackInfo> dh = DownloadRequested;
                    if (dh != null && chosen != null) { try { dh(chosen); } catch { } }
                    WriteResp(res, 200, "application/json", chosen != null ? "{\"ok\":true}" : "{\"ok\":false}");
                    return;
                }

                if (string.Equals(path, "/api/yt/savelib", StringComparison.OrdinalIgnoreCase))
                {
                    YouTubeTrackInfo chosen = PickTrackFromQuery(req);
                    Action<YouTubeTrackInfo> sh = SaveToLibraryRequested;
                    if (sh != null && chosen != null) { try { sh(chosen); } catch { } }
                    WriteResp(res, 200, "application/json", chosen != null ? "{\"ok\":true}" : "{\"ok\":false}");
                    return;
                }

                if (string.Equals(path, "/api/yt/stream", StringComparison.OrdinalIgnoreCase))
                {
                    ProxyAudioStream(req, res);
                    return;
                }

                WriteResp(res, 404, "text/plain", "Not Found");
            }
            catch
            {
                try { res.StatusCode = 500; res.Close(); } catch { }
            }
        }

        private static string GetTempAudioDir()
        {
            string dir = Path.Combine(AppConfig.GetAppDataDir(), "temp_audio");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        private static string FindCachedTempFile(string videoId)
        {
            if (string.IsNullOrWhiteSpace(videoId)) return null;
            try
            {
                string dir = GetTempAudioDir();
                string[] hits = Directory.GetFiles(dir, videoId + ".*");
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].EndsWith(".part", StringComparison.OrdinalIgnoreCase) ||
                        hits[i].EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                    var fi = new FileInfo(hits[i]);
                    if (fi.Length > 16384) return hits[i];
                }
            }
            catch { }
            return null;
        }

        private static string DownloadTempAudioFallback(string videoId)
        {
            string existing = FindCachedTempFile(videoId);
            if (!string.IsNullOrEmpty(existing)) return existing;
            string ytDlp = EnsureYtDlpAvailable(null);
            if (string.IsNullOrEmpty(ytDlp)) return null;
            try
            {
                string dir = GetTempAudioDir();
                string outTpl = Path.Combine(dir, videoId + ".%(ext)s");
                var psi = new ProcessStartInfo
                {
                    FileName = ytDlp,
                    Arguments = string.Format("-f \"bestaudio[ext=m4a]/bestaudio[ext=webm]/bestaudio\" --no-playlist --no-warnings -o \"{0}\" \"https://www.youtube.com/watch?v={1}\"", outTpl, videoId),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (!p.WaitForExit(60000)) { try { p.Kill(); } catch { } return null; }
                }
                return FindCachedTempFile(videoId);
            }
            catch
            {
                return null;
            }
        }

        private string ResolveStreamUrlCached(string videoId, bool forceRefresh)
        {
            if (string.IsNullOrWhiteSpace(videoId)) return null;
            lock (_sync)
            {
                if (forceRefresh)
                {
                    _streamCache.Remove(videoId);
                }
                else
                {
                    CachedStream cs;
                    if (_streamCache.TryGetValue(videoId, out cs) && cs != null && DateTime.UtcNow < cs.ExpiresUtc && !string.IsNullOrEmpty(cs.Url))
                        return cs.Url;
                }
            }
            string ytDlp = EnsureYtDlpAvailable(null);
            if (string.IsNullOrEmpty(ytDlp)) return null;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = ytDlp,
                    Arguments = string.Format("-f \"bestaudio[ext=m4a]/bestaudio[ext=webm]/bestaudio\" --no-playlist --no-warnings -g \"https://www.youtube.com/watch?v={0}\"", videoId),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                using (var p = Process.Start(psi))
                {
                    string outTxt = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(35000)) { try { p.Kill(); } catch { } return null; }
                    if (p.ExitCode != 0 || string.IsNullOrWhiteSpace(outTxt)) return null;
                    string url = outTxt.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                    if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return null;
                    lock (_sync)
                    {
                        _streamCache[videoId] = new CachedStream { Url = url, ExpiresUtc = DateTime.UtcNow.AddMinutes(30) };
                    }
                    return url;
                }
            }
            catch
            {
                return null;
            }
        }

        private void ServeLocalFileWithRange(string filePath, HttpListenerRequest req, HttpListenerResponse res)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            string mime = ext == ".webm" ? "audio/webm" : (ext == ".mp3" ? "audio/mpeg" : (ext == ".ogg" ? "audio/ogg" : "audio/mp4"));
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long total = fs.Length;
                long start = 0;
                long end = total - 1;
                bool isRange = false;
                string rangeHdr = req.Headers["Range"];
                if (!string.IsNullOrEmpty(rangeHdr))
                {
                    Match m = Regex.Match(rangeHdr, @"bytes=(\d+)-(\d*)");
                    if (m.Success)
                    {
                        start = Math.Min(total - 1, long.Parse(m.Groups[1].Value));
                        if (!string.IsNullOrEmpty(m.Groups[2].Value))
                            end = Math.Min(total - 1, long.Parse(m.Groups[2].Value));
                        isRange = true;
                    }
                }
                long len = Math.Max(0, end - start + 1);
                res.StatusCode = isRange ? 206 : 200;
                res.ContentType = mime;
                res.AddHeader("Accept-Ranges", "bytes");
                if (isRange) res.AddHeader("Content-Range", string.Format("bytes {0}-{1}/{2}", start, end, total));
                res.ContentLength64 = len;
                fs.Position = start;
                byte[] buf = new byte[32768];
                long remaining = len;
                while (_running && remaining > 0)
                {
                    int toRead = (int)Math.Min(buf.Length, remaining);
                    int n = fs.Read(buf, 0, toRead);
                    if (n <= 0) break;
                    res.OutputStream.Write(buf, 0, n);
                    remaining -= n;
                }
            }
            res.OutputStream.Close();
        }

        private bool TryProxyRemoteStream(string streamUrl, HttpListenerRequest req, HttpListenerResponse res, out bool wroteHeaders)
        {
            wroteHeaders = false;
            try
            {
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
                var up = (HttpWebRequest)WebRequest.Create(streamUrl);
                up.Method = "GET";
                up.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/126.0.0.0 Safari/537.36";
                up.Timeout = 15000;
                up.ReadWriteTimeout = 30000;
                string rangeHdr = req.Headers["Range"];
                if (!string.IsNullOrEmpty(rangeHdr))
                {
                    Match m = Regex.Match(rangeHdr, @"bytes=(\d+)-(\d*)");
                    if (m.Success)
                    {
                        long start = long.Parse(m.Groups[1].Value);
                        if (!string.IsNullOrEmpty(m.Groups[2].Value))
                            up.AddRange(start, long.Parse(m.Groups[2].Value));
                        else
                            up.AddRange(start);
                    }
                }
                using (var upResp = (HttpWebResponse)up.GetResponse())
                {
                    res.StatusCode = (int)upResp.StatusCode;
                    res.ContentType = string.IsNullOrEmpty(upResp.ContentType) ? "audio/mp4" : upResp.ContentType;
                    res.AddHeader("Accept-Ranges", "bytes");
                    string cr = upResp.Headers["Content-Range"];
                    if (!string.IsNullOrEmpty(cr)) res.AddHeader("Content-Range", cr);
                    if (upResp.ContentLength > 0) res.ContentLength64 = upResp.ContentLength;
                    wroteHeaders = true;
                    using (Stream src = upResp.GetResponseStream())
                    {
                        byte[] buf = new byte[32768];
                        int n;
                        while (_running && (n = src.Read(buf, 0, buf.Length)) > 0)
                            res.OutputStream.Write(buf, 0, n);
                    }
                }
                res.OutputStream.Close();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void ProxyAudioStream(HttpListenerRequest req, HttpListenerResponse res)
        {
            YouTubeTrackInfo track = PickTrackFromQuery(req);
            if (track == null || string.IsNullOrEmpty(track.VideoId))
            {
                WriteResp(res, 404, "text/plain", "No track");
                return;
            }

            // 1. If we already have a temp cached file for this track, serve it instantly (100% immune to 403!)
            string cachedFile = FindCachedTempFile(track.VideoId);
            if (!string.IsNullOrEmpty(cachedFile))
            {
                try { ServeLocalFileWithRange(cachedFile, req, res); return; }
                catch { try { res.OutputStream.Close(); } catch { } try { res.Close(); } catch { } return; }
            }

            // 2. Try direct proxy stream (with cached URL), retry once with fresh URL on failure (e.g. HTTP 403/expired signature)
            bool wroteHeaders = false;
            string streamUrl = ResolveStreamUrlCached(track.VideoId, false);
            if (!string.IsNullOrEmpty(streamUrl) && TryProxyRemoteStream(streamUrl, req, res, out wroteHeaders))
                return;

            if (!wroteHeaders)
            {
                string freshUrl = ResolveStreamUrlCached(track.VideoId, true);
                if (!string.IsNullOrEmpty(freshUrl) && TryProxyRemoteStream(freshUrl, req, res, out wroteHeaders))
                    return;
            }

            // 3. Final resilient fallback: download audio temporarily and stream locally
            if (!wroteHeaders)
            {
                string tempFile = DownloadTempAudioFallback(track.VideoId);
                if (!string.IsNullOrEmpty(tempFile))
                {
                    try { ServeLocalFileWithRange(tempFile, req, res); return; }
                    catch { try { res.OutputStream.Close(); } catch { } try { res.Close(); } catch { } return; }
                }
                WriteResp(res, 502, "text/plain", "Failed to resolve audio");
                return;
            }
            try { res.OutputStream.Close(); } catch { }
            try { res.Close(); } catch { }
        }

        private string BuildPlaylistJson()
        {
            var sb = new StringBuilder();
            lock (_sync)
            {
                sb.Append("{\"volume\":").Append(_volumePercent).Append(",\"index\":").Append(_currentIndex).Append(",\"tracks\":[");
                for (int i = 0; i < _playlist.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"id\":\"").Append(EscapeJson(_playlist[i].VideoId))
                      .Append("\",\"title\":\"").Append(EscapeJson(_playlist[i].Title)).Append("\"}");
                }
                sb.Append("]}");
            }
            return sb.ToString();
        }

        public string BuildPlayerHtml()
        {
            string tokEsc = EscapeJson(_token);
            return "<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\">" +
                   "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
                   "<title>RoboGuard YouTube Music</title>" +
                   "<style>" +
                   "*{box-sizing:border-box}html,body{margin:0;padding:0;background:#05080f;color:#f1f5f9;font-family:'Segoe UI',system-ui,sans-serif;overflow:hidden;height:100vh;display:flex;flex-direction:column}" +
                   ".hdr{padding:8px 12px;background:#0c1322;border-bottom:1px solid rgba(0,240,255,.28);display:flex;align-items:center;gap:8px}" +
                   ".dot{width:9px;height:9px;border-radius:50%;background:#00f0ff;box-shadow:0 0 8px #00f0ff}" +
                   "#trackTitle{font-size:13px;font-weight:700;color:#67e8f9;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;flex:1}" +
                   ".stage{flex:1;position:relative;background:#000}" +
                   "#player{width:100%;height:100%}" +
                   ".bar{padding:8px 10px;background:#0c1322;border-top:1px solid rgba(148,163,184,.2);display:flex;align-items:center;justify-content:center;gap:6px;flex-wrap:wrap}" +
                   "button{border:1px solid rgba(0,240,255,.35);background:#162238;color:#fff;border-radius:8px;padding:6px 10px;font-weight:700;cursor:pointer;font-size:12px}" +
                   "button:hover{background:#1e3a5f}" +
                   "</style></head><body>" +
                   "<div class=\"hdr\"><span class=\"dot\"></span><div id=\"trackTitle\">Đang tải YouTube Music...</div></div>" +
                   "<div class=\"stage\">" +
                   "<div id=\"player\"></div>" +
                   "<div id=\"audFbWrap\" style=\"display:none;position:absolute;inset:0;flex-direction:column;align-items:center;justify-content:center;padding:16px;gap:10px;background:radial-gradient(circle at 50% 35%,rgba(0,240,255,.10),#05080f 70%)\">" +
                   "<div id=\"fbStatus\" style=\"font-size:12px;color:#94a3b8;text-align:center\">Video bị chặn nhúng — đang tự phát âm thanh...</div>" +
                   "<audio id=\"audFb\" controls autoplay style=\"width:100%;max-width:420px;height:40px\"></audio>" +
                   "</div></div>" +
                   "<div class=\"bar\">" +
                   "<button onclick=\"prevTrack()\">⏮ Trước</button>" +
                   "<button onclick=\"togglePlay()\" id=\"btnPlay\">⏯ Phát/Dừng</button>" +
                   "<button onclick=\"nextTrack()\">⏭ Bài tiếp</button>" +
                   "<button onclick=\"downloadDirect()\" style=\"border-color:rgba(16,185,129,.55);color:#6ee7b7\">⬇ Tải về máy</button>" +
                   "<button onclick=\"saveToLib()\" style=\"border-color:rgba(168,85,247,.55);color:#d8b4fe\">💾 Lưu Kho OLED</button>" +
                   "</div>" +
                   "<script src=\"https://www.youtube.com/iframe_api\"></script>" +
                   "<script>" +
                   "const TOK='" + tokEsc + "';" +
                   "const audFb=document.getElementById('audFb');const audFbWrap=document.getElementById('audFbWrap');" +
                   "let ytPlayer=null;let tracks=[];let idx=0;let vol=85;let ready=false;let usingAudioFb=false;let loadedOnce=false;" +
                   "function getPlayerEl(){return document.getElementById('player');}" +
                   "function updateTitle(){if(!tracks.length)return;const t=tracks[idx];document.getElementById('trackTitle').textContent='♪ '+t.title;document.title='RoboGuard YouTube Music - '+t.title;}" +
                   "function reportState(p){fetch('/api/yt/state?token='+TOK+'&idx='+idx+'&playing='+(p?1:0)).catch(()=>{});}" +
                   "function stopAudioFb(){usingAudioFb=false;audFb.pause();audFb.removeAttribute('src');audFbWrap.style.display='none';const el=getPlayerEl();if(el)el.style.display='block';}" +
                   "function startAudioFallback(){if(!tracks.length||usingAudioFb)return;usingAudioFb=true;try{if(ready&&ytPlayer)ytPlayer.stopVideo();}catch{}const el=getPlayerEl();if(el)el.style.display='none';audFbWrap.style.display='flex';document.getElementById('fbStatus').textContent='Video không phát được — đang tự phát âm thanh: '+tracks[idx].title;audFb.volume=Math.max(0,Math.min(1,vol/100));audFb.src='/api/yt/stream?token='+TOK+'&idx='+idx+'&t='+Date.now();audFb.play().then(()=>{document.getElementById('fbStatus').textContent='♪ Đang phát âm thanh mượt (không quảng cáo)';reportState(true);}).catch(()=>{document.getElementById('fbStatus').textContent='Nhấn ▶ trên thanh phát để nghe âm thanh';reportState(false);});}" +
                   "audFb.onplaying=()=>{if(usingAudioFb){document.getElementById('fbStatus').textContent='♪ Đang phát âm thanh mượt (không quảng cáo)';reportState(true);}};" +
                   "audFb.onpause=()=>{if(usingAudioFb&&!audFb.ended)reportState(false);};" +
                   "audFb.onended=()=>{if(usingAudioFb)nextTrack();};" +
                   "audFb.onerror=()=>{if(usingAudioFb){document.getElementById('fbStatus').textContent='⚠ Bài này bị giới hạn/yêu cầu đăng nhập — đang chuyển bài tiếp...';setTimeout(()=>{if(usingAudioFb)nextTrack();},1800);}};" +
                   "function playCurrent(){if(!tracks.length)return;stopAudioFb();updateTitle();if(ready&&ytPlayer){ytPlayer.setVolume(vol);ytPlayer.loadVideoById(tracks[idx].id);reportState(true);}else{startAudioFallback();}}" +
                   "async function fetchPlaylist(autoPlay){try{const r=await fetch('/api/yt/playlist?token='+TOK);const d=await r.json();tracks=d.tracks||[];idx=d.index||0;vol=d.volume!=null?d.volume:85;updateTitle();if(autoPlay&&tracks.length){loadedOnce=true;playCurrent();}}catch{}}" +
                   "function onYouTubeIframeAPIReady(){ytPlayer=new YT.Player('player',{width:'100%',height:'100%',playerVars:{autoplay:1,controls:1,rel:0,playsinline:1,origin:location.origin},events:{onReady:()=>{ready=true;if(!usingAudioFb)fetchPlaylist(true);},onError:()=>{startAudioFallback();},onStateChange:(e)=>{if(usingAudioFb)return;if(e.data===YT.PlayerState.ENDED)nextTrack();else if(e.data===YT.PlayerState.PLAYING)reportState(true);else if(e.data===YT.PlayerState.PAUSED)reportState(false);}}});}" +
                   "fetchPlaylist(false);" +
                   "setTimeout(()=>{if(!ready&&!loadedOnce&&tracks.length&&!usingAudioFb)startAudioFallback();},3500);" +
                   "function nextTrack(){if(!tracks.length)return;idx=(idx+1)%tracks.length;playCurrent();}" +
                   "function prevTrack(){if(!tracks.length)return;idx=(idx-1+tracks.length)%tracks.length;playCurrent();}" +
                   "function togglePlay(){if(usingAudioFb){if(audFb.paused)audFb.play().catch(()=>{});else audFb.pause();return;}if(!ready||!ytPlayer)return;const st=ytPlayer.getPlayerState();if(st===YT.PlayerState.PLAYING)ytPlayer.pauseVideo();else ytPlayer.playVideo();}" +
                   "function downloadDirect(){document.getElementById('trackTitle').textContent='⬇ Đang mở chọn thư mục lưu...';fetch('/api/yt/download?token='+TOK+'&idx='+(tracks.length?idx:-1)).catch(()=>{});}" +
                   "function saveToLib(){document.getElementById('trackTitle').textContent='💾 Đang lưu vào Kho nhạc OLED...';fetch('/api/yt/savelib?token='+TOK+'&idx='+(tracks.length?idx:-1)).catch(()=>{});}" +
                   "async function pollCmd(){try{const r=await fetch('/api/yt/poll?token='+TOK);const d=await r.json();const c=d.cmd||'';" +
                   "if(c==='RELOAD_PLAYLIST')await fetchPlaylist(true);" +
                   "else if(c==='NEXT')nextTrack();" +
                   "else if(c==='PREV')prevTrack();" +
                   "else if(c==='PLAY'){if(usingAudioFb)audFb.play().catch(()=>{});else if(ready&&ytPlayer)ytPlayer.playVideo();}" +
                   "else if(c==='PAUSE'){if(usingAudioFb)audFb.pause();else if(ready&&ytPlayer)ytPlayer.pauseVideo();}" +
                   "else if(c==='STOP'){stopAudioFb();if(ready&&ytPlayer)ytPlayer.stopVideo();window.close();}" +
                   "else if(c.startsWith('VOL:')){vol=parseInt(c.slice(4))||0;if(usingAudioFb)audFb.volume=Math.max(0,Math.min(1,vol/100));else if(ready&&ytPlayer)ytPlayer.setVolume(vol);}" +
                   "}catch{}setTimeout(pollCmd,700);}" +
                   "pollCmd();" +
                   "</script></body></html>";
        }

        private void NotifyState(string title, bool playing)
        {
            Action<string, bool> h = PlaybackStateChanged;
            if (h != null)
            {
                try { h(title, playing); } catch { }
            }
        }

        private static int FindFreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            // RFC 8259 JSON forbids escaping single quotes (\') — only backslash, double quote, and control chars!
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ").Replace("\t", " ");
        }

        private static void WriteResp(HttpListenerResponse res, int code, string mime, string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text ?? "");
            res.StatusCode = code;
            res.ContentType = mime;
            res.ContentLength64 = data.Length;
            res.OutputStream.Write(data, 0, data.Length);
            res.OutputStream.Close();
        }

        public void Dispose()
        {
            lock (_sync)
            {
                _running = false;
                try { if (_listener != null) { _listener.Stop(); _listener.Close(); } } catch { }
                _listener = null;
            }
            try
            {
                string tmpDir = Path.Combine(AppConfig.GetAppDataDir(), "temp_audio");
                if (Directory.Exists(tmpDir))
                {
                    string[] files = Directory.GetFiles(tmpDir);
                    for (int i = 0; i < files.Length; i++)
                    {
                        try { File.Delete(files[i]); } catch { }
                    }
                }
            }
            catch { }
        }
    }
}
