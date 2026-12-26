using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

namespace RoboGuardOLED
{
    [DataContract]
    public class CameraGameRewardPayload
    {
        [DataMember(Name = "score")] public int Score { get; set; }
        [DataMember(Name = "gold")] public int Gold { get; set; }
        [DataMember(Name = "correct")] public int Correct { get; set; }
        [DataMember(Name = "bestCombo")] public int BestCombo { get; set; }
        [DataMember(Name = "durationSec")] public int DurationSec { get; set; }
        [DataMember(Name = "completedFull")] public bool CompletedFull { get; set; }
    }

    public class CameraCapturePayload
    {
        public byte[] JpegBytes { get; set; }
        public string Action { get; set; } // "posture" | "free" | "qr"
    }

    /// <summary>
    /// Lightweight on-demand loopback HTTP host + Edge/Chrome App-Mode launcher for the
    /// Google-Meet-style HD Camera AI Challenge Arena & Capture Studio. Consumes 0% CPU when not running.
    /// </summary>
    public sealed class CameraGameServer : IDisposable
    {
        private readonly object _sync = new object();
        private HttpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;
        private string _token;
        private int _port;

        private readonly string _gameDir;
        private readonly string _modelsDir;

        public event Action<CameraGameRewardPayload> RewardReceived;
        public event Action<CameraCapturePayload> CaptureReceived;

        public int Port { get { return _port; } }
        public string SessionToken { get { return _token; } }

        public CameraGameServer()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _gameDir = FindAssetDir(baseDir, Path.Combine("assets", "cam_game"), "index.html");
            _modelsDir = FindAssetDir(baseDir, Path.Combine("assets", "cam_models"), "vision_bundle.mjs");
            _token = Guid.NewGuid().ToString("N");
        }

        private static string FindAssetDir(string baseDir, string rel, string requiredFile)
        {
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, rel),
                Path.Combine(Environment.CurrentDirectory, rel),
                Path.Combine(baseDir, "RoboGuardOLED", rel),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RoboGuardOLED", rel),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive", "Desktop", "RoboGuardOLED", rel),
                Path.Combine(AppConfig.GetAppDataDir(), rel)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (!string.IsNullOrEmpty(candidates[i]) && Directory.Exists(candidates[i]) &&
                        (string.IsNullOrEmpty(requiredFile) || File.Exists(Path.Combine(candidates[i], requiredFile))))
                    {
                        return Path.GetFullPath(candidates[i]);
                    }
                }
                catch { }
            }
            return Path.GetFullPath(candidates[0]);
        }

        public static void SyncAssetsToLocalAppDataIfAvailable()
        {
            try
            {
                string srcBase = AppDomain.CurrentDomain.BaseDirectory;
                string dstBase = AppConfig.GetAppDataDir();
                if (string.Equals(Path.GetFullPath(srcBase).TrimEnd('\\'), Path.GetFullPath(dstBase).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    return;

                string[] subFolders = new string[]
                {
                    Path.Combine("assets", "cam_game"),
                    Path.Combine("assets", "cam_models")
                };
                for (int i = 0; i < subFolders.Length; i++)
                {
                    string src = Path.Combine(srcBase, subFolders[i]);
                    if (!Directory.Exists(src)) continue;
                    string dst = Path.Combine(dstBase, subFolders[i]);
                    CopyDirectoryTreeIfNewer(src, dst);
                }
            }
            catch { }
        }

        private static void CopyDirectoryTreeIfNewer(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            string[] files = Directory.GetFiles(srcDir);
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileName(files[i]);
                string dstFile = Path.Combine(dstDir, name);
                var si = new FileInfo(files[i]);
                bool needCopy = !File.Exists(dstFile);
                if (!needCopy)
                {
                    var di = new FileInfo(dstFile);
                    needCopy = di.Length != si.Length || si.LastWriteTimeUtc > di.LastWriteTimeUtc;
                }
                if (needCopy) File.Copy(files[i], dstFile, true);
            }
            string[] dirs = Directory.GetDirectories(srcDir);
            for (int i = 0; i < dirs.Length; i++)
            {
                CopyDirectoryTreeIfNewer(dirs[i], Path.Combine(dstDir, Path.GetFileName(dirs[i])));
            }
        }

        public string EnsureStarted()
        {
            lock (_sync)
            {
                if (_running && _listener != null && _listener.IsListening)
                    return GetLaunchUrl(false);

                _port = FindFreePort();
                _listener = new HttpListener();
                _listener.Prefixes.Add(string.Format("http://127.0.0.1:{0}/", _port));
                _listener.Start();
                _running = true;

                _acceptThread = new Thread(AcceptLoop)
                {
                    IsBackground = true,
                    Name = "RoboGuardCameraGameHttp"
                };
                _acceptThread.Start();

                return GetLaunchUrl(false);
            }
        }

        public string GetLaunchUrl(bool previewOnly, string mode = "game", string lang = "vi")
        {
            string m = string.IsNullOrEmpty(mode) ? "game" : mode;
            string l = AppL10n.NormalizeCode(lang);
            if (previewOnly)
                return string.Format("http://127.0.0.1:{0}/?token={1}&mode={2}&lang={3}&preview=1", _port, _token, Uri.EscapeDataString(m), Uri.EscapeDataString(l));
            return string.Format("http://127.0.0.1:{0}/?token={1}&mode={2}&lang={3}", _port, _token, Uri.EscapeDataString(m), Uri.EscapeDataString(l));
        }

        public bool LaunchAppWindow(string lang = "vi")
        {
            return LaunchModeWindow("game", 1140, 760, lang);
        }

        public bool LaunchCaptureWindow(string mode = "capture", string lang = "vi")
        {
            return LaunchModeWindow(string.IsNullOrEmpty(mode) ? "capture" : mode, 980, 680, lang);
        }

        private bool LaunchModeWindow(string mode, int w, int h, string lang = "vi")
        {
            EnsureStarted();
            string url = GetLaunchUrl(false, mode, lang);
            string edge = FindBrowserExe("msedge.exe", new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe"
            });
            string chrome = FindBrowserExe("chrome.exe", new string[]
            {
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe")
            });

            string browser = !string.IsNullOrEmpty(edge) ? edge : chrome;
            try
            {
                if (!string.IsNullOrEmpty(browser))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = browser,
                        Arguments = string.Format("--app=\"{0}\" --window-size={1},{2}", url, w, h),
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

        private static string FindBrowserExe(string exeName, string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
                    return candidates[i];
            }
            return "";
        }

        private static int FindFreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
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

        private void HandleContext(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            try
            {
                string path = (req.Url != null ? req.Url.AbsolutePath : "/") ?? "/";

                if (string.Equals(req.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(path, "/api/camgame/finish", StringComparison.OrdinalIgnoreCase))
                {
                    HandleFinishPost(req, res);
                    return;
                }

                if (string.Equals(req.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(path, "/api/camcapture/submit", StringComparison.OrdinalIgnoreCase))
                {
                    HandleCapturePost(req, res);
                    return;
                }

                if (path == "/" || string.Equals(path, "/index.html", StringComparison.OrdinalIgnoreCase))
                {
                    string htmlPath = Path.Combine(_gameDir, "index.html");
                    if (!File.Exists(htmlPath))
                    {
                        WriteStatus(res, 404, "text/plain", "Camera Arena HTML missing");
                        return;
                    }
                    ServeFile(res, htmlPath, "text/html; charset=utf-8");
                    return;
                }

                if (path.StartsWith("/models/", StringComparison.OrdinalIgnoreCase))
                {
                    string rel = path.Substring("/models/".Length).Replace('/', Path.DirectorySeparatorChar);
                    string candidate = Path.GetFullPath(Path.Combine(_modelsDir, rel));
                    if (!candidate.StartsWith(_modelsDir, StringComparison.OrdinalIgnoreCase) || !File.Exists(candidate))
                    {
                        WriteStatus(res, 404, "text/plain", "Model asset not found");
                        return;
                    }
                    ServeFile(res, candidate, GetMimeType(candidate));
                    return;
                }

                WriteStatus(res, 404, "text/plain", "Not Found");
            }
            catch
            {
                try { res.StatusCode = 500; res.Close(); } catch { }
            }
        }

        private void HandleFinishPost(HttpListenerRequest req, HttpListenerResponse res)
        {
            string tok = req.QueryString["token"] ?? "";
            if (!string.Equals(tok, _token, StringComparison.Ordinal))
            {
                WriteStatus(res, 403, "application/json", "{\"ok\":false}");
                return;
            }

            string body;
            using (var sr = new StreamReader(req.InputStream, Encoding.UTF8))
                body = sr.ReadToEnd();

            CameraGameRewardPayload payload = ParsePayload(body);
            if (payload != null)
            {
                payload.Gold = Math.Max(0, Math.Min(600, payload.Gold));
                Action<CameraGameRewardPayload> cb = RewardReceived;
                if (cb != null) cb(payload);
            }
            WriteStatus(res, 200, "application/json", "{\"ok\":true}");
        }

        private void HandleCapturePost(HttpListenerRequest req, HttpListenerResponse res)
        {
            string tok = req.QueryString["token"] ?? "";
            if (!string.Equals(tok, _token, StringComparison.Ordinal))
            {
                WriteStatus(res, 403, "application/json", "{\"ok\":false}");
                return;
            }

            string action = (req.QueryString["action"] ?? "free").Trim().ToLowerInvariant();
            byte[] jpegBytes;
            using (var ms = new MemoryStream())
            {
                byte[] buf = new byte[16384];
                int read;
                int total = 0;
                while ((read = req.InputStream.Read(buf, 0, buf.Length)) > 0)
                {
                    total += read;
                    if (total > 8 * 1024 * 1024)
                    {
                        WriteStatus(res, 413, "application/json", "{\"ok\":false}");
                        return;
                    }
                    ms.Write(buf, 0, read);
                }
                jpegBytes = ms.ToArray();
            }

            if (jpegBytes != null && jpegBytes.Length > 100)
            {
                Action<CameraCapturePayload> cb = CaptureReceived;
                if (cb != null) cb(new CameraCapturePayload { JpegBytes = jpegBytes, Action = action });
            }
            WriteStatus(res, 200, "application/json", "{\"ok\":true}");
        }

        public static CameraGameRewardPayload ParsePayload(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(CameraGameRewardPayload));
                    return (CameraGameRewardPayload)ser.ReadObject(ms);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string GetMimeType(string file)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".mjs" || ext == ".js") return "application/javascript; charset=utf-8";
            if (ext == ".wasm") return "application/wasm";
            if (ext == ".html") return "text/html; charset=utf-8";
            if (ext == ".css") return "text/css; charset=utf-8";
            if (ext == ".json") return "application/json; charset=utf-8";
            return "application/octet-stream";
        }

        private static void ServeFile(HttpListenerResponse res, string filePath, string mime)
        {
            byte[] data = File.ReadAllBytes(filePath);
            res.StatusCode = 200;
            res.ContentType = mime;
            res.ContentLength64 = data.Length;
            res.Headers["Cache-Control"] = "public, max-age=3600";
            res.OutputStream.Write(data, 0, data.Length);
            res.OutputStream.Close();
        }

        private static void WriteStatus(HttpListenerResponse res, int code, string mime, string text)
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
                try { if (_listener != null) { _listener.Stop(); _listener.Close(); } }
                catch { }
                _listener = null;
            }
        }
    }
}
