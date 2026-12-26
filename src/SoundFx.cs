using System;
using System.IO;
using System.Runtime.InteropServices;

namespace RoboGuardOLED
{
    public static class SoundFx
    {
        [DllImport("winmm.dll", SetLastError = true)]
        private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_NODEFAULT = 0x0002;
        private const uint SND_MEMORY = 0x0004;

        private static readonly object LockObj = new object();
        private static bool _initialized = false;
        private static readonly Random _rng = new Random();
        private static GCHandle[] _clickVariants;
        private static GCHandle _hSelect, _hHit, _hMiss, _hWin, _hCoin, _hBossHit, _hCute;
        private static int _clickSeq = 0;
        private static int _volumePercent = 88;

        public static bool Enabled = true;
        public static int StyleMode = 0; // 0=Cyber, 1=Cute, 2=Silent
        public static int VolumePercent { get { return _volumePercent; } }

        private static bool ShouldPlay() { return Enabled && StyleMode != 2 && _volumePercent > 0; }

        public static void SetVolumePercent(int percent, bool rebuildNow = false)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            lock (LockObj)
            {
                if (_volumePercent == clamped && !rebuildNow) return;
                _volumePercent = clamped;
                if (rebuildNow && _initialized)
                    RebuildPinnedBuffersLocked();
            }
        }

        private static void FreePinnedLocked()
        {
            try { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); } catch { }
            if (_clickVariants != null)
            {
                for (int i = 0; i < _clickVariants.Length; i++)
                {
                    if (_clickVariants[i].IsAllocated) _clickVariants[i].Free();
                }
                _clickVariants = null;
            }
            FreeHandle(ref _hSelect);
            FreeHandle(ref _hHit);
            FreeHandle(ref _hMiss);
            FreeHandle(ref _hWin);
            FreeHandle(ref _hCoin);
            FreeHandle(ref _hBossHit);
            FreeHandle(ref _hCute);
        }

        private static void FreeHandle(ref GCHandle h)
        {
            if (h.IsAllocated) h.Free();
        }

        private static void RebuildPinnedBuffersLocked()
        {
            FreePinnedLocked();
            double scale = _volumePercent / 100.0;
            // 8 distinct pentatonic cyber-marimba tones so every mouse click sounds fresh and playful
            int[] scaleFreqs = new int[] { 523, 587, 659, 784, 880, 1046, 1175, 1318 };
            _clickVariants = new GCHandle[scaleFreqs.Length];
            for (int i = 0; i < scaleFreqs.Length; i++)
            {
                int f1 = scaleFreqs[i];
                int f2 = (int)(f1 * 1.25);
                _clickVariants[i] = AllocPinnedTone(new int[] { f1, f2 }, new int[] { 20, 26 }, 0.15 * scale);
            }

            _hSelect = AllocPinnedTone(new int[] { 587, 784, 1046 }, new int[] { 34, 34, 58 }, 0.17 * scale);
            _hHit = AllocPinnedTone(new int[] { 880, 1320 }, new int[] { 24, 44 }, 0.17 * scale);
            _hBossHit = AllocPinnedTone(new int[] { 440, 659, 880, 1175 }, new int[] { 26, 26, 28, 48 }, 0.19 * scale);
            _hCoin = AllocPinnedTone(new int[] { 988, 1318, 1568 }, new int[] { 28, 32, 72 }, 0.18 * scale);
            _hCute = AllocPinnedTone(new int[] { 659, 784, 988, 1318 }, new int[] { 26, 26, 30, 52 }, 0.17 * scale);
            _hMiss = AllocPinnedTone(new int[] { 310, 210 }, new int[] { 48, 78 }, 0.19 * scale);
            _hWin = AllocPinnedTone(new int[] { 523, 659, 784, 1046, 1318 }, new int[] { 45, 45, 45, 55, 120 }, 0.19 * scale);
            _initialized = true;
        }

        private static void EnsureInit()
        {
            if (_initialized) return;
            lock (LockObj)
            {
                if (_initialized) return;
                RebuildPinnedBuffersLocked();
            }
        }

        private static GCHandle AllocPinnedTone(int[] freqs, int[] durationsMs, double volume)
        {
            byte[] wav = BuildWavBytes(freqs, durationsMs, volume);
            return GCHandle.Alloc(wav, GCHandleType.Pinned);
        }

        private static byte[] BuildWavBytes(int[] freqs, int[] durationsMs, double volume)
        {
            const int sampleRate = 22050;
            int totalSamples = 0;
            for (int i = 0; i < durationsMs.Length; i++)
                totalSamples += (sampleRate * durationsMs[i]) / 1000;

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

                for (int seg = 0; seg < freqs.Length; seg++)
                {
                    int n = (sampleRate * durationsMs[seg]) / 1000;
                    double f = freqs[seg];
                    for (int s = 0; s < n; s++)
                    {
                        double t = (double)s / sampleRate;
                        double env = Math.Sin(Math.PI * s / Math.Max(1, n));
                        double wave = Math.Sin(2.0 * Math.PI * f * t) * 0.72 + Math.Sin(4.0 * Math.PI * f * t) * 0.28;
                        short sample = (short)(Math.Max(-1.0, Math.Min(1.0, wave * env * volume)) * 32767);
                        bw.Write(sample);
                    }
                }
                return ms.ToArray();
            }
        }

        private static void PlayPinned(ref GCHandle handle)
        {
            if (!ShouldPlay()) return;
            try
            {
                EnsureInit();
                if (handle.IsAllocated)
                    PlaySound(handle.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
            }
            catch { }
        }

        public static void PlayClick()
        {
            EnsureInit();
            if (!ShouldPlay() || _clickVariants == null || _clickVariants.Length == 0) return;
            int idx = StyleMode == 1
                ? (4 + (_clickSeq + _rng.Next(2)) % 4)
                : ((_clickSeq + _rng.Next(2)) % _clickVariants.Length);
            _clickSeq = (idx + 1) % _clickVariants.Length;
            PlayPinned(ref _clickVariants[idx]);
        }

        public static void PlaySelect() { EnsureInit(); PlayPinned(ref _hSelect); }
        public static void PlayHit() { EnsureInit(); PlayPinned(ref _hHit); }
        public static void PlayBossHit() { EnsureInit(); PlayPinned(ref _hBossHit); }
        public static void PlayCoin() { EnsureInit(); PlayPinned(ref _hCoin); }
        public static void PlayCutePick() { EnsureInit(); PlayPinned(ref _hCute); }
        public static void PlayMiss() { EnsureInit(); PlayPinned(ref _hMiss); }
        public static void PlayWin() { EnsureInit(); PlayPinned(ref _hWin); }
    }
}
