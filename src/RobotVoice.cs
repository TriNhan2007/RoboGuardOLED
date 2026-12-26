using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;
using Windows.Storage.Streams;

namespace RoboGuardOLED
{
    public enum VoiceClip
    {
        Welcome,
        TestVoice,
        Paused,
        Resumed,
        AuraHi,
        TitanHi,
        MochiHi,
        ZenHi,
        Safe1,
        Safe2,
        Morning,
        NightCare,
        CheckinOk,
        QuestDone,
        GameWin,
        StreakUp,
        SosStart,
        SosBreathe,
        SosVictory,
        AlertBlock,
        AlertImage,
        SlipKind,
        ExitPlea,
        Mot1,
        Mot2,
        Mot3,
        Mot4,
        Mot5
    }

    public class RobotVoice : IDisposable
    {
        private readonly object _lock = new object();
        private MediaPlayer _player;
        private InMemoryRandomAccessStream _currentStream;
        private SpeechSynthesizer _tts;
        private bool _hasVietnameseTts = false;
        private string _activeTtsLang = "vi";
        private volatile bool _disposed = false;
        private double _masterVolume = 0.88;
        private long _speechEpoch = 0;
        private volatile bool _isChatSpeaking = false;
        private volatile bool _acceptMediaEvents = false;
        private ManualResetEventSlim _playDoneEvent = new ManualResetEventSlim(true);

        public event Action<bool> SpeakingStateChanged;
        public event Action ChatSpeechCompleted;
        public bool IsChatReplySpeaking { get { return _isChatSpeaking; } }
        public string EngineSummary { get; private set; }

        public RobotVoice()
        {
            try
            {
                _player = new MediaPlayer();
                _player.Volume = 0.88;
                _player.AudioCategory = MediaPlayerAudioCategory.Media;
                _player.MediaEnded += OnMediaEnded;
                _player.MediaFailed += OnMediaFailed;
            }
            catch { _player = null; }

            try
            {
                _tts = new SpeechSynthesizer();
                var voices = SpeechSynthesizer.AllVoices;
                for (int i = 0; i < voices.Count; i++)
                {
                    if (voices[i].Language != null && voices[i].Language.StartsWith("vi", StringComparison.OrdinalIgnoreCase))
                    {
                        _tts.Voice = voices[i];
                        _hasVietnameseTts = true;
                        break;
                    }
                }
            }
            catch { _tts = null; }

            EngineSummary = "28 giọng Nữ Việt Hoài My + 7 ngôn ngữ EN/ZH/JA/KO/DE/FR/ES (224 MP3)" + (_hasVietnameseTts ? " + WinRT TTS" : " + Neural Female TTS");
        }

        public void StopImmediate()
        {
            Interlocked.Increment(ref _speechEpoch);
            bool wasChat = _isChatSpeaking;
            _isChatSpeaking = false;
            _acceptMediaEvents = false;
            lock (_lock)
            {
                if (_player != null)
                {
                    try { _player.Pause(); _player.Source = null; } catch { }
                }
                if (_currentStream != null)
                {
                    try { _currentStream.Dispose(); } catch { }
                    _currentStream = null;
                }
            }
            _playDoneEvent.Set();
            NotifySpeaking(false);
            if (wasChat) NotifyChatSpeechCompleted();
        }

        private void OnMediaEnded(MediaPlayer sender, object args)
        {
            if (!_acceptMediaEvents) return;
            _playDoneEvent.Set();
            NotifySpeaking(false);
        }

        private void OnMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
        {
            if (!_acceptMediaEvents) return;
            _playDoneEvent.Set();
            NotifySpeaking(false);
        }

        public void SetVolume(int percent)
        {
            int p = Math.Max(0, Math.Min(100, percent));
            double v = p / 100.0;
            lock (_lock)
            {
                _masterVolume = v;
                if (_player != null)
                {
                    try { _player.Volume = v; } catch { }
                }
            }
        }

        public void PlayClipAsync(VoiceClip clip, RobotCharacter character, VoiceProfile profile, string lang = "vi", string localizedCaption = null)
        {
            if (_disposed || _player == null || _masterVolume <= 0.005) return;

            bool urgentAlert = (clip == VoiceClip.AlertBlock || clip == VoiceClip.AlertImage);
            if (!urgentAlert && _isChatSpeaking)
                return;

            long myEpoch = Interlocked.Increment(ref _speechEpoch);
            if (urgentAlert) _isChatSpeaking = false;

            string normLang = AppL10n.NormalizeCode(lang);
            if (!string.Equals(_activeTtsLang, normLang, StringComparison.Ordinal))
                SetPreferredLanguage(normLang);

            double rate = ResolvePlaybackRate(character, profile);
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                if (normLang != "vi")
                {
                    byte[] locMp3 = LoadEmbeddedResourceBytes(GetResourceFileName(clip, normLang));
                    if (locMp3 != null && locMp3.Length > 0)
                    {
                        if (PlayMemoryStreamSync(locMp3, "audio/mpeg", rate * 0.98, 22000, myEpoch))
                            return;
                    }
                    string spoken = !string.IsNullOrWhiteSpace(localizedCaption)
                        ? localizedCaption
                        : AppL10n.GetLocalizedVoiceClipText(normLang, clip);
                    if (!string.IsNullOrWhiteSpace(spoken))
                    {
                        if (SpeakOnlineTtsSync(spoken, normLang, rate * 0.97, 30000, myEpoch))
                            return;
                        if (SpeakDynamicSync(spoken, rate * 0.96, 30000, myEpoch))
                            return;
                    }
                }
                if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                PlayClipSync(clip, normLang, rate, 20000, myEpoch);
            });
        }

        public void SpeakUrgentTextAsync(string text, RobotCharacter character, VoiceProfile profile, string lang = "vi")
        {
            if (_disposed || _player == null || string.IsNullOrWhiteSpace(text)) return;

            long myEpoch = Interlocked.Increment(ref _speechEpoch);
            _isChatSpeaking = false;

            string normLang = AppL10n.NormalizeCode(lang);
            if (!string.Equals(_activeTtsLang, normLang, StringComparison.Ordinal))
                SetPreferredLanguage(normLang);

            double rate = Math.Max(0.95, Math.Min(1.15, ResolvePlaybackRate(character, profile)));
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                double savedVol;
                lock (_lock)
                {
                    savedVol = _masterVolume;
                    _masterVolume = 1.0;
                    try { if (_player != null) _player.Volume = 1.0; } catch { }
                }
                try
                {
                    // Always speak the EXACT alert text (never fall back to AlertBlock MP3 "phát hiện nội dung nhạy cảm")
                    if (SpeakOnlineTtsSync(text, normLang, rate, 12000, myEpoch)) return;
                    if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                    SpeakDynamicSync(text, rate, 12000, myEpoch);
                }
                finally
                {
                    lock (_lock)
                    {
                        if (Interlocked.Read(ref _speechEpoch) == myEpoch && !_disposed)
                        {
                            _masterVolume = savedVol;
                            try { if (_player != null) _player.Volume = savedVol; } catch { }
                        }
                    }
                }
            });
        }

        public void SetPreferredLanguage(string langCode)
        {
            string norm = AppL10n.NormalizeCode(langCode);
            _activeTtsLang = norm;
            if (_tts == null) return;
            try
            {
                var voices = SpeechSynthesizer.AllVoices;
                string prefix = norm == "zh" ? "zh" : norm;
                // Strictly prefer warm Female voices (e.g. Microsoft Zira / HoaiMy) before Male voices (David/Mark)
                for (int i = 0; i < voices.Count; i++)
                {
                    if (voices[i].Language != null &&
                        voices[i].Language.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                        voices[i].Gender == VoiceGender.Female)
                    {
                        _tts.Voice = voices[i];
                        return;
                    }
                }
                for (int i = 0; i < voices.Count; i++)
                {
                    if (voices[i].Language != null && voices[i].Language.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        _tts.Voice = voices[i];
                        return;
                    }
                }
            }
            catch { }
        }

        public static string StripParenthesizedViForSpeech(string text, string lang)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            if (AppL10n.NormalizeCode(lang) == "vi") return text;
            string cleaned = System.Text.RegularExpressions.Regex.Replace(text, "\\s*\\([^()]{2,260}\\)", "");
            cleaned = cleaned.Trim();
            return string.IsNullOrWhiteSpace(cleaned) ? text : cleaned;
        }

        public void SpeakChatReplyAsync(string replyText, RobotCharacter character, VoiceProfile profile, VoiceClip fallbackClip, string lang = "vi")
        {
            if (_disposed || _player == null || _masterVolume <= 0.005)
            {
                NotifyChatSpeechCompleted();
                return;
            }
            string normLang = AppL10n.NormalizeCode(lang);
            string spokenReply = StripParenthesizedViForSpeech(replyText, normLang);
            if (!string.IsNullOrWhiteSpace(replyText) && normLang == "vi" && !string.Equals(_activeTtsLang, "vi", StringComparison.Ordinal))
                SetPreferredLanguage("vi");
            else if (!string.Equals(_activeTtsLang, normLang, StringComparison.Ordinal))
                SetPreferredLanguage(normLang);

            long myEpoch = Interlocked.Increment(ref _speechEpoch);
            _isChatSpeaking = true;

            double rate = ResolvePlaybackRate(character, profile);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;

                    if (!string.IsNullOrWhiteSpace(spokenReply))
                    {
                        // For all non-Vietnamese languages (EN/ZH/JA/KO/DE/FR/ES): warm natural female online TTS first, then female WinRT TTS
                        if (normLang != "vi")
                        {
                            if (SpeakOnlineTtsSync(spokenReply, normLang, rate * 0.97, 30000, myEpoch))
                                return;
                        }

                        if (_hasVietnameseTts || normLang != "vi")
                        {
                            var localChunks = SplitSpeechChunks(spokenReply, 400);
                            bool allLocalOk = localChunks.Count > 0;
                            for (int i = 0; i < localChunks.Count; i++)
                            {
                                if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                                int timeout = Math.Max(20000, Math.Min(120000, localChunks[i].Length * 180 + 8000));
                                if (!SpeakDynamicSync(localChunks[i], normLang != "vi" ? rate * 0.96 : rate, timeout, myEpoch))
                                {
                                    allLocalOk = false;
                                    break;
                                }
                            }
                            if (allLocalOk) return;
                        }

                        if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                        if (SpeakOnlineTtsSync(spokenReply, normLang, rate, 30000, myEpoch))
                            return;
                    }

                    if (Interlocked.Read(ref _speechEpoch) != myEpoch || _disposed) return;
                    PlayClipSync(fallbackClip, normLang, rate, 15000, myEpoch);
                }
                finally
                {
                    if (Interlocked.Read(ref _speechEpoch) == myEpoch || _disposed)
                    {
                        _isChatSpeaking = false;
                        NotifyChatSpeechCompleted();
                    }
                }
            });
        }

        private void NotifyChatSpeechCompleted()
        {
            var h = ChatSpeechCompleted;
            if (h != null)
            {
                try { h(); } catch { }
            }
        }

        public static System.Collections.Generic.List<string> SplitSpeechChunks(string rawText, int maxChunkLen = 165)
        {
            var chunks = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(rawText)) return chunks;

            string cleaned = rawText
                .Replace("**", "")
                .Replace("__", "")
                .Replace("`", "")
                .Replace("###", "")
                .Replace("##", "")
                .Replace("#", "")
                .Replace("\r\n", ". ")
                .Replace("\n", ". ")
                .Replace("\r", ". ")
                .Replace("•", ". ");

            var sbNorm = new System.Text.StringBuilder(cleaned.Length);
            bool prevSpace = false;
            for (int i = 0; i < cleaned.Length; i++)
            {
                char ch = cleaned[i];
                if (ch == '*' && (i == 0 || cleaned[i - 1] == ' ')) continue;
                if (char.IsWhiteSpace(ch))
                {
                    if (!prevSpace) sbNorm.Append(' ');
                    prevSpace = true;
                }
                else
                {
                    sbNorm.Append(ch);
                    prevSpace = false;
                }
            }

            string text = sbNorm.ToString().Trim();
            while (text.Length > 0)
            {
                if (text.Length <= maxChunkLen)
                {
                    chunks.Add(text);
                    break;
                }

                int cut = -1;
                int searchEnd = Math.Min(text.Length - 1, maxChunkLen);
                int minSentence = Math.Max(30, maxChunkLen / 3);
                for (int i = searchEnd; i >= minSentence; i--)
                {
                    char c = text[i];
                    if (c == '.' || c == '!' || c == '?') { cut = i + 1; break; }
                }
                if (cut < 0)
                {
                    for (int i = searchEnd; i >= minSentence; i--)
                    {
                        char c = text[i];
                        if (c == ',' || c == ';' || c == ':') { cut = i + 1; break; }
                    }
                }
                if (cut < 0)
                {
                    for (int i = searchEnd; i >= 20; i--)
                    {
                        if (text[i] == ' ') { cut = i; break; }
                    }
                }
                if (cut <= 0) cut = maxChunkLen;

                string part = text.Substring(0, cut).Trim();
                if (!string.IsNullOrWhiteSpace(part)) chunks.Add(part);
                text = text.Substring(cut).Trim();
            }
            return chunks;
        }

        private bool SpeakOnlineTtsSync(string text, string lang, double playbackRate, int timeoutMs, long epoch = -1)
        {
            if (_disposed || _player == null || _masterVolume <= 0.005 || string.IsNullOrWhiteSpace(text)) return false;
            var chunks = SplitSpeechChunks(text, 165);
            if (chunks.Count == 0) return false;

            bool anyPlayed = false;
            for (int i = 0; i < chunks.Count; i++)
            {
                if (_disposed) return anyPlayed;
                if (epoch >= 0 && Interlocked.Read(ref _speechEpoch) != epoch) return true;

                string part = chunks[i];
                int partTimeout = Math.Max(timeoutMs, part.Length * 180 + 8000);
                bool ok = SpeakSingleOnlineChunkSync(part, lang, playbackRate, partTimeout, epoch);
                if (!ok && (epoch < 0 || Interlocked.Read(ref _speechEpoch) == epoch))
                {
                    // Retry once in case of momentary HTTP jitter between chunks
                    ok = SpeakSingleOnlineChunkSync(part, lang, playbackRate, partTimeout, epoch);
                }
                if (ok) anyPlayed = true;
                else if (i == 0) return false;
            }
            return anyPlayed;
        }

        private bool SpeakSingleOnlineChunkSync(string trimmed, string lang, double playbackRate, int timeoutMs, long epoch)
        {
            try
            {
                string tl = AppL10n.NormalizeCode(lang);
                if (tl == "zh") tl = "zh-CN";

                string url = "https://translate.google.com/translate_tts?ie=UTF-8&client=tw-ob&tl=" + tl + "&q=" + Uri.EscapeDataString(trimmed);
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Timeout = 3500;
                req.ReadWriteTimeout = 3500;
                req.UserAgent = "Mozilla/5.0";

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var stream = resp.GetResponseStream())
                using (var ms = new MemoryStream())
                {
                    if (stream == null) return false;
                    stream.CopyTo(ms);
                    byte[] mp3 = ms.ToArray();
                    if (mp3.Length < 256) return false;
                    return PlayMemoryStreamSync(mp3, "audio/mpeg", playbackRate, timeoutMs, epoch);
                }
            }
            catch
            {
                return false;
            }
        }

        public bool PlayClipSync(VoiceClip clip, double playbackRate, int timeoutMs, long epoch = -1)
        {
            return PlayClipSync(clip, "vi", playbackRate, timeoutMs, epoch);
        }

        public bool PlayClipSync(VoiceClip clip, string lang, double playbackRate, int timeoutMs, long epoch = -1)
        {
            if (_disposed || _player == null) return false;

            string resName = GetResourceFileName(clip, lang);
            byte[] mp3Bytes = LoadEmbeddedResourceBytes(resName);
            if ((mp3Bytes == null || mp3Bytes.Length == 0) && AppL10n.NormalizeCode(lang) != "vi")
                mp3Bytes = LoadEmbeddedResourceBytes(GetResourceFileName(clip, "vi"));
            if (mp3Bytes == null || mp3Bytes.Length == 0)
            {
                return SpeakDynamicSync(GetFallbackText(clip), playbackRate, timeoutMs, epoch);
            }

            return PlayMemoryStreamSync(mp3Bytes, "audio/mpeg", playbackRate, timeoutMs, epoch);
        }

        public bool SpeakDynamicSync(string text, double playbackRate, int timeoutMs, long epoch = -1)
        {
            if (_disposed || _player == null || _tts == null || string.IsNullOrWhiteSpace(text))
                return false;

            try
            {
                using (SpeechSynthesisStream synthStream = AwaitWinRt(_tts.SynthesizeTextToStreamAsync(text)))
                {
                    if (synthStream == null || _disposed) return false;
                    if (epoch >= 0 && Interlocked.Read(ref _speechEpoch) != epoch) return true;
                    byte[] wavBytes;
                    using (Stream s = WindowsRuntimeStreamExtensions.AsStreamForRead(synthStream))
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        wavBytes = ms.ToArray();
                    }
                    int dynTimeout = Math.Max(timeoutMs, text.Length * 180 + 8000);
                    return PlayMemoryStreamSync(wavBytes, synthStream.ContentType ?? "audio/wav", playbackRate, dynTimeout, epoch);
                }
            }
            catch { return false; }
        }

        private bool PlayMemoryStreamSync(byte[] audioBytes, string mimeType, double playbackRate, int timeoutMs, long epoch = -1)
        {
            if (_disposed || _player == null || _masterVolume <= 0.005 || audioBytes == null || audioBytes.Length == 0)
                return false;

            try
            {
                if (epoch >= 0 && Interlocked.Read(ref _speechEpoch) != epoch) return true;

                InMemoryRandomAccessStream ras = new InMemoryRandomAccessStream();
                using (var writer = new DataWriter(ras.GetOutputStreamAt(0)))
                {
                    writer.WriteBytes(audioBytes);
                    AwaitWinRt(writer.StoreAsync());
                    AwaitWinRt(writer.FlushAsync());
                    writer.DetachStream();
                }
                ras.Seek(0);

                lock (_lock)
                {
                    if (_disposed || _player == null || (epoch >= 0 && Interlocked.Read(ref _speechEpoch) != epoch))
                    {
                        ras.Dispose();
                        return false;
                    }

                    _acceptMediaEvents = false;
                    _player.Pause();
                    try { _player.Source = null; } catch { }
                    if (_currentStream != null)
                    {
                        try { _currentStream.Dispose(); } catch { }
                        _currentStream = null;
                    }

                    _currentStream = ras;
                    _playDoneEvent.Reset();
                    _acceptMediaEvents = true;
                    NotifySpeaking(true);

                    MediaSource source = MediaSource.CreateFromStream(ras, mimeType);
                    _player.Source = source;
                    try { _player.PlaybackSession.PlaybackRate = Math.Max(0.82, Math.Min(1.22, playbackRate)); } catch { }
                    _player.Play();
                }

                int waited = 0;
                const int slice = 120;
                while (waited < timeoutMs)
                {
                    if (_disposed || (epoch >= 0 && Interlocked.Read(ref _speechEpoch) != epoch))
                    {
                        NotifySpeaking(false);
                        return true;
                    }
                    if (_playDoneEvent.Wait(slice))
                        return true;
                    waited += slice;
                }
                NotifySpeaking(false);
                return true;
            }
            catch
            {
                NotifySpeaking(false);
                return false;
            }
        }

        public static double ResolvePlaybackRate(RobotCharacter character, VoiceProfile profile)
        {
            VoiceProfile effective = profile;
            if (effective == VoiceProfile.AutoByCharacter)
            {
                switch (character)
                {
                    case RobotCharacter.Titan: effective = VoiceProfile.TitanFirm; break;
                    case RobotCharacter.Mochi: effective = VoiceProfile.MochiPlayful; break;
                    case RobotCharacter.Zen: effective = VoiceProfile.ZenCalm; break;
                    default: effective = VoiceProfile.AuraWarm; break;
                }
            }

            switch (effective)
            {
                case VoiceProfile.TitanFirm: return 1.08;
                case VoiceProfile.MochiPlayful: return 1.14;
                case VoiceProfile.ZenCalm: return 0.91;
                default: return 1.00;
            }
        }

        public static VoiceClip GetCharacterIntroClip(RobotCharacter ch)
        {
            switch (ch)
            {
                case RobotCharacter.Titan: return VoiceClip.TitanHi;
                case RobotCharacter.Mochi: return VoiceClip.MochiHi;
                case RobotCharacter.Zen: return VoiceClip.ZenHi;
                default: return VoiceClip.AuraHi;
            }
        }

        private void NotifySpeaking(bool speaking)
        {
            var handler = SpeakingStateChanged;
            if (handler != null)
            {
                try { handler(speaking); } catch { }
            }
        }

        private static string GetResourceFileName(VoiceClip clip, string lang = "vi")
        {
            string baseName;
            switch (clip)
            {
                case VoiceClip.Welcome: baseName = "welcome.mp3"; break;
                case VoiceClip.TestVoice: baseName = "test_voice.mp3"; break;
                case VoiceClip.Paused: baseName = "paused.mp3"; break;
                case VoiceClip.Resumed: baseName = "resumed.mp3"; break;
                case VoiceClip.AuraHi: baseName = "aura_hi.mp3"; break;
                case VoiceClip.TitanHi: baseName = "titan_hi.mp3"; break;
                case VoiceClip.MochiHi: baseName = "mochi_hi.mp3"; break;
                case VoiceClip.ZenHi: baseName = "zen_hi.mp3"; break;
                case VoiceClip.Safe1: baseName = "safe_1.mp3"; break;
                case VoiceClip.Safe2: baseName = "safe_2.mp3"; break;
                case VoiceClip.Morning: baseName = "morning.mp3"; break;
                case VoiceClip.NightCare: baseName = "night_care.mp3"; break;
                case VoiceClip.CheckinOk: baseName = "checkin_ok.mp3"; break;
                case VoiceClip.QuestDone: baseName = "quest_done.mp3"; break;
                case VoiceClip.GameWin: baseName = "game_win.mp3"; break;
                case VoiceClip.StreakUp: baseName = "streak_up.mp3"; break;
                case VoiceClip.SosStart: baseName = "sos_start.mp3"; break;
                case VoiceClip.SosBreathe: baseName = "sos_breathe.mp3"; break;
                case VoiceClip.SosVictory: baseName = "sos_victory.mp3"; break;
                case VoiceClip.AlertBlock: baseName = "alert_block.mp3"; break;
                case VoiceClip.AlertImage: baseName = "alert_image.mp3"; break;
                case VoiceClip.SlipKind: baseName = "slip_kind.mp3"; break;
                case VoiceClip.ExitPlea: baseName = "exit_plea.mp3"; break;
                case VoiceClip.Mot1: baseName = "mot_1.mp3"; break;
                case VoiceClip.Mot2: baseName = "mot_2.mp3"; break;
                case VoiceClip.Mot3: baseName = "mot_3.mp3"; break;
                case VoiceClip.Mot4: baseName = "mot_4.mp3"; break;
                case VoiceClip.Mot5: baseName = "mot_5.mp3"; break;
                default: baseName = "welcome.mp3"; break;
            }
            string n = AppL10n.NormalizeCode(lang);
            if (n != "vi") return n + "_" + baseName;
            return baseName;
        }

        private static string GetFallbackText(VoiceClip clip)
        {
            switch (clip)
            {
                case VoiceClip.ExitPlea:
                    return "Please don't give up and stay with me!";
                case VoiceClip.AlertBlock:
                case VoiceClip.AlertImage:
                    return "Warning! Sensitive content detected. Closing tab now!";
                default:
                    return "Stay strong! You are in control.";
            }
        }

        public static byte[] LoadEmbeddedResourceBytes(string fileName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string[] names = asm.GetManifestResourceNames();
                string exactSuffix = "." + fileName;
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i], fileName, StringComparison.OrdinalIgnoreCase) ||
                        names[i].EndsWith(exactSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(names[i]))
                        {
                            if (s == null) return null;
                            using (var ms = new MemoryStream())
                            {
                                s.CopyTo(ms);
                                return ms.ToArray();
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static T AwaitWinRt<T>(IAsyncOperation<T> operation)
        {
            using (var done = new ManualResetEventSlim(false))
            {
                Exception error = null;
                T result = default(T);
                operation.Completed = delegate(IAsyncOperation<T> asyncInfo, AsyncStatus asyncStatus)
                {
                    try
                    {
                        if (asyncStatus == AsyncStatus.Completed) result = asyncInfo.GetResults();
                        else if (asyncStatus == AsyncStatus.Error) error = asyncInfo.ErrorCode;
                    }
                    catch (Exception ex) { error = ex; }
                    finally { done.Set(); }
                };
                done.Wait(15000);
                if (error != null) throw error;
                return result;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _acceptMediaEvents = false;
            _isChatSpeaking = false;
            Interlocked.Increment(ref _speechEpoch);
            _playDoneEvent.Set();
            lock (_lock)
            {
                if (_player != null)
                {
                    try
                    {
                        _player.MediaEnded -= OnMediaEnded;
                        _player.MediaFailed -= OnMediaFailed;
                        _player.Pause();
                        _player.Source = null;
                        _player.Dispose();
                    }
                    catch { }
                    _player = null;
                }
                if (_currentStream != null)
                {
                    try { _currentStream.Dispose(); } catch { }
                    _currentStream = null;
                }
            }
            if (_tts != null)
            {
                try { _tts.Dispose(); } catch { }
                _tts = null;
            }
            _playDoneEvent.Dispose();
        }
    }
}
