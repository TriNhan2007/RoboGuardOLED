using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.CSharp;

namespace RoboGuardOLED
{
    [DataContract]
    public class DevPatchRequest
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string DeveloperName { get; set; }
        [DataMember] public string Summary { get; set; }
        [DataMember] public string Status { get; set; } // Pending / Approved / Blocked
        [DataMember] public bool ScreenSharedDuringEdit { get; set; }
        [DataMember] public string Timestamp { get; set; }
        [DataMember] public string ComplaintNote { get; set; }
        [DataMember] public string SessionToken { get; set; }
        [DataMember] public string Code { get; set; }
        [DataMember] public bool IsRemote { get; set; }
    }

    public static class DevRelayClient
    {
        public const string DefaultRelayUrl = "https://roboguard-relay.trinhanluu12.workers.dev";

        public static string EscapeJson(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append(" ");
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static bool SubmitPatch(string devName, string modName, string summary, string code, string sha256, string sessionToken, out string remoteId, out string errorMsg)
        {
            remoteId = "";
            errorMsg = "";
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                string json = string.Format(
                    "{{\"devName\":\"{0}\",\"modName\":\"{1}\",\"summary\":\"{2}\",\"code\":\"{3}\",\"sha256\":\"{4}\",\"sessionToken\":\"{5}\"}}",
                    EscapeJson(devName), EscapeJson(modName), EscapeJson(summary), EscapeJson(code), EscapeJson(sha256), EscapeJson(sessionToken));
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    string resp = wc.UploadString(DefaultRelayUrl + "/api/patch/submit", "POST", json);
                    Match m = Regex.Match(resp ?? "", "\"id\"\\s*:\\s*\"([^\"]+)\"");
                    if (m.Success) remoteId = m.Groups[1].Value;
                    return resp != null && resp.Contains("\"ok\":true");
                }
            }
            catch (WebException wex)
            {
                errorMsg = wex.Message;
                return false;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        public static bool SendDecision(string adminSecret, string id, string status, string complaint, out string errorMsg)
        {
            errorMsg = "";
            if (string.IsNullOrWhiteSpace(adminSecret)) { errorMsg = "Chưa nhập ADMIN_SECRET"; return false; }
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                string json = string.Format(
                    "{{\"id\":\"{0}\",\"status\":\"{1}\",\"complaint\":\"{2}\"}}",
                    EscapeJson(id), EscapeJson(status), EscapeJson(complaint));
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    wc.Headers["X-Admin-Secret"] = adminSecret.Trim();
                    string resp = wc.UploadString(DefaultRelayUrl + "/api/patch/decision", "POST", json);
                    return resp != null && resp.Contains("\"ok\":true");
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        public static List<DevPatchRequest> FetchRequests(string adminSecret, out string errorMsg)
        {
            errorMsg = "";
            var list = new List<DevPatchRequest>();
            if (string.IsNullOrWhiteSpace(adminSecret)) { errorMsg = "Chưa nhập ADMIN_SECRET"; return list; }
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers["X-Admin-Secret"] = adminSecret.Trim();
                    string resp = wc.DownloadString(DefaultRelayUrl + "/api/patch/list");
                    var ser = new DataContractJsonSerializer(typeof(RelayListEnvelope));
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(resp)))
                    {
                        var env = (RelayListEnvelope)ser.ReadObject(ms);
                        if (env != null && env.requests != null)
                        {
                            for (int i = 0; i < env.requests.Count; i++)
                            {
                                var r = env.requests[i];
                                list.Add(new DevPatchRequest
                                {
                                    Id = r.id ?? "",
                                    DeveloperName = r.devName ?? "Dev",
                                    Summary = "ONLINE: " + (r.modName ?? "Mod") + " — " + (r.summary ?? ""),
                                    Status = r.status ?? "Pending",
                                    ScreenSharedDuringEdit = !string.IsNullOrWhiteSpace(r.sessionToken),
                                    Timestamp = r.timestamp ?? "",
                                    ComplaintNote = r.complaint ?? "",
                                    SessionToken = r.sessionToken ?? "",
                                    Code = r.code ?? "",
                                    IsRemote = true
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return list;
        }

        [DataContract]
        private class RelayListEnvelope
        {
            [DataMember] public bool ok { get; set; }
            [DataMember] public List<RelayPatchItem> requests { get; set; }
        }

        [DataContract]
        private class RelayPatchItem
        {
            [DataMember] public string id { get; set; }
            [DataMember] public string devName { get; set; }
            [DataMember] public string modName { get; set; }
            [DataMember] public string summary { get; set; }
            [DataMember] public string code { get; set; }
            [DataMember] public string sessionToken { get; set; }
            [DataMember] public string status { get; set; }
            [DataMember] public string complaint { get; set; }
            [DataMember] public string timestamp { get; set; }
        }
    }

    [DataContract]
    public class DevAdminStore
    {
        [DataMember] public List<DevPatchRequest> Requests { get; set; }
        [DataMember] public List<string> ApprovedDevelopers { get; set; }
        [DataMember] public List<string> SuspendedDevelopers { get; set; }
        [DataMember] public List<AppVersionEntry> ApprovedVersions { get; set; }

        public DevAdminStore()
        {
            Requests = new List<DevPatchRequest>();
            ApprovedDevelopers = new List<string> { "Admin" };
            SuspendedDevelopers = new List<string>();
            ApprovedVersions = new List<AppVersionEntry>();
        }

        public AppVersionEntry RegisterApprovedVersion(string devName, string summary)
        {
            if (ApprovedVersions == null) ApprovedVersions = new List<AppVersionEntry>();
            int maxVer = 7;
            int tmp;
            if (int.TryParse(RpgCatalog.LatestVersion, out tmp) && tmp > maxVer) maxVer = tmp;
            for (int i = 0; i < ApprovedVersions.Count; i++)
                if (int.TryParse(ApprovedVersions[i].Version, out tmp) && tmp > maxVer) maxVer = tmp;
            string nextVer = (maxVer + 1).ToString();
            var entry = new AppVersionEntry
            {
                Version = nextVer,
                Title = "Cập nhật từ " + (string.IsNullOrWhiteSpace(devName) ? "Dev" : devName),
                Notes = (string.IsNullOrWhiteSpace(summary) ? "Gói cập nhật đã được Admin duyệt." : summary) + " (" + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + ")"
            };
            ApprovedVersions.Add(entry);
            return entry;
        }

        public static string GetPath() { return Path.Combine(AppConfig.GetAppDataDir(), "dev_admin_patches.json"); }

        public static DevAdminStore Load()
        {
            var d = new DevAdminStore();
            try
            {
                string p = GetPath();
                if (File.Exists(p))
                {
                    var ser = new DataContractJsonSerializer(typeof(DevAdminStore));
                    using (var fs = File.OpenRead(p))
                    {
                        var l = (DevAdminStore)ser.ReadObject(fs);
                        if (l != null) d = l;
                    }
                }
            }
            catch { }
            if (d.Requests == null) d.Requests = new List<DevPatchRequest>();
            if (d.ApprovedDevelopers == null) d.ApprovedDevelopers = new List<string> { "Admin" };
            if (d.SuspendedDevelopers == null) d.SuspendedDevelopers = new List<string>();
            if (d.ApprovedVersions == null) d.ApprovedVersions = new List<AppVersionEntry>();
            return d;
        }

        public bool IsSuspended(string devName)
        {
            if (string.IsNullOrWhiteSpace(devName)) return false;
            return SuspendedDevelopers.Exists(delegate(string s) { return string.Equals(s, devName.Trim(), StringComparison.OrdinalIgnoreCase); });
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppConfig.GetAppDataDir());
                var ser = new DataContractJsonSerializer(typeof(DevAdminStore));
                using (var fs = File.Create(GetPath())) ser.WriteObject(fs, this);
            }
            catch { }
        }
    }

    public sealed class DevAdminPanelForm : Form
    {
        private readonly DevAdminStore _store;
        private readonly ListBox _lst;
        private readonly TextBox _txtDev;
        private readonly TextBox _txtSummary;
        private readonly CheckBox _chkShare;
        private readonly TextBox _txtAdminSecret;
        private readonly Label _lblWarn;
        private readonly Func<string, string> _aiCodeGenerator;
        private readonly DevScreenShareHost _shareHost = new DevScreenShareHost();

        public DevAdminPanelForm() : this(null) { }

        public DevAdminPanelForm(Func<string, string> aiCodeGenerator)
        {
            _aiCodeGenerator = aiCodeGenerator;
            _store = DevAdminStore.Load();
            Text = "🛠 Hệ Thống Phân Quyền Dev / Admin Cục Bộ — RoboGuard";
            Size = new Size(780, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var hdr = new Label
            {
                Text = "🛡 ADMIN GIỮ QUYỀN CAO NHẤT • DEV PHỤ PHẢI SHARE MÀN HÌNH & ĐƯỢC DUYỆT TRƯỚC KHI ÁP DỤNG",
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(20, 28, 46),
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            _lst = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(12, 17, 28),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f),
                ItemHeight = 24,
                BorderStyle = BorderStyle.None
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 192, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(10) };
            _txtDev = new TextBox { Location = new Point(10, 10), Width = 140, Text = "Dev_Phu_01", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtSummary = new TextBox { Location = new Point(160, 10), Width = 380, Text = "Mô tả gói chỉnh sửa / patch...", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _chkShare = new CheckBox { Text = "Đã bật Share màn hình giám sát", Location = new Point(550, 10), AutoSize = true, ForeColor = Color.FromArgb(52, 211, 153) };

            var btnSubmit = MakeBtn("📤 Gửi yêu cầu Patch", Color.FromArgb(14, 116, 144), 160);
            btnSubmit.Location = new Point(10, 46);
            btnSubmit.Click += delegate { SubmitPatch(); };

            var btnApprove = MakeBtn("✔ Admin Duyệt", Color.FromArgb(16, 185, 129), 130);
            btnApprove.Location = new Point(180, 46);
            btnApprove.Click += delegate { UpdateSelectedStatus("Approved", ""); };

            var btnBlock = MakeBtn("🚫 Chặn & Khiếu nại", Color.FromArgb(185, 28, 28), 160);
            btnBlock.Location = new Point(320, 46);
            btnBlock.Click += delegate { UpdateSelectedStatus("Blocked", "Phát hiện chỉnh sửa khả nghi — đã chặn dev & ghi nhận khiếu nại."); };

            var btnUnblock = MakeBtn("🔓 Mở khóa Dev", Color.FromArgb(71, 85, 105), 130);
            btnUnblock.Location = new Point(490, 46);
            btnUnblock.Click += delegate { UnblockSelectedDev(); };

            var btnStudio = MakeBtn("💻 Mở Dev Studio (Code / AI)", Color.FromArgb(124, 58, 237), 220);
            btnStudio.Location = new Point(10, 88);
            btnStudio.Click += delegate
            {
                string dev = (_txtDev.Text ?? "Dev_Phu_01").Trim();
                if (_store.IsSuspended(dev))
                {
                    MessageBox.Show(this, "Dev '" + dev + "' đang bị Admin khóa quyền!", "Bị chặn quyền", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                new DevStudioForm(dev, _aiCodeGenerator, _shareHost, delegate { RefreshList(); }).Show();
            };

            var btnStartShare = MakeBtn("📡 Phát màn hình Dev", Color.FromArgb(2, 132, 199), 170);
            btnStartShare.Location = new Point(240, 88);
            btnStartShare.Click += delegate
            {
                string dev = (_txtDev.Text ?? "Dev_Phu_01").Trim();
                _shareHost.StartAndLaunchBrowser(dev);
                _chkShare.Checked = true;
                MessageBox.Show(this, "Đang phát màn hình Dev trực tuyến qua Cloudflare Relay!\n• Server: " + DevRelayClient.DefaultRelayUrl + "\n• Mã phiên (Token): " + _shareHost.Token + "\n\n(Đã mở trình duyệt để bạn chọn màn hình cần chia sẻ.)", "Phát màn hình giám sát Online", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnViewShare = MakeBtn("👁 Xem màn hình Live", Color.FromArgb(13, 148, 136), 166);
            btnViewShare.Location = new Point(418, 88);
            btnViewShare.Click += delegate
            {
                string dev = (_txtDev.Text ?? "Dev_Phu_01").Trim();
                string tok = _shareHost.Token;
                string url = DevRelayClient.DefaultRelayUrl;
                int idx = _lst.SelectedIndex;
                if (idx >= 0 && idx < _store.Requests.Count)
                {
                    var req = _store.Requests[idx];
                    if (!string.IsNullOrWhiteSpace(req.DeveloperName)) dev = req.DeveloperName;
                    if (!string.IsNullOrWhiteSpace(req.SessionToken)) tok = req.SessionToken;
                }
                new DevScreenViewerForm(url, tok, _txtAdminSecret.Text, dev, delegate(string blockedDev)
                {
                    if (!_store.IsSuspended(blockedDev)) _store.SuspendedDevelopers.Add(blockedDev);
                    _store.Save();
                    _shareHost.BlockSession();
                    RefreshList();
                }).Show();
            };

            var lblSec = new Label { Text = "Admin Secret:", Location = new Point(10, 130), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _txtAdminSecret = new TextBox { Location = new Point(104, 127), Width = 170, UseSystemPasswordChar = true, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var btnSync = MakeBtn("☁ Tải yêu cầu Online", Color.FromArgb(15, 118, 110), 170);
            btnSync.Location = new Point(284, 124);
            btnSync.Height = 26;
            btnSync.Click += delegate { PullOnlineRequests(); };

            var btnOpenModCode = MakeBtn("📄 Xem code dòng chọn", Color.FromArgb(71, 85, 105), 160);
            btnOpenModCode.Location = new Point(464, 124);
            btnOpenModCode.Height = 26;
            btnOpenModCode.Click += delegate { OpenSelectedRequestCode(); };

            _lblWarn = new Label { Location = new Point(10, 154), Size = new Size(740, 32), ForeColor = Color.FromArgb(250, 204, 21), Font = new Font("Segoe UI", 8.4f), Text = "Relay Online: " + DevRelayClient.DefaultRelayUrl + " • Nhập ADMIN_SECRET để tải yêu cầu, xem màn hình từ xa & duyệt/chặn Dev qua Internet." };

            bottom.Controls.AddRange(new Control[] { _txtDev, _txtSummary, _chkShare, btnSubmit, btnApprove, btnBlock, btnUnblock, btnStudio, btnStartShare, btnViewShare, lblSec, _txtAdminSecret, btnSync, btnOpenModCode, _lblWarn });
            Controls.Add(_lst);
            Controls.Add(bottom);
            Controls.Add(hdr);
            RefreshList();
        }

        private void SubmitPatch()
        {
            string devName = (_txtDev.Text ?? "Dev").Trim();
            if (_store.IsSuspended(devName))
            {
                MessageBox.Show(this, "Dev '" + devName + "' đang bị Admin khóa quyền gửi chỉnh sửa do vi phạm/khiếu nại trước đó!", "Bị chặn quyền", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!_chkShare.Checked)
            {
                MessageBox.Show(this, "Bắt buộc bật xác nhận Share màn hình giám sát trước khi Dev phụ gửi chỉnh sửa!", "Thiếu giám sát", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _store.Requests.Insert(0, new DevPatchRequest
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant(),
                DeveloperName = devName,
                Summary = (_txtSummary.Text ?? "").Trim(),
                Status = "Pending",
                ScreenSharedDuringEdit = true,
                Timestamp = DateTime.Now.ToString("dd/MM HH:mm"),
                ComplaintNote = ""
            });
            _store.Save();
            SoundFx.PlayClick();
            RefreshList();
        }

        private void PullOnlineRequests()
        {
            string secret = (_txtAdminSecret.Text ?? "").Trim();
            if (string.IsNullOrEmpty(secret))
            {
                MessageBox.Show(this, "Hãy nhập mật khẩu ADMIN_SECRET bạn đã đặt trên Cloudflare Workers!", "Thiếu ADMIN_SECRET", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string err;
            var online = DevRelayClient.FetchRequests(secret, out err);
            if (!string.IsNullOrEmpty(err))
            {
                MessageBox.Show(this, "Không tải được yêu cầu online: " + err, "Lỗi kết nối Relay", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _store.Requests.RemoveAll(delegate(DevPatchRequest r) { return r.IsRemote; });
            for (int i = online.Count - 1; i >= 0; i--) _store.Requests.Insert(0, online[i]);
            _store.Save();
            RefreshList();
            _lblWarn.Text = "✔ Đã đồng bộ " + online.Count + " yêu cầu online từ Cloudflare Relay!";
        }

        private void OpenSelectedRequestCode()
        {
            int idx = _lst.SelectedIndex;
            if (idx < 0 || idx >= _store.Requests.Count) return;
            var req = _store.Requests[idx];
            if (string.IsNullOrWhiteSpace(req.Code))
            {
                MessageBox.Show(this, "Yêu cầu này không có đính kèm mã nguồn C#.", "Thông báo");
                return;
            }
            var studio = new DevStudioForm(req.DeveloperName, _aiCodeGenerator, _shareHost, delegate { RefreshList(); });
            studio.LoadCode(req.Code, req.Summary);
            studio.Show();
        }

        private void UpdateSelectedStatus(string status, string complaint)
        {
            int idx = _lst.SelectedIndex;
            if (idx < 0 || idx >= _store.Requests.Count) return;
            var req = _store.Requests[idx];
            req.Status = status;
            req.ComplaintNote = complaint;
            if (status == "Blocked" && !_store.IsSuspended(req.DeveloperName))
                _store.SuspendedDevelopers.Add(req.DeveloperName);
            else if (status == "Approved")
            {
                if (!_store.ApprovedDevelopers.Contains(req.DeveloperName))
                    _store.ApprovedDevelopers.Add(req.DeveloperName);
                var newVer = _store.RegisterApprovedVersion(req.DeveloperName, req.Summary);
                _lblWarn.Text = "✔ Đã duyệt và tự động tạo phiên bản mới: v" + newVer.Version + " — " + newVer.Title;
            }
            _store.Save();

            if (req.IsRemote && !string.IsNullOrWhiteSpace(_txtAdminSecret.Text))
            {
                string err;
                DevRelayClient.SendDecision(_txtAdminSecret.Text.Trim(), req.Id, status, complaint, out err);
            }
            if (status == "Blocked") SoundFx.PlayMiss(); else SoundFx.PlayCoin();
            RefreshList();
        }

        private void UnblockSelectedDev()
        {
            int idx = _lst.SelectedIndex;
            if (idx < 0 || idx >= _store.Requests.Count) return;
            string dev = _store.Requests[idx].DeveloperName;
            _store.SuspendedDevelopers.RemoveAll(delegate(string s) { return string.Equals(s, dev, StringComparison.OrdinalIgnoreCase); });
            _store.Save();
            SoundFx.PlayCoin();
            MessageBox.Show(this, "Đã mở khóa quyền gửi patch cho Dev: " + dev, "Admin mở khóa");
        }

        private void RefreshList()
        {
            _lst.Items.Clear();
            for (int i = 0; i < _store.Requests.Count; i++)
            {
                var r = _store.Requests[i];
                string icon = r.Status == "Approved" ? "✔" : (r.Status == "Blocked" ? "🚫" : "⏳");
                string note = string.IsNullOrEmpty(r.ComplaintNote) ? "" : (" | " + r.ComplaintNote);
                _lst.Items.Add(string.Format("{0} [{1}] ({2}) {3}: {4} [Share:{5}]{6}", icon, r.Id, r.Timestamp, r.DeveloperName, r.Summary, r.ScreenSharedDuringEdit ? "ON" : "OFF", note));
            }
            if (_lst.Items.Count == 0) _lst.Items.Add("(Chưa có gói patch nào từ Dev phụ)");
        }

        private static Button MakeBtn(string t, Color bg, int w)
        {
            var b = new Button { Text = t, Width = w, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }

    [DataContract]
    public class DevModPackage
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public string Author { get; set; }
        [DataMember] public string Summary { get; set; }
        [DataMember] public string Code { get; set; }
        [DataMember] public string Timestamp { get; set; }
        [DataMember] public string Sha256 { get; set; }

        public static string GetModsDir()
        {
            string dir = Path.Combine(AppConfig.GetAppDataDir(), "dev_mods");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string ComputeHash(string code)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(code ?? ""));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        public void SaveToFile(string path)
        {
            Sha256 = ComputeHash(Code);
            var ser = new DataContractJsonSerializer(typeof(DevModPackage));
            using (var fs = File.Create(path)) ser.WriteObject(fs, this);
        }

        public static DevModPackage LoadFromFile(string path)
        {
            var ser = new DataContractJsonSerializer(typeof(DevModPackage));
            using (var fs = File.OpenRead(path)) return (DevModPackage)ser.ReadObject(fs);
        }
    }

    public static class DevModCompiler
    {
        public static bool CompileAndRun(string sourceCode, Action<string> log, Action<string> notify)
        {
            if (string.IsNullOrWhiteSpace(sourceCode))
            {
                log("⚠ Chưa có mã nguồn C# để biên dịch.");
                return false;
            }
            try
            {
                using (var provider = new CSharpCodeProvider())
                {
                    var cp = new CompilerParameters
                    {
                        GenerateInMemory = true,
                        GenerateExecutable = false,
                        IncludeDebugInformation = false
                    };
                    cp.ReferencedAssemblies.Add("System.dll");
                    cp.ReferencedAssemblies.Add("System.Core.dll");
                    cp.ReferencedAssemblies.Add("System.Drawing.dll");
                    cp.ReferencedAssemblies.Add("System.Windows.Forms.dll");

                    CompilerResults cr = provider.CompileAssemblyFromSource(cp, sourceCode);
                    if (cr.Errors.HasErrors)
                    {
                        log("✖ LỖI BIÊN DỊCH (" + cr.Errors.Count + " lỗi):");
                        for (int i = 0; i < cr.Errors.Count; i++)
                        {
                            var err = cr.Errors[i];
                            log(string.Format("  • Dòng {0}: {1}", err.Line, err.ErrorText));
                        }
                        return false;
                    }

                    log("✔ Biên dịch thành công! Đang chạy ModMain.Run(...)...");
                    Type modType = cr.CompiledAssembly.GetType("ModMain");
                    if (modType == null)
                    {
                        Type[] types = cr.CompiledAssembly.GetTypes();
                        for (int i = 0; i < types.Length; i++)
                        {
                            if (types[i].GetMethod("Run", BindingFlags.Public | BindingFlags.Static) != null)
                            {
                                modType = types[i];
                                break;
                            }
                        }
                    }
                    if (modType == null)
                    {
                        log("⚠ Không tìm thấy hàm public static void Run() trong class ModMain.");
                        return false;
                    }

                    MethodInfo runWithNotify = modType.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(Action<string>) }, null);
                    if (runWithNotify != null)
                    {
                        runWithNotify.Invoke(null, new object[] { notify });
                        log("▶ Đã chạy thành công ModMain.Run(notify).");
                        return true;
                    }

                    MethodInfo runEmpty = modType.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                    if (runEmpty != null)
                    {
                        runEmpty.Invoke(null, null);
                        log("▶ Đã chạy thành công ModMain.Run().");
                        return true;
                    }

                    log("⚠ Hàm Run phải có dạng public static void Run() hoặc Run(Action<string> notify).");
                    return false;
                }
            }
            catch (TargetInvocationException tex)
            {
                log("✖ Lỗi khi chạy Mod: " + (tex.InnerException != null ? tex.InnerException.Message : tex.Message));
                return false;
            }
            catch (Exception ex)
            {
                log("✖ Lỗi hệ thống: " + ex.Message);
                return false;
            }
        }
    }

    public sealed class DevScreenShareHost
    {
        private HttpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running = false;
        private volatile bool _blocked = false;
        private readonly object _frameLock = new object();
        private byte[] _latestJpeg = new byte[0];
        private string _devName = "Dev_Phu_01";

        public int Port { get; private set; }
        public string Token { get; private set; }
        public bool IsRunning { get { return _running; } }
        public string BaseUrl { get { return Port > 0 ? string.Format("http://127.0.0.1:{0}", Port) : ""; } }

        public DevScreenShareHost()
        {
            Token = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
        }

        public string StartAndLaunchBrowser()
        {
            return StartAndLaunchBrowser("Dev_Phu_01");
        }

        public string StartAndLaunchBrowser(string devName)
        {
            if (!string.IsNullOrWhiteSpace(devName)) _devName = devName.Trim();
            if (!_running)
            {
                _blocked = false;
                var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
                Port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
                _listener = new HttpListener();
                _listener.Prefixes.Add(string.Format("http://127.0.0.1:{0}/", Port));
                _listener.Start();
                _running = true;
                _acceptThread = new Thread((ThreadStart)AcceptLoop) { IsBackground = true, Name = "DevScreenShareHttp" };
                _acceptThread.Start();
            }

            string url = string.Format("http://127.0.0.1:{0}/devshare?token={1}", Port, Uri.EscapeDataString(Token));
            try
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
                if (!string.IsNullOrEmpty(found))
                    Process.Start(new ProcessStartInfo { FileName = found, Arguments = string.Format("--app=\"{0}\" --window-size=440,320 --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows", url), UseShellExecute = true });
                else
                    Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch { }
            return url;
        }

        public void BlockSession()
        {
            _blocked = true;
        }

        public void Stop()
        {
            _running = false;
            try { if (_listener != null) { _listener.Stop(); _listener.Close(); } } catch { }
            _listener = null;
        }

        private void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate { HandleRequest(ctx); });
                }
                catch { break; }
            }
        }

        private void HandleRequest(HttpListenerContext ctx)
        {
            try
            {
                string path = ctx.Request.Url != null ? ctx.Request.Url.AbsolutePath : "/";
                string tok = ctx.Request.QueryString["token"] ?? "";
                if (!string.Equals(tok, Token, StringComparison.Ordinal))
                {
                    WriteText(ctx.Response, 403, "text/plain", "Invalid Token");
                    return;
                }

                if (string.Equals(path, "/devshare", StringComparison.OrdinalIgnoreCase))
                {
                    WriteText(ctx.Response, 200, "text/html; charset=utf-8", BuildShareHtml());
                    return;
                }
                if (string.Equals(path, "/api/devshare/frame", StringComparison.OrdinalIgnoreCase))
                {
                    if (_blocked) { WriteText(ctx.Response, 200, "application/json", "{\"blocked\":true}"); return; }
                    using (var ms = new MemoryStream())
                    {
                        ctx.Request.InputStream.CopyTo(ms);
                        byte[] data = ms.ToArray();
                        if (data.Length > 100)
                        {
                            lock (_frameLock) { _latestJpeg = data; }
                        }
                    }
                    WriteText(ctx.Response, 200, "application/json", "{\"ok\":true,\"blocked\":false}");
                    return;
                }
                if (string.Equals(path, "/api/devshare/latest", StringComparison.OrdinalIgnoreCase))
                {
                    byte[] snap;
                    lock (_frameLock) { snap = _latestJpeg; }
                    if (snap == null || snap.Length == 0)
                    {
                        ctx.Response.StatusCode = 204;
                        ctx.Response.Close();
                        return;
                    }
                    ctx.Response.StatusCode = 200;
                    ctx.Response.ContentType = "image/jpeg";
                    ctx.Response.ContentLength64 = snap.Length;
                    ctx.Response.OutputStream.Write(snap, 0, snap.Length);
                    ctx.Response.Close();
                    return;
                }
                if (string.Equals(path, "/api/devshare/status", StringComparison.OrdinalIgnoreCase))
                {
                    WriteText(ctx.Response, 200, "application/json", "{\"running\":" + (_running ? "true" : "false") + ",\"blocked\":" + (_blocked ? "true" : "false") + "}");
                    return;
                }
                WriteText(ctx.Response, 404, "text/plain", "Not Found");
            }
            catch { }
        }

        private string BuildShareHtml()
        {
            return "<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'><title>RoboGuard Dev Screen Share</title>" +
                   "<style>body{margin:0;background:#090d16;color:#fff;font-family:'Segoe UI',sans-serif;display:flex;flex-direction:column;height:100vh}" +
                   ".hdr{padding:10px;background:#111c33;border-bottom:1px solid #38bdf8;font-weight:700;text-align:center;font-size:13px}" +
                   "video{flex:1;width:100%;object-fit:contain;background:#000}" +
                   ".bar{padding:10px;text-align:center;font-size:12.5px;background:#0f172a;color:#34d399;font-weight:600}</style></head><body>" +
                   "<div class='hdr'>📡 ĐANG PHÁT MÀN HÌNH DEV CHO ADMIN GIÁM SÁT</div>" +
                   "<video id='v' autoplay playsinline muted></video>" +
                   "<div class='bar' id='st'>Chọn màn hình/cửa sổ để bắt đầu chia sẻ...</div>" +
                   "<canvas id='c' style='display:none'></canvas>" +
                   "<script>const TOK='" + Token + "';const v=document.getElementById('v');const cv=document.getElementById('c');const ctx=cv.getContext('2d');const st=document.getElementById('st');let stopped=false;" +
                   "navigator.mediaDevices.getDisplayMedia({video:{frameRate:2}}).then(s=>{v.srcObject=s;st.textContent='🟢 Đang chia sẻ màn hình trực tiếp (~2 FPS) • Mã: '+TOK;" +
                   "s.getVideoTracks()[0].onended=()=>{stopped=true;st.textContent='⏹ Đã dừng chia sẻ màn hình.';st.style.color='#facc15';};" +
                   "const wk=new Worker(URL.createObjectURL(new Blob(['setInterval(()=>postMessage(1),500)'],{type:'text/javascript'})));" +
                   "wk.onmessage=()=>{if(stopped||v.readyState<2)return;const tw=960,th=Math.round((v.videoHeight/Math.max(1,v.videoWidth))*tw);cv.width=tw;cv.height=Math.max(1,th);ctx.drawImage(v,0,0,tw,th);" +
                    "cv.toBlob(b=>{if(!b)return;fetch('/api/devshare/frame?token='+TOK,{method:'POST',body:b}).then(r=>r.json()).then(j=>{if(j.blocked){stopped=true;s.getTracks().forEach(t=>t.stop());st.textContent='🚫 ADMIN ĐÃ CHẶN PHIÊN DEV NÀY!';st.style.color='#ef4444';}}).catch(()=>{});" +
                    "fetch('" + DevRelayClient.DefaultRelayUrl + "/api/screen/frame?session='+encodeURIComponent(TOK)+'&dev='+encodeURIComponent('" + DevRelayClient.EscapeJson(_devName) + "'),{method:'POST',body:b}).then(r=>r.json()).then(j=>{if(j.blocked){stopped=true;s.getTracks().forEach(t=>t.stop());st.textContent='🚫 ADMIN ĐÃ CHẶN PHIÊN DEV NÀY!';st.style.color='#ef4444';}}).catch(()=>{});},'image/jpeg',0.50);};" +
                   "}).catch(e=>{st.textContent='⚠ Chưa chia sẻ màn hình: '+e.message;st.style.color='#fbbf24';});</script></body></html>";
        }

        private static void WriteText(HttpListenerResponse res, int code, string mime, string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text ?? "");
            res.StatusCode = code;
            res.ContentType = mime;
            res.ContentLength64 = data.Length;
            res.OutputStream.Write(data, 0, data.Length);
            res.OutputStream.Close();
        }
    }

    public sealed class DevScreenViewerForm : Form
    {
        private readonly TextBox _txtUrl;
        private readonly TextBox _txtToken;
        private readonly TextBox _txtSecret;
        private readonly PictureBox _pic;
        private readonly Label _lblStatus;
        private volatile bool _watching = false;
        private Thread _pollThread;
        private readonly string _devName;
        private readonly Action<string> _onBlockDev;

        public DevScreenViewerForm(string defaultBaseUrl, string defaultToken, string devName, Action<string> onBlockDev)
            : this(defaultBaseUrl, defaultToken, "", devName, onBlockDev) { }

        public DevScreenViewerForm(string defaultBaseUrl, string defaultToken, string defaultSecret, string devName, Action<string> onBlockDev)
        {
            _devName = string.IsNullOrWhiteSpace(devName) ? "Dev_Phu_01" : devName;
            _onBlockDev = onBlockDev;
            Text = "👁 Admin Giám Sát Màn Hình Dev Trực Tiếp — " + _devName;
            Size = new Size(980, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(9, 13, 22);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.FromArgb(16, 24, 40), Padding = new Padding(8) };
            _txtUrl = new TextBox { Location = new Point(8, 13), Width = 240, Text = string.IsNullOrEmpty(defaultBaseUrl) ? DevRelayClient.DefaultRelayUrl : defaultBaseUrl, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtToken = new TextBox { Location = new Point(256, 13), Width = 120, Text = defaultToken ?? "", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtSecret = new TextBox { Location = new Point(384, 13), Width = 120, Text = defaultSecret ?? "", UseSystemPasswordChar = true, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            var btnConnect = new Button { Text = "▶ Xem Live", Location = new Point(512, 9), Size = new Size(106, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(16, 185, 129), ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnConnect.FlatAppearance.BorderSize = 0;
            btnConnect.Click += delegate { ToggleWatch(); };

            var btnBlock = new Button { Text = "🚫 Chặn Dev ngay", Location = new Point(626, 9), Size = new Size(134, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(185, 28, 28), ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnBlock.FlatAppearance.BorderSize = 0;
            btnBlock.Click += delegate
            {
                _watching = false;
                if (_onBlockDev != null) _onBlockDev(_devName);
                _lblStatus.Text = "🚫 Đã chặn quyền & ngắt phiên giám sát của " + _devName;
                _lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
            };

            _lblStatus = new Label { Location = new Point(768, 15), Size = new Size(190, 22), ForeColor = Color.FromArgb(148, 163, 184), Text = "Chưa kết nối", TextAlign = ContentAlignment.MiddleRight };
            top.Controls.AddRange(new Control[] { _txtUrl, _txtToken, _txtSecret, btnConnect, btnBlock, _lblStatus });

            _pic = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
            Controls.Add(_pic);
            Controls.Add(top);
        }

        private void ToggleWatch()
        {
            if (_watching) { _watching = false; _lblStatus.Text = "Đã tạm dừng xem"; return; }
            string baseUrl = (_txtUrl.Text ?? "").Trim().TrimEnd('/');
            string token = (_txtToken.Text ?? "").Trim();
            string secret = (_txtSecret.Text ?? "").Trim();
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(token))
            {
                MessageBox.Show(this, "Vui lòng nhập URL Relay và Mã Token của Dev đang share màn hình.", "Thiếu thông tin");
                return;
            }
            bool isLocal = baseUrl.Contains("127.0.0.1") || baseUrl.Contains("localhost");
            _watching = true;
            _lblStatus.Text = "🟢 Đang giám sát trực tiếp...";
            _lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
            _pollThread = new Thread((ThreadStart)delegate
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                using (var wc = new WebClient())
                {
                    while (_watching)
                    {
                        try
                        {
                            string endpoint;
                            wc.Headers.Clear();
                            if (isLocal)
                            {
                                endpoint = string.Format("{0}/api/devshare/latest?token={1}", baseUrl, Uri.EscapeDataString(token));
                            }
                            else
                            {
                                endpoint = string.Format("{0}/api/screen/latest?session={1}", baseUrl, Uri.EscapeDataString(token));
                                if (!string.IsNullOrEmpty(secret)) wc.Headers["X-Admin-Secret"] = secret;
                            }
                            byte[] imgBytes = wc.DownloadData(endpoint);
                            if (imgBytes != null && imgBytes.Length > 100)
                            {
                                Image img;
                                using (var ms = new MemoryStream(imgBytes)) img = Image.FromStream(ms);
                                if (!IsDisposed && IsHandleCreated)
                                {
                                    BeginInvoke((MethodInvoker)delegate
                                    {
                                        var old = _pic.Image;
                                        _pic.Image = img;
                                        if (old != null) old.Dispose();
                                    });
                                }
                            }
                        }
                        catch { }
                        Thread.Sleep(600);
                    }
                }
            })
            { IsBackground = true, Name = "DevScreenViewerPoll" };
            _pollThread.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _watching = false;
            if (_pic.Image != null) { _pic.Image.Dispose(); _pic.Image = null; }
            base.OnFormClosed(e);
        }
    }

    public sealed class DevStudioForm : Form
    {
        private readonly TextBox _txtAuthor;
        private readonly TextBox _txtModName;
        private readonly TextBox _txtAiPrompt;
        private readonly TextBox _txtCode;
        private readonly TextBox _txtLog;
        private readonly ComboBox _cboTpl;
        private readonly Func<string, string> _aiCodeGenerator;
        private readonly DevScreenShareHost _shareHost;
        private readonly Action _onSubmitted;

        private const string TemplateHello =
@"using System;
using System.Windows.Forms;

public class ModMain
{
    public static void Run(Action<string> notify)
    {
        notify(""Xin chào từ Mod tự code trong RoboGuard OLED!"");
        MessageBox.Show(""Mod của bạn đã biên dịch & chạy trực tiếp thành công!"", ""RoboGuard Dev Studio"");
    }
}";

        private const string TemplateTimer =
@"using System;
using System.Drawing;
using System.Windows.Forms;

public class ModMain
{
    public static void Run(Action<string> notify)
    {
        int sec = 60;
        var f = new Form { Text = ""Mini Timer Mod (60s)"", Size = new Size(320, 170), StartPosition = FormStartPosition.CenterScreen, BackColor = Color.FromArgb(14, 20, 32), ForeColor = Color.White };
        var lbl = new Label { Text = ""01:00"", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(""Segoe UI"", 34f, FontStyle.Bold), ForeColor = Color.FromArgb(56, 189, 248) };
        var t = new Timer { Interval = 1000 };
        t.Tick += delegate { sec--; lbl.Text = TimeSpan.FromSeconds(Math.Max(0, sec)).ToString(@""mm\:ss""); if (sec <= 0) { t.Stop(); notify(""Hết giờ đếm ngược!""); } };
        f.FormClosed += delegate { t.Dispose(); };
        f.Controls.Add(lbl);
        t.Start();
        f.Show();
    }
}";

        private const string TemplateQuickNote =
@"using System;
using System.Drawing;
using System.Windows.Forms;

public class ModMain
{
    public static void Run(Action<string> notify)
    {
        var f = new Form { Text = ""Ghi chú nhanh Mod"", Size = new Size(380, 280), StartPosition = FormStartPosition.CenterScreen, BackColor = Color.FromArgb(15, 23, 42), ForeColor = Color.White };
        var box = new TextBox { Multiline = true, Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, Font = new Font(""Segoe UI"", 10.5f), BorderStyle = BorderStyle.None, Text = ""Viết ghi chú nhanh tại đây..."" };
        f.Controls.Add(box);
        f.Show();
        notify(""Đã mở cửa sổ Ghi chú nhanh!"");
    }
}";

        public DevStudioForm(string author, Func<string, string> aiCodeGenerator, DevScreenShareHost shareHost, Action onSubmitted)
        {
            _aiCodeGenerator = aiCodeGenerator;
            _shareHost = shareHost ?? new DevScreenShareHost();
            _onSubmitted = onSubmitted;

            Text = "💻 RoboGuard Dev Studio — Tự code C# & Nhờ AI viết Plugin trực tiếp";
            Size = new Size(980, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(9, 13, 22);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Color.FromArgb(15, 23, 40), Padding = new Padding(10) };
            _txtAuthor = new TextBox { Location = new Point(10, 10), Width = 120, Text = string.IsNullOrWhiteSpace(author) ? "Dev_Phu_01" : author, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtModName = new TextBox { Location = new Point(140, 10), Width = 180, Text = "MyCustomMod", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _cboTpl = new ComboBox { Location = new Point(330, 9), Width = 170, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _cboTpl.Items.AddRange(new object[] { "Mẫu: Hello Mod", "Mẫu: Mini Timer", "Mẫu: Ghi chú nhanh" });
            _cboTpl.SelectedIndex = 0;
            _cboTpl.SelectedIndexChanged += delegate { ApplyTemplate(_cboTpl.SelectedIndex); };

            var btnOpen = MakeBtn("📂 Mở .rgmod", Color.FromArgb(51, 65, 85), 108);
            btnOpen.Location = new Point(510, 6);
            btnOpen.Click += delegate { OpenModFile(); };

            var btnSave = MakeBtn("💾 Xuất .rgmod", Color.FromArgb(14, 116, 144), 108);
            btnSave.Location = new Point(626, 6);
            btnSave.Click += delegate { SaveModFile(); };

            var btnShare = MakeBtn("📡 Phát màn hình", Color.FromArgb(2, 132, 199), 124);
            btnShare.Location = new Point(742, 6);
            btnShare.Click += delegate
            {
                _shareHost.StartAndLaunchBrowser((_txtAuthor.Text ?? "Dev_Phu_01").Trim());
                AppendLog("📡 Đang phát màn hình trực tuyến qua Cloudflare Relay! Mã phiên (Token): " + _shareHost.Token);
            };

            var btnAi = MakeBtn("✨ Nhờ AI Code", Color.FromArgb(124, 58, 237), 130);
            btnAi.Location = new Point(742, 48);
            btnAi.Click += delegate { GenerateCodeWithAi(); };

            _txtAiPrompt = new TextBox { Location = new Point(10, 52), Width = 722, Text = "Ví dụ: tạo cửa sổ máy tính mini nền tối có nút cộng trừ nhân chia", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.6f) };

            top.Controls.AddRange(new Control[] { _txtAuthor, _txtModName, _cboTpl, btnOpen, btnSave, btnShare, _txtAiPrompt, btnAi });

            _txtCode = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                AcceptsTab = true,
                BackColor = Color.FromArgb(8, 12, 20),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Consolas", 10.5f),
                BorderStyle = BorderStyle.None,
                Text = TemplateHello
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 152, BackColor = Color.FromArgb(12, 18, 32), Padding = new Padding(8) };
            var btnRun = MakeBtn("▶ Build & Chạy thử ngay", Color.FromArgb(16, 185, 129), 190);
            btnRun.Location = new Point(8, 6);
            btnRun.Click += delegate
            {
                AppendLog("▶ Đang biên dịch C# trong RAM...");
                DevModCompiler.CompileAndRun(_txtCode.Text, AppendLog, delegate(string msg) { AppendLog("[MOD] " + msg); });
            };

            var btnSubmit = MakeBtn("📤 Gửi gói Mod cho Admin duyệt", Color.FromArgb(217, 119, 6), 220);
            btnSubmit.Location = new Point(208, 6);
            btnSubmit.Click += delegate { SubmitModToAdmin(); };

            var btnClear = MakeBtn("Xóa log", Color.FromArgb(51, 65, 85), 84);
            btnClear.Location = new Point(438, 6);
            btnClear.Click += delegate { _txtLog.Clear(); };

            _txtLog = new TextBox
            {
                Location = new Point(8, 44),
                Size = new Size(948, 98),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(5, 8, 15),
                ForeColor = Color.FromArgb(134, 239, 172),
                Font = new Font("Consolas", 9.0f),
                BorderStyle = BorderStyle.FixedSingle,
                Text = "Sẵn sàng! Bạn có thể tự code C# 5 hoặc nhập yêu cầu ở trên rồi bấm 'Nhờ AI Code'."
            };

            bottom.Controls.AddRange(new Control[] { btnRun, btnSubmit, btnClear, _txtLog });
            Controls.Add(_txtCode);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void ApplyTemplate(int idx)
        {
            if (idx == 0) _txtCode.Text = TemplateHello;
            else if (idx == 1) _txtCode.Text = TemplateTimer;
            else _txtCode.Text = TemplateQuickNote;
        }

        private void GenerateCodeWithAi()
        {
            if (_aiCodeGenerator == null)
            {
                AppendLog("⚠ Chưa kết nối AI! Hãy nhập Gemini API Key ở tab Cài đặt rồi mở lại Dev Studio.");
                return;
            }
            string userReq = (_txtAiPrompt.Text ?? "").Trim();
            if (string.IsNullOrEmpty(userReq)) return;

            AppendLog("✨ Đang nhờ AI viết mã C# 5 cho: " + userReq);
            string prompt =
                "Hãy viết DUY NHẤT 1 khối code C# 5 (.NET Framework 4, System.Windows.Forms + System.Drawing) " +
                "đặt trong class `public class ModMain` có hàm `public static void Run(Action<string> notify)`. " +
                "Không dùng cú pháp C# 6+ (không dùng $ string interpolation, không dùng => expression body, không dùng ?. null-conditional). " +
                "Chỉ dùng thư viện chuẩn: System, System.Core, System.Drawing, System.Windows.Forms. " +
                "Yêu cầu của dev: " + userReq;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string reply = _aiCodeGenerator(prompt) ?? "";
                    string extracted = ExtractCSharpCode(reply);
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (string.IsNullOrWhiteSpace(extracted))
                            {
                                AppendLog("⚠ AI chưa trả về khối code hợp lệ. Phản hồi: " + reply);
                            }
                            else
                            {
                                _txtCode.Text = extracted;
                                AppendLog("✔ AI đã tạo xong code! Bấm '▶ Build & Chạy thử ngay' để kiểm tra.");
                            }
                        });
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("✖ Lỗi gọi AI: " + ex.Message);
                }
            });
        }

        private static string ExtractCSharpCode(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            Match m = Regex.Match(text, @"```(?:csharp|cs|c#)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
            if (text.Contains("class ModMain") || text.Contains("using System")) return text.Trim();
            return "";
        }

        private void OpenModFile()
        {
            using (var ofd = new OpenFileDialog { Filter = "RoboGuard Mod (*.rgmod;*.cs)|*.rgmod;*.cs|All (*.*)|*.*", InitialDirectory = DevModPackage.GetModsDir() })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (ofd.FileName.EndsWith(".rgmod", StringComparison.OrdinalIgnoreCase))
                    {
                        var pkg = DevModPackage.LoadFromFile(ofd.FileName);
                        _txtAuthor.Text = pkg.Author ?? _txtAuthor.Text;
                        _txtModName.Text = pkg.Name ?? _txtModName.Text;
                        _txtCode.Text = pkg.Code ?? "";
                        AppendLog("📂 Đã mở gói Mod: " + pkg.Name + " (tác giả: " + pkg.Author + ", SHA-256: " + (pkg.Sha256 ?? "").Substring(0, Math.Min(12, (pkg.Sha256 ?? "").Length)) + "...)");
                    }
                    else
                    {
                        _txtCode.Text = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                        AppendLog("📂 Đã mở file C#: " + ofd.FileName);
                    }
                }
                catch (Exception ex) { AppendLog("✖ Không mở được file: " + ex.Message); }
            }
        }

        private void SaveModFile()
        {
            string modName = (_txtModName.Text ?? "MyCustomMod").Trim();
            using (var sfd = new SaveFileDialog { Filter = "RoboGuard Mod (*.rgmod)|*.rgmod", FileName = modName + ".rgmod", InitialDirectory = DevModPackage.GetModsDir() })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var pkg = new DevModPackage
                    {
                        Id = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant(),
                        Name = modName,
                        Author = (_txtAuthor.Text ?? "Dev").Trim(),
                        Summary = (_txtAiPrompt.Text ?? "").Trim(),
                        Code = _txtCode.Text ?? "",
                        Timestamp = DateTime.Now.ToString("dd/MM HH:mm")
                    };
                    pkg.SaveToFile(sfd.FileName);
                    AppendLog("💾 Đã xuất gói .rgmod: " + sfd.FileName);
                }
                catch (Exception ex) { AppendLog("✖ Lỗi lưu file: " + ex.Message); }
            }
        }

        public void LoadCode(string code, string title)
        {
            _txtCode.Text = code ?? "";
            if (!string.IsNullOrWhiteSpace(title)) _txtModName.Text = title.Length > 40 ? title.Substring(0, 40) : title;
            AppendLog("📄 Đã nạp mã nguồn từ yêu cầu để Admin xem trước.");
        }

        private void SubmitModToAdmin()
        {
            string author = (_txtAuthor.Text ?? "Dev").Trim();
            var store = DevAdminStore.Load();
            if (store.IsSuspended(author))
            {
                MessageBox.Show(this, "Dev '" + author + "' đang bị Admin khóa quyền!", "Bị chặn quyền", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            string modName = (_txtModName.Text ?? "MyCustomMod").Trim();
            string outPath = Path.Combine(DevModPackage.GetModsDir(), modName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".rgmod");
            var pkg = new DevModPackage
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant(),
                Name = modName,
                Author = author,
                Summary = (_txtAiPrompt.Text ?? modName).Trim(),
                Code = _txtCode.Text ?? "",
                Timestamp = DateTime.Now.ToString("dd/MM HH:mm")
            };
            pkg.SaveToFile(outPath);

            string remoteId, remoteErr;
            bool sentOnline = DevRelayClient.SubmitPatch(author, modName, pkg.Summary, pkg.Code, pkg.Sha256, _shareHost.IsRunning ? _shareHost.Token : "", out remoteId, out remoteErr);

            store.Requests.Insert(0, new DevPatchRequest
            {
                Id = string.IsNullOrEmpty(remoteId) ? pkg.Id : remoteId,
                DeveloperName = author,
                Summary = "MOD: " + modName + " (" + Path.GetFileName(outPath) + ")",
                Status = "Pending",
                ScreenSharedDuringEdit = _shareHost.IsRunning,
                Timestamp = pkg.Timestamp,
                ComplaintNote = "",
                SessionToken = _shareHost.IsRunning ? _shareHost.Token : "",
                Code = pkg.Code,
                IsRemote = sentOnline
            });
            store.Save();
            if (_onSubmitted != null) _onSubmitted();
            if (sentOnline)
                AppendLog("☁ Đã gửi ONLINE lên Cloudflare Relay (ID: " + remoteId + ")! Token xem live: " + _shareHost.Token);
            else
                AppendLog("📤 Đã lưu cục bộ (" + outPath + "). Gửi online chưa thành công: " + remoteErr);
        }

        private void AppendLog(string line)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _txtLog.AppendText((_txtLog.TextLength > 0 ? Environment.NewLine : "") + "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line);
                    });
            }
            catch { }
        }

        private static Button MakeBtn(string t, Color bg, int w)
        {
            var b = new Button { Text = t, Width = w, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
