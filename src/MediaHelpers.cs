using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace RoboGuardOLED
{
    public class AiAttachment
    {
        public string DisplayName { get; set; }
        public string KindLabel { get; set; }
        public string MimeType { get; set; }
        public byte[] BinaryData { get; set; }
        public string ExtractedText { get; set; }

        public int ApproxSizeKb
        {
            get
            {
                if (BinaryData != null && BinaryData.Length > 0) return Math.Max(1, BinaryData.Length / 1024);
                if (!string.IsNullOrEmpty(ExtractedText)) return Math.Max(1, Encoding.UTF8.GetByteCount(ExtractedText) / 1024);
                return 1;
            }
        }
    }

    public static class AiAttachmentHelper
    {
        public const int MaxBinaryBytes = 15 * 1024 * 1024;
        public const int MaxTextChars = 100000;

        private static readonly HashSet<string> ImageExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif"
        };

        private static readonly Dictionary<string, string> VideoMimeByExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".mp4", "video/mp4" },
            { ".m4v", "video/mp4" },
            { ".webm", "video/webm" },
            { ".mov", "video/quicktime" },
            { ".avi", "video/x-msvideo" },
            { ".mkv", "video/x-matroska" },
            { ".wmv", "video/x-ms-wmv" }
        };

        private static readonly Dictionary<string, string> AudioMimeByExt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".mp3", "audio/mpeg" },
            { ".wav", "audio/wav" },
            { ".m4a", "audio/mp4" },
            { ".ogg", "audio/ogg" },
            { ".aac", "audio/aac" },
            { ".flac", "audio/flac" }
        };

        private static readonly HashSet<string> TextExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".txt", ".md", ".csv", ".json", ".xml", ".yaml", ".yml", ".ini", ".cfg", ".conf", ".log", ".sql",
            ".cs", ".py", ".js", ".ts", ".jsx", ".tsx", ".html", ".htm", ".css", ".scss",
            ".java", ".c", ".cpp", ".h", ".hpp", ".go", ".rs", ".php", ".rb", ".swift", ".kt",
            ".ps1", ".bat", ".cmd", ".sh", ".env"
        };

        public static AiAttachment FromClipboardImage(Image img, string label = "Ảnh Clipboard")
        {
            byte[] jpg = ImageCompressionHelper.CompressToJpegBytes(img, 1024, 82L);
            if (jpg == null || jpg.Length == 0) return null;
            return new AiAttachment
            {
                DisplayName = label,
                KindLabel = "Ảnh",
                MimeType = "image/jpeg",
                BinaryData = jpg
            };
        }

        public static AiAttachment PrepareFromFile(string filePath, out string errorMsg)
        {
            errorMsg = "";
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                errorMsg = "Không tìm thấy tệp đã chọn.";
                return null;
            }

            try
            {
                var fi = new FileInfo(filePath);
                string ext = fi.Extension ?? "";
                string name = fi.Name;

                if (ImageExts.Contains(ext))
                {
                    byte[] jpg = ImageCompressionHelper.CompressFileToJpegBytes(filePath, 1024, 82L);
                    if (jpg == null || jpg.Length == 0) { errorMsg = "Không đọc được dữ liệu ảnh."; return null; }
                    return new AiAttachment { DisplayName = name, KindLabel = "Ảnh", MimeType = "image/jpeg", BinaryData = jpg };
                }

                string videoMime;
                if (VideoMimeByExt.TryGetValue(ext, out videoMime))
                {
                    if (fi.Length > MaxBinaryBytes)
                    {
                        errorMsg = string.Format("Video '{0}' nặng {1:0.0} MB (vượt giới hạn 15 MB để tránh lag/timeout). Hãy chọn clip ngắn hơn <= 15 MB nhé.", name, fi.Length / (1024.0 * 1024.0));
                        return null;
                    }
                    return new AiAttachment { DisplayName = name, KindLabel = "Video", MimeType = videoMime, BinaryData = File.ReadAllBytes(filePath) };
                }

                string audioMime;
                if (AudioMimeByExt.TryGetValue(ext, out audioMime))
                {
                    if (fi.Length > MaxBinaryBytes)
                    {
                        errorMsg = string.Format("File âm thanh '{0}' vượt quá 15 MB.", name);
                        return null;
                    }
                    return new AiAttachment { DisplayName = name, KindLabel = "Âm thanh", MimeType = audioMime, BinaryData = File.ReadAllBytes(filePath) };
                }

                if (string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    if (fi.Length > MaxBinaryBytes)
                    {
                        errorMsg = string.Format("File PDF '{0}' vượt quá giới hạn 15 MB.", name);
                        return null;
                    }
                    return new AiAttachment { DisplayName = name, KindLabel = "PDF", MimeType = "application/pdf", BinaryData = File.ReadAllBytes(filePath) };
                }

                if (string.Equals(ext, ".docx", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".pptx", StringComparison.OrdinalIgnoreCase))
                {
                    string officeTxt = ExtractOpenXmlText(filePath);
                    if (string.IsNullOrWhiteSpace(officeTxt))
                    {
                        errorMsg = "Không đọc được nội dung văn bản trong tệp Office này.";
                        return null;
                    }
                    return new AiAttachment { DisplayName = name, KindLabel = "Tài liệu Office", MimeType = "text/plain", ExtractedText = officeTxt };
                }

                if (TextExts.Contains(ext) || IsLikelyTextFile(filePath, fi.Length))
                {
                    string txt = File.ReadAllText(filePath, Encoding.UTF8);
                    if (txt.Length > MaxTextChars)
                        txt = txt.Substring(0, MaxTextChars) + "\n...[Đã rút gọn phần còn lại để tối ưu tốc độ]";
                    return new AiAttachment { DisplayName = name, KindLabel = "Tệp văn bản/Code", MimeType = "text/plain", ExtractedText = txt };
                }

                errorMsg = string.Format("Định dạng '{0}' chưa hỗ trợ đọc trực tiếp (hỗ trợ: Ảnh, Video <=15MB, Audio, PDF, Word/Excel/PowerPoint và mọi tệp Text/Code).", string.IsNullOrEmpty(ext) ? "(không đuôi)" : ext);
                return null;
            }
            catch (Exception ex)
            {
                errorMsg = "Lỗi đọc tệp: " + ex.Message;
                return null;
            }
        }

        private static bool IsLikelyTextFile(string path, long len)
        {
            if (len <= 0 || len > 512 * 1024) return false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    byte[] buf = new byte[Math.Min(1024, (int)len)];
                    int read = fs.Read(buf, 0, buf.Length);
                    for (int i = 0; i < read; i++)
                        if (buf[i] == 0) return false;
                    return true;
                }
            }
            catch { return false; }
        }

        private static string ExtractOpenXmlText(string path)
        {
            var sb = new StringBuilder();
            using (Package pkg = Package.Open(path, FileMode.Open, FileAccess.Read))
            {
                foreach (PackagePart part in pkg.GetParts())
                {
                    string uri = part.Uri.ToString().ToLowerInvariant();
                    if (uri.EndsWith(".xml", StringComparison.Ordinal) &&
                        (uri.Contains("/document.xml") || uri.Contains("/sharedstrings.xml") || uri.Contains("/slides/slide")))
                    {
                        using (Stream s = part.GetStream(FileMode.Open, FileAccess.Read))
                        using (var sr = new StreamReader(s, Encoding.UTF8))
                        {
                            string xml = sr.ReadToEnd();
                            xml = Regex.Replace(xml, @"</w:p>|</a:p>|</si>|</row>", "\n");
                            string plain = Regex.Replace(xml, @"<[^>]+>", " ");
                            plain = System.Net.WebUtility.HtmlDecode(plain);
                            plain = Regex.Replace(plain, @"[ \t]+", " ");
                            sb.AppendLine(plain.Trim());
                            if (sb.Length >= MaxTextChars) break;
                        }
                    }
                }
            }
            string res = sb.ToString().Trim();
            if (res.Length > MaxTextChars) res = res.Substring(0, MaxTextChars) + "\n...[Đã rút gọn]";
            return res;
        }
    }

    public static class ImageCompressionHelper
    {
        public static byte[] CompressToJpegBytes(Image src, int maxDim = 1024, long quality = 82L)
        {
            if (src == null) return null;
            int w = src.Width;
            int h = src.Height;
            if (w <= 0 || h <= 0) return null;

            double scale = 1.0;
            if (w > maxDim || h > maxDim)
                scale = Math.Min((double)maxDim / w, (double)maxDim / h);

            int nw = Math.Max(1, (int)Math.Round(w * scale));
            int nh = Math.Max(1, (int)Math.Round(h * scale));

            using (var bmp = new Bitmap(nw, nh, PixelFormat.Format24bppRgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(src, 0, 0, nw, nh);

                ImageCodecInfo jpgCodec = GetJpegCodec();
                using (var ms = new MemoryStream())
                {
                    if (jpgCodec != null)
                    {
                        using (var ep = new EncoderParameters(1))
                        {
                            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                            bmp.Save(ms, jpgCodec, ep);
                        }
                    }
                    else
                    {
                        bmp.Save(ms, ImageFormat.Jpeg);
                    }
                    return ms.ToArray();
                }
            }
        }

        public static byte[] CompressFileToJpegBytes(string filePath, int maxDim = 1024, long quality = 82L)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            using (var img = Image.FromFile(filePath))
                return CompressToJpegBytes(img, maxDim, quality);
        }

        private static ImageCodecInfo GetJpegCodec()
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            for (int i = 0; i < codecs.Length; i++)
                if (codecs[i].FormatID == ImageFormat.Jpeg.Guid) return codecs[i];
            return null;
        }
    }

    public static class MicWavRecorder
    {
        [DllImport("winmm.dll")]
        private static extern uint waveInGetNumDevs();

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern bool mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

        private const string AliasName = "roboguard_mic";

        public static bool HasMicrophoneDevice()
        {
            try { return waveInGetNumDevs() > 0; }
            catch { return false; }
        }

        public static bool StartRecording(out string errorMsg)
        {
            errorMsg = "";
            try
            {
                mciSendString("close " + AliasName, null, 0, IntPtr.Zero);

                int err = mciSendString("open new Type waveaudio Alias " + AliasName, null, 0, IntPtr.Zero);
                if (err != 0)
                {
                    errorMsg = GetMciError(err);
                    return false;
                }

                // Lightweight 16kHz 16-bit mono PCM (~32 KB/sec) — crystal clear for AI speech recognition
                mciSendString("set " + AliasName + " time format ms bitspersample 16 channels 1 samplespersec 16000 bytespersec 32000 alignment 2", null, 0, IntPtr.Zero);
                err = mciSendString("record " + AliasName, null, 0, IntPtr.Zero);
                if (err != 0)
                {
                    errorMsg = GetMciError(err);
                    mciSendString("close " + AliasName, null, 0, IntPtr.Zero);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        public static byte[] StopAndGetWavBytes(out string errorMsg)
        {
            errorMsg = "";
            string tempWav = Path.Combine(Path.GetTempPath(), "roboguard_mic_" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                mciSendString("stop " + AliasName, null, 0, IntPtr.Zero);
                int err = mciSendString("save " + AliasName + " \"" + tempWav + "\"", null, 0, IntPtr.Zero);
                mciSendString("close " + AliasName, null, 0, IntPtr.Zero);

                if (err != 0 || !File.Exists(tempWav))
                {
                    errorMsg = err != 0 ? GetMciError(err) : "Không lưu được file âm thanh.";
                    return null;
                }

                return File.ReadAllBytes(tempWav);
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return null;
            }
            finally
            {
                try { mciSendString("close " + AliasName, null, 0, IntPtr.Zero); } catch { }
                try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
            }
        }

        public static void CancelRecording()
        {
            try
            {
                mciSendString("stop " + AliasName, null, 0, IntPtr.Zero);
                mciSendString("close " + AliasName, null, 0, IntPtr.Zero);
            }
            catch { }
        }

        private static string GetMciError(int code)
        {
            var sb = new StringBuilder(256);
            if (mciGetErrorString(code, sb, sb.Capacity)) return sb.ToString().Trim();
            return "MCI Error #" + code;
        }
    }
}
