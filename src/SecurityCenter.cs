using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RoboGuardOLED
{
    /// <summary>
    /// Smart Laptop-Move Anti-Theft Monitor (Background-Border Coherent Block Matching).
    /// Runs on a separate thread + lightweight browser app window so OLED UI stays smooth.
    /// Ignores the user/people moving in the frame; triggers ONLY when the laptop itself is
    /// moved/tilted/lifted (coherent global shift of the static background borders).
    /// Sounds a continuous loud looping siren and repeatedly speaks "Có trộm!".
    /// </summary>
    public sealed class AntiTheftCameraForm : Form
    {
        private readonly Label _lblStatus;
        private readonly Label _lblMetric;
        private readonly Button _btnToggle;
        private readonly Button _btnSilence;
        private volatile bool _armed = false;
        private volatile bool _alarmActive = false;
        private int _alarmEpoch = 0;
        private HttpListener _listener;
        private Thread _acceptThread;
        private Thread _speechLoopThread;
        private readonly object _sirenLock = new object();
        private SoundPlayer _sirenPlayer;
        private MemoryStream _sirenStream;
        private int _port;
        private readonly string _token = Guid.NewGuid().ToString("N");
        private readonly Action<string> _onAlarmSpeak;

        public AntiTheftCameraForm(Action<string> onAlarmSpeak)
        {
            _onAlarmSpeak = onAlarmSpeak;
            Text = "🚨 Chống Trộm Camera AI (Phát Hiện Di Chuyển Laptop)";
            Size = new Size(560, 360);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(12, 14, 24);
            ForeColor = Color.White;

            var lblHdr = new Label
            {
                Text = "🚨 CHỐNG TRỘM CAMERA AI — PHÁT HIỆN MÁY BỊ DI CHUYỂN / NGHIÊNG",
                Dock = DockStyle.Top,
                Height = 38,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(251, 113, 133),
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                BackColor = Color.FromArgb(28, 16, 26)
            };

            var lblInfo = new Label
            {
                Text = "Thuật toán thông minh chống báo nhầm:\n• Phân tích 10 vùng viền nền (trên / trái / phải) bằng Block-Matching đồng hướng.\n• Bạn ngồi cử động, vẫy tay hay người đi ngang qua → KHÔNG báo nhầm.\n• Có người NHẤC, XOAY, NGHIÊNG hoặc DI CHUYỂN laptop (nền đồng loạt trượt cùng hướng) → Hú còi + AI nói \"Có trộm!\" trong 10 giây rồi tự tắt.",
                Location = new Point(16, 48),
                Size = new Size(512, 86),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9f)
            };

            _lblStatus = new Label
            {
                Text = "Trạng thái: CHƯA KÍCH HOẠT",
                Location = new Point(16, 142),
                Size = new Size(512, 34),
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _lblMetric = new Label
            {
                Text = "Viền nền đồng hướng: 0/10 ô • Độ lệch máy: 0.0 px",
                Location = new Point(16, 180),
                Size = new Size(512, 22),
                ForeColor = Color.FromArgb(148, 163, 184),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _btnToggle = new Button
            {
                Text = "📷 MỞ CAMERA & BẬT CHỐNG TRỘM",
                Location = new Point(26, 224),
                Size = new Size(300, 46),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.0f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnToggle.FlatAppearance.BorderSize = 0;
            _btnToggle.Click += delegate { ToggleArmed(); };

            _btnSilence = new Button
            {
                Text = "🔇 TẮT BÁO ĐỘNG",
                Location = new Point(340, 224),
                Size = new Size(184, 46),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Enabled = false
            };
            _btnSilence.FlatAppearance.BorderSize = 0;
            _btnSilence.Click += delegate { SilenceAlarmOnly(); };

            Controls.AddRange(new Control[] { lblHdr, lblInfo, _lblStatus, _lblMetric, _btnToggle, _btnSilence });
        }

        private void ToggleArmed()
        {
            if (!_armed)
            {
                StartCameraServer();
                _armed = true;
                _btnToggle.Text = "⏹ TẮT CHỐNG TRỘM";
                _btnToggle.BackColor = Color.FromArgb(51, 65, 85);
                _lblStatus.Text = "📷 ĐANG CANH GÁC — CHỈ BÁO KHI LAPTOP BỊ DI CHUYỂN";
                _lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
                LaunchCameraWindow(string.Format("http://127.0.0.1:{0}/antitheft?token={1}", _port, Uri.EscapeDataString(_token)));
            }
            else
            {
                StopAlarm();
                StopCameraServer();
                _btnToggle.Text = "📷 MỞ CAMERA & BẬT CHỐNG TRỘM";
                _btnToggle.BackColor = Color.FromArgb(220, 38, 38);
                _lblStatus.Text = "Trạng thái: ĐÃ TẮT";
                _lblStatus.ForeColor = Color.FromArgb(250, 204, 21);
            }
        }

        private void SilenceAlarmOnly()
        {
            StopAlarm();
            if (!IsDisposed && IsHandleCreated)
            {
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _btnSilence.Enabled = false;
                        _btnSilence.BackColor = Color.FromArgb(51, 65, 85);
                        if (_armed)
                        {
                            _lblStatus.Text = "📷 ĐÃ TẮT CÒI — TIẾP TỤC CANH GÁC...";
                            _lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
                        }
                    });
                }
                catch { }
            }
        }

        private void StartCameraServer()
        {
            StopCameraServer();
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            _port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
            _listener = new HttpListener();
            _listener.Prefixes.Add(string.Format("http://127.0.0.1:{0}/", _port));
            _listener.Start();
            _acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "AntiTheftCamHttp" };
            _acceptThread.Start();
        }

        private void StopCameraServer()
        {
            _armed = false;
            StopAlarm();
            try { if (_listener != null) { _listener.Stop(); _listener.Close(); } } catch { }
            _listener = null;
        }

        private void AcceptLoop()
        {
            while (_armed && _listener != null)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate { HandleCtx(ctx); });
                }
                catch { break; }
            }
        }

        private void HandleCtx(HttpListenerContext ctx)
        {
            try
            {
                string path = ctx.Request.Url != null ? ctx.Request.Url.AbsolutePath : "/";
                string tok = ctx.Request.QueryString["token"] ?? "";
                if (!string.Equals(tok, _token, StringComparison.Ordinal)) { WriteResp(ctx.Response, 403, "text/plain", "Forbidden"); return; }

                if (string.Equals(path, "/antitheft", StringComparison.OrdinalIgnoreCase))
                {
                    WriteResp(ctx.Response, 200, "text/html; charset=utf-8", BuildCameraHtml());
                    return;
                }
                if (string.Equals(path, "/api/antitheft/metric", StringComparison.OrdinalIgnoreCase))
                {
                    int blocks; int.TryParse(ctx.Request.QueryString["blocks"] ?? "0", out blocks);
                    int total; int.TryParse(ctx.Request.QueryString["total"] ?? "0", out total);
                    double shift; double.TryParse(ctx.Request.QueryString["shift"] ?? "0", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out shift);
                    UpdateMetricUi(blocks, total, shift);
                    WriteResp(ctx.Response, 200, "application/json", "{\"armed\":" + (_armed ? "true" : "false") + ",\"alarm\":" + (_alarmActive ? "true" : "false") + "}");
                    return;
                }
                if (string.Equals(path, "/api/antitheft/alarm", StringComparison.OrdinalIgnoreCase))
                {
                    if (_armed) TriggerTheftAlarm();
                    WriteResp(ctx.Response, 200, "application/json", "{\"ok\":true,\"alarm\":" + (_alarmActive ? "true" : "false") + "}");
                    return;
                }
                if (string.Equals(path, "/api/antitheft/stop", StringComparison.OrdinalIgnoreCase))
                {
                    SilenceAlarmOnly();
                    WriteResp(ctx.Response, 200, "application/json", "{\"ok\":true,\"alarm\":false}");
                    return;
                }
                WriteResp(ctx.Response, 404, "text/plain", "Not Found");
            }
            catch { }
        }

        private string BuildCameraHtml()
        {
            return "<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'><title>RoboGuard Anti-Theft Camera</title>" +
                   "<style>body{margin:0;background:#05080f;color:#fff;font-family:'Segoe UI',sans-serif;display:flex;flex-direction:column;height:100vh;box-sizing:border-box;border:4px solid #1e293b}" +
                   "body.alarm{border-color:#ef4444;animation:flash .45s infinite alternate}" +
                   "@keyframes flash{from{border-color:#ef4444}to{border-color:#facc15}}" +
                   ".hdr{padding:10px;background:#1e1020;border-bottom:1px solid #fb7185;font-weight:700;text-align:center;font-size:13px}" +
                   ".wrap{position:relative;flex:1;background:#000;overflow:hidden}" +
                   "video{width:100%;height:100%;object-fit:cover;display:block}" +
                   "#ov{position:absolute;inset:0;width:100%;height:100%;pointer-events:none}" +
                   ".bar{display:flex;align-items:center;justify-content:space-between;gap:8px;padding:10px;background:#0c1322}" +
                   "#st{font-size:12.5px;font-weight:700;color:#34d399;flex:1}" +
                   "#btnStop{display:none;background:#dc2626;color:#fff;border:none;border-radius:6px;padding:8px 14px;font-weight:700;cursor:pointer}" +
                   "body.alarm #btnStop{display:inline-block}</style></head><body>" +
                   "<div class='hdr'>🛡 ROBOGUARD ANTI-THEFT (CHỈ BÁO KHI DI CHUYỂN / NGHIÊNG LAPTOP)</div>" +
                   "<div class='wrap'><video id='v' autoplay playsinline muted></video><canvas id='ov' width='64' height='48'></canvas></div>" +
                   "<div class='bar'><div id='st'>Đang khởi động camera...</div><button id='btnStop' onclick='stopAlarm()'>🔇 TẮT BÁO ĐỘNG</button></div>" +
                   "<canvas id='c' width='64' height='48' style='display:none'></canvas>" +
                   "<script>" +
                   "const TOK='" + _token + "',W=64,H=48,CW=16,CH=12,SR=5;" +
                   "const BORDER=[[0,0],[1,0],[2,0],[3,0],[0,1],[3,1],[0,2],[3,2],[0,3],[3,3]];" +
                   "const v=document.getElementById('v'),ctx=document.getElementById('c').getContext('2d'),ov=document.getElementById('ov').getContext('2d'),st=document.getElementById('st');" +
                   "let prev=null,warmup=0,streak=0,alarming=false,lastSend=0;" +
                   "function stopAlarm(){alarming=false;streak=0;document.body.classList.remove('alarm');fetch('/api/antitheft/stop?token='+TOK).catch(()=>{});st.textContent='🛡 Đã tắt còi — tiếp tục canh gác laptop...';st.style.color='#34d399';}" +
                   "navigator.mediaDevices.getUserMedia({video:{width:320,height:240}}).then(s=>{v.srcObject=s;v.play().catch(()=>{});st.textContent='🛡 Đang canh gác laptop (thu nhỏ vẫn hoạt động)';" +
                   "try{const wkBlob=new Blob(['setInterval(function(){postMessage(1);},140);'],{type:'text/javascript'});const wk=new Worker(URL.createObjectURL(wkBlob));wk.onmessage=scan;}catch(ex){setInterval(scan,140);}" +
                   "try{const ac=new (window.AudioContext||window.webkitAudioContext)();const osc=ac.createOscillator();const g=ac.createGain();g.gain.value=0.00001;osc.connect(g);g.connect(ac.destination);osc.start();}catch(ex){}" +
                   "}).catch(e=>{st.textContent='⚠ Không mở được Camera: '+e.message;st.style.color='#fbbf24';});" +
                   "function grab(){ctx.drawImage(v,0,0,W,H);const d=ctx.getImageData(0,0,W,H).data;const g=new Float32Array(W*H);let m=0;for(let i=0;i<W*H;i++){const l=(d[i*4]+d[i*4+1]+d[i*4+2])/3;g[i]=l;m+=l;}m/=W*H;for(let i=0;i<W*H;i++)g[i]-=m;return g;}" +
                   "function cellStd(g,cx,cy){const x0=cx*CW,y0=cy*CH;let s=0,s2=0,n=0;for(let y=y0;y<y0+CH;y++){for(let x=x0;x<x0+CW;x++){const v=g[y*W+x];s+=v;s2+=v*v;n++;}}const m=s/n;return Math.sqrt(Math.max(0,s2/n-m*m));}" +
                   "function matchCell(p,c,cx,cy){const x0=cx*CW,y0=cy*CH;let zeroSad=0,zn=0;for(let y=y0;y<y0+CH;y+=2){for(let x=x0;x<x0+CW;x+=2){zeroSad+=Math.abs(p[y*W+x]-c[y*W+x]);zn++;}}zeroSad/=Math.max(1,zn);" +
                   "let bestSad=zeroSad,bdx=0,bdy=0;" +
                   "for(let dy=-SR;dy<=SR;dy++){for(let dx=-SR;dx<=SR;dx++){if(dx===0&&dy===0)continue;let sad=0,n=0;" +
                   "for(let y=y0;y<y0+CH;y+=2){const ny=y+dy;if(ny<0||ny>=H)continue;for(let x=x0;x<x0+CW;x+=2){const nx=x+dx;if(nx<0||nx>=W)continue;sad+=Math.abs(p[y*W+x]-c[ny*W+nx]);n++;}}" +
                   "if(n<16)continue;sad/=n;if(sad<bestSad){bestSad=sad;bdx=dx;bdy=dy;}}}" +
                   "const mag=Math.hypot(bdx,bdy);const moved=(mag>=1.5&&bestSad<zeroSad*0.72);return{dx:bdx,dy:bdy,mag,moved,gain:zeroSad>0?bestSad/zeroSad:1};}" +
                   "function median(arr){const a=arr.slice().sort((x,y)=>x-y);return a[a.length>>1]||0;}" +
                   "function scan(){if(v.readyState<2)return;const cur=grab();if(!prev){prev=cur;return;}warmup++;" +
                   "const bRes=[],bDx=[],bDy=[];let reliableBorder=0;" +
                   "ov.clearRect(0,0,W,H);" +
                   "for(let k=0;k<BORDER.length;k++){const cx=BORDER[k][0],cy=BORDER[k][1];const sd=cellStd(prev,cx,cy);if(sd<5.5)continue;reliableBorder++;" +
                   "const r=matchCell(prev,cur,cx,cy);bRes.push({cx,cy,r});if(r.moved){bDx.push(r.dx);bDy.push(r.dy);}}" +
                   "let agree=0,medMag=0;" +
                   "if(bDx.length>=3){const mdx=median(bDx),mdy=median(bDy);medMag=Math.hypot(mdx,mdy);" +
                   "for(let i=0;i<bRes.length;i++){const r=bRes[i].r;if(r.moved&&Math.hypot(r.dx-mdx,r.dy-mdy)<=1.6)agree++;}}" +
                   "const needed=Math.max(4,Math.ceil(reliableBorder*0.65));" +
                   "const bigMove=(reliableBorder>=4&&medMag>=1.6&&agree>=needed);" +
                   "const hugeMove=(reliableBorder>=4&&medMag>=3.5&&agree>=Math.max(5,Math.ceil(reliableBorder*0.75)));" +
                   "if(warmup>4){if(hugeMove)streak=2;else if(bigMove)streak++;else streak=0;}" +
                   "for(let i=0;i<bRes.length;i++){const {cx,cy,r}=bRes[i];ov.strokeStyle=r.moved?(bigMove?'rgba(239,68,68,0.9)':'rgba(250,204,21,0.75)'):'rgba(52,211,153,0.45)';ov.lineWidth=1;ov.strokeRect(cx*CW+0.5,cy*CH+0.5,CW-1,CH-1);}" +
                   "const now=Date.now();if(now-lastSend>=250){lastSend=now;fetch('/api/antitheft/metric?token='+TOK+'&blocks='+agree+'&total='+reliableBorder+'&shift='+medMag.toFixed(1)).then(r=>r.json()).then(j=>{if(!j.armed){if(alarming){alarming=false;streak=0;document.body.classList.remove('alarm');}st.textContent='⏹ Chống trộm đang tạm tắt (cửa sổ vẫn giữ mở)';st.style.color='#facc15';return;}if(!j.alarm&&alarming){alarming=false;streak=0;document.body.classList.remove('alarm');}}).catch(()=>{});}" +
                   "if(streak>=2){if(!alarming){alarming=true;document.body.classList.add('alarm');fetch('/api/antitheft/alarm?token='+TOK).catch(()=>{});}st.textContent='🚨 CẢNH BÁO! CÓ TRỘM! LAPTOP BỊ DI CHUYỂN ('+agree+'/'+reliableBorder+' ô • lệch '+medMag.toFixed(1)+'px)';st.style.color='#ef4444';}" +
                   "else if(!alarming){if(reliableBorder<4){st.textContent='💡 Nền quá phẳng/tối — bật thêm ánh sáng để nhận diện góc máy';st.style.color='#fbbf24';}else{st.textContent='🛡 Ổn định ('+agree+'/'+reliableBorder+' ô viền đồng hướng • lệch '+medMag.toFixed(1)+'px)';st.style.color=agree>=2?'#fbbf24':'#34d399';}}" +
                   "prev=cur;}" +
                   "</script></body></html>";
        }

        private static void LaunchCameraWindow(string url)
        {
            string[] browsers = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
            string found = "";
            for (int i = 0; i < browsers.Length; i++) if (File.Exists(browsers[i])) { found = browsers[i]; break; }
            try
            {
                if (!string.IsNullOrEmpty(found))
                    Process.Start(new ProcessStartInfo { FileName = found, Arguments = string.Format("--app=\"{0}\" --window-size=480,390 --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion --autoplay-policy=no-user-gesture-required", url), UseShellExecute = true });
                else
                    Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch { }
        }

        private void UpdateMetricUi(int blocks, int total, double shift)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _lblMetric.Text = string.Format("Viền nền đồng hướng: {0}/{1} ô • Độ lệch máy: {2:0.0} px (Bỏ qua người cử động)", blocks, total, shift);
                    });
            }
            catch { }
        }

        private void TriggerTheftAlarm()
        {
            if (_alarmActive) return;
            _alarmActive = true;
            int myAlarmEpoch = Interlocked.Increment(ref _alarmEpoch);
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _lblStatus.Text = "🚨 CẢNH BÁO! CÓ TRỘM! (tự tắt sau 10s)";
                        _lblStatus.ForeColor = Color.Red;
                        _btnSilence.Enabled = true;
                        _btnSilence.BackColor = Color.FromArgb(220, 38, 38);
                    });
            }
            catch { }

            StartContinuousSiren();
            StartAlarmSpeechLoop();
            ThreadPool.QueueUserWorkItem(delegate
            {
                for (int i = 0; i < 100; i++)
                {
                    if (!_armed || !_alarmActive || Volatile.Read(ref _alarmEpoch) != myAlarmEpoch)
                        return;
                    Thread.Sleep(100);
                }
                if (_alarmActive && Volatile.Read(ref _alarmEpoch) == myAlarmEpoch)
                    SilenceAlarmOnly();
            });
        }

        private void StartAlarmSpeechLoop()
        {
            if (_speechLoopThread != null && _speechLoopThread.IsAlive) return;
            _speechLoopThread = new Thread((ThreadStart)delegate
            {
                while (_armed && _alarmActive)
                {
                    try
                    {
                        if (_onAlarmSpeak != null)
                            _onAlarmSpeak("Có trộm! Có trộm! Cảnh báo có trộm!");
                    }
                    catch { }
                    for (int i = 0; i < 32; i++)
                    {
                        if (!_armed || !_alarmActive) return;
                        Thread.Sleep(100);
                    }
                }
            })
            { IsBackground = true, Name = "AntiTheftSpeechLoop" };
            _speechLoopThread.Start();
        }

        private void StartContinuousSiren()
        {
            lock (_sirenLock)
            {
                if (_sirenPlayer != null) return;
                try
                {
                    int sr = 44100;
                    int samples = sr * 2; // 2-second crisp seamless-ish looping emergency siren
                    byte[] wavBytes = BuildSirenWavBytes(sr, samples);
                    _sirenStream = new MemoryStream(wavBytes);
                    _sirenPlayer = new SoundPlayer(_sirenStream);
                    _sirenPlayer.PlayLooping();
                }
                catch { }
            }
        }

        private void StopAlarm()
        {
            _alarmActive = false;
            lock (_sirenLock)
            {
                try
                {
                    if (_sirenPlayer != null)
                    {
                        _sirenPlayer.Stop();
                        _sirenPlayer.Dispose();
                        _sirenPlayer = null;
                    }
                }
                catch { }
                try
                {
                    if (_sirenStream != null)
                    {
                        _sirenStream.Dispose();
                        _sirenStream = null;
                    }
                }
                catch { }
            }
        }

        private static byte[] BuildSirenWavBytes(int sr, int samples)
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + samples * 2);
                bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sr);
                bw.Write(sr * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(samples * 2);

                double phase = 0.0;
                for (int i = 0; i < samples; i++)
                {
                    double t = i / (double)sr;
                    // Alternating urgent burglar/police siren: sweeps 760 Hz <-> 1680 Hz smoothly
                    double sweep = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 1.0 * t);
                    double freq = 760.0 + 920.0 * sweep;
                    phase += (2.0 * Math.PI * freq) / sr;
                    // Add crisp harmonics so it cuts through clearly on laptop speakers
                    double sig = Math.Sin(phase) + 0.35 * Math.Sin(2.0 * phase) + 0.18 * Math.Sin(3.0 * phase);
                    sig = Math.Tanh(sig * 1.35);
                    short v = (short)(sig * 32200.0);
                    bw.Write(v);
                }
                return ms.ToArray();
            }
        }

        private static void WriteResp(HttpListenerResponse res, int code, string mime, string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text ?? "");
            res.StatusCode = code; res.ContentType = mime; res.ContentLength64 = data.Length;
            res.OutputStream.Write(data, 0, data.Length); res.OutputStream.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_armed && e.CloseReason == CloseReason.UserClosing)
            {
                // Do not shut down anti-theft panel accidentally while armed — minimize to taskbar instead
                e.Cancel = true;
                WindowState = FormWindowState.Minimized;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            StopAlarm();
            StopCameraServer();
            base.OnFormClosed(e);
        }
    }

    public sealed class LocalAntivirusForm : Form
    {
        private readonly ListBox _lstLog;
        private readonly ProgressBar _bar;
        private readonly Button _btnScan;
        private readonly Button _btnStartup;
        private readonly Label _lblSummary;
        private volatile bool _scanning = false;

        private static readonly HashSet<string> KnownBadSha256 = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "275a021bbfb6489e54d471899f7db9d1663fc695ec2fe2a2c4538aabf651fd0f"
        };

        private static readonly string[] SuspiciousExts = new string[] { ".scr", ".pif", ".vbs", ".hta", ".bat", ".cmd" };

        public LocalAntivirusForm()
        {
            Text = "🛡 Quét Virus Cục Bộ (SHA-256 & Startup Audit) — RoboGuard";
            Size = new Size(680, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(14, 24, 38), Padding = new Padding(10) };
            _btnScan = new Button { Text = "🔍 Quét thư mục...", Location = new Point(10, 10), Size = new Size(170, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(16, 185, 129), ForeColor = Color.White, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), Cursor = Cursors.Hand };
            _btnScan.FlatAppearance.BorderSize = 0;
            _btnScan.Click += delegate { StartFolderScan(); };

            _btnStartup = new Button { Text = "⚙ Startup", Location = new Point(156, 10), Size = new Size(106, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White, Font = new Font("Segoe UI", 9.0f, FontStyle.Bold), Cursor = Cursors.Hand };
            _btnStartup.FlatAppearance.BorderSize = 0;
            _btnStartup.Click += delegate { AuditStartupEntries(); };

            var btnQuarantine = new Button { Text = "☣ Cách ly file", Location = new Point(270, 10), Size = new Size(124, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(185, 28, 28), ForeColor = Color.White, Font = new Font("Segoe UI", 9.0f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnQuarantine.FlatAppearance.BorderSize = 0;
            btnQuarantine.Click += delegate { QuarantineSelectedEntry(); };

            _lblSummary = new Label { Text = "Sẵn sàng quét offline", Location = new Point(404, 16), Size = new Size(256, 24), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.6f, FontStyle.Bold) };
            top.Controls.AddRange(new Control[] { _btnScan, _btnStartup, btnQuarantine, _lblSummary });

            _bar = new ProgressBar { Dock = DockStyle.Top, Height = 12, Minimum = 0, Maximum = 100 };
            _lstLog = new ListBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 12, 20), ForeColor = Color.FromArgb(226, 232, 240), BorderStyle = BorderStyle.None, Font = new Font("Consolas", 9f) };

            Controls.Add(_lstLog);
            Controls.Add(_bar);
            Controls.Add(top);
        }

        private void StartFolderScan()
        {
            if (_scanning) return;
            string folder = null;
            using (var fbd = new FolderBrowserDialog { Description = "Chọn thư mục cần quét virus (SHA-256 cục bộ)" })
            {
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                folder = fbd.SelectedPath;
            }
            _lstLog.Items.Clear();
            _lstLog.Items.Add("▶ Bắt đầu quét: " + folder);
            _scanning = true;
            _btnScan.Enabled = false;
            _bar.Value = 0;

            ThreadPool.QueueUserWorkItem(delegate
            {
                int total = 0, flagged = 0;
                try
                {
                    string[] files = Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories);
                    int count = files.Length;
                    for (int i = 0; i < count; i++)
                    {
                        total++;
                        string f = files[i];
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        bool isSusExt = false;
                        for (int k = 0; k < SuspiciousExts.Length; k++)
                            if (SuspiciousExts[k] == ext) { isSusExt = true; break; }
                        try
                        {
                            string hash = LocalVaultCrypto.ComputeFileSha256(f);
                            if (KnownBadSha256.Contains(hash))
                            {
                                flagged++;
                                LogLine("🚨 [NGUY HIỂM SHA-256] " + f);
                            }
                            else if (isSusExt)
                            {
                                flagged++;
                                LogLine("⚠ [ĐUÔI ĐÁNG NGỜ " + ext + "] " + f);
                            }
                        }
                        catch { }
                        if (i % 10 == 0 || i == count - 1)
                        {
                            int pct = count > 0 ? (int)((i + 1) * 100.0 / count) : 100;
                            try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { _bar.Value = Math.Min(100, pct); }); } catch { }
                        }
                    }
                }
                catch (Exception ex) { LogLine("Lỗi: " + ex.Message); }
                try
                {
                    if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate
                    {
                        _scanning = false;
                        _btnScan.Enabled = true;
                        _bar.Value = 100;
                        _lblSummary.Text = string.Format("Xong: {0} file • {1} cảnh báo", total, flagged);
                        _lblSummary.ForeColor = flagged > 0 ? Color.FromArgb(251, 113, 133) : Color.FromArgb(52, 211, 153);
                    });
                }
                catch { }
            });
        }

        private void AuditStartupEntries()
        {
            _lstLog.Items.Clear();
            _lstLog.Items.Add("=== KIỂM TRA MỤC KHỞI ĐỘNG CÙNG WINDOWS (HKCU\\Run) ===");
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) { _lstLog.Items.Add("(Không có mục nào)"); return; }
                    foreach (string name in key.GetValueNames())
                    {
                        string val = Convert.ToString(key.GetValue(name));
                        bool sus = val.IndexOf("temp", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   val.IndexOf(".vbs", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   val.IndexOf("powershell", StringComparison.OrdinalIgnoreCase) >= 0;
                        _lstLog.Items.Add((sus ? "⚠ [CẦN XEM] " : "✔ ") + name + " -> " + val);
                    }
                }
            }
            catch (Exception ex) { _lstLog.Items.Add("Lỗi đọc Registry: " + ex.Message); }
        }

        private void QuarantineSelectedEntry()
        {
            if (_lstLog.SelectedItem == null)
            {
                MessageBox.Show(this, "Hãy chọn 1 dòng cảnh báo chứa đường dẫn file cần cách ly!", "Cách ly file");
                return;
            }
            string line = _lstLog.SelectedItem.ToString();
            int idx = line.IndexOf("] ", StringComparison.Ordinal);
            if (idx < 0) return;
            string path = line.Substring(idx + 2).Trim();
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "Không tìm thấy file: " + path, "Cách ly file");
                return;
            }
            try
            {
                string qDir = Path.Combine(AppConfig.GetAppDataDir(), "quarantine");
                if (!Directory.Exists(qDir)) Directory.CreateDirectory(qDir);
                string dst = Path.Combine(qDir, Path.GetFileName(path) + ".quar");
                File.Move(path, dst);
                _lstLog.Items.Add("☣ Đã cách ly an toàn: " + dst);
                SoundFx.PlayCoin();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không thể cách ly: " + ex.Message, "Lỗi cách ly");
            }
        }

        private void LogLine(string line)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke((MethodInvoker)delegate { _lstLog.Items.Add(line); });
            }
            catch { }
        }
    }
}
