using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace RoboGuardOLED
{
    // On-demand lightweight webcam AI dialog: turns camera ON only while open (~3 FPS preview),
    // captures 1 crisp frame on demand, then immediately disposes MediaCapture (0% idle battery).
    public class CameraAiForm : Form
    {
        private PictureBox _picPreview;
        private Label _lblStatus;
        private Button _btnPosture;
        private Button _btnCapture;
        private Button _btnCancel;
        private Button _btnGrantPerm;
        private readonly object _frameLock = new object();
        private Image _latestFrame;
        private MediaCapture _mediaCapture;
        private volatile bool _running = true;
        private volatile bool _captured = false;
        private readonly string _lang;

        public byte[] CapturedJpegBytes { get; private set; }
        public bool AnalyzePostureImmediately { get; private set; }

        public CameraAiForm(string lang = "vi")
        {
            _lang = AppL10n.NormalizeCode(lang);
            Text = AppL10n.T(_lang, "cam_title");
            Size = new System.Drawing.Size(590, 440);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(14, 17, 24);
            ForeColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9.5f);

            string camWait;
            switch (_lang)
            {
                case "en": camWait = "Starting light webcam preview (auto-off right after capture)..."; break;
                case "zh": camWait = "正在开启轻量摄像头预览（拍照后立即关闭）..."; break;
                case "ja": camWait = "軽量カメラを起動中（撮影後すぐに自動オフ）..."; break;
                case "ko": camWait = "가벼운 카메라 미리보기 켜는 중(촬영 후 즉시 꺼짐)..."; break;
                case "de": camWait = "Leichte Kameravorschau wird gestartet (danach sofort aus)..."; break;
                case "fr": camWait = "Aperçu caméra léger en cours (arrêt auto juste après)..."; break;
                case "es": camWait = "Iniciando vista previa ligera (se apaga justo tras capturar)..."; break;
                default: camWait = "Đang bật Camera nhẹ nhàng (tự tắt ngay sau khi chụp để không hao pin)..."; break;
            }
            _lblStatus = new Label
            {
                Text = camWait,
                Dock = DockStyle.Top,
                Height = 28,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(0, 240, 255),
                BackColor = Color.FromArgb(20, 26, 38),
                UseMnemonic = false
            };

            _picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black
            };

            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(22, 27, 38), Padding = new Padding(10, 9, 10, 9) };
            var btnRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

            _btnPosture = CreateBtn(AppL10n.T(_lang, "cam_posture"), Color.FromArgb(16, 185, 129), 174);
            _btnPosture.Enabled = false;
            _btnPosture.Click += delegate { FinalizeCapture(true); };

            _btnCapture = CreateBtn(AppL10n.T(_lang, "cam_free"), Color.FromArgb(0, 184, 212), 160);
            _btnCapture.Enabled = false;
            _btnCapture.Click += delegate { FinalizeCapture(false); };

            _btnCancel = CreateBtn(AppL10n.T(_lang, "cam_cancel"), Color.FromArgb(71, 85, 105), 76);
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnGrantPerm = CreateBtn(AppL10n.T(_lang, "cam_perm"), Color.FromArgb(180, 83, 9), 124);
            _btnGrantPerm.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:privacy-webcam", UseShellExecute = true }); }
                catch { }
            };

            btnRow.Controls.Add(_btnPosture);
            btnRow.Controls.Add(_btnCapture);
            btnRow.Controls.Add(_btnCancel);
            btnRow.Controls.Add(_btnGrantPerm);

            bottomPanel.Controls.Add(btnRow);

            Controls.Add(_picPreview);
            Controls.Add(bottomPanel);
            Controls.Add(_lblStatus);

            Shown += delegate { StartPreviewWorker(); };
            FormClosing += delegate { ShutdownCamera(); };
        }

        private static Button CreateBtn(string text, Color bg, int w)
        {
            var b = new Button
            {
                Text = text,
                Width = w,
                Height = 32,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 2, 8, 2),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(120, Math.Min(255, bg.R + 50), Math.Min(255, bg.G + 50), Math.Min(255, bg.B + 50));
            return b;
        }

        private void StartPreviewWorker()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var mc = new MediaCapture();
                    var settings = new MediaCaptureInitializationSettings
                    {
                        StreamingCaptureMode = StreamingCaptureMode.Video
                    };
                    AwaitAction(mc.InitializeAsync(settings));
                    _mediaCapture = mc;

                    SetStatus(_lang == "en"
                        ? "Camera ready! Click 'Check Study Posture' or 'Capture & Ask Free'."
                        : "Camera sẵn sàng! Chọn 'Nhận xét tư thế học' hoặc 'Chụp & Hỏi tự do'.",
                        Color.FromArgb(52, 211, 153), true);

                    ImageEncodingProperties props = ImageEncodingProperties.CreateJpeg();
                    while (_running && !_captured)
                    {
                        try
                        {
                            using (var ras = new InMemoryRandomAccessStream())
                            {
                                AwaitAction(mc.CapturePhotoToStreamAsync(props, ras));
                                if (!_running || _captured) break;
                                ras.Seek(0);
                                using (Stream s = WindowsRuntimeStreamExtensions.AsStreamForRead(ras))
                                using (var mem = new MemoryStream())
                                {
                                    s.CopyTo(mem);
                                    mem.Position = 0;
                                    using (var rawImg = Image.FromStream(mem))
                                    {
                                        var copy = new Bitmap(rawImg);
                                        if (_running && !IsDisposed && IsHandleCreated)
                                        {
                                            BeginInvoke((MethodInvoker)delegate
                                            {
                                                if (!_running || IsDisposed) { copy.Dispose(); return; }
                                                lock (_frameLock)
                                                {
                                                    if (_latestFrame != null) _latestFrame.Dispose();
                                                    _latestFrame = new Bitmap(copy);
                                                }
                                                Image old = _picPreview.Image;
                                                _picPreview.Image = copy;
                                                if (old != null) old.Dispose();
                                            });
                                        }
                                        else copy.Dispose();
                                    }
                                }
                            }
                        }
                        catch { }

                        // Gentle ~3 FPS preview to keep laptop cool and battery minimal while open
                        Thread.Sleep(320);
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("Chưa bật được Camera (nhấn 'Quyền Camera' để cấp quyền Windows). Chi tiết: " + ex.Message, Color.FromArgb(248, 113, 113), false);
                }
            });
        }

        private void SetStatus(string msg, Color col, bool enableBtns)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed) return;
                        _lblStatus.Text = msg;
                        _lblStatus.ForeColor = col;
                        _btnPosture.Enabled = enableBtns;
                        _btnCapture.Enabled = enableBtns;
                    });
                }
            }
            catch { }
        }

        private void FinalizeCapture(bool analyzePosture)
        {
            _captured = true;
            AnalyzePostureImmediately = analyzePosture;
            lock (_frameLock)
            {
                if (_latestFrame != null)
                    CapturedJpegBytes = ImageCompressionHelper.CompressToJpegBytes(_latestFrame, 1024, 82L);
            }
            ShutdownCamera();
            DialogResult = (CapturedJpegBytes != null && CapturedJpegBytes.Length > 0) ? DialogResult.OK : DialogResult.Cancel;
            Close();
        }

        private void ShutdownCamera()
        {
            _running = false;
            try
            {
                if (_mediaCapture != null)
                {
                    _mediaCapture.Dispose();
                    _mediaCapture = null;
                }
            }
            catch { }
            lock (_frameLock)
            {
                if (_latestFrame != null) { _latestFrame.Dispose(); _latestFrame = null; }
            }
        }

        private static void AwaitAction(IAsyncAction action)
        {
            using (var ev = new ManualResetEventSlim(false))
            {
                Exception err = null;
                action.Completed = delegate(IAsyncAction info, AsyncStatus st)
                {
                    try { if (st == AsyncStatus.Error) err = info.ErrorCode; }
                    catch (Exception ex) { err = ex; }
                    finally { ev.Set(); }
                };
                ev.Wait(8000);
                if (err != null) throw err;
            }
        }
    }
}
