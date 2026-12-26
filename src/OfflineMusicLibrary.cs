using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Media.Core;
using Windows.Media.MediaProperties;
using Windows.Media.Playback;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace RoboGuardOLED
{
    public class OfflineTrackItem
    {
        public string FilePath { get; set; }
        public string DisplayName { get; set; }
        public long SizeBytes { get; set; }
    }

    [DataContract]
    public class TrackMetaEntry
    {
        [DataMember] public string FileName { get; set; }
        [DataMember] public string CustomTitle { get; set; }
        [DataMember] public string Artist { get; set; }
        [DataMember] public string Category { get; set; }
        [DataMember] public bool IsFavorite { get; set; }
        [DataMember] public int PlayCount { get; set; }
        [DataMember] public string Lyrics { get; set; }
        [DataMember] public List<string> Playlists { get; set; }

        public TrackMetaEntry()
        {
            CustomTitle = "";
            Artist = "";
            Category = "";
            Lyrics = "";
            Playlists = new List<string>();
        }
    }

    [DataContract]
    public class MusicLibraryState
    {
        [DataMember] public string LastTrackPath { get; set; }
        [DataMember] public double LastPositionSec { get; set; }
        [DataMember] public int LastVolume { get; set; }
        [DataMember] public int RepeatMode { get; set; } // 0=All, 1=One, 2=Off
        [DataMember] public bool ShuffleEnabled { get; set; }
        [DataMember] public List<string> PlaylistNames { get; set; }
        [DataMember] public List<TrackMetaEntry> TracksMeta { get; set; }

        public MusicLibraryState()
        {
            LastTrackPath = "";
            LastVolume = 85;
            RepeatMode = 0;
            PlaylistNames = new List<string> { "Tất cả", "★ Bài tủ" };
            TracksMeta = new List<TrackMetaEntry>();
        }

        public static string GetPath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "music_library_meta.json");
        }

        public static MusicLibraryState Load()
        {
            var d = new MusicLibraryState();
            try
            {
                string p = GetPath();
                if (File.Exists(p))
                {
                    var ser = new DataContractJsonSerializer(typeof(MusicLibraryState));
                    using (var fs = File.OpenRead(p))
                    {
                        var loaded = (MusicLibraryState)ser.ReadObject(fs);
                        if (loaded != null) d = loaded;
                    }
                }
            }
            catch { }
            if (d.PlaylistNames == null || d.PlaylistNames.Count == 0)
                d.PlaylistNames = new List<string> { "Tất cả", "★ Bài tủ" };
            if (!d.PlaylistNames.Contains("Tất cả")) d.PlaylistNames.Insert(0, "Tất cả");
            if (!d.PlaylistNames.Contains("★ Bài tủ")) d.PlaylistNames.Insert(1, "★ Bài tủ");
            if (d.TracksMeta == null) d.TracksMeta = new List<TrackMetaEntry>();
            if (d.LastVolume < 0 || d.LastVolume > 100) d.LastVolume = 85;
            return d;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppConfig.GetAppDataDir());
                var ser = new DataContractJsonSerializer(typeof(MusicLibraryState));
                using (var fs = File.Create(GetPath()))
                    ser.WriteObject(fs, this);
            }
            catch { }
        }

        public TrackMetaEntry GetOrCreateMeta(string fileName)
        {
            for (int i = 0; i < TracksMeta.Count; i++)
            {
                if (string.Equals(TracksMeta[i].FileName, fileName, StringComparison.OrdinalIgnoreCase))
                {
                    if (TracksMeta[i].Playlists == null) TracksMeta[i].Playlists = new List<string>();
                    return TracksMeta[i];
                }
            }
            var m = new TrackMetaEntry { FileName = fileName };
            TracksMeta.Add(m);
            return m;
        }
    }

    public static class OfflineMusicLibrary
    {
        private static readonly string[] AudioExts = new string[] { ".m4a", ".mp3", ".wav", ".ogg", ".webm", ".flac" };

        public static string GetLibraryDir()
        {
            string dir = Path.Combine(AppConfig.GetAppDataDir(), "music_library");
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        public static string CleanTrackTitle(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = Regex.Replace(raw, @"\((?:Official\s*(?:Music\s*)?(?:Video|Audio|MV)|Lyrics?|Vietsub)\)", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\[(?:Official\s*(?:Music\s*)?(?:Video|Audio|MV)|Lyrics?[^\]]*|Vietsub[^\]]*)\]", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s{2,}", " ").Trim();
            return string.IsNullOrEmpty(s) ? raw.Trim() : s;
        }

        public static List<OfflineTrackItem> ListTracks()
        {
            var list = new List<OfflineTrackItem>();
            try
            {
                string dir = GetLibraryDir();
                if (!Directory.Exists(dir)) return list;
                string[] files = Directory.GetFiles(dir);
                Array.Sort(files, delegate(string a, string b)
                {
                    return File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a));
                });
                for (int i = 0; i < files.Length; i++)
                {
                    string ext = Path.GetExtension(files[i]).ToLowerInvariant();
                    bool ok = false;
                    for (int j = 0; j < AudioExts.Length; j++)
                        if (AudioExts[j] == ext) { ok = true; break; }
                    if (!ok) continue;
                    var fi = new FileInfo(files[i]);
                    if (fi.Length < 4096) continue;
                    list.Add(new OfflineTrackItem
                    {
                        FilePath = files[i],
                        DisplayName = CleanTrackTitle(Path.GetFileNameWithoutExtension(files[i])),
                        SizeBytes = fi.Length
                    });
                }
            }
            catch { }
            return list;
        }

        public static bool SaveTrackToLibrary(YouTubeTrackInfo track, Action<string> onStatus, out string errorMsg)
        {
            string dir = GetLibraryDir();
            return YouTubeMusicHost.DownloadTrackToFolder(track, dir, onStatus, out errorMsg);
        }

        public static string FindFirstTrackInPlaylist(string playlistName)
        {
            if (string.IsNullOrWhiteSpace(playlistName)) return null;
            var state = MusicLibraryState.Load();
            var tracks = ListTracks();
            for (int i = 0; i < tracks.Count; i++)
            {
                string fn = Path.GetFileName(tracks[i].FilePath);
                var meta = state.GetOrCreateMeta(fn);
                if (meta != null && meta.Playlists != null &&
                    meta.Playlists.Exists(delegate(string p) { return string.Equals(p, playlistName, StringComparison.OrdinalIgnoreCase); }))
                    return tracks[i].FilePath;
            }
            return null;
        }
    }

    public sealed class OfflineMusicLibraryForm : Form
    {
        private enum RepeatMode { RepeatAll = 0, RepeatOne = 1, Off = 2 }

        private static MediaPlayer _player;
        private static readonly object _playerLock = new object();
        private static event Action GlobalMediaEnded;

        private readonly MusicLibraryState _state;
        private readonly ListBox _listBox;
        private readonly Label _lblStatus;
        private readonly Label _lblNowPlaying;
        private readonly Label _lblTime;
        private readonly TrackBar _seekBar;
        private readonly TrackBar _volBar;
        private readonly TextBox _txtSearch;
        private readonly TextBox _txtQuickAdd;
        private readonly ComboBox _cboPlaylistFilter;
        private readonly ComboBox _cboCategory;
        private readonly Button _btnFilterCat;
        private bool _filterByCategory = false;
        private readonly Button _btnAddFromYt;
        private readonly Button _btnPlayPause;
        private readonly Button _btnRepeat;
        private readonly Button _btnShuffle;
        private readonly Button _btnFav;
        private readonly Button _btnAddToPl;
        private readonly Func<YouTubeTrackInfo> _getCurrentYtTrack;
        private readonly System.Windows.Forms.Timer _fadeTimer;
        private readonly System.Windows.Forms.Timer _posTimer;
        private readonly Random _rng = new Random();

        private List<OfflineTrackItem> _allTracks = new List<OfflineTrackItem>();
        private List<OfflineTrackItem> _viewTracks = new List<OfflineTrackItem>();
        private readonly List<int> _shuffleBag = new List<int>();
        private readonly List<int> _shuffleHistory = new List<int>();
        private int _currentIndex = -1;
        private bool _isPlaying = false;
        private bool _shuffleEnabled = false;
        private bool _userSeeking = false;
        private RepeatMode _repeatMode = RepeatMode.RepeatAll;

        private double _fadeCurrent = 1.0;
        private double _fadeTarget = 1.0;
        private Action _afterFadeOutAction = null;

        private static readonly Color BgDark = Color.FromArgb(8, 12, 22);
        private static readonly Color BgCard = Color.FromArgb(16, 23, 38);
        private static readonly Color AccentCyan = Color.FromArgb(0, 240, 255);
        private static readonly Color AccentGreen = Color.FromArgb(52, 211, 153);
        private static readonly Color AccentPurple = Color.FromArgb(168, 85, 247);

        public OfflineMusicLibraryForm(Func<YouTubeTrackInfo> getCurrentYtTrack)
        {
            _getCurrentYtTrack = getCurrentYtTrack;
            _state = MusicLibraryState.Load();
            _repeatMode = (RepeatMode)Math.Max(0, Math.Min(2, _state.RepeatMode));
            _shuffleEnabled = _state.ShuffleEnabled;

            Text = "🎵 Kho nhạc Offline Spotify-Style — RoboGuard OLED";
            Size = new Size(940, 580);
            MinimumSize = new Size(860, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            var hdr = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = BgCard, Padding = new Padding(12, 8, 12, 6) };
            hdr.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var pen = new Pen(Color.FromArgb(90, AccentCyan), 1f))
                    pe.Graphics.DrawLine(pen, 0, hdr.Height - 1, hdr.Width, hdr.Height - 1);
            };
            var lblTitle = new Label { Text = "🎵 KHO NHẠC OFFLINE (SPOTIFY-STYLE • LƯU TRẠNG THÁI • KHÔNG CẦN MẠNG)", Dock = DockStyle.Top, Height = 20, ForeColor = AccentCyan, Font = new Font("Segoe UI", 10.2f, FontStyle.Bold) };
            _lblNowPlaying = new Label { Text = "Chọn 1 bài bên dưới để nghe ngoại tuyến (vẫn tương tác OLED nổi bình thường)", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), AutoEllipsis = true };
            hdr.Controls.Add(_lblNowPlaying);
            hdr.Controls.Add(lblTitle);

            var filterBar = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.FromArgb(12, 18, 30), Padding = new Padding(10, 6, 10, 6) };
            var lblSearch = new Label { Text = "🔎 Lọc:", Location = new Point(10, 11), Size = new Size(48, 22), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _txtSearch = new TextBox { Location = new Point(60, 8), Width = 280, BackColor = Color.FromArgb(22, 32, 50), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtSearch.TextChanged += delegate { ApplyFilterAndRender(); };

            _cboPlaylistFilter = new ComboBox { Location = new Point(350, 8), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(22, 32, 50), ForeColor = Color.White };
            _cboPlaylistFilter.SelectedIndexChanged += delegate { ApplyFilterAndRender(); };

            var btnNewPl = MakeBtn("+ Playlist", Color.FromArgb(71, 85, 105), 86);
            btnNewPl.Location = new Point(498, 6);
            btnNewPl.Height = 26;
            btnNewPl.Click += delegate { CreateNewPlaylist(); };

            _cboCategory = new ComboBox { Location = new Point(592, 8), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(22, 32, 50), ForeColor = Color.White };
            _cboCategory.Items.AddRange(new object[] { "(Trống)", "Chill", "Lo-fi", "Focus", "Energy", "Khác" });
            _cboCategory.SelectedIndex = 0;

            var btnTagCat = MakeBtn("Gắn loại", Color.FromArgb(30, 64, 175), 74);
            btnTagCat.Location = new Point(698, 6);
            btnTagCat.Height = 26;
            btnTagCat.Click += delegate { TagSelectedCategory(); };

            _btnFilterCat = MakeBtn("🔎 Lọc loại", Color.FromArgb(51, 65, 85), 88);
            _btnFilterCat.Location = new Point(778, 6);
            _btnFilterCat.Height = 26;
            _btnFilterCat.Click += delegate
            {
                _filterByCategory = !_filterByCategory;
                RefreshCategoryFilterButton();
                ApplyFilterAndRender();
            };

            _cboCategory.SelectedIndexChanged += delegate
            {
                if (_filterByCategory)
                {
                    RefreshCategoryFilterButton();
                    ApplyFilterAndRender();
                }
            };

            var lblAddHint = new Label { Text = "YT tải:", Location = new Point(10, 44), Size = new Size(48, 22), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _txtQuickAdd = new TextBox { Location = new Point(60, 41), Width = 668, BackColor = Color.FromArgb(22, 32, 50), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtQuickAdd.KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; DownloadQueryIntoLibrary(); } };
            _btnAddFromYt = MakeBtn("⬇ Tải vào Kho", Color.FromArgb(16, 185, 129), 130);
            _btnAddFromYt.Location = new Point(736, 39);
            _btnAddFromYt.Height = 27;
            _btnAddFromYt.Click += delegate { DownloadQueryIntoLibrary(); };

            filterBar.Controls.AddRange(new Control[] { lblSearch, _txtSearch, _cboPlaylistFilter, btnNewPl, _cboCategory, btnTagCat, _btnFilterCat, lblAddHint, _txtQuickAdd, _btnAddFromYt });

            _listBox = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(10, 15, 26),
                ForeColor = Color.FromArgb(241, 245, 249),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.6f),
                ItemHeight = 28,
                IntegralHeight = false
            };
            _listBox.DoubleClick += delegate { if (_listBox.SelectedIndex >= 0) SwitchToTrackSmooth(_listBox.SelectedIndex, true); };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 152, BackColor = BgCard, Padding = new Padding(10, 6, 10, 8) };
            bottom.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var pen = new Pen(Color.FromArgb(70, AccentCyan), 1f))
                    pe.Graphics.DrawLine(pen, 0, 0, bottom.Width, 0);
            };

            _lblStatus = new Label { Dock = DockStyle.Top, Height = 20, ForeColor = AccentGreen, Font = new Font("Segoe UI", 8.3f, FontStyle.Bold), AutoEllipsis = true };

            var seekRow = new Panel { Dock = DockStyle.Top, Height = 34 };
            _seekBar = new TrackBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 1000, Value = 0, TickStyle = TickStyle.None, BackColor = BgCard };
            _seekBar.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left)
                {
                    _userSeeking = true;
                    SetSeekBarFromMouseX(me.X);
                    SeekToBarValue();
                }
            };
            _seekBar.MouseMove += delegate(object s, MouseEventArgs me)
            {
                if (_userSeeking && me.Button == MouseButtons.Left)
                {
                    SetSeekBarFromMouseX(me.X);
                }
            };
            _seekBar.MouseUp += delegate(object s, MouseEventArgs me)
            {
                if (_userSeeking)
                {
                    _userSeeking = false;
                    SetSeekBarFromMouseX(me.X);
                    SeekToBarValue();
                }
            };
            _lblTime = new Label { Text = "00:00 / 00:00", Dock = DockStyle.Right, Width = 96, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            seekRow.Controls.Add(_seekBar);
            seekRow.Controls.Add(_lblTime);

            var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 3, 0, 0) };
            var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 3, 0, 0) };

            var btnBack5 = MakeBtn("-5s", Color.FromArgb(30, 41, 59), 42);
            btnBack5.Click += delegate { SeekRelative(-5); };
            var btnPrev = MakeBtn("⏮", Color.FromArgb(30, 41, 59), 40);
            btnPrev.Click += delegate { PlayPrev(); };
            _btnPlayPause = MakeBtn("▶ Phát", Color.FromArgb(16, 185, 129), 82);
            _btnPlayPause.Click += delegate { TogglePlayPause(); };
            var btnNext = MakeBtn("⏭", Color.FromArgb(30, 41, 59), 40);
            btnNext.Click += delegate { PlayNext(true); };
            var btnFwd5 = MakeBtn("+5s", Color.FromArgb(30, 41, 59), 42);
            btnFwd5.Click += delegate { SeekRelative(5); };
            var btnStop = MakeBtn("⏹ Dừng", Color.FromArgb(153, 27, 27), 70);
            btnStop.Click += delegate { StopPlayback(); };
            _btnRepeat = MakeBtn("🔁 Lặp hết", Color.FromArgb(14, 116, 144), 102);
            _btnRepeat.Click += delegate { CycleRepeatMode(); };
            _btnShuffle = MakeBtn("🔀 Trộn: TẮT", Color.FromArgb(51, 65, 85), 112);
            _btnShuffle.Click += delegate { ToggleShuffle(); };
            _volBar = new TrackBar { Minimum = 0, Maximum = 100, Value = _state.LastVolume, Width = 130, TickStyle = TickStyle.None, BackColor = BgCard, Margin = new Padding(8, 2, 0, 0) };
            _volBar.ValueChanged += delegate { _state.LastVolume = _volBar.Value; ApplyEffectiveVolume(); };
            row1.Controls.AddRange(new Control[] { btnBack5, btnPrev, _btnPlayPause, btnNext, btnFwd5, btnStop, _btnRepeat, _btnShuffle, _volBar });

            _btnFav = MakeBtn("★ Bài tủ", Color.FromArgb(161, 98, 7), 86);
            _btnFav.Click += delegate { ToggleFavoriteSelected(); };
            var btnLyrics = MakeBtn("📜 Lyrics", Color.FromArgb(79, 70, 229), 84);
            btnLyrics.Click += delegate { OpenLyricsEditor(); };
            var btnTrim = MakeBtn("✂ Cắt nhạc", Color.FromArgb(15, 118, 110), 100);
            btnTrim.Click += delegate { TrimSelectedTrack(); };
            var btnEditMeta = MakeBtn("✏ Sửa tên/ca sĩ", Color.FromArgb(100, 116, 139), 120);
            btnEditMeta.Click += delegate { EditSelectedMetadata(); };
            _btnAddToPl = MakeBtn("+ Playlist ▾", Color.FromArgb(88, 28, 135), 108);
            _btnAddToPl.Click += delegate { AddSelectedToPlaylist(); };
            var btnImport = MakeBtn("+ Từ máy", Color.FromArgb(37, 99, 235), 88);
            btnImport.Click += delegate { ImportLocalAudioFile(); };
            var btnDelete = MakeBtn("🗑 Xóa", Color.FromArgb(127, 29, 29), 70);
            btnDelete.Click += delegate { DeleteSelectedTrack(); };
            var btnFolder = MakeBtn("📂 Thư mục", Color.FromArgb(51, 65, 85), 96);
            btnFolder.Click += delegate { try { Process.Start("explorer.exe", OfflineMusicLibrary.GetLibraryDir()); } catch { } };
            row2.Controls.AddRange(new Control[] { _btnFav, btnLyrics, btnTrim, btnEditMeta, _btnAddToPl, btnImport, btnDelete, btnFolder });

            bottom.Controls.Add(row2);
            bottom.Controls.Add(row1);
            bottom.Controls.Add(seekRow);
            bottom.Controls.Add(_lblStatus);

            Controls.Add(_listBox);
            Controls.Add(filterBar);
            Controls.Add(hdr);
            Controls.Add(bottom);

            _fadeTimer = new System.Windows.Forms.Timer { Interval = 28 };
            _fadeTimer.Tick += OnFadeTimerTick;
            _posTimer = new System.Windows.Forms.Timer { Interval = 450 };
            _posTimer.Tick += OnPosTimerTick;
            _posTimer.Start();

            EnsurePlayer();
            GlobalMediaEnded += OnGlobalTrackEnded;
            RefreshPlaylistDropdown();
            RefreshModeButtons();
            ReloadList();
            RestoreLastTrackPosition();
        }

        private void RefreshPlaylistDropdown()
        {
            string prev = _cboPlaylistFilter.Text;
            _cboPlaylistFilter.Items.Clear();
            for (int i = 0; i < _state.PlaylistNames.Count; i++)
                _cboPlaylistFilter.Items.Add(_state.PlaylistNames[i]);
            int idx = _cboPlaylistFilter.Items.IndexOf(prev);
            _cboPlaylistFilter.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void RefreshModeButtons()
        {
            if (_repeatMode == RepeatMode.RepeatAll) { _btnRepeat.Text = "🔁 Lặp: HẾT"; _btnRepeat.BackColor = Color.FromArgb(14, 116, 144); }
            else if (_repeatMode == RepeatMode.RepeatOne) { _btnRepeat.Text = "🔂 Lặp: 1 BÀI"; _btnRepeat.BackColor = Color.FromArgb(217, 119, 6); }
            else { _btnRepeat.Text = "🔁 Lặp: TẮT"; _btnRepeat.BackColor = Color.FromArgb(51, 65, 85); }

            if (_shuffleEnabled) { _btnShuffle.Text = "🔀 Trộn: BẬT"; _btnShuffle.BackColor = AccentPurple; }
            else { _btnShuffle.Text = "🔀 Trộn: TẮT"; _btnShuffle.BackColor = Color.FromArgb(51, 65, 85); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            PersistPlaybackState();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            GlobalMediaEnded -= OnGlobalTrackEnded;
            _fadeTimer.Stop(); _fadeTimer.Dispose();
            _posTimer.Stop(); _posTimer.Dispose();
            base.OnFormClosed(e);
        }

        private void PersistPlaybackState()
        {
            _state.RepeatMode = (int)_repeatMode;
            _state.ShuffleEnabled = _shuffleEnabled;
            _state.LastVolume = _volBar.Value;
            if (_currentIndex >= 0 && _currentIndex < _viewTracks.Count)
                _state.LastTrackPath = _viewTracks[_currentIndex].FilePath;
            lock (_playerLock)
            {
                if (_player != null && _player.PlaybackSession != null)
                {
                    try { _state.LastPositionSec = _player.PlaybackSession.Position.TotalSeconds; } catch { }
                }
            }
            _state.Save();
        }

        private void RestoreLastTrackPosition()
        {
            if (string.IsNullOrEmpty(_state.LastTrackPath)) return;
            for (int i = 0; i < _viewTracks.Count; i++)
            {
                if (string.Equals(_viewTracks[i].FilePath, _state.LastTrackPath, StringComparison.OrdinalIgnoreCase))
                {
                    _currentIndex = i;
                    _listBox.SelectedIndex = i;
                    double resumeSec = Math.Max(0, _state.LastPositionSec);
                    _lblNowPlaying.Text = string.Format("💾 Đã khôi phục: {0} (tại {1})", _viewTracks[i].DisplayName, FormatSec(resumeSec));
                    _lblTime.Text = FormatSec(resumeSec) + " / --:--";
                    lock (_playerLock)
                    {
                        EnsurePlayer();
                        if (_player != null && _player.Source == null && File.Exists(_viewTracks[i].FilePath))
                        {
                            try
                            {
                                _player.Volume = _volBar.Value / 100.0;
                                _player.Source = MediaSource.CreateFromUri(new Uri(_viewTracks[i].FilePath));
                                if (resumeSec > 1.0 && _player.PlaybackSession != null)
                                    _player.PlaybackSession.Position = TimeSpan.FromSeconds(resumeSec);
                            }
                            catch { }
                        }
                    }
                    break;
                }
            }
        }

        private void OnPosTimerTick(object sender, EventArgs e)
        {
            if (_userSeeking) return;
            double pos = 0, dur = 0;
            lock (_playerLock)
            {
                if (_player != null && _player.PlaybackSession != null)
                {
                    try
                    {
                        pos = _player.PlaybackSession.Position.TotalSeconds;
                        dur = _player.PlaybackSession.NaturalDuration.TotalSeconds;
                    }
                    catch { }
                }
            }
            if (dur > 0.5)
            {
                int v = (int)Math.Max(0, Math.Min(1000, (pos / dur) * 1000.0));
                _seekBar.Value = v;
                _lblTime.Text = FormatSec(pos) + " / " + FormatSec(dur);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!(ActiveControl is TextBox))
            {
                if (keyData == Keys.Left)
                {
                    SeekRelative(-5);
                    return true;
                }
                if (keyData == Keys.Right)
                {
                    SeekRelative(5);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void SetSeekBarFromMouseX(int x)
        {
            int pad = 12;
            int usable = Math.Max(1, _seekBar.Width - pad * 2);
            double ratio = Math.Max(0.0, Math.Min(1.0, (x - pad) / (double)usable));
            _seekBar.Value = (int)Math.Round(ratio * (_seekBar.Maximum - _seekBar.Minimum)) + _seekBar.Minimum;
        }

        private void RefreshCategoryFilterButton()
        {
            if (_filterByCategory)
            {
                _btnFilterCat.Text = "✖ " + _cboCategory.Text;
                _btnFilterCat.BackColor = Color.FromArgb(14, 116, 144);
            }
            else
            {
                _btnFilterCat.Text = "🔎 Lọc loại";
                _btnFilterCat.BackColor = Color.FromArgb(51, 65, 85);
            }
        }

        private void SeekToBarValue()
        {
            lock (_playerLock)
            {
                if (_player == null || _player.PlaybackSession == null) return;
                try
                {
                    double dur = _player.PlaybackSession.NaturalDuration.TotalSeconds;
                    if (dur > 0.5)
                        _player.PlaybackSession.Position = TimeSpan.FromSeconds((_seekBar.Value / 1000.0) * dur);
                }
                catch { }
            }
        }

        private void SeekRelative(double deltaSec)
        {
            lock (_playerLock)
            {
                if (_player == null || _player.PlaybackSession == null) return;
                try
                {
                    double dur = _player.PlaybackSession.NaturalDuration.TotalSeconds;
                    double target = Math.Max(0, Math.Min(Math.Max(0, dur - 0.5), _player.PlaybackSession.Position.TotalSeconds + deltaSec));
                    _player.PlaybackSession.Position = TimeSpan.FromSeconds(target);
                }
                catch { }
            }
        }

        private static string FormatSec(double sec)
        {
            if (sec < 0 || double.IsNaN(sec) || double.IsInfinity(sec)) sec = 0;
            TimeSpan ts = TimeSpan.FromSeconds(sec);
            return string.Format("{0:00}:{1:00}", (int)ts.TotalMinutes, ts.Seconds);
        }

        private void OnGlobalTrackEnded()
        {
            try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { OnCurrentTrackNaturallyEnded(); }); } catch { }
        }

        private void OnCurrentTrackNaturallyEnded()
        {
            if (_viewTracks.Count == 0 || !_isPlaying) return;
            if (_repeatMode == RepeatMode.RepeatOne && _currentIndex >= 0 && _currentIndex < _viewTracks.Count)
            {
                PlayAtIndexImmediate(_currentIndex, false);
                return;
            }
            PlayNext(false);
        }

        private void EnsurePlayer()
        {
            lock (_playerLock)
            {
                if (_player != null) return;
                try
                {
                    _player = new MediaPlayer();
                    _player.AudioCategory = MediaPlayerAudioCategory.Media;
                    _player.Volume = _state.LastVolume / 100.0;
                    _player.MediaEnded += delegate { Action h = GlobalMediaEnded; if (h != null) h(); };
                }
                catch { }
            }
        }

        private void ApplyEffectiveVolume()
        {
            double eff = Math.Max(0.0, Math.Min(1.0, (_volBar.Value / 100.0) * _fadeCurrent));
            lock (_playerLock) { if (_player != null) try { _player.Volume = eff; } catch { } }
        }

        private void OnFadeTimerTick(object sender, EventArgs e)
        {
            if (_fadeCurrent > _fadeTarget)
            {
                _fadeCurrent = Math.Max(_fadeTarget, _fadeCurrent - 0.24);
                ApplyEffectiveVolume();
                if (_fadeCurrent <= _fadeTarget + 0.001)
                {
                    _fadeTimer.Stop();
                    Action act = _afterFadeOutAction;
                    _afterFadeOutAction = null;
                    if (act != null) act();
                }
            }
            else if (_fadeCurrent < _fadeTarget)
            {
                _fadeCurrent = Math.Min(_fadeTarget, _fadeCurrent + 0.12);
                ApplyEffectiveVolume();
                if (_fadeCurrent >= _fadeTarget - 0.001) _fadeTimer.Stop();
            }
            else _fadeTimer.Stop();
        }

        private void CycleRepeatMode()
        {
            SoundFx.PlayClick();
            _repeatMode = _repeatMode == RepeatMode.RepeatAll ? RepeatMode.RepeatOne : (_repeatMode == RepeatMode.RepeatOne ? RepeatMode.Off : RepeatMode.RepeatAll);
            RefreshModeButtons();
            PersistPlaybackState();
        }

        private void ToggleShuffle()
        {
            SoundFx.PlayClick();
            _shuffleEnabled = !_shuffleEnabled;
            if (_shuffleEnabled) RebuildShuffleBag(_currentIndex);
            else _shuffleBag.Clear();
            RefreshModeButtons();
            PersistPlaybackState();
        }

        private void RebuildShuffleBag(int excludeIndex)
        {
            _shuffleBag.Clear();
            for (int i = 0; i < _viewTracks.Count; i++)
            {
                if (_viewTracks.Count > 1 && i == excludeIndex) continue;
                _shuffleBag.Add(i);
            }
            for (int i = _shuffleBag.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                int tmp = _shuffleBag[i]; _shuffleBag[i] = _shuffleBag[j]; _shuffleBag[j] = tmp;
            }
        }

        private int PickNextIndex(bool isManual)
        {
            if (_viewTracks.Count == 0) return -1;
            if (_viewTracks.Count == 1) return (_repeatMode == RepeatMode.Off && !isManual) ? -1 : 0;
            if (_shuffleEnabled)
            {
                if (_shuffleBag.Count == 0)
                {
                    if (_repeatMode == RepeatMode.Off && !isManual) return -1;
                    RebuildShuffleBag(_currentIndex);
                }
                if (_shuffleBag.Count == 0) return 0;
                int n = _shuffleBag[0]; _shuffleBag.RemoveAt(0); return n;
            }
            int next = _currentIndex + 1;
            if (next >= _viewTracks.Count) return (_repeatMode == RepeatMode.Off && !isManual) ? -1 : 0;
            return next;
        }

        private void ReloadList()
        {
            _allTracks = OfflineMusicLibrary.ListTracks();
            ApplyFilterAndRender();
        }

        private void ApplyFilterAndRender()
        {
            string q = (_txtSearch != null ? _txtSearch.Text : "").Trim().ToLowerInvariant();
            string pl = _cboPlaylistFilter != null ? _cboPlaylistFilter.Text : "Tất cả";
            _viewTracks = new List<OfflineTrackItem>();
            _listBox.BeginUpdate();
            _listBox.Items.Clear();
            for (int i = 0; i < _allTracks.Count; i++)
            {
                OfflineTrackItem t = _allTracks[i];
                string fn = Path.GetFileName(t.FilePath);
                TrackMetaEntry meta = _state.GetOrCreateMeta(fn);
                if (pl == "★ Bài tủ" && !meta.IsFavorite) continue;
                if (pl != "Tất cả" && pl != "★ Bài tủ" && !meta.Playlists.Contains(pl)) continue;
                if (_filterByCategory)
                {
                    string filterCat = _cboCategory.Text == "(Trống)" ? "" : _cboCategory.Text;
                    if (!string.Equals(meta.Category ?? "", filterCat, StringComparison.OrdinalIgnoreCase)) continue;
                }
                string shownTitle = !string.IsNullOrWhiteSpace(meta.CustomTitle) ? meta.CustomTitle.Trim() : t.DisplayName;
                if (!string.IsNullOrEmpty(q) &&
                    shownTitle.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    t.DisplayName.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    (meta.Artist ?? "").ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    (meta.Category ?? "").ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                    continue;
                _viewTracks.Add(t);
                string fav = meta.IsFavorite ? "★ " : "♪ ";
                string artistPart = string.IsNullOrWhiteSpace(meta.Artist) ? "" : (" — " + meta.Artist.Trim());
                string catPart = string.IsNullOrWhiteSpace(meta.Category) ? "" : (meta.Category.Trim() + " • ");
                _listBox.Items.Add(string.Format("{0}{1}{2}  [{3}{4} lượt]", fav, shownTitle, artistPart, catPart, meta.PlayCount));
            }
            _listBox.EndUpdate();
            if (_shuffleEnabled) RebuildShuffleBag(_currentIndex);
            _lblStatus.Text = string.Format("Hiển thị {0}/{1} bài • Lưu tại %LOCALAPPDATA%\\RoboGuardOLED\\music_library", _viewTracks.Count, _allTracks.Count);
        }

        private void SwitchToTrackSmooth(int idx, bool recordHistory)
        {
            if (_viewTracks.Count == 0) return;
            idx = (idx + _viewTracks.Count) % _viewTracks.Count;
            if (recordHistory && _currentIndex >= 0 && _currentIndex != idx) { _shuffleHistory.Add(_currentIndex); if (_shuffleHistory.Count > 50) _shuffleHistory.RemoveAt(0); }
            if (_isPlaying) { _afterFadeOutAction = delegate { PlayAtIndexImmediate(idx, false); }; _fadeTarget = 0.0; _fadeTimer.Start(); }
            else PlayAtIndexImmediate(idx, false);
        }

        private void PlayAtIndexImmediate(int idx, bool recordHistory)
        {
            if (_viewTracks.Count == 0) return;
            idx = (idx + _viewTracks.Count) % _viewTracks.Count;
            if (recordHistory && _currentIndex >= 0 && _currentIndex != idx) { _shuffleHistory.Add(_currentIndex); if (_shuffleHistory.Count > 50) _shuffleHistory.RemoveAt(0); }
            _currentIndex = idx;
            _listBox.SelectedIndex = idx;
            OfflineTrackItem item = _viewTracks[idx];
            try
            {
                TrackMetaEntry meta = _state.GetOrCreateMeta(Path.GetFileName(item.FilePath));
                meta.PlayCount++;
                _state.LastTrackPath = item.FilePath;
                _state.Save();

                _fadeCurrent = 0.05; _fadeTarget = 1.0;
                lock (_playerLock)
                {
                    EnsurePlayer();
                    if (_player != null)
                    {
                        _player.Volume = (_volBar.Value / 100.0) * _fadeCurrent;
                        _player.Source = MediaSource.CreateFromUri(new Uri(item.FilePath));
                        _player.Play();
                    }
                }
                _fadeTimer.Start();
                _isPlaying = true;
                _btnPlayPause.Text = "⏸ Dừng";
                _lblNowPlaying.Text = "♪ Đang phát: " + item.DisplayName;
                _lblNowPlaying.ForeColor = AccentGreen;
            }
            catch (Exception ex) { _lblStatus.Text = "⚠ Lỗi phát: " + ex.Message; }
        }

        private void PlayNext(bool isManual)
        {
            int next = PickNextIndex(isManual);
            if (next < 0) { StopPlayback(); return; }
            if (isManual) SwitchToTrackSmooth(next, true); else PlayAtIndexImmediate(next, true);
        }

        private void PlayPrev()
        {
            if (_viewTracks.Count == 0) return;
            if (_shuffleEnabled && _shuffleHistory.Count > 0)
            {
                int prevIdx = _shuffleHistory[_shuffleHistory.Count - 1];
                _shuffleHistory.RemoveAt(_shuffleHistory.Count - 1);
                if (prevIdx >= 0 && prevIdx < _viewTracks.Count) { SwitchToTrackSmooth(prevIdx, false); return; }
            }
            SwitchToTrackSmooth(_currentIndex < 0 ? 0 : (_currentIndex - 1 + _viewTracks.Count) % _viewTracks.Count, false);
        }

        private void TogglePlayPause()
        {
            if (_viewTracks.Count == 0) return;
            if (_currentIndex < 0) { PlayAtIndexImmediate(_listBox.SelectedIndex >= 0 ? _listBox.SelectedIndex : 0, false); return; }
            lock (_playerLock)
            {
                if (_player == null) return;
                if (_isPlaying)
                {
                    try { _player.Pause(); } catch { }
                    _isPlaying = false; _btnPlayPause.Text = "▶ Phát";
                    PersistPlaybackState();
                }
                else
                {
                    _fadeCurrent = 0.2; _fadeTarget = 1.0; ApplyEffectiveVolume();
                    try { _player.Play(); } catch { }
                    _fadeTimer.Start(); _isPlaying = true; _btnPlayPause.Text = "⏸ Dừng";
                }
            }
        }

        private void StopPlayback()
        {
            _fadeTimer.Stop(); _afterFadeOutAction = null;
            lock (_playerLock) { if (_player != null) try { _player.Pause(); _player.Source = null; } catch { } }
            _isPlaying = false; _btnPlayPause.Text = "▶ Phát";
        }

        private OfflineTrackItem GetSelectedTrack()
        {
            int idx = _listBox.SelectedIndex;
            if (idx < 0 || idx >= _viewTracks.Count) return null;
            return _viewTracks[idx];
        }

        private void ToggleFavoriteSelected()
        {
            var t = GetSelectedTrack(); if (t == null) return;
            var meta = _state.GetOrCreateMeta(Path.GetFileName(t.FilePath));
            meta.IsFavorite = !meta.IsFavorite;
            _state.Save();
            ApplyFilterAndRender();
            SoundFx.PlayCoin();
        }

        private void TagSelectedCategory()
        {
            var t = GetSelectedTrack(); if (t == null) return;
            var meta = _state.GetOrCreateMeta(Path.GetFileName(t.FilePath));
            meta.Category = _cboCategory.Text == "(Trống)" ? "" : _cboCategory.Text;
            _state.Save();
            ApplyFilterAndRender();
        }

        private void CreateNewPlaylist()
        {
            string name = PromptInput("Tạo Playlist mới", "Nhập tên Playlist:", "");
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (!_state.PlaylistNames.Contains(name)) { _state.PlaylistNames.Add(name); _state.Save(); RefreshPlaylistDropdown(); }
        }

        private void EditSelectedMetadata()
        {
            var t = GetSelectedTrack();
            if (t == null) { MessageBox.Show(this, "Hãy chọn 1 bài hát trong danh sách trước khi sửa!", "Chưa chọn bài", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var meta = _state.GetOrCreateMeta(Path.GetFileName(t.FilePath));
            using (var dlg = new Form { Text = "✏ Sửa thông tin bài hát", Size = new Size(420, 250), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = BgDark, ForeColor = Color.White })
            {
                var lTitle = new Label { Text = "Tên bài hát hiển thị:", Location = new Point(14, 14), Size = new Size(370, 20) };
                var tTitle = new TextBox { Text = !string.IsNullOrWhiteSpace(meta.CustomTitle) ? meta.CustomTitle : t.DisplayName, Location = new Point(14, 36), Width = 376, BackColor = BgCard, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

                var lArtist = new Label { Text = "Tên tác giả / ca sĩ:", Location = new Point(14, 70), Size = new Size(370, 20) };
                var tArtist = new TextBox { Text = meta.Artist ?? "", Location = new Point(14, 92), Width = 376, BackColor = BgCard, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

                var lCat = new Label { Text = "Thể loại:", Location = new Point(14, 126), Size = new Size(100, 20) };
                var cCat = new ComboBox { Location = new Point(14, 148), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgCard, ForeColor = Color.White };
                cCat.Items.AddRange(new object[] { "(Trống)", "Chill", "Lo-fi", "Focus", "Energy", "Khác" });
                string curCat = string.IsNullOrWhiteSpace(meta.Category) ? "(Trống)" : meta.Category;
                int ci = cCat.Items.IndexOf(curCat);
                cCat.SelectedIndex = ci >= 0 ? ci : 0;

                var ok = MakeBtn("💾 Lưu thay đổi", Color.FromArgb(16, 185, 129), 130);
                ok.Location = new Point(176, 178);
                ok.DialogResult = DialogResult.OK;
                var cancel = MakeBtn("Hủy", Color.FromArgb(71, 85, 105), 76);
                cancel.Location = new Point(314, 178);
                cancel.DialogResult = DialogResult.Cancel;

                dlg.Controls.AddRange(new Control[] { lTitle, tTitle, lArtist, tArtist, lCat, cCat, ok, cancel });
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string newTitle = (tTitle.Text ?? "").Trim();
                meta.CustomTitle = string.Equals(newTitle, t.DisplayName, StringComparison.Ordinal) ? "" : newTitle;
                meta.Artist = (tArtist.Text ?? "").Trim();
                meta.Category = cCat.Text == "(Trống)" ? "" : cCat.Text;
                _state.Save();
                ApplyFilterAndRender();
                _lblStatus.Text = "✔ Đã lưu thông tin: " + (string.IsNullOrEmpty(meta.CustomTitle) ? t.DisplayName : meta.CustomTitle) + (string.IsNullOrEmpty(meta.Artist) ? "" : (" — " + meta.Artist));
                SoundFx.PlayCoin();
            }
        }

        private void AddSelectedToPlaylist()
        {
            var t = GetSelectedTrack();
            if (t == null) { MessageBox.Show(this, "Hãy chọn 1 bài hát trước khi thêm vào Playlist!", "Chưa chọn bài", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var meta = _state.GetOrCreateMeta(Path.GetFileName(t.FilePath));

            var menu = new ContextMenuStrip
            {
                BackColor = BgCard,
                ForeColor = Color.White,
                ShowImageMargin = false
            };

            bool anyCustom = false;
            for (int i = 0; i < _state.PlaylistNames.Count; i++)
            {
                string plName = _state.PlaylistNames[i];
                if (plName == "Tất cả") continue;
                anyCustom = true;
                bool isFavSpecial = (plName == "★ Bài tủ");
                bool inPl = isFavSpecial ? meta.IsFavorite : meta.Playlists.Contains(plName);
                string captured = plName;
                var item = new ToolStripMenuItem((inPl ? "✔ " : "    ") + plName + (inPl ? "  (bấm để bỏ)" : ""))
                {
                    ForeColor = inPl ? AccentGreen : Color.White,
                    Font = new Font("Segoe UI", 9.2f, inPl ? FontStyle.Bold : FontStyle.Regular)
                };
                item.Click += delegate
                {
                    if (isFavSpecial)
                    {
                        meta.IsFavorite = !meta.IsFavorite;
                    }
                    else
                    {
                        if (meta.Playlists.Contains(captured)) meta.Playlists.Remove(captured);
                        else meta.Playlists.Add(captured);
                    }
                    _state.Save();
                    ApplyFilterAndRender();
                    _lblStatus.Text = "✔ Đã cập nhật Playlist '" + captured + "' cho: " + t.DisplayName;
                    SoundFx.PlayCoin();
                };
                menu.Items.Add(item);
            }
            if (anyCustom) menu.Items.Add(new ToolStripSeparator());

            string curPlFilter = _cboPlaylistFilter != null ? _cboPlaylistFilter.Text : "Tất cả";
            if (curPlFilter != "Tất cả")
            {
                bool isFavF = (curPlFilter == "★ Bài tủ");
                bool inCur = isFavF ? meta.IsFavorite : meta.Playlists.Contains(curPlFilter);
                if (inCur)
                {
                    var rmCur = new ToolStripMenuItem("✖ Bỏ bài khỏi '" + curPlFilter + "'")
                    {
                        ForeColor = Color.FromArgb(248, 113, 113),
                        Font = new Font("Segoe UI", 9.2f, FontStyle.Bold)
                    };
                    rmCur.Click += delegate
                    {
                        if (isFavF) meta.IsFavorite = false;
                        else meta.Playlists.Remove(curPlFilter);
                        _state.Save();
                        ApplyFilterAndRender();
                        _lblStatus.Text = "✔ Đã bỏ bài khỏi Playlist '" + curPlFilter + "'";
                        SoundFx.PlayClick();
                    };
                    menu.Items.Add(rmCur);
                    menu.Items.Add(new ToolStripSeparator());
                }
            }

            var createItem = new ToolStripMenuItem("➕ Tạo Playlist mới & thêm bài này...")
            {
                ForeColor = AccentCyan,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold)
            };
            createItem.Click += delegate
            {
                string name = PromptInput("Tạo Playlist mới", "Nhập tên Playlist mới:", "");
                if (string.IsNullOrWhiteSpace(name)) return;
                name = name.Trim();
                if (!_state.PlaylistNames.Contains(name)) _state.PlaylistNames.Add(name);
                if (!meta.Playlists.Contains(name)) meta.Playlists.Add(name);
                _state.Save();
                RefreshPlaylistDropdown();
                ApplyFilterAndRender();
                _lblStatus.Text = "✔ Đã tạo & thêm vào Playlist '" + name + "'";
                SoundFx.PlayCoin();
            };
            menu.Items.Add(createItem);

            menu.Show(_btnAddToPl, new Point(0, -menu.PreferredSize.Height - 2));
        }

        private void OpenLyricsEditor()
        {
            var t = GetSelectedTrack();
            if (t == null) { MessageBox.Show(this, "Hãy chọn 1 bài hát trước khi xem Lyrics!", "Chưa chọn bài", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var meta = _state.GetOrCreateMeta(Path.GetFileName(t.FilePath));

            if (string.IsNullOrWhiteSpace(meta.Lyrics))
            {
                try
                {
                    string baseNoExt = Path.Combine(Path.GetDirectoryName(t.FilePath) ?? "", Path.GetFileNameWithoutExtension(t.FilePath));
                    if (File.Exists(baseNoExt + ".lrc")) meta.Lyrics = File.ReadAllText(baseNoExt + ".lrc", Encoding.UTF8);
                    else if (File.Exists(baseNoExt + ".txt")) meta.Lyrics = File.ReadAllText(baseNoExt + ".txt", Encoding.UTF8);
                }
                catch { }
            }

            string displayTitle = !string.IsNullOrWhiteSpace(meta.CustomTitle) ? meta.CustomTitle : t.DisplayName;
            string initialLyrics = NormalizeLyricsLines(meta.Lyrics ?? "");
            using (var dlg = new Form { Text = "📜 Lyrics — " + displayTitle, Size = new Size(560, 520), StartPosition = FormStartPosition.CenterParent, BackColor = BgDark, ForeColor = Color.White })
            {
                var lblInfo = new Label { Dock = DockStyle.Top, Height = 28, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0), BackColor = BgCard, ForeColor = AccentCyan, Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), Text = string.IsNullOrWhiteSpace(initialLyrics) ? "Chưa có lời bài hát — bấm 'Tự tìm Lyrics online' hoặc tự dán vào bên dưới." : "Đã nạp Lyrics (lưu offline trên máy)." };
                var txt = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 18, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 10.2f), Text = initialLyrics, BorderStyle = BorderStyle.None };
                var bar = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = BgCard, Padding = new Padding(8, 7, 8, 7) };

                var btnFetch = MakeBtn("🔎 Tự tìm Lyrics online", Color.FromArgb(79, 70, 229), 186);
                btnFetch.Dock = DockStyle.Left;
                btnFetch.Click += delegate
                {
                    btnFetch.Enabled = false;
                    lblInfo.Text = "⏳ Đang tìm lời bài hát trên LRCLIB...";
                    string query = (displayTitle + " " + (meta.Artist ?? "")).Trim();
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        string found = NormalizeLyricsLines(FetchOnlineLyrics(query));
                        try
                        {
                            if (!dlg.IsDisposed && dlg.IsHandleCreated)
                                dlg.BeginInvoke((MethodInvoker)delegate
                                {
                                    btnFetch.Enabled = true;
                                    if (!string.IsNullOrWhiteSpace(found))
                                    {
                                        txt.Text = found;
                                        lblInfo.Text = "✔ Đã tìm thấy lời bài hát! Bấm '💾 Lưu Lyrics' để lưu offline.";
                                        lblInfo.ForeColor = AccentGreen;
                                    }
                                    else
                                    {
                                        lblInfo.Text = "⚠ Không tìm thấy lời online cho '" + query + "' — bạn có thể tự sửa/dán vào.";
                                        lblInfo.ForeColor = Color.FromArgb(250, 204, 21);
                                    }
                                });
                        }
                        catch { }
                    });
                };

                var btnSave = MakeBtn("💾 Lưu Lyrics", Color.FromArgb(16, 185, 129), 136);
                btnSave.Dock = DockStyle.Right;
                btnSave.Click += delegate { meta.Lyrics = NormalizeLyricsLines(txt.Text); _state.Save(); _lblStatus.Text = "✔ Đã lưu Lyrics offline cho: " + displayTitle; dlg.Close(); };

                bar.Controls.Add(btnSave);
                bar.Controls.Add(btnFetch);
                dlg.Controls.Add(txt);
                dlg.Controls.Add(lblInfo);
                dlg.Controls.Add(bar);
                dlg.ShowDialog(this);
            }
        }

        private static string NormalizeLyricsLines(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = Regex.Replace(raw, @"\r\n|\r|\n", "\r\n");
            // Ensure proper Windows line breaks even when a phrase is followed immediately by a parenthesized repeat/capitalized new line
            s = Regex.Replace(s, @"\r\n(\s*\r\n){2,}", "\r\n\r\n");
            return s.Trim();
        }

        [DataContract]
        private class LrcLibItem
        {
            [DataMember] public string plainLyrics { get; set; }
            [DataMember] public string syncedLyrics { get; set; }
        }

        private static string FetchOnlineLyrics(string query)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                string q = Regex.Replace(query ?? "", @"\b(official|music|video|audio|mv|lyrics?|vietsub|slowed|reverb|sped up|nightcore)\b", "", RegexOptions.IgnoreCase).Trim();
                q = Regex.Replace(q, @"[\[\]\(\)\|]+", " ").Trim();
                if (string.IsNullOrWhiteSpace(q)) q = query;
                string url = "https://lrclib.net/api/search?q=" + Uri.EscapeDataString(q);
                using (var wc = new WebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Headers[HttpRequestHeader.UserAgent] = "RoboGuardOLED/1.0";
                    string json = wc.DownloadString(url);
                    var ser = new DataContractJsonSerializer(typeof(List<LrcLibItem>));
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var items = (List<LrcLibItem>)ser.ReadObject(ms);
                        if (items != null)
                        {
                            for (int i = 0; i < items.Count; i++)
                            {
                                if (!string.IsNullOrWhiteSpace(items[i].plainLyrics)) return items[i].plainLyrics.Trim();
                                if (!string.IsNullOrWhiteSpace(items[i].syncedLyrics)) return items[i].syncedLyrics.Trim();
                            }
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static double ParseTimeInput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return -1;
            string s = raw.Trim();
            string[] parts = s.Split(':');
            double val;
            if (parts.Length == 1)
                return double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val) ? val : -1;
            if (parts.Length == 2)
            {
                double m, sec;
                if (double.TryParse(parts[0], out m) && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec))
                    return m * 60.0 + sec;
            }
            if (parts.Length == 3)
            {
                double h, m, sec;
                if (double.TryParse(parts[0], out h) && double.TryParse(parts[1], out m) && double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec))
                    return h * 3600.0 + m * 60.0 + sec;
            }
            return -1;
        }

        private static T AwaitWinRtTrim<T>(Windows.Foundation.IAsyncOperation<T> op)
        {
            return System.WindowsRuntimeSystemExtensions.AsTask(op).GetAwaiter().GetResult();
        }

        private static bool TrimWithWindowsNative(string inputPath, string outputPath, double startSec, double endSec, out string errorMsg)
        {
            errorMsg = "";
            try
            {
                StorageFile srcFile = AwaitWinRtTrim(StorageFile.GetFileFromPathAsync(inputPath));
                string outDir = Path.GetDirectoryName(outputPath);
                string outName = Path.GetFileName(outputPath);
                StorageFolder dstFolder = AwaitWinRtTrim(StorageFolder.GetFolderFromPathAsync(outDir));
                StorageFile dstFile = AwaitWinRtTrim(dstFolder.CreateFileAsync(outName, CreationCollisionOption.ReplaceExisting));

                MediaEncodingProfile profile = MediaEncodingProfile.CreateM4a(AudioEncodingQuality.High);
                var transcoder = new MediaTranscoder
                {
                    TrimStartTime = TimeSpan.FromSeconds(Math.Max(0, startSec)),
                    TrimStopTime = TimeSpan.FromSeconds(Math.Max(startSec + 0.5, endSec))
                };

                PrepareTranscodeResult prep = AwaitWinRtTrim(transcoder.PrepareFileTranscodeAsync(srcFile, dstFile, profile));
                if (!prep.CanTranscode)
                {
                    errorMsg = "Không thể cắt định dạng này: " + prep.FailureReason;
                    return false;
                }
                var task = System.WindowsRuntimeSystemExtensions.AsTask(prep.TranscodeAsync());
                task.GetAwaiter().GetResult();
                return File.Exists(outputPath) && new FileInfo(outputPath).Length > 1024;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        private void TrimSelectedTrack()
        {
            var t = GetSelectedTrack();
            if (t == null) { MessageBox.Show(this, "Hãy chọn 1 bài hát trước khi cắt!", "Chưa chọn bài", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            double curDur = 0;
            lock (_playerLock)
            {
                try { if (_player != null && _player.PlaybackSession != null) curDur = _player.PlaybackSession.NaturalDuration.TotalSeconds; } catch { }
            }
            string defEnd = curDur > 5 ? FormatSec(Math.Min(curDur, 60)) : "01:00";

            double startSec = 0, endSec = 60;
            using (var dlg = new Form { Text = "✂ Cắt nhạc (Windows Native — không cần ffmpeg)", Size = new Size(400, 210), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = BgDark, ForeColor = Color.White })
            {
                var lInfo = new Label { Text = "Bài: " + t.DisplayName + (curDur > 1 ? (" (" + FormatSec(curDur) + ")") : ""), Location = new Point(14, 12), Size = new Size(358, 22), ForeColor = AccentCyan, AutoEllipsis = true };
                var lS = new Label { Text = "Bắt đầu (mm:ss hoặc giây):", Location = new Point(14, 44), Size = new Size(190, 20) };
                var txtS = new TextBox { Text = "00:00", Location = new Point(214, 42), Width = 152, BackColor = BgCard, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var lE = new Label { Text = "Kết thúc (mm:ss hoặc giây):", Location = new Point(14, 78), Size = new Size(190, 20) };
                var txtE = new TextBox { Text = defEnd, Location = new Point(214, 76), Width = 152, BackColor = BgCard, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var ok = MakeBtn("✂ Cắt & Lưu bản mới", Color.FromArgb(16, 185, 129), 156);
                ok.Location = new Point(122, 120);
                ok.DialogResult = DialogResult.OK;
                var cancel = MakeBtn("Hủy", Color.FromArgb(71, 85, 105), 76);
                cancel.Location = new Point(290, 120);
                cancel.DialogResult = DialogResult.Cancel;
                dlg.Controls.AddRange(new Control[] { lInfo, lS, txtS, lE, txtE, ok, cancel });
                dlg.AcceptButton = ok; dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                startSec = ParseTimeInput(txtS.Text);
                endSec = ParseTimeInput(txtE.Text);
                if (startSec < 0 || endSec <= startSec + 0.5)
                {
                    MessageBox.Show(this, "Mốc thời gian không hợp lệ! Thời điểm kết thúc phải lớn hơn bắt đầu ít nhất 1 giây.", "Lỗi mốc cắt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            string baseName = OfflineMusicLibrary.CleanTrackTitle(Path.GetFileNameWithoutExtension(t.FilePath));
            string outPath = Path.Combine(OfflineMusicLibrary.GetLibraryDir(), string.Format("{0} ({1}-{2}).m4a", baseName, FormatSec(startSec).Replace(":", "."), FormatSec(endSec).Replace(":", ".")));
            _lblStatus.Text = "✂ Đang cắt nhạc native Windows (không làm đơ giao diện)...";

            ThreadPool.QueueUserWorkItem(delegate
            {
                string err = "";
                bool ok = TrimWithWindowsNative(t.FilePath, outPath, startSec, endSec, out err);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (ok)
                            {
                                ReloadList();
                                _lblStatus.Text = "✔ Đã cắt thành công: " + Path.GetFileName(outPath);
                                SoundFx.PlayCoin();
                            }
                            else
                            {
                                _lblStatus.Text = "⚠ Lỗi cắt nhạc: " + err;
                                MessageBox.Show(this, "Không cắt được bài hát:\n" + err, "Lỗi cắt nhạc", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        });
                }
                catch { }
            });
        }

        private void ImportLocalAudioFile()
        {
            using (var ofd = new OpenFileDialog { Title = "Chọn file nhạc trên máy", Filter = "Audio Files|*.mp3;*.m4a;*.wav;*.ogg;*.webm;*.flac|All Files|*.*", Multiselect = true })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                string dir = OfflineMusicLibrary.GetLibraryDir();
                foreach (string src in ofd.FileNames) try { File.Copy(src, Path.Combine(dir, Path.GetFileName(src)), true); } catch { }
                ReloadList(); SoundFx.PlayCoin();
            }
        }

        private void DeleteSelectedTrack()
        {
            var t = GetSelectedTrack(); if (t == null) return;
            if (MessageBox.Show(this, "Xóa bài '" + t.DisplayName + "' khỏi Kho?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            if (_currentIndex >= 0 && _currentIndex < _viewTracks.Count && _viewTracks[_currentIndex].FilePath == t.FilePath) StopPlayback();
            try { File.Delete(t.FilePath); } catch { }
            _currentIndex = -1; ReloadList();
        }

        private void DownloadQueryIntoLibrary()
        {
            string q = (_txtQuickAdd.Text ?? "").Trim();
            YouTubeTrackInfo cur = (!string.IsNullOrEmpty(q) || _getCurrentYtTrack == null) ? null : _getCurrentYtTrack();
            if (cur == null && string.IsNullOrEmpty(q)) { _txtQuickAdd.Focus(); return; }
            _btnAddFromYt.Enabled = false;
            _lblStatus.Text = "⬇ Đang tìm và tải vào Kho Offline...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                YouTubeTrackInfo target = cur;
                string err = ""; bool ok = false;
                try
                {
                    if (target == null) { var found = YouTubeMusicHost.SearchTracks(q, 3); if (found != null && found.Count > 0) target = found[0]; }
                    if (target != null)
                        ok = OfflineMusicLibrary.SaveTrackToLibrary(target, delegate(string msg) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { _lblStatus.Text = msg; }); } catch { } }, out err);
                }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate
                    {
                        _btnAddFromYt.Enabled = true;
                        if (ok) { _txtQuickAdd.Clear(); ReloadList(); SoundFx.PlayCoin(); }
                        else { _lblStatus.Text = "⚠ Lỗi tải: " + err; SoundFx.PlayMiss(); }
                    });
                }
                catch { }
            });
        }

        private string PromptInput(string title, string label, string defVal)
        {
            using (var f = new Form { Text = title, Size = new Size(340, 148), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = BgDark, ForeColor = Color.White })
            {
                var l = new Label { Text = label, Location = new Point(12, 12), Size = new Size(300, 20) };
                var t = new TextBox { Text = defVal, Location = new Point(12, 36), Width = 300, BackColor = BgCard, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var ok = MakeBtn("OK", Color.FromArgb(16, 185, 129), 80); ok.Location = new Point(150, 70); ok.DialogResult = DialogResult.OK;
                var cancel = MakeBtn("Hủy", Color.FromArgb(71, 85, 105), 76); cancel.Location = new Point(236, 70); cancel.DialogResult = DialogResult.Cancel;
                f.Controls.AddRange(new Control[] { l, t, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
                return f.ShowDialog(this) == DialogResult.OK ? t.Text : null;
            }
        }

        private static Button MakeBtn(string text, Color bg, int w)
        {
            var b = new Button { Text = text, Width = w, Height = 30, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 0, 4, 0), UseMnemonic = false };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
