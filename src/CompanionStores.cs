using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace RoboGuardOLED
{
    [DataContract]
    public class PersistedChatItem
    {
        [DataMember] public string Speaker { get; set; }
        [DataMember] public string Role { get; set; }
        [DataMember] public string Text { get; set; }
        [DataMember] public string TimeLabel { get; set; }
    }

    public static class ChatHistoryStore
    {
        public static List<PersistedChatItem> Load()
        {
            try
            {
                string p = AppConfig.GetChatHistoryPath();
                if (!File.Exists(p)) return new List<PersistedChatItem>();
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<PersistedChatItem>));
                    var list = (List<PersistedChatItem>)ser.ReadObject(fs);
                    return list ?? new List<PersistedChatItem>();
                }
            }
            catch { return new List<PersistedChatItem>(); }
        }

        public static void Save(List<PersistedChatItem> items)
        {
            try
            {
                if (items == null) return;
                if (items.Count > 80)
                    items = items.GetRange(items.Count - 80, 80);

                string p = AppConfig.GetChatHistoryPath();
                using (var fs = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, true, true, "  "))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<PersistedChatItem>));
                    ser.WriteObject(writer, items);
                }
            }
            catch { }
        }

        public static void Clear()
        {
            try
            {
                string p = AppConfig.GetChatHistoryPath();
                if (File.Exists(p)) File.Delete(p);
            }
            catch { }
        }
    }

    [DataContract]
    public class VoiceTaskItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Title { get; set; }
        [DataMember] public string DueTimeHm { get; set; } // "HH:mm" or ""
        [DataMember] public bool Done { get; set; }
        [DataMember] public bool RemindedToday { get; set; }
        [DataMember] public string CreatedDateKey { get; set; }
    }

    public static class TaskListStore
    {
        public static List<VoiceTaskItem> Load()
        {
            try
            {
                string p = AppConfig.GetTasksPath();
                if (!File.Exists(p)) return new List<VoiceTaskItem>();
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<VoiceTaskItem>));
                    var list = (List<VoiceTaskItem>)ser.ReadObject(fs);
                    return list ?? new List<VoiceTaskItem>();
                }
            }
            catch { return new List<VoiceTaskItem>(); }
        }

        public static void Save(List<VoiceTaskItem> tasks)
        {
            try
            {
                if (tasks == null) return;
                string p = AppConfig.GetTasksPath();
                using (var fs = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, true, true, "  "))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<VoiceTaskItem>));
                    ser.WriteObject(writer, tasks);
                }
            }
            catch { }
        }
    }

    [DataContract]
    public class DailyUsageEntry
    {
        [DataMember] public string DateKey { get; set; }
        [DataMember] public int WorkSeconds { get; set; }
        [DataMember] public int BrowserSeconds { get; set; }
        [DataMember] public int OtherSeconds { get; set; }
        [DataMember] public int PomodoroMinutes { get; set; }
    }

    public class AppUsageTracker
    {
        private List<DailyUsageEntry> _entries = new List<DailyUsageEntry>();
        private DateTime _lastTickUtc = DateTime.UtcNow;
        private int _unsavedTicks = 0;

        public AppUsageTracker()
        {
            Load();
        }

        public void RecordSlice(ForegroundInfo fg)
        {
            DateTime nowUtc = DateTime.UtcNow;
            double sec = (nowUtc - _lastTickUtc).TotalSeconds;
            _lastTickUtc = nowUtc;
            if (sec <= 0 || sec > 15) sec = 1.0;
            int addSec = Math.Max(1, (int)Math.Round(sec));

            DailyUsageEntry today = GetToday();
            if (fg != null && ScreenInspector.IsProtectedWorkWindow(fg))
                today.WorkSeconds += addSec;
            else if (fg != null && fg.IsBrowser)
                today.BrowserSeconds += addSec;
            else
                today.OtherSeconds += addSec;

            _unsavedTicks++;
            if (_unsavedTicks >= 45)
            {
                _unsavedTicks = 0;
                Save();
            }
        }

        public void AddPomodoroMinutes(int mins)
        {
            GetToday().PomodoroMinutes += Math.Max(0, mins);
            Save();
        }

        public DailyUsageEntry GetToday()
        {
            string key = DateTime.Now.ToString("yyyy-MM-dd");
            for (int i = 0; i < _entries.Count; i++)
                if (string.Equals(_entries[i].DateKey, key, StringComparison.Ordinal))
                    return _entries[i];

            var entry = new DailyUsageEntry { DateKey = key };
            _entries.Add(entry);
            if (_entries.Count > 14) _entries.RemoveRange(0, _entries.Count - 14);
            return entry;
        }

        public string GetSummaryText()
        {
            DailyUsageEntry t = GetToday();
            return string.Format("Hôm nay: Tập trung Work/Code {0}p • Trình duyệt {1}p • Pomodoro {2}p",
                t.WorkSeconds / 60, t.BrowserSeconds / 60, t.PomodoroMinutes);
        }

        public void Load()
        {
            try
            {
                string p = AppConfig.GetUsageStatsPath();
                if (!File.Exists(p)) return;
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<DailyUsageEntry>));
                    var list = (List<DailyUsageEntry>)ser.ReadObject(fs);
                    if (list != null) _entries = list;
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                string p = AppConfig.GetUsageStatsPath();
                using (var fs = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, true, true, "  "))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<DailyUsageEntry>));
                    ser.WriteObject(writer, _entries);
                }
            }
            catch { }
        }
    }

    public enum FocusSoundKind
    {
        Off = 0,
        SoftRain = 1,
        BrownNoise = 2,
        AlphaWave = 3,
        LoFiRhodes = 4,
        ForestStream = 5,
        CyberChill = 6,
        LoFiStudy = 7,
        LoFiNight = 8
    }

    // Reliable zero-CPU ambient focus & Lo-Fi music synthesizer via WinRT MediaPlayer (looped in-memory WAV, independent of click SFX & Voice)
    public static class FocusSoundEngine
    {
        private static readonly object LockObj = new object();
        private static MediaPlayer _player;
        private static InMemoryRandomAccessStream _stream;
        private static FocusSoundKind _current = FocusSoundKind.Off;
        private static int _musicPercent = 75;
        private static double _volume = 0.75;
        private static readonly Random _mixRng = new Random();
        private static System.Threading.Timer _autoMixTimer;
        private static readonly FocusSoundKind[] MixPool = new FocusSoundKind[]
        {
            FocusSoundKind.LoFiStudy,
            FocusSoundKind.LoFiNight,
            FocusSoundKind.LoFiRhodes,
            FocusSoundKind.BrownNoise,
            FocusSoundKind.AlphaWave,
            FocusSoundKind.ForestStream,
            FocusSoundKind.CyberChill,
            FocusSoundKind.SoftRain
        };

        public static FocusSoundKind Current { get { return _current; } }
        public static bool AutoMixEnabled { get; private set; }
        public static int MusicVolumePercent { get { return _musicPercent; } }
        public static event Action<FocusSoundKind> AutoMixTrackChanged;

        // Music volume is 100% independent of Floating OLED Voice/SFX volume
        public static void SetMasterVolume(int percent)
        {
            // Intentionally decoupled so changing Floating OLED volume never quiets Focus Music
        }

        public static void SetMusicVolume(int percent)
        {
            lock (LockObj)
            {
                _musicPercent = Math.Max(0, Math.Min(100, percent));
                _volume = _musicPercent / 100.0;
                if (_player != null)
                {
                    try { _player.Volume = _volume; } catch { }
                }
            }
        }

        public static bool Start(FocusSoundKind kind, bool keepAutoMix = false)
        {
            if (!keepAutoMix) DisableAutoMixTimer();
            StopPlayerOnly();
            if (kind == FocusSoundKind.Off) return true;
            try
            {
                byte[] wav = BuildAmbientWav(kind);
                var ras = new InMemoryRandomAccessStream();
                using (var writer = new DataWriter(ras.GetOutputStreamAt(0)))
                {
                    writer.WriteBytes(wav);
                    AwaitWinRt(writer.StoreAsync());
                    AwaitWinRt(writer.FlushAsync());
                    writer.DetachStream();
                }
                ras.Seek(0);

                lock (LockObj)
                {
                    if (_player == null)
                    {
                        _player = new MediaPlayer();
                        _player.AudioCategory = MediaPlayerAudioCategory.Media;
                    }
                    _player.IsLoopingEnabled = true;
                    _player.Volume = _volume;
                    if (_stream != null)
                    {
                        try { _stream.Dispose(); } catch { }
                        _stream = null;
                    }
                    _stream = ras;
                    _player.Source = MediaSource.CreateFromStream(ras, "audio/wav");
                    _player.Play();
                    _current = kind;
                }
                return true;
            }
            catch
            {
                _current = FocusSoundKind.Off;
                return false;
            }
        }

        public static FocusSoundKind ToggleAutoMix()
        {
            if (AutoMixEnabled)
            {
                Stop();
                return FocusSoundKind.Off;
            }
            AutoMixEnabled = true;
            FocusSoundKind first = PickNextMixTrack(_current);
            Start(first, true);
            lock (LockObj)
            {
                if (_autoMixTimer != null) _autoMixTimer.Dispose();
                _autoMixTimer = new System.Threading.Timer(delegate
                {
                    if (!AutoMixEnabled) return;
                    FocusSoundKind next = PickNextMixTrack(_current);
                    if (Start(next, true) && AutoMixTrackChanged != null)
                    {
                        try { AutoMixTrackChanged(next); } catch { }
                    }
                }, null, 120000, 120000);
            }
            return first;
        }

        public static FocusSoundKind NextAutoMixTrack()
        {
            FocusSoundKind next = PickNextMixTrack(_current);
            Start(next, AutoMixEnabled);
            return next;
        }

        private static FocusSoundKind PickNextMixTrack(FocusSoundKind exclude)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                FocusSoundKind cand = MixPool[_mixRng.Next(MixPool.Length)];
                if (cand != exclude) return cand;
            }
            return FocusSoundKind.LoFiStudy;
        }

        private static void DisableAutoMixTimer()
        {
            AutoMixEnabled = false;
            lock (LockObj)
            {
                if (_autoMixTimer != null)
                {
                    try { _autoMixTimer.Dispose(); } catch { }
                    _autoMixTimer = null;
                }
            }
        }

        public static void Stop()
        {
            DisableAutoMixTimer();
            StopPlayerOnly();
        }

        private static void StopPlayerOnly()
        {
            lock (LockObj)
            {
                try
                {
                    if (_player != null)
                    {
                        _player.Pause();
                        _player.Source = null;
                    }
                    if (_stream != null)
                    {
                        _stream.Dispose();
                        _stream = null;
                    }
                }
                catch { }
                _current = FocusSoundKind.Off;
            }
        }

        private static void AwaitWinRt<T>(IAsyncOperation<T> op)
        {
            using (var ev = new ManualResetEventSlim(false))
            {
                op.Completed = delegate(IAsyncOperation<T> info, AsyncStatus st) { ev.Set(); };
                ev.Wait(2500);
            }
        }

        public static byte[] BuildAmbientWav(FocusSoundKind kind)
        {
            const int sampleRate = 22050;
            const int seconds = 8; // seamless 8-second loop (~352 KB RAM, ~0% CPU)
            int totalSamples = sampleRate * seconds;
            var rng = new Random(1337 + (int)kind * 71);

            // Chord frequencies (C4=261.63 based) for musical modes
            double[][] lofiChords = new double[][]
            {
                new double[] { 130.81, 261.63, 329.63, 392.00, 493.88 }, // Cmaj7
                new double[] { 110.00, 220.00, 261.63, 329.63, 392.00 }, // Am7
                new double[] { 174.61, 220.00, 261.63, 329.63, 392.00 }, // Fmaj9
                new double[] { 196.00, 246.94, 293.66, 329.63, 440.00 }  // G6
            };
            double[] pentatonic = new double[] { 261.63, 293.66, 329.63, 392.00, 440.00, 523.25, 587.33, 659.25 };

            using (var ms = new MemoryStream(44 + totalSamples * 2))
            using (var bw = new BinaryWriter(ms))
            {
                int dataBytes = totalSamples * 2;
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);

                double lp1 = 0.0, lp2 = 0.0;
                double[] rawBuf = new double[totalSamples];

                for (int i = 0; i < totalSamples; i++)
                {
                    double t = (double)i / sampleRate;
                    double white = rng.NextDouble() * 2.0 - 1.0;
                    double outVal = 0.0;

                    if (kind == FocusSoundKind.SoftRain)
                    {
                        // 1. Lo-Fi Soft Light Rain & Warm Pad: whisper-quiet filtered rain over soothing warm chords
                        lp1 = lp1 * 0.94 + white * 0.06;
                        lp2 = lp2 * 0.98 + lp1 * 0.02;
                        int ci = Math.Min(3, (int)(t / 2.0));
                        double lt = t - ci * 2.0;
                        double[] ch = lofiChords[ci];
                        double pad = 0.0;
                        for (int n = 0; n < ch.Length; n++)
                            pad += Math.Sin(2.0 * Math.PI * ch[n] * t) * 0.22;
                        double padEnv = Math.Min(1.0, lt / 0.22) * (0.76 + 0.24 * Math.Exp(-lt * 0.35));
                        outVal = pad * padEnv * 0.72 + lp1 * 0.18 + lp2 * 0.24;
                    }
                    else if (kind == FocusSoundKind.BrownNoise)
                    {
                        // 2. Lo-Fi Acoustic Guitar (G -> Em -> C -> D warm plucked arpeggio)
                        double[][] gtrChords = new double[][]
                        {
                            new double[] { 196.00, 246.94, 293.66, 392.00 }, // G
                            new double[] { 164.81, 246.94, 329.63, 392.00 }, // Em
                            new double[] { 130.81, 261.63, 329.63, 392.00 }, // C
                            new double[] { 146.83, 220.00, 293.66, 369.99 }  // D
                        };
                        int step = Math.Min(15, (int)(t * 2.0));
                        int ci = step / 4;
                        int noteIdx = step % 4;
                        double noteT = t - step * 0.5;
                        double[] gc = gtrChords[ci];
                        double chordT = t - ci * 2.0;
                        double strum = 0.0;
                        for (int k = 0; k < gc.Length; k++)
                        {
                            double sd = k * 0.028;
                            if (chordT >= sd)
                            {
                                double nt = chordT - sd;
                                double gf = gc[k];
                                strum += (Math.Sin(2.0 * Math.PI * gf * t) * 0.58
                                        + Math.Sin(2.0 * Math.PI * (gf * 2.0) * t) * 0.28 * Math.Exp(-nt * 2.8)
                                        + Math.Sin(2.0 * Math.PI * (gf * 3.0) * t) * 0.14 * Math.Exp(-nt * 4.5))
                                        * Math.Min(1.0, nt / 0.014) * Math.Exp(-nt * 1.15) * 0.30;
                            }
                        }
                        double pickF = gc[noteIdx] * 2.0;
                        double melody = (Math.Sin(2.0 * Math.PI * pickF * t) + 0.35 * Math.Sin(2.0 * Math.PI * pickF * 2.0 * t) * Math.Exp(-noteT * 5.0))
                                      * Math.Min(1.0, noteT / 0.012) * Math.Exp(-noteT * 2.6) * 0.24;
                        lp1 = lp1 * 0.93 + white * 0.07;
                        outVal = strum + melody + lp1 * 0.06;
                    }
                    else if (kind == FocusSoundKind.AlphaWave)
                    {
                        // 3. Lo-Fi Guitar & Gentle Light Rain (Am7 -> Dm7 -> G7 -> Cmaj7)
                        double[][] grChords = new double[][]
                        {
                            new double[] { 220.00, 261.63, 329.63, 392.00 }, // Am7
                            new double[] { 146.83, 220.00, 261.63, 349.23 }, // Dm7
                            new double[] { 196.00, 246.94, 293.66, 349.23 }, // G7
                            new double[] { 130.81, 261.63, 329.63, 493.88 }  // Cmaj7
                        };
                        int ci = Math.Min(3, (int)(t / 2.0));
                        double lt = t - ci * 2.0;
                        double[] gc = grChords[ci];
                        double gSum = 0.0;
                        for (int n = 0; n < gc.Length; n++)
                        {
                            double dl = n * 0.08;
                            if (lt >= dl)
                            {
                                double nt = lt - dl;
                                gSum += (Math.Sin(2.0 * Math.PI * gc[n] * t) + 0.32 * Math.Sin(2.0 * Math.PI * gc[n] * 2.0 * t) * Math.Exp(-nt * 3.2))
                                      * Math.Min(1.0, nt / 0.018) * Math.Exp(-nt * 1.1) * 0.28;
                            }
                        }
                        lp1 = lp1 * 0.95 + white * 0.05;
                        outVal = gSum + lp1 * 0.14;
                    }
                    else if (kind == FocusSoundKind.LoFiRhodes)
                    {
                        // 4. Lo-Fi Warm Rhodes Piano chords + soft vinyl dust
                        int chordIdx = Math.Min(3, (int)(t / 2.0));
                        double localT = t - chordIdx * 2.0;
                        double env = Math.Min(1.0, localT / 0.045) * Math.Exp(-localT * 0.90);
                        double[] ch = lofiChords[chordIdx];
                        double chordSum = 0.0;
                        for (int n = 0; n < ch.Length; n++)
                        {
                            double f = ch[n];
                            chordSum += Math.Sin(2.0 * Math.PI * f * t) * (n == 0 ? 0.44 : 0.26)
                                      + Math.Sin(2.0 * Math.PI * (f * 2.0) * t) * Math.Exp(-localT * 3.5) * 0.14;
                        }
                        lp1 = lp1 * 0.92 + white * 0.08;
                        double bass = Math.Sin(2.0 * Math.PI * (ch[0] * 0.5) * t) * 0.22;
                        outVal = chordSum * env * 0.48 + bass * Math.Min(1.0, localT / 0.08) + lp1 * 0.08;
                    }
                    else if (kind == FocusSoundKind.ForestStream)
                    {
                        // 5. Lo-Fi Melodic Solo Piano (Am -> F -> C -> G sentimental melody)
                        double[][] pChords = new double[][]
                        {
                            new double[] { 110.00, 164.81, 220.00 }, // Am
                            new double[] { 87.31, 130.81, 174.61 },  // F
                            new double[] { 130.81, 196.00, 261.63 }, // C
                            new double[] { 98.00, 146.83, 196.00 }   // G
                        };
                        double[] melNotes = new double[]
                        {
                            523.25, 493.88, 440.00, 392.00,
                            440.00, 523.25, 440.00, 349.23,
                            392.00, 523.25, 659.25, 587.33,
                            523.25, 493.88, 392.00, 440.00
                        };
                        int step = Math.Min(15, (int)(t * 2.0));
                        int ci = step / 4;
                        double lt = t - ci * 2.0;
                        double nt = t - step * 0.5;
                        double[] pc = pChords[ci];
                        double lh = 0.0;
                        for (int k = 0; k < pc.Length; k++)
                            lh += Math.Sin(2.0 * Math.PI * pc[k] * t) * Math.Exp(-lt * 0.72) * 0.25;
                        double mf = melNotes[step];
                        double rh = (Math.Sin(2.0 * Math.PI * mf * t) * 0.68
                                   + Math.Sin(2.0 * Math.PI * mf * 2.0 * t) * 0.24 * Math.Exp(-nt * 3.5))
                                   * Math.Min(1.0, nt / 0.018) * Math.Exp(-nt * 1.45) * 0.42;
                        lp2 = lp2 * 0.93 + white * 0.07;
                        outVal = lh + rh + lp2 * 0.07;
                    }
                    else if (kind == FocusSoundKind.LoFiStudy)
                    {
                        // 7. Lo-Fi Deep Study Beats + faint gentle rain
                        double[][] studyChords = new double[][]
                        {
                            new double[] { 220.00, 261.63, 329.63, 392.00 }, // Am7
                            new double[] { 146.83, 220.00, 261.63, 329.63 }, // Dm9
                            new double[] { 196.00, 246.94, 293.66, 329.63 }, // G6
                            new double[] { 130.81, 261.63, 329.63, 493.88 }  // Cmaj7
                        };
                        int barIdx = Math.Min(3, (int)(t / 2.0));
                        double barT = t - barIdx * 2.0;
                        double beatPos = (t * 1.5) % 1.0;
                        int beatIdx = (int)(t * 1.5) % 4;
                        double kick = (beatIdx == 0 || beatIdx == 2) && beatPos < 0.14
                            ? Math.Sin(2.0 * Math.PI * (82.0 - beatPos * 240.0) * beatPos) * Math.Exp(-beatPos * 22.0) * 0.44
                            : 0.0;
                        double hatPos = (t * 3.0) % 1.0;
                        double hat = hatPos < 0.030 ? (white * 0.05 * Math.Exp(-hatPos * 95.0)) : 0.0;
                        double env = Math.Min(1.0, barT / 0.04) * Math.Exp(-barT * 0.72);
                        double[] sc = studyChords[barIdx];
                        double keys = 0.0;
                        for (int n = 0; n < sc.Length; n++)
                            keys += Math.Sin(2.0 * Math.PI * sc[n] * t) * 0.28;
                        double bass = Math.Sin(2.0 * Math.PI * (sc[0] * 0.5) * t) * 0.26 * Math.Exp(-barT * 0.45);
                        lp1 = lp1 * 0.94 + white * 0.06;
                        outVal = keys * env * 0.48 + bass + kick + hat + lp1 * 0.08;
                    }
                    else if (kind == FocusSoundKind.LoFiNight)
                    {
                        // 8. Lo-Fi Cafe Jazz (Fmaj9 -> Em9 -> Dm9 -> Cmaj9 + walking warm jazz bass + brush)
                        double[][] jazzChords = new double[][]
                        {
                            new double[] { 174.61, 220.00, 261.63, 329.63, 392.00 }, // Fmaj9
                            new double[] { 164.81, 196.00, 246.94, 293.66, 369.99 }, // Em9
                            new double[] { 146.83, 174.61, 220.00, 261.63, 329.63 }, // Dm9
                            new double[] { 130.81, 196.00, 246.94, 293.66, 329.63 }  // Cmaj9
                        };
                        int ci = Math.Min(3, (int)(t / 2.0));
                        double lt = t - ci * 2.0;
                        double[] jc = jazzChords[ci];
                        double sum = 0.0;
                        for (int n = 0; n < jc.Length; n++)
                        {
                            double strumDelay = n * 0.038;
                            if (lt >= strumDelay)
                            {
                                double nt = lt - strumDelay;
                                sum += Math.Sin(2.0 * Math.PI * jc[n] * t) * Math.Exp(-nt * 0.78) * 0.24;
                            }
                        }
                        double walkFreq = (lt < 1.0) ? (jc[0] * 0.5) : (jc[1] * 0.5);
                        double sub = Math.Sin(2.0 * Math.PI * walkFreq * t) * 0.28 * Math.Exp(-(lt % 1.0) * 0.9);
                        lp2 = lp2 * 0.93 + white * 0.07;
                        outVal = sum * 0.62 + sub + lp2 * 0.09;
                    }
                    else // CyberChill -> 6. Lo-Fi Midnight Chillhop (Em7 -> Bm7 -> Cmaj7 -> D6)
                    {
                        double[][] chillChords = new double[][]
                        {
                            new double[] { 164.81, 246.94, 293.66, 392.00 }, // Em7
                            new double[] { 123.47, 220.00, 293.66, 369.99 }, // Bm7
                            new double[] { 130.81, 246.94, 329.63, 392.00 }, // Cmaj7
                            new double[] { 146.83, 246.94, 293.66, 369.99 }  // D6
                        };
                        int ci = Math.Min(3, (int)(t / 2.0));
                        double lt = t - ci * 2.0;
                        double[] cc = chillChords[ci];
                        double ep = 0.0;
                        double env = Math.Min(1.0, lt / 0.05) * Math.Exp(-lt * 0.85);
                        for (int n = 0; n < cc.Length; n++)
                            ep += Math.Sin(2.0 * Math.PI * cc[n] * t) * 0.26;
                        double stepPos = (t * 2.0) % 1.0;
                        int stepIdx = (int)(t * 2.0) % 4;
                        double kick = (stepIdx == 0) && stepPos < 0.13
                            ? Math.Sin(2.0 * Math.PI * (78.0 - stepPos * 210.0) * stepPos) * Math.Exp(-stepPos * 20.0) * 0.42
                            : 0.0;
                        double snare = (stepIdx == 2) && stepPos < 0.07 ? (white * 0.08 * Math.Exp(-stepPos * 45.0)) : 0.0;
                        double sub = Math.Sin(2.0 * Math.PI * (cc[0] * 0.5) * t) * 0.26;
                        lp1 = lp1 * 0.94 + white * 0.06;
                        outVal = ep * env * 0.56 + sub + kick + snare + lp1 * 0.06;
                    }

                    rawBuf[i] = outVal;
                }

                // True auto-gain RMS normalizer + soft limiter -> max crisp loudness with zero clipping!
                double sqSum = 0.0;
                for (int i = 0; i < totalSamples; i++) sqSum += rawBuf[i] * rawBuf[i];
                double rawRms = Math.Sqrt(sqSum / Math.Max(1, totalSamples));
                double masterGain = rawRms > 0.001 ? Math.Min(6.0, 0.42 / rawRms) : 1.0;

                for (int i = 0; i < totalSamples; i++)
                {
                    double normalized = Math.Tanh(rawBuf[i] * masterGain) * 0.96;
                    double fade = 1.0;
                    if (i < 600) fade = i / 600.0;
                    else if (i > totalSamples - 600) fade = (totalSamples - i) / 600.0;

                    short s = (short)(Math.Max(-1.0, Math.Min(1.0, normalized * fade)) * 32767);
                    bw.Write(s);
                }
                return ms.ToArray();
            }
        }
    }

    [DataContract]
    public class MoodCheckinEntry
    {
        [DataMember] public string DateKey { get; set; }
        [DataMember] public string Mood { get; set; }
        [DataMember] public string Answer { get; set; }
        [DataMember] public string Persona { get; set; }
    }

    public static class MoodCheckinStore
    {
        public static string GetPath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "mood_checkin.json");
        }

        public static List<MoodCheckinEntry> Load()
        {
            try
            {
                string p = GetPath();
                if (!File.Exists(p)) return new List<MoodCheckinEntry>();
                using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<MoodCheckinEntry>));
                    return (List<MoodCheckinEntry>)ser.ReadObject(fs) ?? new List<MoodCheckinEntry>();
                }
            }
            catch { return new List<MoodCheckinEntry>(); }
        }

        public static void AddEntry(string mood, string answer, string persona)
        {
            var list = Load();
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            list.RemoveAll(delegate(MoodCheckinEntry e) { return e.DateKey == today; });
            list.Add(new MoodCheckinEntry
            {
                DateKey = today,
                Mood = mood ?? "Bình thường",
                Answer = answer ?? "",
                Persona = persona ?? "Bạn thân"
            });
            if (list.Count > 60) list.RemoveRange(0, list.Count - 60);
            try
            {
                Directory.CreateDirectory(AppConfig.GetAppDataDir());
                using (var fs = new FileStream(GetPath(), FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    var ser = new DataContractJsonSerializer(typeof(List<MoodCheckinEntry>));
                    ser.WriteObject(fs, list);
                }
            }
            catch { }
        }

        public static string GetRecentMoodContext()
        {
            var list = Load();
            if (list.Count == 0) return "";
            var last = list[list.Count - 1];
            return string.Format("Last evening check-in ({0}): mood='{1}', note='{2}'.", last.DateKey, last.Mood, last.Answer);
        }
    }
}
