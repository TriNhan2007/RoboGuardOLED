using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Globalization;
using Windows.Media.SpeechRecognition;

namespace RoboGuardOLED
{
    public class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly RecoveryData _recovery;
        private readonly ScreenInspector _inspector;
        private readonly ContentDetector _detector;
        private readonly RobotVoice _voice;
        private readonly object _configLock = new object();
        private readonly Random _rng = new Random();

        private Thread _workerThread;
        private Thread _wakeListenerThread;
        private EventWaitHandle _wakeEvent;
        private volatile bool _isRunning = true;
        private volatile bool _allowExit = false;
        private volatile bool _isSystemSuspended = false;
        private volatile bool _isSessionLocked = false;
        private int _staticStreak = 0;
        private DateTime _cooldownUntilUtc = DateTime.MinValue;
        private DateTime _pausedUntilUtc = DateTime.MinValue;
        private System.Windows.Forms.Timer _pauseCountdownTimer;
        private readonly object _boundsLock = new object();
        private readonly List<Rectangle> _cachedOwnBounds = new List<Rectangle>();
        private IntPtr _lastOcrHwnd = IntPtr.Zero;
        private string _lastOcrTitle = "";
        private DateTime _lastOcrRunUtc = DateTime.MinValue;
        private int _usageSaveTicks = 0;
        private readonly List<int> _speechBag = new List<int>();
        private int _speechBagIdx = 0;
        private bool _drawerOpen = false;

        private System.Windows.Forms.Timer _motivationTimer;
        private bool _motivationPausedByChat = false;
        private bool _motivationDueDuringChat = false;
        private int _motivationRemainingMsBeforePause = 45000;
        private DateTime _nextMotivationDueUtc = DateTime.UtcNow.AddMilliseconds(15000);
        private System.Windows.Forms.Timer _stageExteriorTimer;
        private readonly Stopwatch _stageClock = Stopwatch.StartNew();
        private OledCircleCloseButton _btnMainPermanentExit;
        private int _stageExteriorTick = 0;
        private string _lastQuestsSig = "";
        private string _lastShopSig = "";
        private NotifyIcon _trayIcon;

        private Panel _pnlTopSpeech;
        private Label _lblTopSpeech;
        private Panel _pnlOledStage;
        private OledRobotControl _mainOled;
        private OledGameControl _oledGame;
        private Panel _pnlDrawer;
        private TabControl _tabs;
        private TabPage _shopTabPage;
        private TabPage _chatTabPage;
        private Button _btnChat;
        private Button _btnShop;
        private Button _btnPlayGame;
        private Button _btnCuteAnimals;
        private Button _btnSleepToggle;
        private Button _btnMuteSpeech;
        private Button _btnGear;
        private Button _btnCloseDrawer;
        private Panel _pnlControlsBar;
        private FlowLayoutPanel _flowTopButtons;
        private ToolStripMenuItem _traySleepMenuItem;
        private ContextMenuStrip _gameMenu;

        private UnicodeRichTextBox _rtbChatLog;
        private TextBox _txtChatInput;
        private Label _lblAttachment;
        private Button _btnSendChat;
        private Button _btnImgChat;
        private Button _btnCamChat;
        private Button _btnMicChat;
        private Button _btnMuteChat;
        private Button _btnAiKey;
        private volatile bool _micListening = false;
        private volatile bool _micWavRecording = false;
        private volatile bool _awaitingAiReply = false;
        private System.Windows.Forms.Timer _micElapsedTimer;
        private DateTime _micRecStartedUtc = DateTime.MinValue;
        private Button _btnLangToggle;
        private ComboBox _cboLangChars;
        private Label _lblCharsHdr;
        private Label _lblVoiceProf;
        private Button _btnTestVoiceChars;
        private Button _btnMotivateChars;
        private Label _lblShopDailyHdr;
        private Label _lblShopInvHdr;
        private Label _lblSendWays;
        private YouTubeMusicHost _ytMusicHost;
        private Panel _pnlMusicBar;
        private TextBox _txtMusicSearch;
        private Button _btnYtPlay;
        private Button _btnYtPrev;
        private Button _btnYtToggle;
        private Button _btnYtNext;
        private Button _btnYtStop;
        private Button _btnYtDownload;
        private Button _btnYtLibrary;
        private OfflineMusicLibraryForm _offlineMusicForm;
        private OledPaintToolbarForm _paintToolbarForm;
        private PlannerStoreData _plannerStore;
        private Button _btnNoExit24h;
        private Button _btnGuardToggle;
        private Button _btnGuideSpotlight;
        private Button _btnVersionDrop;
        private Button _btnToolsMore;
        private Button _btnHabits;
        private Label _lblYtNowPlaying;
        private volatile bool _ytSearching = false;
        private HabitReminderService _habitService;
        private readonly List<HabitReminderPopupForm> _openHabitPopups = new List<HabitReminderPopupForm>();
        private AiAttachment _pendingAttachment;
        private readonly List<ChatTurn> _chatHistory = new List<ChatTurn>();

        private Label _lblStreakMain;
        private Label _lblCoinsTop;
        private Label _lblAuraTop;
        private Label _lblRankXp;
        private Panel _pnlExpBar;
        private Panel _pnlQuestsList;
        private MonsterBattleControl _bossControl;
        private ComboBox _cboMood;
        private ComboBox _cboTrigger;
        private TextBox _txtJournalNote;
        private Panel _pnlCalendar;

        private Label _lblShopWallet;
        private TableLayoutPanel _flowDailyShop;
        private FlowLayoutPanel _flowOwnedGear;

        private Panel[] _charCards;
        private Label[] _charBadges;
        private int _selectedCharUi = 0;
        private ComboBox _cboVoiceProfile;

        private readonly AppUsageTracker _usageTracker = new AppUsageTracker();
        private List<PersistedChatItem> _persistedChat = new List<PersistedChatItem>();
        private List<VoiceTaskItem> _voiceTasks = new List<VoiceTaskItem>();
        private FileSystemWatcher _downloadsWatcher;
        private System.Windows.Forms.Timer _pomodoroTimer;
        private System.Windows.Forms.Timer _wellnessTimer;
        private int _pomodoroSecondsLeft = 0;
        private int _pomodoroTotalMinutes = 25;
        private int _pomodoroBreakMinutes = 5;
        private bool _pomodoroIsBreakPhase = false;
        private bool _pomodoroAutoBreak = true;
        private string _pomodoroGoalText = "";
        private FocusStatsData _focusStats = FocusStatsData.Load();
        private int _motivationCount = 0;
        private int _workStreakTicks = 0;
        private bool _floatingBuddyHiddenByUser = false;
        private bool _lastPowerOnline = true;
        private DateTime _lastLowBatWarnUtc = DateTime.MinValue;
        private DateTime _lastDownloadsWarnUtc = DateTime.MinValue;
        private string _lastHolidayCheckDate = "";

        private Label _lblTelemetryApp;
        private Label _lblTelemetryScan;
        private Label _lblTelemetryEngines;
        private Label _lblTelemetryBlocked;
        private Label _lblUsageAnalytics;
        private Label _lblTriggerAnalytics;
        private Label _lblAchievements;
        private ListView _lvIncidents;

        private CheckBox _chkOcr;
        private CheckBox _chkUrl;
        private CheckBox _chkVisual;
        private ComboBox _cboImgSensitivity;
        private NumericUpDown _numVisualCorr;
        private NumericUpDown _numVisualStandalone;
        private CheckBox _chkAllMonitors;
        private CheckBox _chkBlockSocial;
        private CheckBox _chkWaitEnter;
        private CheckBox _chkAutoClose;
        private CheckBox _chkAltF4;
        private CheckBox _chkOverlay;
        private CheckBox _chkVoice;
        private CheckBox _chkRandomMotivation;
        private CheckBox _chkStartup;
        private CheckBox _chkHighRisk;
        private NumericUpDown _numRiskStartH;
        private NumericUpDown _numRiskEndH;
        private CheckBox _chkSafeSearch;
        private CheckBox _chkEye20;
        private CheckBox _chkHydration;
        private ComboBox _cboSfxStyle;
        private ComboBox _cboProfile;
        private Button _btnPomodoro;
        private Button _btnFocusSound;
        private Button _btnAutoMix;
        private Label _lblMusicVolPct;
        private OledVolumeSlider _musicVolSlider;
        private Label _lblMusicMenuVol;
        private OledVolumeSlider _musicMenuSlider;
        private Button _btnFloatingOled;
        private ToolStripMenuItem _trayFloatingMenuItem;
        private Button _btnSocratic;
        private Button _btnSnipChat;
        private Button _btnQrChat;
        private Button _btnExpandChat;
        private Panel _chatRightBtnCol;
        private Panel _chatInputBar;
        private bool _chatExpandedMode = false;
        private SplitContainer _chatSplit;
        private Button _btnQuizChat;
        private Button _btnClearChat;
        private Button _btnEod;
        private Button _btnAchTasks;
        private Button _btnExport;
        private Button _btnImport;
        private Button _btnSaveSettings;
        private Button _btnSaveJournal;
        private Button _btnViewJournal;
        private Button _btnSlipJournal;
        private Label _lblQuestsHdr;
        private Label _lblJournalHdr;
        private Label _lblCalLegend;
        private Label _lblDrawerTitle;
        private Label _lblShortcutsGuide;
        private ContextMenuStrip _musicMenu;
        private TabPage _journeyPage;
        private TabPage _charsPage;
        private TabPage _settingsPage;
        private TabPage _keywordsPage;
        private NumericUpDown _numInterval;
        private volatile IntPtr _lastExternalHwnd = IntPtr.Zero;
        private bool _hotkeysRegistered = false;
        private TextBox _txtPin;

        private ListBox _lstKeywords;
        private TextBox _txtNewKeyword;
        private ListBox _lstWhitelist;
        private TextBox _txtNewWhitelist;

        private OledAlertForm _currentAlertForm;
        private OledBuddyForm _buddyForm;
        private CuteAnimalForm _currentAnimalForm;
        private CameraGameServer _cameraGameServer;

        private static readonly Color BgHousing = Color.FromArgb(14, 17, 24);
        private static readonly Color BgPanel = Color.FromArgb(22, 27, 38);
        private static readonly Color BgInput = Color.FromArgb(33, 41, 56);
        private static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        private static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
        private static readonly Color AccentCyan = Color.FromArgb(0, 184, 212);
        private static readonly Color AccentGreen = Color.FromArgb(16, 185, 129);
        private static readonly Color AccentRed = Color.FromArgb(220, 38, 38);
        private static readonly Color AccentPurple = Color.FromArgb(124, 58, 237);

        public MainForm(bool startMinimized)
        {
            _config = AppConfig.Load();
            _recovery = RecoveryData.Load();
            _persistedChat = ChatHistoryStore.Load();
            _voiceTasks = TaskListStore.Load();
            _lastPowerOnline = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online;
            SoundFx.Enabled = _config.EnableSfx;
            SoundFx.StyleMode = _config.SfxStyle;
            SoundFx.SetVolumePercent(_config.AudioVolumePercent, false);
            FocusSoundEngine.SetMasterVolume(_config.AudioVolumePercent);
            FocusSoundEngine.SetMusicVolume(_config.MusicVolumePercent);
            _inspector = new ScreenInspector();
            _detector = new ContentDetector();
            _voice = new RobotVoice();
            _voice.SetVolume(_config.AudioVolumePercent);
            _voice.SetPreferredLanguage(_config.PreferredLanguage);
            _voice.SpeakingStateChanged += OnVoiceSpeakingChanged;
            _voice.ChatSpeechCompleted += OnVoiceChatSpeechCompleted;
            _cameraGameServer = new CameraGameServer();
            CameraGameServer.SyncAssetsToLocalAppDataIfAvailable();
            _cameraGameServer.RewardReceived += OnCameraGameRewardReceived;
            _cameraGameServer.CaptureReceived += OnMeetCameraCaptureReceived;
            _ytMusicHost = new YouTubeMusicHost();
            _ytMusicHost.SetVolumePercent(_config.MusicVolumePercent);
            _ytMusicHost.PlaybackStateChanged += OnYtMusicStateChanged;
            _ytMusicHost.DownloadRequested += OnYtDownloadRequested;
            _ytMusicHost.SaveToLibraryRequested += OnYtSaveToLibraryRequested;
            _habitService = HabitReminderService.Load();
            _plannerStore = PlannerStoreData.Load();
            SystemEvents.SessionEnding += OnSessionEnding;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;

            // Check heartbeat lock before resetting clean_exit flag, then attach Guardian immediately (<200ms)
            bool restartedAfterAbnormalKill = CheckAndResetHeartbeatLocks();
            SpawnInstantGuardian();

            InitializeUi();
            InitializeTray();
            LoadConfigToUi();
            LoadRecoveryToUi();
            LoadExistingIncidents();
            UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
            SyncFloatingWidget();
            InitRandomMotivationScheduler();

            _pauseCountdownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _pauseCountdownTimer.Tick += OnPauseCountdownTick;
            DateTime bootNowUtc = DateTime.UtcNow;
            _recovery.TryCompleteExpiredSleep(bootNowUtc);
            _recovery.TryClearExpiredSleepLock(bootNowUtc);
            _recovery.TryClearExpiredGameLock(bootNowUtc);
            if (_recovery.IsSleepingAt(bootNowUtc))
            {
                _pausedUntilUtc = _recovery.GetSleepUntilUtc();
                _pauseCountdownTimer.Start();
            }
            else if (_recovery.IsSleepLockedAt(bootNowUtc))
            {
                _pauseCountdownTimer.Start();
            }
            RefreshSleepCycleUi();
            RefreshGameLockUi();

            _pomodoroTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _pomodoroTimer.Tick += OnPomodoroTick;

            _wellnessTimer = new System.Windows.Forms.Timer { Interval = 60000 };
            _wellnessTimer.Tick += OnWellnessMinuteTick;
            _wellnessTimer.Start();

            StartDownloadsWatcher();
            CheckSpecialDayGreeting();

            // Auto-register Windows startup to launch BOTH main OLED + Floating OLED on boot cleanly
            SetStartupEnabled(true);
            if (_chkStartup != null) _chkStartup.Checked = IsStartupEnabled();

            if (restartedAfterAbnormalKill)
            {
                string penMsg = "⚠ Phát hiện vừa bị tắt ngang (End Task)! Đã tự bật lại ngay (-50 Gold & lùi 1 ngày Hào quang).";
                UpdateTopSpeechBanner(penMsg, AccentRed);
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.ShowSpeechBubble(penMsg, AccentRed, 150);
                SpeakVoiceClip(VoiceClip.AlertBlock, penMsg);
                RecordIncident(new IncidentRecord
                {
                    Timestamp = DateTime.Now,
                    AppName = "Taskmgr",
                    WindowTitle = "Tắt ngang bất thường",
                    DetectionSource = "Giám sát Heartbeat",
                    ReasonMasked = "End Task",
                    ActionTaken = "Tự mở lại ngay (-50 Gold, -1 ngày Hào quang)"
                });
            }
            else
            {
                PlayTimeAwareGreeting();
            }

            StartMonitorThread();
            StartWakeListenerThread();

            FocusSoundEngine.AutoMixTrackChanged += delegate(FocusSoundKind kind)
            {
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            string l; lock (_configLock) { l = _config.PreferredLanguage ?? "vi"; }
                            UpdateMusicButtonText(l);
                            UpdateTopSpeechBanner("Auto-Mix ♫ " + AppL10n.GetFocusSoundLabel(l, kind), AccentCyan);
                        });
                    }
                }
                catch { }
            };
            VisibleChanged += delegate { UpdateGlobalHotkeysState(); RefreshCachedOwnBounds(); SyncStageTimerState(); };
            SizeChanged += delegate
            {
                UpdateGlobalHotkeysState();
                RefreshCachedOwnBounds();
                SyncStageTimerState();
            };
            Deactivate += delegate { NativeMethods.SetChatMouseVanishSuppressed(false); };
            Move += delegate { RefreshCachedOwnBounds(); };
            Shown += delegate { RefreshCachedOwnBounds(); SyncStageTimerState(); };
        }

        public static int PickRandomMotivationDelayMs(Random rng)
        {
            return rng.Next(45000, 60001);
        }

        private class RobotSpeechStyle
        {
            public OledMood Mood;
            public Color AccentColor;
            public VoiceClip Clip;
            public string Caption;
        }

        private RobotSpeechStyle NextExpressiveSpeech()
        {
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            bool night = DateTime.Now.Hour >= 22 || DateTime.Now.Hour < 5;
            string[] caps = AppL10n.GetMotivationDeck(lang, _recovery.GetCurrentCleanDays(), _recovery.BlockedAttemptsCount, night);
            var deck = new RobotSpeechStyle[]
            {
                new RobotSpeechStyle { Mood = OledMood.CoolSunglasses, AccentColor = Color.FromArgb(0, 240, 255), Clip = VoiceClip.Mot1, Caption = caps[0] },
                new RobotSpeechStyle { Mood = OledMood.SparkleStar, AccentColor = Color.FromArgb(250, 204, 21), Clip = VoiceClip.StreakUp, Caption = caps[1] },
                new RobotSpeechStyle { Mood = OledMood.LoveHeart, AccentColor = Color.FromArgb(244, 114, 182), Clip = VoiceClip.Mot2, Caption = caps[2] },
                new RobotSpeechStyle { Mood = OledMood.DeterminedFire, AccentColor = Color.FromArgb(251, 146, 60), Clip = VoiceClip.Mot4, Caption = caps[3] },
                new RobotSpeechStyle { Mood = OledMood.ChillCalm, AccentColor = Color.FromArgb(52, 211, 153), Clip = VoiceClip.Safe2, Caption = caps[4] },
                new RobotSpeechStyle { Mood = OledMood.WinkLeft, AccentColor = Color.FromArgb(167, 139, 250), Clip = VoiceClip.Mot3, Caption = caps[5] },
                new RobotSpeechStyle { Mood = OledMood.CheeringJoy, AccentColor = Color.FromArgb(56, 189, 248), Clip = VoiceClip.GameWin, Caption = caps[6] },
                new RobotSpeechStyle { Mood = OledMood.CuriousTilt, AccentColor = Color.FromArgb(163, 230, 53), Clip = VoiceClip.Mot5, Caption = caps[7] },
                new RobotSpeechStyle { Mood = OledMood.HappyWink, AccentColor = Color.FromArgb(248, 113, 113), Clip = VoiceClip.CheckinOk, Caption = caps[8] },
                new RobotSpeechStyle { Mood = OledMood.Scanning, AccentColor = Color.FromArgb(45, 212, 191), Clip = night ? VoiceClip.NightCare : VoiceClip.Safe1, Caption = caps[9] }
            };

            if (_speechBag.Count != deck.Length || _speechBagIdx >= _speechBag.Count)
            {
                int prevLast = _speechBag.Count > 0 ? _speechBag[_speechBag.Count - 1] : -1;
                _speechBag.Clear();
                for (int i = 0; i < deck.Length; i++) _speechBag.Add(i);
                for (int i = _speechBag.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    int tmp = _speechBag[i]; _speechBag[i] = _speechBag[j]; _speechBag[j] = tmp;
                }
                if (_speechBag.Count > 1 && _speechBag[0] == prevLast)
                {
                    int tmp = _speechBag[0]; _speechBag[0] = _speechBag[_speechBag.Count - 1]; _speechBag[_speechBag.Count - 1] = tmp;
                }
                _speechBagIdx = 0;
            }

            int pickIndex = _speechBag[_speechBagIdx++];
            return deck[pickIndex];
        }

        private void InitRandomMotivationScheduler()
        {
            _motivationTimer = new System.Windows.Forms.Timer();
            _motivationTimer.Tick += OnMotivationTimerTick;
            ScheduleNextMotivationTick(15000);
            _motivationTimer.Start();
        }

        private void ScheduleNextMotivationTick(int delayMs)
        {
            if (_motivationTimer == null) return;
            int clamped = Math.Max(1000, delayMs);
            _motivationTimer.Interval = clamped;
            _nextMotivationDueUtc = DateTime.UtcNow.AddMilliseconds(clamped);
        }

        private void PauseMotivationForAiSpeech()
        {
            if (_motivationTimer == null || IsDisposed) return;
            if (!_motivationPausedByChat)
            {
                int rem = (int)(_nextMotivationDueUtc - DateTime.UtcNow).TotalMilliseconds;
                if (rem <= 0)
                    _motivationDueDuringChat = true;
                else
                    _motivationRemainingMsBeforePause = Math.Max(3000, rem);
                _motivationPausedByChat = true;
            }
            _motivationTimer.Stop();
        }

        private void SpeakChatReplyAndPauseMotivation(string replyText, RobotCharacter ch, VoiceProfile vp, VoiceClip fallbackClip, string lang)
        {
            if (_voice == null) return;
            PauseMotivationForAiSpeech();
            _voice.SpeakChatReplyAsync(replyText, ch, vp, fallbackClip, lang);
        }

        private bool IsSilenceLockedForMicOrAi()
        {
            return _micWavRecording || _micListening || _awaitingAiReply || (_voice != null && _voice.IsChatReplySpeaking);
        }

        private void SilenceOledForRecording()
        {
            PauseMotivationForAiSpeech();
            if (_voice != null) _voice.StopImmediate();
            if (_mainOled != null && !_mainOled.IsDisposed)
            {
                _mainOled.IsSpeaking = false;
                _mainOled.Mood = OledMood.CuriousTilt;
                _mainOled.SpeechCaption = "";
            }
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.SetSpeaking(false);
                _buddyForm.SetMood(OledMood.CuriousTilt);
                _buddyForm.ClearSpeechBubble();
            }
        }

        private void OnVoiceChatSpeechCompleted()
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed || _voice == null || IsSilenceLockedForMicOrAi()) return;
                    if (_motivationPausedByChat)
                    {
                        _motivationPausedByChat = false;
                        if (_motivationTimer != null)
                        {
                            if (_motivationDueDuringChat)
                            {
                                _motivationDueDuringChat = false;
                                ScheduleNextMotivationTick(2500);
                            }
                            else
                            {
                                int resumeMs = Math.Max(3000, Math.Min(60000, _motivationRemainingMsBeforePause));
                                ScheduleNextMotivationTick(resumeMs);
                            }
                            _motivationTimer.Start();
                        }
                    }
                });
            }
            catch { }
        }

        private void OnMotivationTimerTick(object sender, EventArgs e)
        {
            if (IsSilenceLockedForMicOrAi())
            {
                _motivationDueDuringChat = true;
                _motivationPausedByChat = true;
                if (_motivationTimer != null) _motivationTimer.Stop();
                return;
            }

            ScheduleNextMotivationTick(PickRandomMotivationDelayMs(_rng));

            bool enabled, motOn, muted;
            lock (_configLock)
            {
                enabled = _config.MonitoringEnabled;
                motOn = _config.EnableRandomMotivation;
                muted = _config.RobotMuted;
            }
            if (!enabled || !motOn || muted || _isSystemSuspended || DateTime.UtcNow < _pausedUntilUtc) return;
            if (_oledGame != null && _oledGame.Visible) return;

            TriggerSpontaneousMotivation();
        }

        private void TriggerSpontaneousMotivation()
        {
            if (IsSilenceLockedForMicOrAi()) return;
            bool muted;
            lock (_configLock) { muted = _config.RobotMuted; }
            if (muted) return;
            _motivationCount++;

            string langNow, nameNow;
            bool hasKey;
            lock (_configLock)
            {
                langNow = AppL10n.NormalizeCode(_config.PreferredLanguage);
                nameNow = _config.UserDisplayName ?? "";
                hasKey = !string.IsNullOrWhiteSpace(_config.GeminiApiKey);
            }
            bool night = DateTime.Now.Hour >= 22 || DateTime.Now.Hour < 5;

            // Every 3rd spontaneous moment, blend in a deeply tender real-friend message!
            RobotSpeechStyle style = NextExpressiveSpeech();
            if (_motivationCount % 3 == 0)
            {
                string[] warmDeck = AppL10n.GetWarmFriendMessages(langNow, nameNow, _recovery.GetCurrentCleanDays(), night);
                style.Caption = warmDeck[_rng.Next(warmDeck.Length)];
                style.Mood = OledMood.LoveHeart;
                style.AccentColor = Color.FromArgb(244, 114, 182);
            }

            // Every 5th spontaneous moment with Gemini API Key, lazily fetch a personalized warm message in background
            if (hasKey && _motivationCount % 5 == 0)
            {
                AppConfig snap;
                lock (_configLock)
                {
                    snap = new AppConfig
                    {
                        GeminiApiKey = _config.GeminiApiKey,
                        UserDisplayName = _config.UserDisplayName,
                        PreferredLanguage = _config.PreferredLanguage,
                        SelectedCharacter = _config.SelectedCharacter,
                        BackupAiProvider = _config.BackupAiProvider,
                        BackupAiApiKey = _config.BackupAiApiKey
                    };
                }
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string aiLine = RobotChatEngine.TryFetchWarmCompanionMessage(snap, _recovery);
                    if (!string.IsNullOrWhiteSpace(aiLine))
                    {
                        try
                        {
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((MethodInvoker)delegate
                                {
                                    if (IsSilenceLockedForMicOrAi()) return;
                                    _mainOled.ShowExpression(OledMood.LoveHeart, Color.FromArgb(244, 114, 182), 200);
                                    if (_buddyForm != null && !_buddyForm.IsDisposed)
                                    {
                                        _buddyForm.ShowExpression(OledMood.LoveHeart, Color.FromArgb(244, 114, 182), 200);
                                        _buddyForm.ShowSpeechBubble(aiLine, Color.FromArgb(244, 114, 182), 140);
                                    }
                                    UpdateTopSpeechBanner(aiLine, Color.FromArgb(244, 114, 182));
                                });
                            }
                        }
                        catch { }
                    }
                });
            }

            _mainOled.ShowExpression(style.Mood, style.AccentColor, 220);
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.ShowExpression(style.Mood, style.AccentColor, 220);
                _buddyForm.ShowSpeechBubble(style.Caption, style.AccentColor, 130);
            }
            UpdateTopSpeechBanner(style.Caption, style.AccentColor);

            SpeakVoiceClip(style.Clip, style.Caption);

            if (!Visible && _trayIcon != null)
            {
                _trayIcon.ShowBalloonTip(3500, "Lời nhắn từ RoboGuard OLED", style.Caption, ToolTipIcon.Info);
            }
        }

        private void UpdateTopSpeechBanner(string caption, Color accentColor)
        {
            if (_lblTopSpeech == null || _pnlTopSpeech == null || IsDisposed) return;
            bool muted;
            lock (_configLock) { muted = _config.RobotMuted; }
            string txt = caption ?? "";
            if (muted && !txt.StartsWith("[Im lặng]", StringComparison.Ordinal) && !txt.StartsWith("[Silent]", StringComparison.Ordinal) && !txt.StartsWith("⚠", StringComparison.Ordinal))
                return;
            _lblTopSpeech.Text = "» " + txt;
            _lblTopSpeech.ForeColor = accentColor;
            AdjustTopSpeechHeight();
            _pnlTopSpeech.Invalidate();
        }

        private void AdjustTopSpeechHeight()
        {
            if (_lblTopSpeech == null || _pnlTopSpeech == null || IsDisposed) return;
            int availW = Math.Max(260, ClientSize.Width - 40);
            Size sz = TextRenderer.MeasureText(_lblTopSpeech.Text ?? "", _lblTopSpeech.Font,
                new Size(availW, 200), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int targetH = Math.Max(44, Math.Min(92, sz.Height + 18));
            if (_pnlTopSpeech.Height != targetH) _pnlTopSpeech.Height = targetH;
        }

        private void PlayTimeAwareGreeting()
        {
            if (IsSilenceLockedForMicOrAi()) return;
            bool muted;
            string lang;
            lock (_configLock) { muted = _config.RobotMuted; lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            if (muted)
            {
                UpdateTopSpeechBanner(lang == "en" ? "[Silent / Muted]" : "[Mute / Im lặng]", TextMuted);
                return;
            }
            int hour = DateTime.Now.Hour;
            var today = _recovery.GetOrCreateTodayEntry();
            string msg;
            VoiceClip clip;
            if (hour >= 22 || hour < 5)
            {
                clip = VoiceClip.NightCare;
                msg = lang == "vi" ? "Khuya rồi đó bạn ơi! Nghỉ ngơi sớm để giữ sức nhé!" : AppL10n.GetLocalizedVoiceClipText(lang, clip);
            }
            else if (hour >= 5 && hour <= 10 && !today.CheckedIn)
            {
                clip = VoiceClip.Morning;
                msg = lang == "vi" ? "Chào buổi sáng! Cố lên — bắt đầu ngày mới thật tập trung nào!" : AppL10n.GetLocalizedVoiceClipText(lang, clip);
            }
            else
            {
                clip = VoiceClip.Welcome;
                msg = lang == "vi" ? "Cố lên bạn ơi! Mình luôn đồng hành cùng bạn 24/7!" : AppL10n.GetLocalizedVoiceClipText(lang, clip);
            }
            bool sleepingBoot = _recovery.IsSleepingAt(DateTime.UtcNow);
            if (sleepingBoot)
            {
                TimeSpan sRem = _recovery.GetSleepRemaining(DateTime.UtcNow);
                string sMsg = string.Format("😴 Đang ngủ tạm — tự bật bảo vệ sau {0:00}:{1:00}", (int)Math.Max(0, sRem.TotalMinutes), Math.Max(0, sRem.Seconds));
                _mainOled.Mood = OledMood.Sleeping;
                UpdateTopSpeechBanner(sMsg, Color.FromArgb(251, 191, 36));
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Sleeping);
                    _buddyForm.ShowSpeechBubble(sMsg, Color.FromArgb(251, 191, 36), 110);
                }
                return;
            }
            UpdateTopSpeechBanner(msg, Color.FromArgb(0, 240, 255));
            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(0, 240, 255), 110);
            SpeakVoiceClip(clip, msg);
        }

        private void InitializeUi()
        {
            Text = "RoboGuard OLED - Người bạn đồng hành (Kéo góc để phóng to/thu nhỏ)";
            Size = new Size(790, 480);
            MinimumSize = new Size(640, 370);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgHousing;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            Icon = CreateOledTrayIcon(true);

            _pnlOledStage = new Panel
            {
                Dock = DockStyle.Fill, BackColor = BgHousing, Padding = new Padding(58, 36, 58, 12)
            };
            try
            {
                typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(_pnlOledStage, true, null);
            }
            catch { }
            _pnlOledStage.Paint += delegate(object s, PaintEventArgs e)
            {
                if (_mainOled != null && _mainOled.Visible)
                {
                    OledExteriorDecorator.PaintExterior(
                        e.Graphics, _mainOled.Bounds, (float)_stageClock.Elapsed.TotalSeconds,
                        _recovery.AuraDay, _recovery.EquippedAccessoryId, false);
                }
            };
            _stageExteriorTimer = new System.Windows.Forms.Timer { Interval = 22 };
            _stageExteriorTimer.Tick += delegate
            {
                if (!Visible || WindowState == FormWindowState.Minimized) return;
                bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
                bool activeFocus = (Form.ActiveForm == this);
                int desired = activeFocus ? (onBattery ? 32 : 20) : (onBattery ? 160 : 95);
                if (_stageExteriorTimer.Interval != desired) _stageExteriorTimer.Interval = desired;
                if (_mainOled != null && _mainOled.Visible && (_recovery.AuraDay > 0 || !string.IsNullOrEmpty(_recovery.EquippedAccessoryId)))
                {
                    _stageExteriorTick++;
                    _pnlOledStage.Invalidate(false);
                }
            };
            _stageExteriorTimer.Start();

            _mainOled = new OledRobotControl
            {
                Dock = DockStyle.Fill, Character = _config.GetCharacter(), Mood = OledMood.Guarding, ShowCaptionInsideOled = true
            };
            _mainOled.Click += delegate { SoundFx.PlayClick(); InteractWithRobot(); };
            _pnlOledStage.Controls.Add(_mainOled);

            _btnMainPermanentExit = new OledCircleCloseButton
            {
                Name = "btnMainPermanentExit",
                Location = new Point(12, 10),
                Size = new Size(26, 26),
                CircleBackColor = Color.FromArgb(220, 38, 38),
                CircleHoverColor = Color.FromArgb(239, 68, 68),
                CircleDownColor = Color.FromArgb(153, 27, 27),
                CircleBorderColor = Color.FromArgb(254, 202, 202),
                CrossColor = Color.White,
                TabStop = false
            };
            _btnMainPermanentExit.Click += delegate
            {
                SoundFx.PlayClick();
                ExecutePaidPermanentExit();
            };
            var mainExitTip = new ToolTip();
            mainExitTip.SetToolTip(_btnMainPermanentExit, "Thoát hẳn RoboGuard (Xác nhận bỏ cuộc • Lùi 1 ngày đỏ, mất Gold & khóa Cửa hàng hôm nay)");
            _pnlOledStage.Controls.Add(_btnMainPermanentExit);
            _btnMainPermanentExit.BringToFront();

            _oledGame = new OledGameControl { Dock = DockStyle.Fill, Visible = false };
            _oledGame.ChallengeGameFinished += OnChallengeGameFinished;
            _oledGame.CancelRequested += CloseOledActivity;
            _pnlOledStage.Controls.Add(_oledGame);

            _gameMenu = new ContextMenuStrip();
            _gameMenu.Items.Add("🎮 Chọn trò chơi (5 phút • Khóa 30p sau khi chơi)...", null, delegate { OpenGameChooserUi(); });

            _pnlControlsBar = new Panel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 48), BackColor = BgHousing, Padding = new Padding(10, 6, 10, 6)
            };
            _flowTopButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight, WrapContents = true, BackColor = BgHousing
            };

            _btnChat = CreateFlatButton("Chat Robot", Color.FromArgb(14, 165, 233), 86, 34);
            _btnChat.Margin = new Padding(0, 3, 5, 3);
            _btnChat.Click += delegate
            {
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                if (_txtChatInput != null && !_txtChatInput.IsDisposed) _txtChatInput.Focus();
            };
            _flowTopButtons.Controls.Add(_btnChat);

            _btnShop = CreateFlatButton("Cửa hàng", Color.FromArgb(217, 119, 6), 78, 34);
            _btnShop.Margin = new Padding(0, 2, 4, 2);
            _btnShop.Click += delegate
            {
                SetDrawerOpen(true);
                if (_shopTabPage != null) _tabs.SelectedTab = _shopTabPage;
                SoundFx.PlayCoin();
            };
            _flowTopButtons.Controls.Add(_btnShop);

            _btnPlayGame = CreateFlatButton("Trò chơi", AccentPurple, 82, 34);
            _btnPlayGame.Margin = new Padding(0, 2, 4, 2);
            _btnPlayGame.Click += delegate { OpenGameChooserUi(); };
            _flowTopButtons.Controls.Add(_btnPlayGame);

            _btnCuteAnimals = CreateFlatButton("Động vật", Color.FromArgb(219, 39, 119), 76, 34);
            _btnCuteAnimals.Margin = new Padding(0, 2, 4, 2);
            _btnCuteAnimals.Click += delegate { OpenCuteAnimalsUi(); };
            _flowTopButtons.Controls.Add(_btnCuteAnimals);

            _btnSleepToggle = CreateFlatButton("Ngủ 5p", Color.FromArgb(180, 83, 9), 90, 34);
            _btnSleepToggle.Margin = new Padding(0, 2, 4, 2);
            _btnSleepToggle.Click += delegate { ToggleSleep5MinFromUi(); };
            _flowTopButtons.Controls.Add(_btnSleepToggle);

            _btnMuteSpeech = CreateFlatButton("Im lặng", Color.FromArgb(51, 65, 85), 74, 34);
            _btnMuteSpeech.Margin = new Padding(0, 2, 4, 2);
            _btnMuteSpeech.Click += delegate { ToggleRobotMuted(); };
            _flowTopButtons.Controls.Add(_btnMuteSpeech);

            _btnFloatingOled = CreateFlatButton("Ẩn OLED", Color.FromArgb(30, 58, 138), 84, 34);
            _btnFloatingOled.Margin = new Padding(0, 2, 4, 2);
            _btnFloatingOled.Click += delegate { ToggleFloatingOledVisibilityFromUi(); };
            _flowTopButtons.Controls.Add(_btnFloatingOled);

            _btnLangToggle = CreateFlatButton("🌐 VI ▾", Color.FromArgb(30, 64, 110), 80, 34);
            _btnLangToggle.Margin = new Padding(0, 2, 4, 2);
            _btnLangToggle.Click += delegate { ShowLanguageDropdownMenu(); };
            _flowTopButtons.Controls.Add(_btnLangToggle);

            _btnHabits = CreateFlatButton(_habitService != null ? _habitService.GetWaterSummaryText() : "💧 0/8", Color.FromArgb(14, 116, 144), 68, 34);
            _btnHabits.Margin = new Padding(0, 2, 4, 2);
            _btnHabits.Click += delegate { OpenHabitDashboard(); };
            _flowTopButtons.Controls.Add(_btnHabits);

            _btnGear = CreateFlatButton("Nhật ký RPG", AccentCyan, 96, 34);
            _btnGear.Margin = new Padding(0, 2, 4, 2);
            _btnGear.Click += OnToggleDrawerClick;
            _flowTopButtons.Controls.Add(_btnGear);

            _btnNoExit24h = CreateFlatButton("Bỏ thoát (1 ngày)", Color.FromArgb(37, 99, 235), 118, 34);
            _btnNoExit24h.Margin = new Padding(0, 2, 4, 2);
            _btnNoExit24h.Click += delegate { ActivateNoExit24hFromUi(); };
            _flowTopButtons.Controls.Add(_btnNoExit24h);

            _btnGuardToggle = CreateFlatButton("Canh gác: BẬT", Color.FromArgb(16, 185, 129), 104, 34);
            _btnGuardToggle.Margin = new Padding(0, 2, 4, 2);
            _btnGuardToggle.Click += delegate { ToggleGuardMonitoringFromUi(); };
            _flowTopButtons.Controls.Add(_btnGuardToggle);

            _btnGuideSpotlight = CreateFlatButton("Hướng dẫn", Color.FromArgb(71, 85, 105), 82, 34);
            _btnGuideSpotlight.Margin = new Padding(0, 2, 4, 2);
            _btnGuideSpotlight.Click += delegate { ShowSpotlightTutorial(); };
            _flowTopButtons.Controls.Add(_btnGuideSpotlight);

            _btnVersionDrop = CreateFlatButton("v" + RpgCatalog.LatestVersion + " ▾", Color.FromArgb(30, 64, 110), 68, 34);
            _btnVersionDrop.Margin = new Padding(0, 2, 4, 2);
            _btnVersionDrop.Click += delegate { ShowVersionDropdownMenu(); };
            _flowTopButtons.Controls.Add(_btnVersionDrop);

            _btnToolsMore = CreateFlatButton("Tiện ích ▾", Color.FromArgb(126, 34, 206), 84, 34);
            _btnToolsMore.Margin = new Padding(0, 2, 0, 2);
            _btnToolsMore.Click += delegate { ShowToolsMoreDropdown(); };
            _flowTopButtons.Controls.Add(_btnToolsMore);

            _pnlControlsBar.Controls.Add(_flowTopButtons);

            _pnlDrawer = new Panel { Dock = DockStyle.Fill, Visible = false, BackColor = BgHousing, Padding = new Padding(12, 2, 12, 10) };
            var pnlDrawerBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(18, 24, 36), Padding = new Padding(10, 3, 4, 3) };
            _lblDrawerTitle = new Label
            {
                Text = "BẢNG ĐIỀU KHIỂN, RPG & CHAT VỚI ROBOT",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            pnlDrawerBar.Controls.Add(_lblDrawerTitle);
            _btnCloseDrawer = CreateFlatButton("✕ Đóng", Color.FromArgb(185, 28, 28), 94, 26);
            _btnCloseDrawer.Dock = DockStyle.Right;
            _btnCloseDrawer.Click += delegate { SetDrawerOpen(false); };
            pnlDrawerBar.Controls.Add(_btnCloseDrawer);

            _tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                DrawMode = TabDrawMode.OwnerDrawFixed,
                SizeMode = TabSizeMode.Fixed,
                ItemSize = new Size(124, 30),
                Padding = new Point(4, 4)
            };
            _tabs.DrawItem += OnDrawDarkTab;
            _tabs.Selecting += delegate(object s, TabControlCancelEventArgs ev)
            {
                // Settings tab is now UNLOCKED for free customization (per user request v22.12.26)
                SoundFx.PlayClick();
            };
            _tabs.SelectedIndexChanged += delegate
            {
                SoundFx.PlayClick();
                if (_tabs.SelectedTab == _shopTabPage) LoadShopToUi();
                if (_tabs.SelectedTab == _chatTabPage)
                    NativeMethods.SetChatMouseVanishSuppressed(true);
                else
                    NativeMethods.SetChatMouseVanishSuppressed(false);
            };
            _journeyPage = BuildJourneyTab();
            _chatTabPage = BuildChatTab();
            _shopTabPage = BuildShopTab();
            _charsPage = BuildCharactersTab();
            _settingsPage = BuildSettingsTab();
            _keywordsPage = BuildKeywordsTab();
            _tabs.TabPages.Add(_journeyPage);
            _tabs.TabPages.Add(_chatTabPage);
            _tabs.TabPages.Add(_shopTabPage);
            _tabs.TabPages.Add(_charsPage);
            _tabs.TabPages.Add(_settingsPage);
            _tabs.TabPages.Add(_keywordsPage);
            _pnlDrawer.Controls.Add(_tabs);
            _pnlDrawer.Controls.Add(pnlDrawerBar);

            _pnlTopSpeech = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.FromArgb(16, 22, 34), Padding = new Padding(16, 6, 16, 6) };
            _lblTopSpeech = new Label
            {
                Text = "💬 Cố lên bạn ơi! Tiếp tục giữ vững nhịp tập trung hôm nay nhé!",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 240, 255),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };
            _pnlTopSpeech.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(70, _lblTopSpeech.ForeColor), 1.5f))
                    e.Graphics.DrawLine(pen, 14, _pnlTopSpeech.Height - 1, _pnlTopSpeech.Width - 14, _pnlTopSpeech.Height - 1);
            };
            _pnlTopSpeech.Controls.Add(_lblTopSpeech);

            _pnlMusicBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Color.FromArgb(12, 18, 30),
                Padding = new Padding(12, 4, 12, 3)
            };
            _pnlMusicBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var p = new Pen(Color.FromArgb(55, 0, 240, 255), 1f))
                    pe.Graphics.DrawLine(p, 12, _pnlMusicBar.Height - 1, _pnlMusicBar.Width - 12, _pnlMusicBar.Height - 1);
            };
            var pnlMusicTopRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.Transparent
            };
            var lblYtIcon = new Label
            {
                Text = "🎵 YouTube:",
                ForeColor = AccentCyan,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Dock = DockStyle.Left,
                Width = 78,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _txtMusicSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(22, 30, 46),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.0f)
            };
            _txtMusicSearch.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    ke.SuppressKeyPress = true;
                    SearchAndPlayYouTubeMusic();
                }
            };
            var musicBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(6, 1, 0, 0),
                BackColor = Color.Transparent
            };
            _btnYtPlay = CreateFlatButton("▶ Phát", Color.FromArgb(16, 185, 129), 62, 26);
            _btnYtPlay.Margin = new Padding(0, 0, 3, 0);
            _btnYtPlay.Click += delegate { SearchAndPlayYouTubeMusic(); };
            _btnYtPrev = CreateFlatButton("⏮", BgInput, 30, 26);
            _btnYtPrev.Width = 30;
            _btnYtPrev.Margin = new Padding(0, 0, 2, 0);
            _btnYtPrev.Click += delegate { if (_ytMusicHost != null) _ytMusicHost.SendControlCommand("PREV"); };
            _btnYtToggle = CreateFlatButton("⏯", BgInput, 30, 26);
            _btnYtToggle.Width = 30;
            _btnYtToggle.Margin = new Padding(0, 0, 2, 0);
            _btnYtToggle.Click += delegate
            {
                if (_ytMusicHost != null)
                    _ytMusicHost.SendControlCommand(_ytMusicHost.IsPlaying ? "PAUSE" : "PLAY");
            };
            _btnYtNext = CreateFlatButton("⏭", BgInput, 30, 26);
            _btnYtNext.Width = 30;
            _btnYtNext.Margin = new Padding(0, 0, 2, 0);
            _btnYtNext.Click += delegate { if (_ytMusicHost != null) _ytMusicHost.SendControlCommand("NEXT"); };
            _btnYtStop = CreateFlatButton("⏹", Color.FromArgb(153, 27, 27), 30, 26);
            _btnYtStop.Width = 30;
            _btnYtStop.Margin = new Padding(0, 0, 3, 0);
            _btnYtStop.Click += delegate { if (_ytMusicHost != null) _ytMusicHost.SendControlCommand("STOP"); };
            _btnYtDownload = CreateFlatButton("⬇ Tải", Color.FromArgb(14, 116, 144), 56, 26);
            _btnYtDownload.Margin = new Padding(0, 0, 3, 0);
            _btnYtDownload.Click += delegate { DownloadCurrentYouTubeSong(); };
            _btnYtLibrary = CreateFlatButton("🎵 Kho nhạc", Color.FromArgb(126, 34, 206), 92, 26);
            _btnYtLibrary.Margin = new Padding(0, 0, 0, 0);
            _btnYtLibrary.Click += delegate { OpenOfflineMusicLibrary(); };
            musicBtns.Controls.Add(_btnYtPlay);
            musicBtns.Controls.Add(_btnYtPrev);
            musicBtns.Controls.Add(_btnYtToggle);
            musicBtns.Controls.Add(_btnYtNext);
            musicBtns.Controls.Add(_btnYtStop);
            musicBtns.Controls.Add(_btnYtDownload);
            musicBtns.Controls.Add(_btnYtLibrary);

            pnlMusicTopRow.Controls.Add(_txtMusicSearch);
            pnlMusicTopRow.Controls.Add(musicBtns);
            pnlMusicTopRow.Controls.Add(lblYtIcon);

            _lblYtNowPlaying = new Label
            {
                Text = "Nhập tên bài hát rồi nhấn Enter để tự phát nhạc • Bấm 🎵 Kho nhạc để nghe offline",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(2, 0, 0, 0),
                UseMnemonic = false
            };
            _pnlMusicBar.Controls.Add(_lblYtNowPlaying);
            _pnlMusicBar.Controls.Add(pnlMusicTopRow);

            Controls.Add(_pnlDrawer);
            Controls.Add(_pnlMusicBar);
            Controls.Add(_pnlControlsBar);
            Controls.Add(_pnlOledStage);
            Controls.Add(_pnlTopSpeech);
            SizeChanged += delegate { UpdateResponsiveLayout(); };
        }

        private void OnDrawDarkTab(object sender, DrawItemEventArgs e)
        {
            TabPage page = _tabs.TabPages[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Color.FromArgb(20, 32, 48) : Color.FromArgb(14, 17, 24);
            Color fg = selected ? Color.FromArgb(0, 240, 255) : TextMuted;
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
            if (selected)
                using (var accentLine = new SolidBrush(Color.FromArgb(0, 240, 255)))
                    e.Graphics.FillRectangle(accentLine, e.Bounds.X + 4, e.Bounds.Bottom - 3, e.Bounds.Width - 8, 3);
            using (var f = new Font("Segoe UI", 8.8f, selected ? FontStyle.Bold : FontStyle.Regular))
            using (var txtBr = new SolidBrush(fg))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                e.Graphics.DrawString(page.Text, f, txtBr, e.Bounds, sf);
        }

        private TabPage BuildJourneyTab()
        {
            var page = new TabPage("Nhật ký & RPG") { BackColor = BgHousing, ForeColor = TextPrimary, AutoScroll = true, Padding = new Padding(8) };

            // Top RPG Hero Panel (Rank, Streak, Gold, Aura Day + Labeled EXP Bar, zero clutter underneath!)
            var pnlHero = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = BgPanel, Padding = new Padding(12, 8, 12, 8) };
            pnlHero.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var p = new Pen(Color.FromArgb(45, 65, 95), 1.5f))
                    e.Graphics.DrawRectangle(p, 0, 0, pnlHero.Width - 1, pnlHero.Height - 1);
            };

            var heroTop = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 4, RowCount = 1, BackColor = BgPanel };
            heroTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            heroTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f));
            heroTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            heroTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));

            _lblRankXp = new Label { Text = "Cấp 0 • Tân Binh Khởi Đầu", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(250, 204, 21), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            _lblStreakMain = new Label { Text = "🔥 Chuỗi sạch: 0 ngày", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(0, 240, 255), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
            _lblCoinsTop = new Label { Text = "💰 Tiền: 0 Gold", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(251, 191, 36), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false };
            _lblAuraTop = new Label { Text = "🌟 Hào quang: Ngày 0/365", Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), ForeColor = Color.FromArgb(52, 211, 153), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false };

            heroTop.Controls.Add(_lblRankXp, 0, 0);
            heroTop.Controls.Add(_lblStreakMain, 1, 0);
            heroTop.Controls.Add(_lblCoinsTop, 2, 0);
            heroTop.Controls.Add(_lblAuraTop, 3, 0);

            _pnlExpBar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Color.FromArgb(10, 14, 22) };
            _pnlExpBar.Paint += OnPaintExpBar;

            pnlHero.Controls.Add(_pnlExpBar);
            pnlHero.Controls.Add(heroTop);

            // Middle 3-column RPG layout: Scrollable Real Quests | Animated Monster Boss | Emotion Journal
            var midGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 278, ColumnCount = 3, RowCount = 1, BackColor = BgHousing, Padding = new Padding(0, 8, 0, 8) };
            midGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            midGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            midGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));

            var pnlQuests = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(8, 8, 8, 8) };
            _lblQuestsHdr = new Label { Text = "⚔ Nhiệm vụ Thực Tế Hôm Nay", Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), ForeColor = AccentGreen, Dock = DockStyle.Top, Height = 24, UseMnemonic = false };
            pnlQuests.Controls.Add(_lblQuestsHdr);
            _pnlQuestsList = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, AutoScroll = true, Padding = new Padding(0, 4, 4, 0) };
            pnlQuests.Controls.Add(_pnlQuestsList);
            _pnlQuestsList.BringToFront();
            midGrid.Controls.Add(pnlQuests, 0, 0);

            _bossControl = new MonsterBattleControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
            midGrid.Controls.Add(_bossControl, 1, 0);

            var pnlJournal = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, Margin = new Padding(0), Padding = new Padding(10) };
            _lblJournalHdr = new Label { Text = "📖 Nhật ký cảm xúc & Tác nhân", Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), ForeColor = Color.FromArgb(167, 139, 250), Dock = DockStyle.Top, Height = 24, UseMnemonic = false };
            pnlJournal.Controls.Add(_lblJournalHdr);

            var comboRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 2, RowCount = 1, BackColor = BgPanel };
            comboRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            comboRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _cboMood = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary, Margin = new Padding(0, 2, 4, 2) };
            _cboMood.Items.AddRange(new object[] { "Tốt / Tỉnh táo", "Bình thường", "Căng thẳng", "Buồn chán", "Cô đơn", "Mệt / Mất ngủ" });
            _cboTrigger = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary, Margin = new Padding(4, 2, 0, 2) };
            _cboTrigger.Items.AddRange(new object[] { "Không có", "Thức khuya", "Áp lực học/làm", "Lướt MXH", "Ở một mình" });
            comboRow.Controls.Add(_cboMood, 0, 0);
            comboRow.Controls.Add(_cboTrigger, 1, 0);

            var btnBar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 36, ColumnCount = 3, RowCount = 1, BackColor = BgPanel };
            btnBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            btnBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            btnBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            _btnSaveJournal = CreateFlatButton("💾 Lưu", AccentCyan, 68, 30);
            _btnSaveJournal.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _btnSaveJournal.Padding = new Padding(0);
            _btnSaveJournal.Dock = DockStyle.Fill;
            _btnSaveJournal.Margin = new Padding(0, 4, 2, 0);
            _btnSaveJournal.Click += delegate
            {
                _recovery.SaveJournalNoteToday(_cboMood.Text, _cboTrigger.Text, _txtJournalNote.Text.Trim());
                LoadRecoveryToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                _mainOled.TriggerBurst(AccentCyan, 12);
                SpeakVoiceClip(VoiceClip.QuestDone, "Đã lưu nhật ký hôm nay! (Hoàn thành nhiệm vụ thực tế để nhận XP & Gold)");
            };
            _btnViewJournal = CreateFlatButton("📚 Xem lại", Color.FromArgb(124, 58, 237), 82, 30);
            _btnViewJournal.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _btnViewJournal.Padding = new Padding(0);
            _btnViewJournal.Dock = DockStyle.Fill;
            _btnViewJournal.Margin = new Padding(1, 4, 1, 0);
            _btnViewJournal.Click += delegate { OpenJournalHistoryDialog(null); };

            _btnSlipJournal = CreateFlatButton("🔄 Lỡ trượt", Color.FromArgb(146, 64, 14), 84, 30);
            _btnSlipJournal.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            _btnSlipJournal.Padding = new Padding(0);
            _btnSlipJournal.Dock = DockStyle.Fill;
            _btnSlipJournal.Margin = new Padding(2, 4, 0, 0);
            _btnSlipJournal.Click += OnSlipResetClick;
            btnBar.Controls.Add(_btnSaveJournal, 0, 0);
            btnBar.Controls.Add(_btnViewJournal, 1, 0);
            btnBar.Controls.Add(_btnSlipJournal, 2, 0);

            _txtJournalNote = new TextBox { Dock = DockStyle.Fill, Multiline = true, BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            var noteWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 4), BackColor = BgPanel };
            noteWrap.Controls.Add(_txtJournalNote);

            pnlJournal.Controls.Add(noteWrap);
            pnlJournal.Controls.Add(btnBar);
            pnlJournal.Controls.Add(comboRow);
            comboRow.BringToFront();
            noteWrap.BringToFront();

            midGrid.Controls.Add(pnlJournal, 2, 0);

            var pnlCalWrap = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = BgPanel, Padding = new Padding(12, 6, 12, 6) };
            _lblCalLegend = new Label { Text = "Lịch 28 ngày (Click ô ngày để xem lại nhật ký • Xanh = Sạch • Vàng = Trượt chân):", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f), Dock = DockStyle.Top, Height = 20, UseMnemonic = false };
            pnlCalWrap.Controls.Add(_lblCalLegend);
            _pnlCalendar = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, Cursor = Cursors.Hand };
            _pnlCalendar.Paint += OnPaintCalendar;
            _pnlCalendar.MouseClick += delegate(object s, MouseEventArgs me)
            {
                int idx = me.X / 28;
                if (idx >= 0 && idx < 28)
                {
                    string dk = DateTime.Now.Date.AddDays(-(27 - idx)).ToString("yyyy-MM-dd");
                    OpenJournalHistoryDialog(dk);
                }
            };
            pnlCalWrap.Controls.Add(_pnlCalendar);
            _pnlCalendar.BringToFront();

            var pnlToolsRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 72, BackColor = BgHousing, Padding = new Padding(0, 6, 0, 2), FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
            _btnPomodoro = CreateFlatButton("Pomodoro 25p", Color.FromArgb(234, 88, 12), 114, 30);
            _btnPomodoro.Margin = new Padding(0, 2, 5, 2);
            _btnPomodoro.Click += delegate { TogglePomodoro25(); };

            _musicMenu = new ContextMenuStrip { BackColor = Color.FromArgb(14, 20, 34), ForeColor = TextPrimary };
            _btnFocusSound = CreateFlatButton("Nhạc: Tắt ▾", Color.FromArgb(51, 65, 85), 146, 30);
            _btnFocusSound.Margin = new Padding(0, 2, 5, 2);
            _btnFocusSound.Click += delegate { ShowFocusMusicMenu(); };

            _btnAutoMix = CreateFlatButton("Trộn tự động: Tắt", Color.FromArgb(30, 41, 59), 124, 30);
            _btnAutoMix.Margin = new Padding(0, 2, 5, 2);
            _btnAutoMix.Click += delegate { ToggleFocusAutoMixUi(); };

            var pnlMusicVol = new Panel
            {
                Size = new Size(150, 30),
                Margin = new Padding(0, 2, 5, 2),
                BackColor = Color.FromArgb(18, 28, 46)
            };
            pnlMusicVol.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var pen = new Pen(Color.FromArgb(51, 78, 104), 1f))
                    pe.Graphics.DrawRectangle(pen, 0, 0, pnlMusicVol.Width - 1, pnlMusicVol.Height - 1);
            };
            _lblMusicVolPct = new Label
            {
                Location = new Point(5, 6),
                Size = new Size(58, 18),
                ForeColor = Color.FromArgb(125, 249, 255),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold),
                Text = string.Format("♫ {0}%", _config != null ? _config.MusicVolumePercent : 75),
                UseMnemonic = false
            };
            _musicVolSlider = new OledVolumeSlider
            {
                Location = new Point(64, 3),
                Size = new Size(82, 24),
                BackColor = Color.FromArgb(18, 28, 46),
                Value = _config != null ? _config.MusicVolumePercent : 75
            };
            _musicVolSlider.ValueChanged += delegate(int val, bool finalCommit) { OnMusicVolumeChanged(val, finalCommit); };
            pnlMusicVol.Controls.Add(_lblMusicVolPct);
            pnlMusicVol.Controls.Add(_musicVolSlider);

            _btnEod = CreateFlatButton("Tóm tắt cuối ngày AI", AccentPurple, 142, 30);
            _btnEod.Margin = new Padding(0, 2, 5, 2);
            _btnEod.Click += delegate { OnEndOfDaySummaryClick(); };

            _btnAchTasks = CreateFlatButton("Thành tựu & Việc", Color.FromArgb(14, 116, 144), 132, 30);
            _btnAchTasks.Margin = new Padding(0, 2, 5, 2);
            _btnAchTasks.Click += delegate { OnShowAchievementsAndTasksClick(); };

            _btnExport = CreateFlatButton("Sao lưu", Color.FromArgb(21, 128, 61), 76, 30);
            _btnExport.Margin = new Padding(0, 2, 5, 2);
            _btnExport.Click += delegate { OnExportRecoveryClick(); };

            _btnImport = CreateFlatButton("Khôi phục", Color.FromArgb(71, 85, 105), 82, 30);
            _btnImport.Margin = new Padding(0, 2, 0, 2);
            _btnImport.Click += delegate { OnImportRecoveryClick(); };

            pnlToolsRow.Controls.Add(_btnPomodoro);
            // Volume slider removed from main screen per user request
            pnlToolsRow.Controls.Add(_btnEod);
            pnlToolsRow.Controls.Add(_btnAchTasks);
            pnlToolsRow.Controls.Add(_btnExport);
            pnlToolsRow.Controls.Add(_btnImport);

            _lblAchievements = new Label
            {
                Text = "Huy hiệu: Chưa mở khóa huy hiệu nào — tiếp tục chuỗi sạch và Pomodoro nhé!",
                Dock = DockStyle.Top, Height = 22, ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), UseMnemonic = false
            };

            page.Controls.Add(_lblAchievements);
            page.Controls.Add(pnlToolsRow);
            page.Controls.Add(pnlCalWrap);
            page.Controls.Add(midGrid);
            page.Controls.Add(pnlHero);
            pnlHero.SendToBack();
            pnlCalWrap.BringToFront();
            pnlToolsRow.BringToFront();
            _lblAchievements.BringToFront();

            return page;
        }

        private void OnPaintExpBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = _pnlExpBar.Width;
            int h = _pnlExpBar.Height;
            if (w <= 10 || h <= 6) return;

            int level, curIn, needIn;
            _recovery.GetExpBarProgress(out level, out curIn, out needIn);
            float pct = Math.Max(0f, Math.Min(1f, (float)curIn / needIn));

            using (var bg = new SolidBrush(Color.FromArgb(14, 20, 32)))
            using (var pen = new Pen(Color.FromArgb(65, 0, 240, 255), 1.5f))
            {
                g.FillRectangle(bg, 0, 0, w, h);
                int fillW = (int)(w * pct);
                if (fillW > 2)
                {
                    using (var fill = new LinearGradientBrush(new Point(0, 0), new Point(w, 0), Color.FromArgb(0, 200, 255), Color.FromArgb(167, 139, 250)))
                        g.FillRectangle(fill, 1, 1, Math.Max(2, fillW - 2), h - 2);
                }
                g.DrawRectangle(pen, 0, 0, w - 1, h - 1);
            }

            string langBar;
            lock (_configLock) { langBar = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            string barLabel = string.Format(AppL10n.Pick(langBar,
                "THANH KINH NGHIỆM (EXP Cấp {0}):  {1} / {2} XP  (Tổng: {3} XP)",
                "EXPERIENCE BAR (EXP Lv {0}):  {1} / {2} XP  (Total: {3} XP)",
                "经验值进度条 (EXP 等级 {0}):  {1} / {2} XP  (总计: {3} XP)",
                "経験値バー (EXP Lv {0}): {1} / {2} XP (合計: {3} XP)",
                "경험치 바 (EXP Lv {0}): {1} / {2} XP (총: {3} XP)",
                "ERFAHRUNGSBALKEN (EXP Lv {0}): {1} / {2} XP (Gesamt: {3} XP)",
                "BARRE D'EXPÉRIENCE (Niv {0}) : {1} / {2} XP (Total : {3} XP)",
                "BARRA DE EXPERIENCIA (Nv {0}): {1} / {2} XP (Total: {3} XP)"), level, curIn, needIn, _recovery.Xp);
            using (var f = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (var tb = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(barLabel, f, tb, new RectangleF(0, 0, w, h), sf);
        }

        private TabPage BuildShopTab()
        {
            var page = new TabPage("Cửa hàng") { BackColor = BgHousing, ForeColor = TextPrimary, AutoScroll = true, Padding = new Padding(10) };

            var header = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = BgPanel, Padding = new Padding(12, 6, 12, 6) };
            _lblShopWallet = new Label { Text = "💰 Vàng hiện có: 0 Gold  |  🌟 Hào quang: Ngày 0/365  |  👑 Phụ kiện: Chưa đeo", ForeColor = Color.FromArgb(250, 204, 21), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            var btnGachaHist = CreateFlatButton("📜 LS Gacha", BgInput, 96, 28);
            btnGachaHist.Dock = DockStyle.Right;
            btnGachaHist.Click += delegate
            {
                string hist = (_recovery.GachaHistory != null && _recovery.GachaHistory.Count > 0)
                    ? string.Join("\n", _recovery.GachaHistory.ToArray())
                    : "(Chưa có lịch sử quay Gacha nào)";
                MessageBox.Show(this, RpgCatalog.GachaRatesSummary + "\n\n" + hist, "📜 Lịch sử & Tỷ lệ Gacha", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            var btnGacha = CreateFlatButton("🎲 Gacha 500💰", Color.FromArgb(147, 51, 234), 126, 28);
            btnGacha.Dock = DockStyle.Right;
            btnGacha.Click += delegate { OnRollGachaClick(); };
            var btnUnequip = CreateFlatButton("Gỡ phụ kiện", BgInput, 110, 28);
            btnUnequip.Dock = DockStyle.Right;
            btnUnequip.Click += delegate
            {
                _recovery.EquipOwnedAccessory("");
                LoadShopToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
            };
            header.Controls.Add(_lblShopWallet);
            header.Controls.Add(btnUnequip);
            header.Controls.Add(btnGachaHist);
            header.Controls.Add(btnGacha);

            _lblShopDailyHdr = new Label { Text = "🎁 CỬA HÀNG HÔM NAY (8 Ô • Đủ bậc Common → Null + Huy hiệu đeo OLED nổi):", Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), ForeColor = AccentCyan, Dock = DockStyle.Top, Height = 26, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false };
            _flowDailyShop = new TableLayoutPanel
            {
                Dock = DockStyle.Top, Height = 336, ColumnCount = 4, RowCount = 2,
                BackColor = BgHousing, Padding = new Padding(0, 4, 0, 4)
            };
            for (int c = 0; c < 4; c++) _flowDailyShop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            for (int r = 0; r < 2; r++) _flowDailyShop.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            _lblShopInvHdr = new Label { Text = "🎒 KHO PHỤ KIỆN & HUY HIỆU ĐÃ SỞ HỮU (Cuộn xuống để xem & bấm để đeo lên OLED nổi):", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = AccentGreen, Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.BottomLeft, UseMnemonic = false };
            _flowOwnedGear = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                BackColor = BgPanel,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 145),
                WrapContents = true,
                Padding = new Padding(8)
            };
            var shopSpacer = new Panel { Dock = DockStyle.Top, Height = 16, BackColor = BgHousing };

            page.Controls.Add(shopSpacer);
            page.Controls.Add(_flowOwnedGear);
            page.Controls.Add(_lblShopInvHdr);
            page.Controls.Add(_flowDailyShop);
            page.Controls.Add(_lblShopDailyHdr);
            page.Controls.Add(header);

            return page;
        }

        private void LoadShopToUi()
        {
            if (_flowDailyShop == null || _flowOwnedGear == null) return;

            string langShop;
            lock (_configLock) { langShop = AppL10n.NormalizeCode(_config.PreferredLanguage); }

            RpgShopItem eq = RpgCatalog.FindItemById(_recovery.EquippedAccessoryId);
            AuraVisualSpec aura = RpgCatalog.GetAuraForDay(_recovery.AuraDay, langShop);
            bool shopLockedToday = _recovery.IsShopLockedToday(DateTime.Now);
            if (shopLockedToday)
            {
                _lblShopWallet.Text = AppL10n.Pick(langShop,
                    "🔒 CỬA HÀNG BỊ KHÓA HÔM NAY (do bạn đã thoát hẳn bỏ cuộc) — Ngày mai mở lại sẽ mua được đồ!",
                    "🔒 SHOP LOCKED TODAY (due to permanent exit quit) — Come back tomorrow!",
                    "🔒 商店今日已锁定（由于主动彻底退出）— 明天再回来购买吧！",
                    "🔒 本日のショップはロック中（強制終了ペナルティ）— 明日また利用できます！",
                    "🔒 오늘 상점이 잠겼습니다 (종료 페널티) — 내일 다시 열립니다!",
                    "🔒 SHOP HEUTE GESPERRT (wegen Beenden-Strafe) — Komm morgen wieder!",
                    "🔒 BOUTIQUE VERROUILLÉE AUJOURD'HUI (pénalité) — Reviens demain !",
                    "🔒 TIENDA BLOQUEADA HOY (penalización) — ¡Vuelve mañana!");
                _lblShopWallet.ForeColor = Color.FromArgb(251, 113, 133);
            }
            else
            {
                string autoEquip = AppL10n.Pick(langShop, "(Tự động theo Hào quang)", "(Auto by Aura)", "（按光环自动搭配）", "（オーラ自動）", "(오라 자동)", "(Auto per Aura)", "(Auto selon Aura)", "(Auto por Aura)");
                string eqName = eq != null ? RpgCatalog.GetShopItemName(eq, langShop) : autoEquip;
                _lblShopWallet.Text = string.Format(AppL10n.Pick(langShop,
                    "💰 Tài sản: {0}  |  🌟 Hào quang: {1}  |  👑 Đang đeo: {2}  |  {3}",
                    "💰 Balance: {0}  |  🌟 Aura: {1}  |  👑 Equipped: {2}  |  {3}",
                    "💰 资产: {0}  |  🌟 光环: {1}  |  👑 当前佩戴: {2}  |  {3}",
                    "💰 所持: {0}  |  🌟 オーラ: {1}  |  👑 装備: {2}  |  {3}",
                    "💰 보유: {0}  |  🌟 오라: {1}  |  👑 장착: {2}  |  {3}",
                    "💰 Guthaben: {0}  |  🌟 Aura: {1}  |  👑 Ausgerüstet: {2}  |  {3}",
                    "💰 Solde : {0}  |  🌟 Aura : {1}  |  👑 Équipé : {2}  |  {3}",
                    "💰 Saldo: {0}  |  🌟 Aura: {1}  |  👑 Equipado: {2}  |  {3}"),
                    CurrencyFormatter.Format(_recovery.Coins), aura.TierName, eqName, RpgCatalog.GachaRatesSummary);
                _lblShopWallet.ForeColor = Color.FromArgb(250, 204, 21);
            }

            string sig = string.Format("{0:yyyyMMdd}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                DateTime.Now, langShop, _recovery.Coins, _recovery.AuraDay, _recovery.BestStreakDays,
                _recovery.EquippedAccessoryId ?? "",
                _recovery.OwnedAccessoryIds != null ? string.Join(",", _recovery.OwnedAccessoryIds) : "",
                _recovery.UnlockedAchievements != null ? string.Join(",", _recovery.UnlockedAchievements) : "",
                shopLockedToday ? "LOCK" : "OPEN");
            if (string.Equals(sig, _lastShopSig, StringComparison.Ordinal)) return;
            _lastShopSig = sig;

            _flowDailyShop.SuspendLayout();
            _flowOwnedGear.SuspendLayout();
            _flowDailyShop.Controls.Clear();
            List<DailyShopOffer> offers = RpgCatalog.GetDailyShopOffers(DateTime.Now);
            var fRar = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            var fName = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            var fDesc = new Font("Segoe UI", 7.8f);

            for (int i = 0; i < offers.Count; i++)
            {
                DailyShopOffer offer = offers[i];
                Color rarColor = RpgCatalog.GetRarityColor(offer.Item.Rarity);
                string rarLabel = RpgCatalog.GetRarityLabel(offer.Item.Rarity);
                bool owned = _recovery.OwnedAccessoryIds != null && _recovery.OwnedAccessoryIds.Contains(offer.Item.Id);
                bool equipped = string.Equals(_recovery.EquippedAccessoryId, offer.Item.Id, StringComparison.Ordinal);
                bool reqMet = _recovery.CanMeetItemUnlockRequirements(offer.Item);
                string itemTitle = RpgCatalog.GetShopItemName(offer.Item, langShop);
                string itemDesc = RpgCatalog.GetShopItemDescription(offer.Item, langShop);

                var card = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, Margin = new Padding(4), Padding = new Padding(8) };
                card.Paint += delegate(object s, PaintEventArgs e)
                {
                    using (var p = new Pen(rarColor, offer.IsFeatured ? 2.5f : 1.5f))
                        e.Graphics.DrawRectangle(p, 1, 1, card.Width - 3, card.Height - 3);
                };

                string badgePrefix = offer.Item.IsBadgeAccessory
                    ? AppL10n.Pick(langShop, "🎖️ HUY HIỆU • ", "🎖️ BADGE • ", "🎖️ 徽章 • ", "🎖️ 実績 • ", "🎖️ 배지 • ", "🎖️ ABZEICHEN • ", "🎖️ BADGE • ", "🎖️ INSIGNIA • ")
                    : (offer.IsFeatured ? AppL10n.Pick(langShop, "★ HÔM NAY • ", "★ TODAY • ", "★ 今日推荐 • ", "★ 本日限定 • ", "★ 오늘 추천 • ", "★ HEUTE • ", "★ DU JOUR • ", "★ HOY • ") : "");
                var lblRar = new Label { Text = badgePrefix + rarLabel, ForeColor = rarColor, Font = fRar, Dock = DockStyle.Top, Height = 18, UseMnemonic = false };
                var lblName = new Label { Text = itemTitle, ForeColor = Color.White, Font = fName, Dock = DockStyle.Top, Height = 34, UseMnemonic = false };
                var lblDesc = new Label { Text = itemDesc, ForeColor = TextMuted, Font = fDesc, Dock = DockStyle.Fill, UseMnemonic = false };

                string lockHint = "";
                if (!owned && !reqMet)
                {
                    if (offer.Item.MinCleanDaysRequired > 0)
                        lockHint = string.Format(AppL10n.Pick(langShop, "🔒 {0} ngày sạch • {1}💰", "🔒 {0}d clean • {1}💰", "🔒 需清醒{0}天 • {1}💰", "🔒 {0}日 • {1}💰", "🔒 {0}일 • {1}💰", "🔒 {0}T • {1}💰", "🔒 {0}j • {1}💰", "🔒 {0}d • {1}💰"), offer.Item.MinCleanDaysRequired, offer.DailyPrice);
                    else
                        lockHint = string.Format(AppL10n.Pick(langShop, "🔒 Huy hiệu • {0}💰", "🔒 Badge req • {0}💰", "🔒 需徽章 • {0}💰", "🔒 実績必要 • {0}💰", "🔒 배지 필요 • {0}💰", "🔒 Abzeichen • {0}💰", "🔒 Badge req • {0}💰", "🔒 Insignia • {0}💰"), offer.DailyPrice);
                }
                string btnText = equipped
                    ? AppL10n.Pick(langShop, "✓ ĐANG ĐEO", "✓ EQUIPPED", "✓ 已佩戴", "✓ 装備中", "✓ 장착됨", "✓ ANGELEGT", "✓ ÉQUIPÉ", "✓ EQUIPADO")
                    : (owned ? AppL10n.Pick(langShop, "ĐÃ MUA • ĐEO", "OWNED • EQUIP", "已拥有 • 佩戴", "所持 • 装備", "보유 • 장착", "BESITZ • ANLEGEN", "ACQUIS • ÉQUIPER", "TUYO • EQUIPAR")
                    : (shopLockedToday ? AppL10n.Pick(langShop, "🔒 KHÓA HÔM NAY", "🔒 LOCKED", "🔒 今日锁定", "🔒 本日ロック", "🔒 오늘 잠김", "🔒 GESPERRT", "🔒 VERROUILLÉ", "🔒 BLOQUEADO")
                    : (!reqMet ? lockHint : string.Format(AppL10n.Pick(langShop, "MUA • {0} 💰", "BUY • {0} 💰", "购买 • {0} 💰", "購入 • {0} 💰", "구매 • {0} 💰", "KAUFEN • {0} 💰", "ACHETER • {0} 💰", "COMPRAR • {0} 💰"), offer.DailyPrice))));
                Color btnBg = equipped ? AccentGreen : (owned ? AccentCyan : (shopLockedToday ? Color.FromArgb(62, 34, 40) : (!reqMet ? Color.FromArgb(46, 52, 68) : rarColor)));
                var btnBuy = CreateFlatButton(btnText, btnBg, 140, 28);
                btnBuy.Dock = DockStyle.Bottom;
                btnBuy.Enabled = owned || !shopLockedToday;
                bool brightBg = !owned && !shopLockedToday && reqMet && (offer.Item.Rarity == ItemRarity.Legendary || offer.Item.Rarity == ItemRarity.Rainbow || offer.Item.Rarity == ItemRarity.Enchanted);
                btnBuy.ForeColor = (!owned && shopLockedToday) ? Color.FromArgb(252, 165, 165) : ((!owned && !reqMet) ? Color.FromArgb(250, 204, 21) : (brightBg ? Color.Black : Color.White));
                btnBuy.Click += delegate
                {
                    if (!owned && _recovery.IsShopLockedToday(DateTime.Now))
                    {
                        SoundFx.PlayMiss();
                        MessageBox.Show(AppL10n.Pick(langShop,
                            "Cửa hàng đã bị khóa trong ngày hôm nay do bạn đã thoát hẳn bỏ cuộc. Hãy quay lại vào ngày mai để tiếp tục mua đồ!",
                            "Shop is locked today because you exited permanently earlier. Come back tomorrow!",
                            "商店今日已锁定（因主动彻底退出）。请明天再来购买！",
                            "本日のショップはロック中です。明日またお越しください！",
                            "오늘 상점은 잠금 상태입니다. 내일 다시 이용해 주세요!",
                            "Der Shop ist heute gesperrt. Komm morgen wieder!",
                            "La boutique est verrouillée aujourd'hui. Reviens demain !",
                            "La tienda está bloqueada hoy. ¡Vuelve mañana!"),
                            AppL10n.Pick(langShop, "Cửa hàng đang khóa hôm nay", "Shop Locked Today", "商店今日锁定", "ショップロック中", "상점 잠김", "Shop gesperrt", "Boutique bloquée", "Tienda bloqueada"),
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!owned && !_recovery.CanMeetItemUnlockRequirements(offer.Item))
                    {
                        SoundFx.PlayMiss();
                        MessageBox.Show(AppL10n.Pick(langShop,
                            "Chưa đủ điều kiện mở khóa vật phẩm này!\n\n",
                            "Unlock milestone not met yet!\n\n",
                            "尚未达到解锁条件！\n\n",
                            "解除条件をまだ満たしていません！\n\n",
                            "해금 조건이 아직 부족합니다!\n\n",
                            "Freischalt-Meilenstein noch nicht erreicht!\n\n",
                            "Condition de déblocage non remplie !\n\n",
                            "¡Aún no cumples el requisito de desbloqueo!\n\n") + _recovery.GetShopRequirementFailureReason(offer.Item),
                            AppL10n.Pick(langShop, "Vật phẩm đang khóa theo mốc", "Milestone Locked", "条件未达成", "条件ロック", "조건 잠김", "Meilenstein gesperrt", "Objet verrouillé", "Objeto bloqueado"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (offer.Item.RequiresRealWorldConfirm && !owned)
                    {
                        DialogResult rwConfirm = MessageBox.Show(this,
                            "Vật phẩm giá trị cao (" + CurrencyFormatter.Format(offer.DailyPrice) + ")!\n\nHãy xác nhận bạn đã thực sự đạt kết quả kỷ luật ngoài đời thật trước khi mở khóa món này nhé?",
                            "Xác nhận thành quả ngoài đời thật", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (rwConfirm != DialogResult.Yes) return;
                    }
                    if (_recovery.BuyAndEquipShopItem(offer))
                    {
                        SoundFx.PlayCoin();
                        _mainOled.TriggerCelebrationBurst(rarColor, 18, 3);
                        if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.TriggerCelebrationBurst(rarColor, 14, 3);
                        LoadShopToUi();
                        LoadRecoveryToUi();
                        UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                        SpeakVoiceClip(VoiceClip.QuestDone, string.Format(AppL10n.Pick(langShop,
                            "Tuyệt vời! Đã trang bị {0} lên Robot OLED!",
                            "Awesome! Equipped {0} on RoboGuard OLED!",
                            "太棒了！已将 {0} 装备到 RoboGuard OLED！",
                            "最高！{0} を RoboGuard OLED に装備しました！",
                            "멋져요! {0} 아이템을 RoboGuard OLED에 장착했어요!",
                            "Klasse! {0} auf RoboGuard OLED ausgerüstet!",
                            "Super ! {0} équipé sur RoboGuard OLED !",
                            "¡Genial! ¡{0} equipado en RoboGuard OLED!"), itemTitle));
                    }
                    else
                    {
                        SoundFx.PlayMiss();
                        MessageBox.Show(string.Format(AppL10n.Pick(langShop,
                            "Chưa đủ vàng! Cần {0} 💰 (bạn đang có {1} 💰). Hãy tích thêm nhiệm vụ hằng ngày nhé!",
                            "Not enough Gold! Need {0} 💰 (you have {1} 💰). Complete more daily quests!",
                            "金币不足！需要 {0} 💰（当前拥有 {1} 💰）。多完成每日任务来赚取金币吧！",
                            "ゴールド不足！必要: {0} 💰（所持: {1} 💰）。毎日のクエストで集めよう！",
                            "골드 부족! 필요: {0} 💰 (보유: {1} 💰). 오늘의 퀘스트로 모아보세요!",
                            "Nicht genug Gold! Benötigt: {0} 💰 (du hast {1} 💰). Schließe Quests ab!",
                            "Pas assez d'Or ! Il faut {0} 💰 (tu as {1} 💰). Complète tes quêtes !",
                            "¡No hay suficiente Oro! Necesitas {0} 💰 (tienes {1} 💰). ¡Haz misiones!"), offer.DailyPrice, _recovery.Coins),
                            AppL10n.T(langShop, "btn_shop"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                };

                card.Controls.Add(lblDesc);
                card.Controls.Add(lblName);
                card.Controls.Add(lblRar);
                card.Controls.Add(btnBuy);
                _flowDailyShop.Controls.Add(card, i % 4, i / 4);
            }

            _flowOwnedGear.Controls.Clear();
            if (_recovery.OwnedAccessoryIds == null || _recovery.OwnedAccessoryIds.Count == 0)
            {
                _flowOwnedGear.Controls.Add(new Label
                {
                    Text = AppL10n.Pick(langShop,
                        "Kho đồ đang trống — Hoàn thành nhiệm vụ đánh Boss để kiếm Gold mua phụ kiện!",
                        "Inventory empty — Complete daily quests & defeat Bosses to earn Gold!",
                        "背包暂空 — 完成每日任务击败 Boss 赚取金币购买配饰吧！",
                        "所持品はありません — デイリークエストとボス討伐でゴールドを集めよう！",
                        "인벤토리가 비어 있어요 — 퀘스트와 보스 처치로 골드를 모아보세요!",
                        "Inventar leer — Schließe Quests ab & besiege Bosse für Gold!",
                        "Inventaire vide — Termine des quêtes et bats des Boss pour gagner de l'Or !",
                        "Inventario vacío — ¡Completa misiones y derrota Jefes para ganar Oro!"),
                    ForeColor = TextMuted, AutoSize = true, Margin = new Padding(6), UseMnemonic = false
                });
            }
            else
            {
                for (int i = 0; i < _recovery.OwnedAccessoryIds.Count; i++)
                {
                    RpgShopItem ownedItem = RpgCatalog.FindItemById(_recovery.OwnedAccessoryIds[i]);
                    if (ownedItem == null) continue;
                    Color rc = RpgCatalog.GetRarityColor(ownedItem.Rarity);
                    bool eqNow = string.Equals(_recovery.EquippedAccessoryId, ownedItem.Id, StringComparison.Ordinal);
                    string gearPrefix = ownedItem.IsBadgeAccessory ? "🎖️ " : "";
                    var b = CreateFlatButton((eqNow ? "✓ " : "") + gearPrefix + RpgCatalog.GetShopItemName(ownedItem, langShop) + " [" + RpgCatalog.GetRarityLabel(ownedItem.Rarity) + "]", eqNow ? AccentGreen : BgInput, 272, 34);
                    b.ForeColor = eqNow ? Color.White : rc;
                    b.Margin = new Padding(0, 0, 8, 8);
                    b.Click += delegate
                    {
                        SoundFx.PlaySelect();
                        _recovery.EquipOwnedAccessory(ownedItem.Id);
                        _mainOled.TriggerBurst(rc, 12);
                        LoadShopToUi();
                        UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                    };
                    _flowOwnedGear.Controls.Add(b);
                }
            }
            _flowDailyShop.ResumeLayout(true);
            _flowOwnedGear.ResumeLayout(true);
        }

        private void OnPaintCalendar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int boxSize = 22;
            int gap = 6;
            DateTime today = DateTime.Now.Date;

            for (int i = 27; i >= 0; i--)
            {
                DateTime day = today.AddDays(-i);
                string key = day.ToString("yyyy-MM-dd");
                JournalEntry found = null;
                for (int j = 0; j < _recovery.Entries.Count; j++)
                    if (_recovery.Entries[j].DateKey == key) { found = _recovery.Entries[j]; break; }

                Color fill = Color.FromArgb(45, 55, 72);
                if (found != null)
                {
                    if (found.RedPenaltyDay) fill = Color.FromArgb(220, 38, 38);
                    else if (!found.IsCleanDay) fill = Color.FromArgb(217, 119, 6);
                    else if (found.CheckedIn) fill = Color.FromArgb(16, 185, 129);
                }

                int x = (27 - i) * (boxSize + gap);
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, x, 4, boxSize, boxSize);
                if (i == 0)
                    using (var pen = new Pen(Color.FromArgb(0, 240, 255), 2f)) g.DrawRectangle(pen, x, 4, boxSize, boxSize);
            }
        }

        private TabPage BuildCharactersTab()
        {
            var page = new TabPage("Nhân vật") { BackColor = BgHousing, ForeColor = TextPrimary, AutoScroll = true, Padding = new Padding(12) };

            _lblCharsHdr = new Label { Text = "Bấm vào thẻ nhân vật bên dưới để chọn bạn đồng hành OLED & màu chủ đạo:", Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = TextPrimary, Dock = DockStyle.Top, Height = 28, UseMnemonic = false };
            page.Controls.Add(_lblCharsHdr);

            string[] names = new string[]
            {
                "AURA — Nữ vệ binh Ánh sáng Xanh (Ấm áp, tinh tế, dịu dàng)",
                "TITAN — Chiến binh Khiên Thép (Kỷ luật, bản lĩnh, dứt khoát)",
                "MOCHI — Bạn nhỏ Kawaii Hồng (Vui tươi, đáng yêu, cổ vũ nhiệt tình)",
                "ZEN — Bậc thầy Tĩnh tâm Ngọc (Điềm đạm, chữa lành cơn thèm)"
            };
            Color[] colors = new Color[]
            {
                Color.FromArgb(0, 240, 255), Color.FromArgb(56, 189, 248),
                Color.FromArgb(244, 114, 182), Color.FromArgb(52, 211, 153)
            };

            var cardsHost = new Panel { Dock = DockStyle.Top, Height = 228, BackColor = BgHousing, Padding = new Padding(0, 6, 0, 6) };
            _charCards = new Panel[4];
            _charBadges = new Label[4];

            for (int i = 3; i >= 0; i--)
            {
                int idx = i;
                Color c = colors[i];
                var card = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = BgPanel, Margin = new Padding(0, 0, 0, 6), Cursor = Cursors.Hand };
                card.Paint += delegate(object s, PaintEventArgs e)
                {
                    bool active = (_selectedCharUi == idx);
                    using (var pen = new Pen(active ? c : Color.FromArgb(45, 55, 74), active ? 2.5f : 1f))
                        e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                };

                var lblName = new Label
                {
                    Text = names[i], ForeColor = c, Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                    Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0),
                    Cursor = Cursors.Hand, UseMnemonic = false
                };
                var lblBadge = new Label
                {
                    Text = "Bấm để chọn", ForeColor = TextMuted, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    Dock = DockStyle.Right, Width = 140, TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand, UseMnemonic = false
                };

                EventHandler clickCard = delegate { SelectCharacterExclusive(idx, true); };
                card.Click += clickCard;
                lblName.Click += clickCard;
                lblBadge.Click += clickCard;

                card.Controls.Add(lblName);
                card.Controls.Add(lblBadge);
                _charCards[idx] = card;
                _charBadges[idx] = lblBadge;

                var spacer = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = BgHousing };
                cardsHost.Controls.Add(spacer);
                cardsHost.Controls.Add(card);
            }

            var voiceBar = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = BgPanel, Padding = new Padding(12, 8, 12, 8) };
            _lblVoiceProf = new Label { Text = "Sắc thái giọng nói:", Location = new Point(12, 13), AutoSize = true, UseMnemonic = false };
            voiceBar.Controls.Add(_lblVoiceProf);
            _cboVoiceProfile = new ComboBox { Location = new Point(150, 10), Size = new Size(270, 26), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary };
            _cboVoiceProfile.Items.AddRange(new object[]
            {
                "Tự động theo nhân vật (Khuyên dùng)",
                "Giọng Aura — Tự nhiên ấm áp",
                "Giọng Titan — Nhanh dứt khoát",
                "Giọng Mochi — Vui tươi năng động",
                "Giọng Zen — Chậm rãi thư giãn"
            });
            _cboVoiceProfile.SelectedIndexChanged += delegate
            {
                if (_cboVoiceProfile.SelectedIndex < 0) return;
                lock (_configLock) { _config.SelectedVoiceProfile = _cboVoiceProfile.SelectedIndex; _config.Save(); }
            };
            voiceBar.Controls.Add(_cboVoiceProfile);

            _btnTestVoiceChars = CreateFlatButton("Thử giọng nói ngay", AccentCyan, 165, 30);
            _btnTestVoiceChars.Location = new Point(438, 8);
            _btnTestVoiceChars.Click += OnTestVoiceClick;
            voiceBar.Controls.Add(_btnTestVoiceChars);

            _btnMotivateChars = CreateFlatButton("Nghe động viên ngay", AccentGreen, 175, 30);
            _btnMotivateChars.Location = new Point(615, 8);
            _btnMotivateChars.Click += delegate { TriggerSpontaneousMotivation(); };
            voiceBar.Controls.Add(_btnMotivateChars);

            var lblLangChars = new Label { Text = "Ngôn ngữ / Language:", Location = new Point(12, 48), AutoSize = true, ForeColor = AccentCyan, Font = new Font("Segoe UI", 9f, FontStyle.Bold), UseMnemonic = false };
            voiceBar.Controls.Add(lblLangChars);
            _cboLangChars = new ComboBox { Location = new Point(150, 44), Size = new Size(270, 26), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary };
            _cboLangChars.Items.AddRange(new object[]
            {
                "🇻🇳 Tiếng Việt (Hoài My ấm áp)",
                "🇺🇸 English (Warm Female Voice)",
                "🇨🇳 中文 (温暖女声 Mandarin)",
                "🇯🇵 日本語 (優しい女性ボイス)",
                "🇰🇷 한국어 (따뜻한 여성 음성)",
                "🇩🇪 Deutsch (Warme Frauenstimme)",
                "🇫🇷 Français (Voix féminine douce)",
                "🇪🇸 Español (Voz femenina cálida)"
            });
            _cboLangChars.SelectedIndexChanged += delegate
            {
                if (_cboLangChars.Tag != null || _cboLangChars.SelectedIndex < 0 || _cboLangChars.SelectedIndex >= AppL10n.SupportedCodes.Length) return;
                SetLanguageAndSave(AppL10n.SupportedCodes[_cboLangChars.SelectedIndex], true);
            };
            voiceBar.Controls.Add(_cboLangChars);

            page.Controls.Add(voiceBar);
            page.Controls.Add(cardsHost);
            cardsHost.BringToFront();
            voiceBar.BringToFront();

            return page;
        }

        private void SelectCharacterExclusive(int idx, bool announce)
        {
            if (idx < 0 || idx > 3) idx = 0;
            _selectedCharUi = idx;

            Color[] colors = new Color[]
            {
                Color.FromArgb(0, 240, 255), Color.FromArgb(56, 189, 248),
                Color.FromArgb(244, 114, 182), Color.FromArgb(52, 211, 153)
            };

            if (_charCards != null && _charBadges != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    bool active = (i == idx);
                    _charCards[i].BackColor = active ? Color.FromArgb(26, 36, 54) : BgPanel;
                    _charBadges[i].Text = active ? "✓ ĐANG CHỌN" : "Bấm để chọn";
                    _charBadges[i].ForeColor = active ? colors[i] : TextMuted;
                    _charCards[i].Invalidate();
                }
            }

            if (announce)
            {
                SoundFx.PlaySelect();
                lock (_configLock) { _config.SelectedCharacter = idx; _config.Save(); }
                RobotCharacter ch = (RobotCharacter)idx;
                _mainOled.Character = ch;
                _mainOled.TriggerBurst(colors[idx], 14);
                if (_buddyForm != null && !_buddyForm.IsDisposed) { _buddyForm.SetCharacter(ch); _buddyForm.TriggerBurst(colors[idx], 12); }
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                SpeakVoiceClip(RobotVoice.GetCharacterIntroClip(ch), "Đã đổi nhân vật đồng hành sang " + ch.ToString() + "!");
            }
        }

        private TabPage BuildSettingsTab()
        {
            var page = new TabPage("Cài đặt") { BackColor = BgHousing, ForeColor = TextPrimary, AutoScroll = true, Padding = new Padding(12) };

            int y = 10;

            _chkOcr = AddCheckBox(page, "Lớp 1 (Tiên quyết): Quét chữ toàn màn hình (Windows OCR) + Chống tắt nhầm tab làm việc", 14, y); y += 26;
            _chkUrl = AddCheckBox(page, "Lớp 1: Kiểm tra thanh địa chỉ trình duyệt (UIA nông 0% lag) & Tiêu đề tab", 14, y); y += 26;
            _chkVisual = AddCheckBox(page, "Lớp 2: Quét hình ảnh/video nhạy cảm & 18+ toàn màn hình", 14, y); y += 28;

            page.Controls.Add(new Label { Text = "Mức quét ảnh nhạy cảm:", Location = new Point(36, y + 4), AutoSize = true, ForeColor = TextMuted });
            _cboImgSensitivity = new ComboBox { Location = new Point(195, y), Size = new Size(340, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary };
            _cboImgSensitivity.Items.AddRange(new object[]
            {
                "Cân bằng (Chặn ảnh 18+ lớn, ít ảnh hưởng ảnh đời thường)",
                "Nghiêm ngặt (Chặn cả ảnh nhạy cảm, hở hang, lưới nhiều ảnh)"
            });
            page.Controls.Add(_cboImgSensitivity);
            y += 30;

            page.Controls.Add(new Label { Text = "Ngưỡng ảnh kèm chữ (%):", Location = new Point(36, y + 4), AutoSize = true, ForeColor = TextMuted });
            _numVisualCorr = new NumericUpDown { Location = new Point(215, y), Size = new Size(60, 24), Minimum = 10, Maximum = 65, Value = 18, BackColor = BgInput, ForeColor = TextPrimary };
            page.Controls.Add(_numVisualCorr);

            page.Controls.Add(new Label { Text = "Ngưỡng ảnh thuần (%):", Location = new Point(295, y + 4), AutoSize = true, ForeColor = TextMuted });
            _numVisualStandalone = new NumericUpDown { Location = new Point(455, y), Size = new Size(60, 24), Minimum = 18, Maximum = 80, Value = 30, BackColor = BgInput, ForeColor = TextPrimary };
            page.Controls.Add(_numVisualStandalone);
            y += 30;

            _chkAllMonitors = AddCheckBox(page, "Quét tất cả màn hình đang kết nối", 14, y); y += 25;
            _chkBlockSocial = AddCheckBox(page, "Chặn trang MXH thuần giải trí gây xao nhãng (YouTube, Facebook, TikTok...) — không tắt tab làm việc", 14, y); y += 25;
            _chkWaitEnter = AddCheckBox(page, "Chờ nhấn Enter tìm kiếm xong mới quét & đóng tab (không tắt lúc đang gõ thanh tìm kiếm)", 14, y); y += 25;
            _chkAutoClose = AddCheckBox(page, "Tự động đóng tab trình duyệt ngay lập tức khi vi phạm (Ctrl+W)", 14, y); y += 25;
            _chkAltF4 = AddCheckBox(page, "Đóng/tắt app & folder nhạy cảm toàn máy (Telegram, Photos, Explorer...)", 14, y); y += 25;
            _chkOverlay = AddCheckBox(page, "Hiển thị khung OLED cảnh báo đỏ nổi trên màn hình", 14, y); y += 25;
            _chkVoice = AddCheckBox(page, "Bật giọng nói tiếng Việt của Robot", 14, y); y += 25;
            _chkRandomMotivation = AddCheckBox(page, "Robot tự động đổi biểu cảm sắc màu & nói động lực ngẫu nhiên trong mỗi ~1 phút", 14, y); y += 25;
            _chkStartup = AddCheckBox(page, "Tự động mở cùng Windows khi khởi động máy", 14, y); y += 26;
            _chkHighRisk = AddCheckBox(page, "Khung giờ nguy hiểm / Giới nghiêm đêm (Tăng độ nhạy lọc & chặn MXH):", 14, y);
            _numRiskStartH = new NumericUpDown { Location = new Point(515, y - 2), Size = new Size(52, 24), Minimum = 0, Maximum = 23, Value = 22, BackColor = BgInput, ForeColor = TextPrimary };
            page.Controls.Add(_numRiskStartH);
            page.Controls.Add(new Label { Text = "h →", Location = new Point(571, y + 2), AutoSize = true, ForeColor = TextMuted });
            _numRiskEndH = new NumericUpDown { Location = new Point(604, y - 2), Size = new Size(52, 24), Minimum = 0, Maximum = 23, Value = 6, BackColor = BgInput, ForeColor = TextPrimary };
            page.Controls.Add(_numRiskEndH);
            page.Controls.Add(new Label { Text = "h", Location = new Point(660, y + 2), AutoSize = true, ForeColor = TextMuted });
            y += 26;

            _chkSafeSearch = AddCheckBox(page, "Bật SafeSearch guard nhẹ trên Google/Bing (không sửa file hệ thống)", 14, y); y += 25;
            _chkEye20 = AddCheckBox(page, "Nhắc bảo vệ mắt 20-20-20 mỗi 25 phút nhìn màn hình", 14, y); y += 25;
            _chkHydration = AddCheckBox(page, "Nhắc uống nước & giãn cơ nhẹ mỗi 90 phút", 14, y); y += 28;

            page.Controls.Add(new Label { Text = "Chế độ nhanh (Profile):", Location = new Point(14, y + 4), AutoSize = true, ForeColor = TextMuted });
            _cboProfile = new ComboBox { Location = new Point(175, y), Size = new Size(260, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary };
            _cboProfile.Items.AddRange(new object[]
            {
                "Cân bằng (Mặc định)",
                "Học sâu / Code (Chặn gắt + Pomodoro + Lo-Fi)",
                "Thư giãn lành mạnh (Chặn 18+, nới MXH học)",
                "Họp / Im lặng (Tắt tiếng, giữ OLED nổi)"
            });
            _cboProfile.SelectedIndexChanged += delegate
            {
                if (_cboProfile.Tag != null) return;
                ApplySelectedProfile(_cboProfile.SelectedIndex, false);
            };
            page.Controls.Add(_cboProfile);

            page.Controls.Add(new Label { Text = "Âm thanh click:", Location = new Point(450, y + 4), AutoSize = true, ForeColor = TextMuted });
            _cboSfxStyle = new ComboBox { Location = new Point(552, y), Size = new Size(150, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary };
            _cboSfxStyle.Items.AddRange(new object[] { "Cyber Nhẹ", "Dễ thương", "Tắt âm click" });
            page.Controls.Add(_cboSfxStyle);
            y += 32;

            page.Controls.Add(new Label { Text = "Chu kỳ quét (ms):", Location = new Point(14, y + 4), AutoSize = true });
            _numInterval = new NumericUpDown { Location = new Point(145, y), Size = new Size(80, 24), Minimum = 500, Maximum = 10000, Increment = 200, Value = 1000, BackColor = BgInput, ForeColor = TextPrimary };
            page.Controls.Add(_numInterval);

            page.Controls.Add(new Label { Text = "Mã PIN khóa (tùy chọn):", Location = new Point(250, y + 4), AutoSize = true });
            _txtPin = new TextBox { Location = new Point(405, y), Size = new Size(130, 24), UseSystemPasswordChar = true, BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            page.Controls.Add(_txtPin);

            _btnSaveSettings = CreateFlatButton("Lưu cài đặt", AccentGreen, 130, 30);
            _btnSaveSettings.Location = new Point(560, y - 3);
            _btnSaveSettings.Click += OnSaveSettingsClick;
            page.Controls.Add(_btnSaveSettings);

            var btnSafeExit = CreateFlatButton("⏳ Tạm nghỉ 15p / Thoát an toàn (60s)", Color.FromArgb(146, 64, 14), 265, 30);
            btnSafeExit.Location = new Point(14, y + 36);
            btnSafeExit.Click += delegate { OnRequestSafeExitOrPauseClick(); };
            page.Controls.Add(btnSafeExit);

            var btnPaidExit = CreateFlatButton("⚠ Thoát hẳn ngay (Mất hết Gold & Lùi 1 ngày đỏ)", Color.FromArgb(153, 27, 27), 335, 30);
            btnPaidExit.Location = new Point(btnSafeExit.Right + 10, y + 36);
            btnPaidExit.Click += delegate { ExecutePaidPermanentExit(); };
            page.Controls.Add(btnPaidExit);

            var pnlShortcuts = new Panel { Location = new Point(14, y + 74), Size = new Size(820, 74), BackColor = BgPanel };
            _lblShortcutsGuide = new Label
            {
                Text = "PHÍM TẮT NHANH (Chỉ hoạt động khi mở cửa sổ RoboGuard OLED — chỉ mở OLED nổi sẽ không kích hoạt):\r\n" +
                       "Ctrl+Shift+E: Gia sư giải thích chữ bôi đen ngoài app   |   Ctrl+Shift+S: Chụp vùng màn hình & Giải thích ngay   |   Ctrl+Shift+Q: Quét mã QR màn hình\r\n" +
                       "Ctrl+Shift+C: Chat AI   |   Ctrl+Shift+P: Pomodoro   |   Ctrl+Shift+Z: Ngủ 5p / Bật lại   |   Ctrl+Shift+R: Đổi nhạc / Auto-Mix   |   Ctrl+Shift+M: Im lặng   |   Ctrl+Shift+G: Bảng dưới",
                ForeColor = Color.FromArgb(0, 240, 255), Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Dock = DockStyle.Fill, Padding = new Padding(8, 6, 8, 6), UseMnemonic = false
            };
            pnlShortcuts.Controls.Add(_lblShortcutsGuide);
            page.Controls.Add(pnlShortcuts);

            return page;
        }

        private TabPage BuildKeywordsTab()
        {
            var page = new TabPage("Từ khóa") { BackColor = BgHousing, ForeColor = TextPrimary, Padding = new Padding(10) };

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = BgHousing };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 6, 0), BackColor = BgHousing };
            left.Controls.Add(new Label { Text = "Từ khóa chặn thêm:", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Dock = DockStyle.Top, Height = 24, UseMnemonic = false });
            _lstKeywords = new ListBox { Dock = DockStyle.Fill, BackColor = BgPanel, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            var kwBar = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(0, 6, 0, 0), BackColor = BgHousing };
            _txtNewKeyword = new TextBox { Dock = DockStyle.Fill, BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            var btnAddKw = CreateFlatButton("Thêm", AccentCyan, 74, 28); btnAddKw.Dock = DockStyle.Right;
            btnAddKw.Click += delegate
            {
                string kw = _txtNewKeyword.Text.Trim();
                if (!string.IsNullOrEmpty(kw) && !_lstKeywords.Items.Contains(kw)) { _lstKeywords.Items.Add(kw); _txtNewKeyword.Clear(); PersistKeywordLists(); }
            };
            var btnDelKw = CreateFlatButton("Xóa", AccentRed, 74, 28); btnDelKw.Dock = DockStyle.Right;
            btnDelKw.Click += delegate
            {
                if (_lstKeywords.SelectedIndex >= 0 && PromptPinIfNeeded()) { _lstKeywords.Items.RemoveAt(_lstKeywords.SelectedIndex); PersistKeywordLists(); }
            };
            kwBar.Controls.Add(_txtNewKeyword); kwBar.Controls.Add(btnAddKw); kwBar.Controls.Add(btnDelKw);
            left.Controls.Add(_lstKeywords); left.Controls.Add(kwBar);
            _lstKeywords.BringToFront();

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0), BackColor = BgHousing };
            right.Controls.Add(new Label { Text = "Ngoại lệ an toàn (Whitelist):", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Dock = DockStyle.Top, Height = 24, UseMnemonic = false });
            _lstWhitelist = new ListBox { Dock = DockStyle.Fill, BackColor = BgPanel, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            var wlBar = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(0, 6, 0, 0), BackColor = BgHousing };
            _txtNewWhitelist = new TextBox { Dock = DockStyle.Fill, BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            var btnAddWl = CreateFlatButton("Thêm", AccentCyan, 74, 28); btnAddWl.Dock = DockStyle.Right;
            btnAddWl.Click += delegate
            {
                string wl = _txtNewWhitelist.Text.Trim();
                if (!string.IsNullOrEmpty(wl) && !_lstWhitelist.Items.Contains(wl) && PromptPinIfNeeded()) { _lstWhitelist.Items.Add(wl); _txtNewWhitelist.Clear(); PersistKeywordLists(); }
            };
            var btnDelWl = CreateFlatButton("Xóa", AccentRed, 74, 28); btnDelWl.Dock = DockStyle.Right;
            btnDelWl.Click += delegate
            {
                if (_lstWhitelist.SelectedIndex >= 0) { _lstWhitelist.Items.RemoveAt(_lstWhitelist.SelectedIndex); PersistKeywordLists(); }
            };
            wlBar.Controls.Add(_txtNewWhitelist); wlBar.Controls.Add(btnAddWl); wlBar.Controls.Add(btnDelWl);
            right.Controls.Add(_lstWhitelist); right.Controls.Add(wlBar);
            _lstWhitelist.BringToFront();

            grid.Controls.Add(left, 0, 0);
            grid.Controls.Add(right, 1, 0);
            page.Controls.Add(grid);

            return page;
        }

        private CheckBox AddCheckBox(Control parent, string text, int x, int y)
        {
            var chk = new CheckBox { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = TextPrimary };
            parent.Controls.Add(chk);
            return chk;
        }

        private static void FitFlatButton(Button btn, int minWidth)
        {
            if (btn == null || btn.IsDisposed || btn.Dock == DockStyle.Fill) return;
            Size measured = TextRenderer.MeasureText(
                btn.Text ?? "", btn.Font, new Size(900, btn.Height),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int targetW = Math.Max(minWidth, measured.Width + 22);
            if (btn.Width != targetW) btn.Width = targetW;
        }

        private static Button CreateFlatButton(string text, Color bg, int width, int height)
        {
            Color hover = Color.FromArgb(
                Math.Min(255, bg.R + 24),
                Math.Min(255, bg.G + 24),
                Math.Min(255, bg.B + 24));
            var btn = new Button
            {
                Text = text, Size = new Size(width, height), FlatStyle = FlatStyle.Flat,
                BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand, UseMnemonic = false, Padding = new Padding(0)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(120, Math.Min(255, bg.R + 60), Math.Min(255, bg.G + 60), Math.Min(255, bg.B + 60));
            btn.FlatAppearance.MouseOverBackColor = hover;
            btn.Click += delegate { SoundFx.PlayClick(); };
            FitFlatButton(btn, width);
            return btn;
        }

        private TabPage BuildChatTab()
        {
            var page = new TabPage("Chat Robot") { BackColor = BgHousing, ForeColor = TextPrimary, Padding = new Padding(10) };
            page.Enter += delegate { NativeMethods.SetChatMouseVanishSuppressed(true); NativeMethods.EnsureCursorVisible(); };
            page.Leave += delegate { NativeMethods.SetChatMouseVanishSuppressed(false); };

            var quickBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 36),
                Padding = new Padding(0, 2, 0, 4),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = BgHousing
            };

            _btnAiKey = CreateFlatButton("Gắn AI Key", Color.FromArgb(180, 83, 9), 114, 28);
            _btnAiKey.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnAiKey.Margin = new Padding(4, 2, 6, 2);
            _btnAiKey.Click += OnSetGeminiApiKeyClick;
            quickBar.Controls.Add(_btnAiKey);

            _btnMuteChat = CreateFlatButton("Im lặng", Color.FromArgb(51, 65, 85), 106, 28);
            _btnMuteChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnMuteChat.Margin = new Padding(0, 2, 6, 2);
            _btnMuteChat.Click += delegate { ToggleRobotMuted(); };
            quickBar.Controls.Add(_btnMuteChat);

            var btnPerm = CreateFlatButton("Quyền Mic/Cam", Color.FromArgb(71, 85, 105), 118, 28);
            btnPerm.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnPerm.Margin = new Padding(0, 2, 6, 2);
            btnPerm.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:privacy-microphone", UseShellExecute = true }); }
                catch { }
            };
            quickBar.Controls.Add(btnPerm);

            _btnSnipChat = CreateFlatButton("Chụp màn hình", Color.FromArgb(14, 116, 144), 116, 28);
            _btnSnipChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnSnipChat.Margin = new Padding(0, 2, 6, 2);
            _btnSnipChat.Click += delegate { OnSnipScreenAiClick(); };
            quickBar.Controls.Add(_btnSnipChat);

            _btnQrChat = CreateFlatButton("Quét mã QR", Color.FromArgb(15, 118, 110), 102, 28);
            _btnQrChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnQrChat.Margin = new Padding(0, 2, 6, 2);
            _btnQrChat.Click += delegate { ShowQrChatMenu(); };
            quickBar.Controls.Add(_btnQrChat);

            _btnSocratic = CreateFlatButton("Gia sư: Tắt", Color.FromArgb(51, 65, 85), 98, 28);
            _btnSocratic.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnSocratic.Margin = new Padding(0, 2, 6, 2);
            _btnSocratic.Click += delegate
            {
                lock (_configLock) { _config.SocraticTutorMode = !_config.SocraticTutorMode; _config.Save(); }
                SyncMuteUi();
                AppendChatMessage("Hệ thống", _config.SocraticTutorMode ? "Đã BẬT chế độ Gia sư (chỉ gợi ý từng bước)." : "Đã TẮT chế độ Gia sư (trả lời thẳng).", AccentCyan, false);
            };
            quickBar.Controls.Add(_btnSocratic);

            _btnQuizChat = CreateFlatButton("Đố vui ôn bài", Color.FromArgb(124, 58, 237), 112, 28);
            _btnQuizChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnQuizChat.Margin = new Padding(0, 2, 6, 2);
            _btnQuizChat.Click += delegate { SendChatMessage("Dựa vào tài liệu/chủ đề vừa trao đổi (hoặc kiến thức tổng quát nếu chưa có tệp), hãy tạo 5 câu hỏi trắc nghiệm ngắn kèm gợi ý ôn bài cho mình!"); };
            quickBar.Controls.Add(_btnQuizChat);

            _btnClearChat = CreateFlatButton("Xóa chat", Color.FromArgb(127, 29, 29), 80, 28);
            _btnClearChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnClearChat.Margin = new Padding(0, 2, 6, 2);
            _btnClearChat.Click += delegate
            {
                _persistedChat.Clear();
                ChatHistoryStore.Clear();
                lock (_chatHistory) { _chatHistory.Clear(); }
                if (_rtbChatLog != null && !_rtbChatLog.IsDisposed) _rtbChatLog.Clear();
                AppendChatMessage("Robot OLED", "Đã xóa lịch sử trò chuyện cũ!", AccentCyan, false);
            };
            quickBar.Controls.Add(_btnClearChat);

            _btnExpandChat = CreateFlatButton("Phóng to Chat", Color.FromArgb(14, 165, 233), 112, 28);
            _btnExpandChat.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnExpandChat.Margin = new Padding(0, 2, 0, 2);
            _btnExpandChat.Click += delegate { ToggleExpandChatMode(); };
            quickBar.Controls.Add(_btnExpandChat);

            _lblAttachment = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                Visible = false,
                BackColor = Color.FromArgb(20, 42, 48),
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            _lblAttachment.Click += delegate { ClearPendingAttachment(); };

            _chatInputBar = new Panel { Dock = DockStyle.Fill, BackColor = BgPanel, Padding = new Padding(8, 6, 8, 6) };
            _chatInputBar.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _chatInputBar.MouseMove += delegate { NativeMethods.EnsureCursorVisible(); };
            _chatRightBtnCol = new Panel { Dock = DockStyle.Right, Width = 358, BackColor = BgPanel };
            _chatRightBtnCol.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _chatRightBtnCol.MouseMove += delegate { NativeMethods.EnsureCursorVisible(); };
            var rightBtnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = BgPanel,
                Padding = new Padding(0)
            };
            rightBtnFlow.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnMicChat = CreateFlatButton("Nói Mic", Color.FromArgb(124, 58, 237), 90, 32);
            _btnMicChat.Margin = new Padding(5, 0, 0, 0);
            _btnMicChat.CausesValidation = false;
            _btnMicChat.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnMicChat.Click += OnToggleMicChatClick;

            _btnCamChat = CreateFlatButton("Camera AI", Color.FromArgb(16, 185, 129), 92, 32);
            _btnCamChat.Margin = new Padding(5, 0, 0, 0);
            _btnCamChat.CausesValidation = false;
            _btnCamChat.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnCamChat.Click += OnOpenCameraAiClick;

            _btnImgChat = CreateFlatButton("Tải tệp", Color.FromArgb(37, 99, 235), 84, 32);
            _btnImgChat.Margin = new Padding(5, 0, 0, 0);
            _btnImgChat.CausesValidation = false;
            _btnImgChat.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnImgChat.Click += OnPickFileOrMediaClick;

            _btnSendChat = CreateFlatButton("Gửi", AccentCyan, 70, 32);
            _btnSendChat.Margin = new Padding(0);
            _btnSendChat.CausesValidation = false;
            _btnSendChat.TabStop = false;
            _btnSendChat.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnSendChat.MouseMove += delegate { NativeMethods.EnsureCursorVisible(); };
            _btnSendChat.Click += delegate
            {
                NativeMethods.SetChatMouseVanishSuppressed(true);
                NativeMethods.EnsureCursorVisible();
                SendChatFromInput();
            };

            rightBtnFlow.Controls.Add(_btnMicChat);
            rightBtnFlow.Controls.Add(_btnCamChat);
            rightBtnFlow.Controls.Add(_btnImgChat);
            rightBtnFlow.Controls.Add(_btnSendChat);
            _chatRightBtnCol.Controls.Add(rightBtnFlow);

            var txtWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 8, 2), BackColor = BgPanel };
            _txtChatInput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                MaxLength = 0,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 10.2f),
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.IBeam
            };
            _txtChatInput.GotFocus += delegate { NativeMethods.SetChatMouseVanishSuppressed(true); NativeMethods.EnsureCursorVisible(); };
            _txtChatInput.Leave += delegate { NativeMethods.EnsureCursorVisible(); };
            _txtChatInput.MouseMove += delegate { NativeMethods.EnsureCursorVisible(); };
            _txtChatInput.MouseEnter += delegate { NativeMethods.EnsureCursorVisible(); };
            _txtChatInput.KeyUp += delegate { NativeMethods.SetChatMouseVanishSuppressed(true); NativeMethods.EnsureCursorVisible(); };
            _txtChatInput.TextChanged += delegate
            {
                try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { NativeMethods.EnsureCursorVisible(); AdjustChatInputBoxHeight(); }); }
                catch { }
            };
            _txtChatInput.KeyDown += delegate(object s, KeyEventArgs e)
            {
                NativeMethods.SetChatMouseVanishSuppressed(true);
                if (e.Control && e.KeyCode == Keys.V && TryAttachFromClipboard())
                {
                    e.SuppressKeyPress = true;
                    return;
                }
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.SuppressKeyPress = true;
                    SendChatFromInput();
                }
            };
            txtWrap.Controls.Add(_txtChatInput);

            _chatInputBar.Controls.Add(txtWrap);
            _chatInputBar.Controls.Add(_chatRightBtnCol);

            _lblSendWays = new Label
            {
                Text = "Khung nhập không giới hạn (Enter: Gửi • Shift+Enter: Xuống dòng • Kéo thanh chia ngang để kéo khung chữ to tùy thích) • Dán Ctrl+V / Kéo thả / Tải tệp",
                Dock = DockStyle.Bottom,
                Height = 20,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.2f),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0),
                UseMnemonic = false
            };

            var logWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 4), BackColor = BgHousing };
            _rtbChatLog = new UnicodeRichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                WordWrap = true,
                DetectUrls = true,
                MaxLength = 0,
                LanguageOption = RichTextBoxLanguageOptions.UIFonts,
                BackColor = Color.FromArgb(12, 16, 26),
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Regular, GraphicsUnit.Point, 163),
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };
            _rtbChatLog.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.V && TryAttachFromClipboard())
                    e.SuppressKeyPress = true;
            };
            logWrap.Controls.Add(_rtbChatLog);

            _chatSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 7,
                BackColor = Color.FromArgb(36, 48, 70),
                Panel1MinSize = 60,
                Panel2MinSize = 52,
                TabStop = false
            };
            _chatSplit.Panel1.BackColor = BgHousing;
            _chatSplit.Panel2.BackColor = BgPanel;
            _chatSplit.Panel2.TabStop = false;
            _chatSplit.Panel1.Controls.Add(logWrap);
            _chatSplit.Panel2.Controls.Add(_chatInputBar);
            _chatSplit.SizeChanged += delegate
            {
                try
                {
                    if (_chatSplit.Height > 140 && _chatSplit.Tag == null)
                    {
                        _chatSplit.Tag = "init";
                        _chatSplit.SplitterDistance = Math.Max(80, _chatSplit.Height - 76);
                    }
                }
                catch { }
            };

            AttachChatDropTarget(page);
            AttachChatDropTarget(logWrap);
            AttachChatDropTarget(_rtbChatLog);
            AttachChatDropTarget(_txtChatInput);

            page.Controls.Add(_chatSplit);
            page.Controls.Add(_lblAttachment);
            page.Controls.Add(_lblSendWays);
            page.Controls.Add(quickBar);

            _micElapsedTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _micElapsedTimer.Tick += delegate
            {
                if (!_micWavRecording) return;
                TimeSpan elapsed = DateTime.UtcNow - _micRecStartedUtc;
                string langNow;
                lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
                int secs = (int)Math.Max(0, elapsed.TotalSeconds);
                if (_btnMicChat != null && !_btnMicChat.IsDisposed)
                {
                    _btnMicChat.Text = string.Format(AppL10n.Pick(langNow, "Dừng ({0:00}:{1:00})", "Stop ({0:00}:{1:00})", "停止 ({0:00}:{1:00})", "停止 ({0:00}:{1:00})", "정지 ({0:00}:{1:00})", "Stopp ({0:00}:{1:00})", "Stop ({0:00}:{1:00})", "Parar ({0:00}:{1:00})"), secs / 60, secs % 60);
                }
                if (secs >= 580)
                {
                    // Safety ceiling (~18.5 MB WAV) so inline audio upload stays within API payload limits
                    StopAndSendMicRecording();
                }
            };

            if (_persistedChat != null && _persistedChat.Count > 0)
            {
                int startIdx = Math.Max(0, _persistedChat.Count - 30);
                for (int i = startIdx; i < _persistedChat.Count; i++)
                {
                    PersistedChatItem it = _persistedChat[i];
                    Color col = string.Equals(it.Role, "user", StringComparison.OrdinalIgnoreCase)
                        ? Color.FromArgb(52, 211, 153)
                        : Color.FromArgb(0, 240, 255);
                    AppendChatMessageVisualOnly(it.Speaker, it.Text, col, it.TimeLabel);
                    _chatHistory.Add(new ChatTurn { Role = it.Role == "user" ? "user" : "model", Text = it.Text });
                }
                if (_chatHistory.Count > 12) _chatHistory.RemoveRange(0, _chatHistory.Count - 12);
            }
            else
            {
                AppendChatMessage("Robot OLED", "Chào bạn! Bạn có thể gõ, Nói Mic, bấm Camera AI / Chụp màn hình (Ctrl+Shift+S), hoặc gửi Ảnh/Video/PDF/Tệp bằng 3 cách: Dán Ctrl+V • Kéo thả vào khung chat • Tải tệp từ máy tính.", Color.FromArgb(0, 240, 255), false);
            }
            return page;
        }

        private void AttachChatDropTarget(Control ctrl)
        {
            if (ctrl == null) return;
            ctrl.AllowDrop = true;
            ctrl.DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Bitmap)))
                    e.Effect = DragDropEffects.Copy;
                else
                    e.Effect = DragDropEffects.None;
            };
            ctrl.DragDrop += delegate(object s, DragEventArgs e)
            {
                if (e.Data == null) return;
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0)
                        AttachFileFromPath(files[0]);
                }
                else if (e.Data.GetDataPresent(DataFormats.Bitmap))
                {
                    var bmp = e.Data.GetData(DataFormats.Bitmap) as Image;
                    if (bmp != null)
                    {
                        var att = AiAttachmentHelper.FromClipboardImage(bmp, "Ảnh kéo thả");
                        if (att != null) SetPendingAttachment(att);
                    }
                }
            };
        }

        private bool TryAttachFromClipboard()
        {
            try
            {
                if (Clipboard.ContainsImage())
                {
                    using (Image clipImg = Clipboard.GetImage())
                    {
                        var att = AiAttachmentHelper.FromClipboardImage(clipImg, "Ảnh từ Clipboard (Ctrl+V)");
                        if (att != null) { SetPendingAttachment(att); return true; }
                    }
                }
                else if (Clipboard.ContainsFileDropList())
                {
                    var files = Clipboard.GetFileDropList();
                    if (files != null && files.Count > 0)
                    {
                        AttachFileFromPath(files[0]);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void AttachFileFromPath(string path)
        {
            string err;
            AiAttachment att = AiAttachmentHelper.PrepareFromFile(path, out err);
            if (att != null)
            {
                SetPendingAttachment(att);
            }
            else if (!string.IsNullOrEmpty(err))
            {
                AppendChatMessage("Hệ thống Tệp", err, Color.FromArgb(248, 113, 113));
            }
        }

        private void SetPendingAttachment(AiAttachment att)
        {
            _pendingAttachment = att;
            if (_lblAttachment != null && !_lblAttachment.IsDisposed && att != null)
            {
                _lblAttachment.Text = string.Format("✓ Đã đính kèm [{0}]: {1} ({2} KB) — Gõ câu hỏi rồi nhấn Enter/Gửi (Click dòng này để bỏ)", att.KindLabel, att.DisplayName, att.ApproxSizeKb);
                _lblAttachment.Visible = true;
            }
            if (_txtChatInput != null && !_txtChatInput.IsDisposed) _txtChatInput.Focus();
        }

        private void ClearPendingAttachment()
        {
            _pendingAttachment = null;
            if (_lblAttachment != null && !_lblAttachment.IsDisposed)
            {
                _lblAttachment.Visible = false;
                _lblAttachment.Text = "";
            }
        }

        private void OnPickFileOrMediaClick(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Tải Ảnh, Video, PDF hoặc Tệp văn bản/Code lên cho Robot AI";
                ofd.Filter = "Tệp AI hỗ trợ|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.mp4;*.webm;*.mov;*.m4v;*.avi;*.mkv;*.pdf;*.mp3;*.wav;*.m4a;*.txt;*.md;*.csv;*.json;*.xml;*.cs;*.py;*.js;*.ts;*.html;*.css;*.docx;*.xlsx;*.pptx|Hình ảnh|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif|Video (<=15MB)|*.mp4;*.webm;*.mov;*.m4v;*.avi;*.mkv|PDF, Office & Văn bản/Code|*.pdf;*.docx;*.xlsx;*.pptx;*.txt;*.md;*.csv;*.json;*.cs;*.py;*.js;*.html;*.css|Tất cả tệp (*.*)|*.*";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                    AttachFileFromPath(ofd.FileName);
            }
        }

        private void OnOpenCameraAiClick(object sender, EventArgs e)
        {
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            if (_cameraGameServer != null && _cameraGameServer.LaunchCaptureWindow("capture", lang))
            {
                UpdateTopSpeechBanner(AppL10n.Pick(lang,
                    "📹 Đã mở Camera AI kiểu Google Meet — Chụp tư thế học hoặc chụp hỏi AI ngay!",
                    "📹 Google-Meet Camera AI opened — Check study posture or capture anything to ask AI!",
                    "📹 已开启 Google Meet 风格相机 AI — 立即检查坐姿或拍照向 AI 提问！",
                    "📹 Google Meet 風カメラAIを開きました — 姿勢チェックや自由撮影で質問できます！",
                    "📹 Google Meet 스타일 카메라 AI가 열렸어요 — 자세 점검 또는 촬영 후 AI에게 물어보세요!",
                    "📹 Meet-Kamera-KI geöffnet — Haltung prüfen oder Foto an KI senden!",
                    "📹 Caméra IA ouverte — Vérifie ta posture ou prends une photo pour l'IA !",
                    "📹 Cámara IA abierta — ¡Revisa tu postura o toma una foto para la IA!"), AccentCyan);
                return;
            }

            // Fallback to WinRT dialog only if Chromium browser is unavailable
            byte[] captured = null;
            bool analyzePosture = false;
            using (var camDlg = new CameraAiForm(lang))
            {
                if (camDlg.ShowDialog(this) == DialogResult.OK)
                {
                    captured = camDlg.CapturedJpegBytes;
                    analyzePosture = camDlg.AnalyzePostureImmediately;
                }
            }
            if (captured != null && captured.Length > 0)
                ProcessCapturedCameraAttachment(captured, analyzePosture);
        }

        private void OnMeetCameraCaptureReceived(CameraCapturePayload cap)
        {
            if (cap == null || cap.JpegBytes == null || cap.JpegBytes.Length == 0 || IsDisposed) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed) return;
                    RestoreFromTray();
                    SetDrawerOpen(true);
                    if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                    SoundFx.PlaySelect();

                    if (string.Equals(cap.Action, "qr", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var ms = new MemoryStream(cap.JpegBytes))
                        using (var img = Image.FromStream(ms))
                        using (var bmp = new Bitmap(img))
                            HandleDecodedQrBitmap(bmp, "Camera Google Meet HD");
                        return;
                    }

                    bool isPosture = string.Equals(cap.Action, "posture", StringComparison.OrdinalIgnoreCase);
                    ProcessCapturedCameraAttachment(cap.JpegBytes, isPosture);
                });
            }
            catch { }
        }

        private void ProcessCapturedCameraAttachment(byte[] captured, bool analyzePosture)
        {
            if (captured == null || captured.Length == 0) return;
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            var att = new AiAttachment
            {
                DisplayName = string.Format(analyzePosture ? "Posture_{0:HHmmss}.jpg" : "Camera_{0:HHmmss}.jpg", DateTime.Now),
                KindLabel = analyzePosture ? AppL10n.T(lang, "cam_posture") : "Camera Meet HD",
                MimeType = "image/jpeg",
                BinaryData = captured
            };
            if (analyzePosture)
            {
                string posturePrompt = AppL10n.GetPostureAnalysisPrompt(lang);
                SendChatMessageWithAttachment("[" + att.KindLabel + ": " + att.DisplayName + "] " + posturePrompt, posturePrompt, att);
            }
            else
            {
                SetPendingAttachment(att);
                if (_txtChatInput != null && !_txtChatInput.IsDisposed) _txtChatInput.Focus();
            }
        }

        private void OnSetGeminiApiKeyClick(object sender, EventArgs e)
        {
            string currentKey, backupProv, backupKey;
            lock (_configLock)
            {
                currentKey = _config.GeminiApiKey ?? "";
                backupProv = _config.BackupAiProvider ?? "None";
                backupKey = _config.BackupAiApiKey ?? "";
            }

            using (var dlg = new Form())
            {
                dlg.Text = "Cài đặt AI Key, Dự phòng & Quét mã QR Key";
                dlg.Size = new Size(495, 325);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = BgPanel;
                dlg.ForeColor = TextPrimary;

                var lbl = new Label
                {
                    Text = "1) Gemini API Key (AIza... từ aistudio.google.com hoặc AQ...):",
                    Location = new Point(16, 12),
                    Size = new Size(455, 22),
                    UseMnemonic = false
                };
                var txt = new TextBox
                {
                    Location = new Point(16, 36),
                    Size = new Size(448, 26),
                    Text = currentKey,
                    UseSystemPasswordChar = true,
                    BackColor = BgInput,
                    ForeColor = TextPrimary
                };

                var lblBk = new Label
                {
                    Text = "2) AI Dự phòng khi hết quota (Groq gsk_... / OpenAI sk-...):",
                    Location = new Point(16, 74),
                    Size = new Size(455, 22),
                    ForeColor = TextMuted,
                    UseMnemonic = false
                };
                var cboProv = new ComboBox
                {
                    Location = new Point(16, 100),
                    Size = new Size(126, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = BgInput,
                    ForeColor = TextPrimary
                };
                cboProv.Items.AddRange(new object[] { "None", "Groq", "OpenAI" });
                cboProv.SelectedItem = cboProv.Items.Contains(backupProv) ? backupProv : "None";

                var txtBk = new TextBox
                {
                    Location = new Point(150, 100),
                    Size = new Size(314, 26),
                    Text = backupKey,
                    UseSystemPasswordChar = true,
                    BackColor = BgInput,
                    ForeColor = TextPrimary
                };

                var lblQrInfo = new Label
                {
                    Text = "Hoặc quét mã QR chứa API Key (hỗ trợ cả Gemini / Groq / OpenAI):",
                    Location = new Point(16, 142),
                    Size = new Size(448, 20),
                    ForeColor = AccentCyan,
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                    UseMnemonic = false
                };

                Action<Bitmap> applyQrBitmap = delegate(Bitmap qrBmp)
                {
                    string decoded;
                    if (qrBmp != null && QrCodeDecoder.TryDecode(qrBmp, out decoded) && !string.IsNullOrWhiteSpace(decoded))
                    {
                        string kClean = decoded.Trim();
                        string prov = QrCodeDecoder.DetectProviderFromKey(kClean);
                        if (prov == "Groq") { cboProv.SelectedItem = "Groq"; txtBk.Text = kClean; }
                        else if (prov == "OpenAI") { cboProv.SelectedItem = "OpenAI"; txtBk.Text = kClean; }
                        else { txt.Text = kClean; }
                        lblQrInfo.Text = string.Format("✓ Đã quét mã QR [{0}] ({1} ký tự)! Bấm Lưu API Key.", prov, kClean.Length);
                        lblQrInfo.ForeColor = AccentGreen;
                    }
                    else
                    {
                        lblQrInfo.Text = "Không nhận diện được mã QR rõ nét trong ảnh — thử chụp/cắt gần hơn nhé.";
                        lblQrInfo.ForeColor = Color.FromArgb(248, 113, 113);
                    }
                };

                var btnQrCam = CreateFlatButton("QR từ Camera", Color.FromArgb(16, 185, 129), 134, 30);
                btnQrCam.Location = new Point(16, 168);
                btnQrCam.Click += delegate
                {
                    using (var cam = new CameraAiForm(_config.PreferredLanguage ?? "vi"))
                    {
                        if (cam.ShowDialog(dlg) == DialogResult.OK && cam.CapturedJpegBytes != null)
                        {
                            using (var ms = new MemoryStream(cam.CapturedJpegBytes))
                            using (var img = Image.FromStream(ms))
                            using (var bmp = new Bitmap(img))
                                applyQrBitmap(bmp);
                        }
                    }
                };

                var btnQrSnip = CreateFlatButton("QR trên màn hình", Color.FromArgb(14, 116, 144), 146, 30);
                btnQrSnip.Location = new Point(158, 168);
                btnQrSnip.Click += delegate
                {
                    dlg.Hide();
                    Thread.Sleep(150);
                    try
                    {
                        using (var snip = new ScreenSnipForm())
                        {
                            if (snip.ShowDialog() == DialogResult.OK && snip.CapturedJpegBytes != null)
                            {
                                using (var ms = new MemoryStream(snip.CapturedJpegBytes))
                                using (var img = Image.FromStream(ms))
                                using (var bmp = new Bitmap(img))
                                    applyQrBitmap(bmp);
                            }
                        }
                    }
                    finally { dlg.Show(); dlg.Activate(); }
                };

                var btnQrFile = CreateFlatButton("QR từ Ảnh / Ctrl+V", Color.FromArgb(37, 99, 235), 152, 30);
                btnQrFile.Location = new Point(312, 168);
                btnQrFile.Click += delegate
                {
                    try
                    {
                        if (Clipboard.ContainsImage())
                        {
                            using (Image ci = Clipboard.GetImage())
                            using (var bmp = new Bitmap(ci))
                                applyQrBitmap(bmp);
                            return;
                        }
                    }
                    catch { }
                    using (var ofd = new OpenFileDialog { Filter = "Ảnh QR|*.png;*.jpg;*.jpeg;*.bmp;*.webp" })
                    {
                        if (ofd.ShowDialog(dlg) == DialogResult.OK)
                        {
                            using (var img = Image.FromFile(ofd.FileName))
                            using (var bmp = new Bitmap(img))
                                applyQrBitmap(bmp);
                        }
                    }
                };

                var btnOk = CreateFlatButton("Lưu API Key", AccentCyan, 130, 32);
                btnOk.Location = new Point(334, 240);
                btnOk.DialogResult = DialogResult.OK;
                dlg.AcceptButton = btnOk;

                dlg.Controls.Add(lbl);
                dlg.Controls.Add(txt);
                dlg.Controls.Add(lblBk);
                dlg.Controls.Add(cboProv);
                dlg.Controls.Add(txtBk);
                dlg.Controls.Add(lblQrInfo);
                dlg.Controls.Add(btnQrCam);
                dlg.Controls.Add(btnQrSnip);
                dlg.Controls.Add(btnQrFile);
                dlg.Controls.Add(btnOk);

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string newKey = txt.Text.Trim();
                    string newProv = cboProv.SelectedItem != null ? cboProv.SelectedItem.ToString() : "None";
                    string newBkKey = txtBk.Text.Trim();
                    lock (_configLock)
                    {
                        _config.GeminiApiKey = newKey;
                        _config.BackupAiProvider = newProv;
                        _config.BackupAiApiKey = newBkKey;
                        _config.Save();
                    }
                    AppendChatMessage("Hệ thống AI",
                        string.IsNullOrEmpty(newKey) && string.IsNullOrEmpty(newBkKey)
                            ? "Đã xóa API Key — đang chạy bộ trả lời nhanh Offline."
                            : string.Format("Đã lưu API Key (Dự phòng: {0})! Sẵn sàng trả lời trọng tâm.", newProv),
                        AccentGreen, false);
                    SyncMuteUi();
                }
            }
        }

        private void OnFloatingVolumeChanged(int percent, bool saveNow)
        {
            int p = Math.Max(0, Math.Min(100, percent));
            if (_voice != null) _voice.SetVolume(p);
            FocusSoundEngine.SetMasterVolume(p);
            SoundFx.SetVolumePercent(p, saveNow);
            if (saveNow)
            {
                lock (_configLock)
                {
                    _config.AudioVolumePercent = p;
                    _config.Save();
                }
            }
        }

        private void ToggleRobotMuted()
        {
            bool nextMuted;
            lock (_configLock)
            {
                _config.RobotMuted = !_config.RobotMuted;
                nextMuted = _config.RobotMuted;
                _config.Save();
            }
            SyncMuteUi();

            if (nextMuted)
            {
                _mainOled.SpeechCaption = "[Im lặng] Bấm 'Bật thoại' để trò chuyện lại";
                UpdateTopSpeechBanner("[Im lặng] Robot đang im lặng — không phát thoại hay nhắc ngẫu nhiên.", TextMuted);
            }
            else
            {
                _mainOled.TriggerHappyWink();
                UpdateTopSpeechBanner("Đã bật lại trò chuyện! Mình sẵn sàng đồng hành cùng bạn.", AccentGreen);
                SpeakVoiceClip(VoiceClip.Resumed, "Đã bật lại trò chuyện!");
            }
        }

        private void SyncMuteUi()
        {
            bool muted, hasKey, socratic;
            string lang;
            lock (_configLock)
            {
                muted = _config.RobotMuted;
                hasKey = !string.IsNullOrWhiteSpace(_config.GeminiApiKey) || !string.IsNullOrWhiteSpace(_config.BackupAiApiKey);
                socratic = _config.SocraticTutorMode;
                lang = _config.PreferredLanguage ?? "vi";
            }
            string muteLabel = AppL10n.T(lang, muted ? "btn_unmute" : "btn_mute");
            if (_btnMuteSpeech != null && !_btnMuteSpeech.IsDisposed)
            {
                _btnMuteSpeech.Text = muteLabel;
                _btnMuteSpeech.BackColor = muted ? Color.FromArgb(180, 83, 9) : Color.FromArgb(51, 65, 85);
                FitFlatButton(_btnMuteSpeech, 78);
            }
            if (_btnMuteChat != null && !_btnMuteChat.IsDisposed)
            {
                _btnMuteChat.Text = muteLabel;
                _btnMuteChat.BackColor = muted ? Color.FromArgb(180, 83, 9) : Color.FromArgb(51, 65, 85);
            }
            if (_btnAiKey != null && !_btnAiKey.IsDisposed)
            {
                _btnAiKey.Text = hasKey ? "AI: Đã bật" : "Gắn AI Key";
                _btnAiKey.BackColor = hasKey ? AccentGreen : Color.FromArgb(180, 83, 9);
            }
            if (_btnSocratic != null && !_btnSocratic.IsDisposed)
            {
                _btnSocratic.Text = socratic ? "Gia sư: Bật" : "Gia sư: Tắt";
                _btnSocratic.BackColor = socratic ? AccentCyan : Color.FromArgb(51, 65, 85);
            }
            if (_mainOled != null && !_mainOled.IsDisposed)
                _mainOled.SilentAnimationBoost = muted;
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.SetMutedUi(muted);
                _buddyForm.SetSilentAnimationBoost(muted);
            }
        }

        private void AppendChatMessage(string speaker, string text, Color headerColor, bool persist = true)
        {
            string tl = DateTime.Now.ToString("HH:mm");
            AppendChatMessageVisualOnly(speaker, text, headerColor, tl);
            if (persist)
            {
                string role = string.Equals(speaker, "Bạn", StringComparison.OrdinalIgnoreCase) ? "user" : "model";
                _persistedChat.Add(new PersistedChatItem { Speaker = speaker, Role = role, Text = text, TimeLabel = tl });
                if (_persistedChat.Count > 80) _persistedChat.RemoveRange(0, _persistedChat.Count - 80);
                ChatHistoryStore.Save(_persistedChat);
            }
        }

        private void AppendChatMessageVisualOnly(string speaker, string text, Color headerColor, string timeLabel)
        {
            if (_rtbChatLog == null || _rtbChatLog.IsDisposed) return;
            _rtbChatLog.SelectionStart = _rtbChatLog.TextLength;
            _rtbChatLog.SelectionLength = 0;
            _rtbChatLog.SelectionColor = headerColor;
            _rtbChatLog.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point, 163);
            _rtbChatLog.AppendText(string.Format("[{0} • {1}] ", speaker, string.IsNullOrEmpty(timeLabel) ? DateTime.Now.ToString("HH:mm") : timeLabel));

            _rtbChatLog.SelectionStart = _rtbChatLog.TextLength;
            _rtbChatLog.SelectionColor = Color.FromArgb(241, 245, 249);
            _rtbChatLog.SelectionFont = new Font("Segoe UI", 9.8f, FontStyle.Regular, GraphicsUnit.Point, 163);
            _rtbChatLog.AppendText(text + "\r\n\r\n");
            _rtbChatLog.ScrollToCaret();
        }

        private void SendChatFromInput()
        {
            if (_txtChatInput == null) return;
            NativeMethods.EnsureCursorVisible();
            string txt = _txtChatInput.Text.Trim();
            if (_pendingAttachment != null)
            {
                AiAttachment att = _pendingAttachment;
                _txtChatInput.Clear();
                ClearPendingAttachment();
                string displayUser = string.IsNullOrEmpty(txt)
                    ? string.Format("[{0}: {1}]", att.KindLabel, att.DisplayName)
                    : string.Format("[{0}: {1}] {2}", att.KindLabel, att.DisplayName, txt);
                SendChatMessageWithAttachment(displayUser, txt, att);
                RefocusChatInputSafely();
                return;
            }
            if (string.IsNullOrEmpty(txt)) return;
            _txtChatInput.Clear();
            SendChatMessage(txt);
            RefocusChatInputSafely();
        }

        private void RefocusChatInputSafely()
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (_txtChatInput != null && !_txtChatInput.IsDisposed && _tabs != null && _tabs.SelectedTab == _chatTabPage)
                        {
                            NativeMethods.SetChatMouseVanishSuppressed(true);
                            _txtChatInput.Focus();
                            NativeMethods.EnsureCursorVisible();
                        }
                    });
                }
            }
            catch { }
        }

        private void SendChatMessage(string userText)
        {
            if (string.IsNullOrWhiteSpace(userText)) return;
            SendChatMessageWithAttachment(userText.Trim(), userText.Trim(), null);
        }

        private void SendChatMessageWithMedia(string displayUserText, string promptText, byte[] mediaBytes, string mediaMime)
        {
            var att = new AiAttachment
            {
                DisplayName = "Audio Mic",
                KindLabel = "Âm thanh",
                MimeType = mediaMime,
                BinaryData = mediaBytes
            };
            SendChatMessageWithAttachment(displayUserText, promptText, att);
        }

        private void SendChatMessageWithAttachment(string displayUserText, string promptText, AiAttachment attachment)
        {
            if (!_micWavRecording) SoundFx.PlayClick();
            _awaitingAiReply = true;
            PauseMotivationForAiSpeech();

            RobotCharacter ch;
            VoiceProfile vp;
            bool useVoice, muted;
            AppConfig cfgSnap;
            List<ChatTurn> historySnap;
            string langNow;
            lock (_configLock)
            {
                ch = _config.GetCharacter();
                vp = _config.GetVoiceProfile();
                useVoice = _config.EnableRobotVoice;
                muted = _config.RobotMuted;
                langNow = AppL10n.NormalizeCode(_config.PreferredLanguage);
                cfgSnap = _config;
            }
            AppendChatMessage(langNow == "en" ? "You" : "Bạn", displayUserText, Color.FromArgb(52, 211, 153));
            lock (_chatHistory)
            {
                historySnap = new List<ChatTurn>(_chatHistory);
            }

            if (_btnSendChat != null) { _btnSendChat.Enabled = false; _btnSendChat.Text = "..."; }

            ThreadPool.QueueUserWorkItem(delegate
            {
                ChatReplyResult res = null;
                try
                {
                    res = attachment != null
                        ? RobotChatEngine.GenerateAttachmentReply(promptText, attachment, ch, _recovery, cfgSnap, historySnap, true)
                        : RobotChatEngine.GenerateSmartReply(promptText, ch, _recovery, cfgSnap, historySnap, _rng, true);

                    if (!string.IsNullOrEmpty(res.UpdatedUserName))
                    {
                        lock (_configLock) { _config.UserDisplayName = res.UpdatedUserName; _config.Save(); }
                    }
                    if (!string.IsNullOrEmpty(res.UpdatedBirthdayMmDd))
                    {
                        lock (_configLock) { _config.UserBirthdayMmDd = res.UpdatedBirthdayMmDd; _config.Save(); }
                    }
                    if (res.CreatedTask != null)
                    {
                        _voiceTasks.Add(res.CreatedTask);
                        TaskListStore.Save(_voiceTasks);
                    }

                    lock (_chatHistory)
                    {
                        _chatHistory.Add(new ChatTurn { Role = "user", Text = displayUserText });
                        _chatHistory.Add(new ChatTurn { Role = "model", Text = res.ReplyText });
                        if (_chatHistory.Count > 12) _chatHistory.RemoveRange(0, _chatHistory.Count - 12);
                    }
                }
                catch { }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            try
                            {
                                if (_btnSendChat != null && !_btnSendChat.IsDisposed)
                                {
                                    _btnSendChat.Enabled = true;
                                    _btnSendChat.Text = AppL10n.T(langNow, "btn_send");
                                }
                                if (res == null) return;

                                string botLabel = res.UsedCloudAi ? (ch.ToString() + " AI") : ch.ToString();
                                AppendChatMessage(botLabel, res.ReplyText, res.AccentColor);
                                if (res.StartPomodoroMinutes > 0)
                                    StartPomodoroSession(res.StartPomodoroMinutes);

                                _mainOled.ShowExpression(res.Mood, res.AccentColor, 200);
                                _mainOled.SpeechCaption = res.ReplyText;
                                if (_buddyForm != null && !_buddyForm.IsDisposed)
                                {
                                    _buddyForm.ShowExpression(res.Mood, res.AccentColor, 200);
                                    // Always show explicit chat replies even when muted (forceShow: true)
                                    _buddyForm.ShowSpeechBubble(res.ReplyText, res.AccentColor, 150, true);
                                }
                                UpdateTopSpeechBanner(res.ReplyText, res.AccentColor);
                                if (!muted && useVoice)
                                {
                                    SpeakChatReplyAndPauseMotivation(res.ReplyText, ch, vp, res.FallbackClip, cfgSnap.PreferredLanguage);
                                    return;
                                }
                            }
                            finally
                            {
                                _awaitingAiReply = false;
                            }
                            if (!IsSilenceLockedForMicOrAi())
                                OnVoiceChatSpeechCompleted();
                        });
                    }
                    else
                    {
                        _awaitingAiReply = false;
                    }
                }
                catch { _awaitingAiReply = false; }
            });
        }

        private void OnToggleMicChatClick(object sender, EventArgs e)
        {
            if (_micWavRecording)
            {
                StopAndSendMicRecording();
                return;
            }
            if (_micListening) return;

            bool hasApiKey;
            string langNow;
            lock (_configLock)
            {
                hasApiKey = !string.IsNullOrWhiteSpace(_config.GeminiApiKey);
                langNow = AppL10n.NormalizeCode(_config.PreferredLanguage);
            }
            // Primary path: continuous WAV recording -> Gemini Multimodal Audio until user clicks Stop
            if (hasApiKey)
            {
                if (!MicWavRecorder.HasMicrophoneDevice())
                {
                    PromptOpenPrivacySettings(AppL10n.Pick(langNow,
                        "Không tìm thấy micro trên máy hoặc quyền Microphone đang tắt. Bạn muốn mở Cài đặt Microphone Windows để bật ngay không?",
                        "No microphone detected or Microphone access is disabled. Open Windows Microphone settings?",
                        "未检测到麦克风或麦克风权限已关闭。是否立即打开 Windows 麦克风设置？",
                        "マイクが検出されないか許可がオフです。Windowsのマイク設定を開きますか？",
                        "마이크가 감지되지 않거나 권한이 꺼져 있습니다. Windows 마이크 설정을 여시겠어요?",
                        "Kein Mikrofon erkannt oder Zugriff deaktiviert. Windows-Mikrofoneinstellungen öffnen?",
                        "Aucun micro détecté ou accès refusé. Ouvrir les paramètres micro Windows ?",
                        "No se detectó micrófono o está desactivado. ¿Abrir configuración de Windows?"), "ms-settings:privacy-microphone");
                    return;
                }

                string recErr;
                if (MicWavRecorder.StartRecording(out recErr))
                {
                    SilenceOledForRecording();
                    _micWavRecording = true;
                    _micRecStartedUtc = DateTime.UtcNow;
                    _btnMicChat.Text = AppL10n.Pick(langNow, "Dừng (00:00)", "Stop (00:00)", "停止 (00:00)", "停止 (00:00)", "정지 (00:00)", "Stopp (00:00)", "Stop (00:00)", "Parar (00:00)");
                    _btnMicChat.BackColor = AccentRed;
                    FitFlatButton(_btnMicChat, 98);
                    if (_micElapsedTimer != null) _micElapsedTimer.Start();
                    AppendChatMessage("Mic AI", AppL10n.Pick(langNow,
                        "Đang ghi âm liên tục (Robot sẽ im lặng hoàn toàn cho tới khi AI trả lời xong)... Nói xong bạn bấm 'Dừng' nhé!",
                        "Recording continuously (Robot stays silent until AI finishes answering)... Click 'Stop' anytime when you're done!",
                        "正在持续录音（机器人将保持静音直到 AI 回答完毕）... 说完后点击“停止”即可！",
                        "連続録音中（AIの回答が終わるまでロボットは静かに待機します）... 話し終えたら「停止」を押してください！",
                        "계속 녹음 중 (AI 답변이 끝날 때까지 로봇이 조용히 기다립니다)... 다 말하면 '정지'를 누르세요!",
                        "Daueraufnahme aktiv (Roboter bleibt stumm bis KI fertig antwortet)... Zum Beenden 'Stopp' klicken!",
                        "Enregistrement continu (le robot reste silencieux jusqu'à la fin de la réponse)... Clique sur 'Stop' une fois fini !",
                        "Grabando continuamente (el robot guarda silencio hasta que la IA responda)... ¡Pulsa 'Parar' al terminar!"), Color.FromArgb(167, 139, 250));
                    return;
                }
                else
                {
                    PromptOpenPrivacySettings((langNow == "vi" ? "Chưa thu âm được (" : "Mic Error (") + recErr + ").", "ms-settings:privacy-microphone");
                    return;
                }
            }

            // Offline fallback when no Gemini API Key: Windows SpeechRecognizer
            SilenceOledForRecording();
            _micListening = true;
            _btnMicChat.Text = AppL10n.Pick(langNow, "Đang nghe...", "Listening...", "正在聆听...", "聴き取り中...", "듣는 중...", "Hört zu...", "Écoute...", "Escuchando...");
            _btnMicChat.BackColor = AccentRed;
            _btnMicChat.Enabled = false;

            string speechLocale = AppL10n.Pick(langNow, "vi-VN", "en-US", "zh-CN", "ja-JP", "ko-KR", "de-DE", "fr-FR", "es-ES");
            ThreadPool.QueueUserWorkItem(delegate
            {
                string recognized = "";
                string errInfo = "";
                bool privacyBlocked = false;
                try
                {
                    SpeechRecognizer recognizer = null;
                    try { recognizer = new SpeechRecognizer(new Language(speechLocale)); }
                    catch { recognizer = new SpeechRecognizer(); }

                    using (recognizer)
                    {
                        var compRes = AwaitWinRtOp(recognizer.CompileConstraintsAsync());
                        if (compRes.Status == SpeechRecognitionResultStatus.Success)
                        {
                            SpeechRecognitionResult sr = AwaitWinRtOp(recognizer.RecognizeAsync());
                            if (sr != null && sr.Status == SpeechRecognitionResultStatus.Success && !string.IsNullOrWhiteSpace(sr.Text))
                                recognized = sr.Text.Trim();
                            else if (sr != null)
                                errInfo = langNow == "vi"
                                    ? ("Chưa nghe rõ (Status: " + sr.Status + "). Hãy gắn Gemini AI Key để nói không giới hạn!")
                                    : ("Didn't catch that cleanly (Status: " + sr.Status + ").");
                        }
                        else
                        {
                            errInfo = "Speech init failed (" + compRes.Status + ").";
                        }
                    }
                }
                catch (Exception ex)
                {
                    privacyBlocked = true;
                    errInfo = (langNow == "vi" ? "Chưa bật quyền Mic/Speech Windows (" : "Windows Speech privacy disabled (") + ex.Message + ")";
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            _micListening = false;
                            _btnMicChat.Text = AppL10n.T(langNow, "btn_mic");
                            _btnMicChat.BackColor = AccentPurple;
                            _btnMicChat.Enabled = true;

                            if (!string.IsNullOrEmpty(recognized))
                                SendChatMessage(recognized);
                            else
                            {
                                if (!string.IsNullOrEmpty(errInfo))
                                {
                                    AppendChatMessage("Mic", errInfo, Color.FromArgb(251, 191, 36));
                                    if (privacyBlocked)
                                        PromptOpenPrivacySettings(langNow == "vi" ? "Bạn muốn mở Cài đặt Microphone / Speech của Windows ngay không?" : "Open Windows Speech & Microphone privacy settings?", "ms-settings:privacy-speech");
                                }
                                OnVoiceChatSpeechCompleted();
                            }
                        });
                    }
                }
                catch { _micListening = false; }
            });
        }

        private void StopAndSendMicRecording()
        {
            _awaitingAiReply = true;
            _micWavRecording = false;
            if (_micElapsedTimer != null) _micElapsedTimer.Stop();
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            _btnMicChat.Text = AppL10n.T(langNow, "btn_mic");
            _btnMicChat.BackColor = AccentPurple;
            FitFlatButton(_btnMicChat, 90);

            string err;
            byte[] wav = MicWavRecorder.StopAndGetWavBytes(out err);
            if (wav == null || wav.Length < 1024)
            {
                _awaitingAiReply = false;
                AppendChatMessage(langNow == "en" ? "Mic System" : "Hệ thống Mic",
                    langNow == "en"
                        ? ("No valid audio recorded (" + err + "). Please try again or check Microphone privacy!")
                        : ("Không thu được âm thanh hợp lệ (" + err + "). Hãy thử nói lại hoặc kiểm tra quyền Microphone!"),
                    Color.FromArgb(251, 191, 36));
                OnVoiceChatSpeechCompleted();
                return;
            }
            SendChatMessageWithMedia(
                string.Format(langNow == "en" ? "[Voice Message • {0} KB]" : "[Tin nhắn thoại Mic • {0} KB]", Math.Max(1, wav.Length / 1024)),
                "", wav, "audio/wav");
        }

        private void PromptOpenPrivacySettings(string msg, string settingsUri)
        {
            if (MessageBox.Show(this, msg, "RoboGuard OLED - Quyền Microphone", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo { FileName = settingsUri, UseShellExecute = true }); }
                catch { }
            }
        }

        private static T AwaitWinRtOp<T>(Windows.Foundation.IAsyncOperation<T> op)
        {
            using (var ev = new ManualResetEventSlim(false))
            {
                Exception err = null;
                T result = default(T);
                op.Completed = delegate(Windows.Foundation.IAsyncOperation<T> info, Windows.Foundation.AsyncStatus st)
                {
                    try
                    {
                        if (st == Windows.Foundation.AsyncStatus.Completed) result = info.GetResults();
                        else if (st == Windows.Foundation.AsyncStatus.Error) err = info.ErrorCode;
                    }
                    catch (Exception ex) { err = ex; }
                    finally { ev.Set(); }
                };
                ev.Wait(15000);
                if (err != null) throw err;
                return result;
            }
        }

        private void OpenGameChooserUi()
        {
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            SelectedMiniGameKind picked;
            using (var chooser = new GameChooserForm(langNow))
            {
                chooser.ShowDialog(Visible && WindowState != FormWindowState.Minimized ? (IWin32Window)this : null);
                picked = chooser.SelectedGame;
            }
            if (picked == SelectedMiniGameKind.None) return;

            _recovery.RecordUrgeVictory();
            LoadRecoveryToUi();
            RefreshGameLockUi();

            if (picked == SelectedMiniGameKind.Asteroid)
            {
                new AsteroidGameForm().Show();
                return;
            }
            if (picked == SelectedMiniGameKind.ChessAi)
            {
                new ChessGameForm().Show();
                return;
            }
            if (picked == SelectedMiniGameKind.XiangqiAi)
            {
                new XiangqiGameForm().Show();
                return;
            }

            if (picked == SelectedMiniGameKind.CameraAi5Min)
            {
                SpeakVoiceClip(VoiceClip.SosStart, langNow == "en"
                    ? "Starting 5-minute Camera AI Challenge! Get ready 3 2 1 to earn Gold!"
                    : "Bắt đầu Thử Thách Camera AI 5 phút! Chuẩn bị 3 2 1 để nhận Gold nhé!");
                StartCameraArenaGameUi();
                return;
            }

            RestoreFromTray();
            if (_drawerOpen) SetDrawerOpen(false);
            _mainOled.Visible = false;
            if (_btnMainPermanentExit != null) _btnMainPermanentExit.Visible = false;
            _oledGame.SetLanguage(langNow);
            _oledGame.SetPreviousHighScore(_recovery.HighScoreFocusGame);
            _oledGame.Visible = true;
            _oledGame.Focus();

            if (picked == SelectedMiniGameKind.Typing5Min)
            {
                _oledGame.StartTypingChallenge5Min();
                UpdateTopSpeechBanner("⌨ Đang chơi Luyện Gõ Đánh Máy 5 Phút — Tập trung gõ chuẩn để nhận Gold!", AccentCyan);
            }
            else if (picked == SelectedMiniGameKind.FruitNinja5Min)
            {
                _oledGame.StartFruitNinja5Min();
                UpdateTopSpeechBanner("🍉 Đang chơi Chém Hoa Quả OLED — Rê chuột chém trái & né bom!", Color.FromArgb(251, 191, 36));
            }
            else if (picked == SelectedMiniGameKind.SpaceAlien5Min)
            {
                _oledGame.StartSpaceAlien5Min();
                UpdateTopSpeechBanner("🚀 Đang chơi Bắn Alien Không Gian — Né đạn & bắn rụng hạm đội Alien!", Color.FromArgb(96, 165, 250));
            }
            else if (picked == SelectedMiniGameKind.FlappyBird5Min)
            {
                _oledGame.StartFlappyBird5Min();
                UpdateTopSpeechBanner("🐦 Đang chơi Flappy Bird OLED — Bấm Space / Click để bay qua ống cống!", Color.FromArgb(45, 212, 191));
            }
            else if (picked == SelectedMiniGameKind.Snake5Min)
            {
                _oledGame.StartSnake5Min();
                UpdateTopSpeechBanner("🐍 Đang chơi Rắn Săn Mồi OLED — Mũi tên / WASD ăn táo & đừng đụng tường!", AccentGreen);
            }
            else if (picked == SelectedMiniGameKind.Puzzle40965Min)
            {
                _oledGame.Start40965Min();
                UpdateTopSpeechBanner("🔢 Đang chơi Ghép Số 4096 OLED — Gộp các số bội của 2 hướng tới 4096!", Color.FromArgb(244, 114, 182));
            }
            else if (picked == SelectedMiniGameKind.Arkanoid5Min)
            {
                _oledGame.StartArkanoid5Min();
                UpdateTopSpeechBanner("🧱 Đang chơi Phá Gạch Arkanoid — Đỡ bóng phá sạch gạch bọc thép!", Color.FromArgb(248, 113, 113));
            }
        }

        private void OpenCuteAnimalsUi()
        {
            if (_currentAnimalForm != null && !_currentAnimalForm.IsDisposed)
            {
                _currentAnimalForm.Activate();
                return;
            }

            var dlg = new CuteAnimalForm();
            _currentAnimalForm = dlg;
            dlg.LocationChanged += delegate { RefreshCachedOwnBounds(); };
            dlg.SizeChanged += delegate { RefreshCachedOwnBounds(); };
            dlg.VisibleChanged += delegate { RefreshCachedOwnBounds(); };
            dlg.AnimalPicked += delegate(string animalName)
            {
                SoundFx.PlayCutePick();
                _recovery.RecordUrgeVictory();
                LoadRecoveryToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                _mainOled.TriggerHappyWink();
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.TriggerHappyWink();
                SpeakVoiceClip(VoiceClip.Safe1, string.Format("Bạn chọn {0}! Dễ thương xỉu luôn, tâm trạng tốt lên nhiều rồi đúng không?", animalName));
            };
            dlg.FormClosed += delegate
            {
                if (_currentAnimalForm == dlg) _currentAnimalForm = null;
                RefreshCachedOwnBounds();
                dlg.Dispose();
            };
            SpeakVoiceClip(VoiceClip.Welcome, "Cùng ngắm 2 bé động vật dễ thương nhé — bạn thấy bé nào cute hơn?");
            dlg.Show();
        }

        private void CloseOledActivity()
        {
            _oledGame.StopActivity();
            _oledGame.Visible = false;
            _mainOled.Visible = true;
            if (_btnMainPermanentExit != null)
            {
                _btnMainPermanentExit.Visible = true;
                _btnMainPermanentExit.BringToFront();
            }
            RefreshGameLockUi();
        }

        private void OnChallengeGameFinished(string title, int score, int gold, bool completedFull5Min)
        {
            CloseOledActivity();
            _recovery.Coins += Math.Max(0, gold);
            _recovery.GamesPlayedCount++;
            bool newBest = score > _recovery.HighScoreFocusGame;
            if (newBest) _recovery.HighScoreFocusGame = score;
            List<string> newBadges = _recovery.EvaluateAchievements();
            _recovery.Save();

            _lastShopSig = "";
            LoadRecoveryToUi();
            UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
            RefreshGameLockUi();

            if (gold > 0) SoundFx.PlayCoin();
            _mainOled.TriggerHappyWink();
            _mainOled.TriggerCelebrationBurst(Color.FromArgb(251, 191, 36), newBest ? 24 : 16, newBest ? 3 : 1);
            string msg = newBest
                ? string.Format("🏆 KỶ LỤC MỚI ({0}): {1} điểm → +{2} Gold!", title, score, gold)
                : string.Format("🏆 {0}: {1} điểm → Thưởng +{2} Gold!", title, score, gold);
            if (newBadges != null && newBadges.Count > 0)
                msg += " | 🎖️ Mở huy hiệu: " + RpgCatalog.GetAchievementDisplayName(newBadges[0]);
            UpdateTopSpeechBanner(msg, Color.FromArgb(251, 191, 36));
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.TriggerHappyWink();
                _buddyForm.TriggerCelebrationBurst(Color.FromArgb(251, 191, 36), 16, newBest ? 3 : 1);
                _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(251, 191, 36), 130);
            }
            SpeakVoiceClip(VoiceClip.GameWin, string.Format("Chúc mừng! Bạn đạt {0} điểm và nhận thưởng {1} Gold!", score, gold));
        }

        private void OnSlipResetClick(object sender, EventArgs e)
        {
            var confirm = MessageBox.Show(
                "Không sao cả — trung thực với bản thân là bước đầu của sức mạnh.\nXác nhận ghi nhận 'Lỡ trượt chân' hôm nay? (Chỉ trừ 1 ngày chuỗi sạch & 1 ngày Hào quang, không reset về 0)",
                "RoboGuard OLED - Làm lại mạnh mẽ hơn",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                _recovery.RecordSlipReset(_cboTrigger.Text, _txtJournalNote.Text.Trim());
                LoadRecoveryToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                SpeakVoiceClip(VoiceClip.SlipKind, "Không sao đâu bạn ơi, hãy đứng dậy ngay lúc này nhé!");
            }
        }

        private void OnToggleDrawerClick(object sender, EventArgs e)
        {
            SetDrawerOpen(!_drawerOpen);
        }

        private void SetDrawerOpen(bool open)
        {
            if (_drawerOpen == open) return;
            SuspendLayout();
            try
            {
                _drawerOpen = open;
                _pnlDrawer.Visible = _drawerOpen;
                if (_drawerOpen)
                {
                    _pnlOledStage.Dock = DockStyle.Top;
                    _pnlOledStage.Visible = !_chatExpandedMode;
                    Rectangle wa = Screen.FromControl(this).WorkingArea;
                    int w = Math.Min(wa.Width - 20, Math.Max(Width, 960));
                    int h = Math.Min(wa.Height - 20, Math.Max(Height, 825));
                    Size = new Size(w, h);
                    Left = Math.Max(wa.Left + 8, Math.Min(Left, wa.Right - Width - 8));
                    Top = Math.Max(wa.Top + 8, Math.Min(Top, wa.Bottom - Height - 8));
                    _btnGear.BackColor = AccentCyan;
                    UpdateResponsiveLayout();
                    LoadRecoveryToUi();
                }
                else
                {
                    _chatExpandedMode = false;
                    _pnlOledStage.Visible = true;
                    _pnlTopSpeech.Visible = true;
                    _pnlOledStage.Dock = DockStyle.Fill;
                    if (_btnExpandChat != null) _btnExpandChat.Text = "Phóng to Chat";
                    if (WindowState == FormWindowState.Normal)
                        Size = new Size(790, 480);
                    _btnGear.BackColor = Color.FromArgb(42, 54, 74);
                }
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private void UpdateResponsiveLayout()
        {
            if (IsDisposed) return;
            AdjustTopSpeechHeight();
            if (_flowTopButtons != null && _pnlControlsBar != null)
            {
                bool shouldWrap = ClientSize.Width < 735;
                if (_flowTopButtons.WrapContents != shouldWrap)
                    _flowTopButtons.WrapContents = shouldWrap;
                int desiredH = shouldWrap ? 92 : 54;
                if (_pnlControlsBar.Height != desiredH)
                    _pnlControlsBar.Height = desiredH;
            }
            if (_drawerOpen && _pnlOledStage != null)
            {
                int targetH = Math.Max(215, Math.Min(360, (int)(ClientSize.Height * 0.34)));
                if (_pnlOledStage.Height != targetH) _pnlOledStage.Height = targetH;
                if (_tabs != null && _tabs.TabCount > 0)
                    _tabs.ItemSize = new Size(Math.Max(78, (ClientSize.Width - 54) / _tabs.TabCount), 30);
            }
            else if (!_drawerOpen && _pnlOledStage != null && _oledGame != null && _oledGame.Visible)
            {
                int fullH = Math.Max(260, ClientSize.Height - 135);
                if (_pnlOledStage.Height != fullH) _pnlOledStage.Height = fullH;
            }
        }

        private void InitializeTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Mở RoboGuard OLED", null, delegate { SoundFx.PlayClick(); RestoreFromTray(); });
            _trayFloatingMenuItem = new ToolStripMenuItem("Ẩn OLED nổi (Góc màn hình)", null, delegate { SoundFx.PlayClick(); ToggleFloatingOledVisibilityFromUi(); });
            menu.Items.Add(_trayFloatingMenuItem);
            menu.Items.Add("🎮 Chọn Trò Chơi Giải Tỏa (5p • +Gold)", null, delegate { SoundFx.PlayClick(); OpenGameChooserUi(); });
            menu.Items.Add("🐾 Chọn động vật dễ thương!", null, delegate { SoundFx.PlayClick(); OpenCuteAnimalsUi(); });
            _traySleepMenuItem = new ToolStripMenuItem("😴 Ngủ tạm 5 phút (Khóa 30p sau khi bật)", null, delegate { SoundFx.PlayClick(); ToggleSleep5MinFromUi(); });
            menu.Items.Add(_traySleepMenuItem);
            menu.Items.Add("⏳ Tạm nghỉ 15p / Thoát an toàn (60s)...", null, delegate { SoundFx.PlayClick(); OnRequestSafeExitOrPauseClick(); });
            menu.Items.Add("⚠ Thoát hẳn ngay (Mất hết Gold & Lùi 1 ngày đỏ)...", null, delegate { SoundFx.PlayClick(); ExecutePaidPermanentExit(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Tự bật lại ngay nếu tắt nóng (-50 Gold & lùi Hào quang)", null, null).Enabled = false;

            _trayIcon = new NotifyIcon { Icon = CreateOledTrayIcon(true), Text = "RoboGuard OLED - Đồng hành 24/7", ContextMenuStrip = menu, Visible = true };
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RestoreFromTray() { Show(); ShowInTaskbar = true; WindowState = FormWindowState.Normal; Activate(); }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            try
            {
                if (e.Mode == PowerModes.Suspend)
                {
                    _isSystemSuspended = true;
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)SyncFloatingWidget);
                }
                else if (e.Mode == PowerModes.Resume)
                {
                    _isSystemSuspended = false;
                    _staticStreak = 0;
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)SyncFloatingWidget);
                }
                else if (e.Mode == PowerModes.StatusChange)
                {
                    PowerStatus ps = SystemInformation.PowerStatus;
                    bool online = (ps.PowerLineStatus == PowerLineStatus.Online);
                    if (online && !_lastPowerOnline)
                    {
                        _lastPowerOnline = true;
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((MethodInvoker)delegate
                            {
                                _mainOled.ShowExpression(OledMood.Charging, Color.FromArgb(52, 211, 153), 180);
                                UpdateTopSpeechBanner("Đã cắm sạc! Đang nạp đầy năng lượng chiến đấu cùng bạn!", AccentGreen);
                                if (_buddyForm != null && !_buddyForm.IsDisposed)
                                {
                                    _buddyForm.ShowExpression(OledMood.Charging, Color.FromArgb(52, 211, 153), 180);
                                    _buddyForm.ShowSpeechBubble("Đang sạc đầy năng lượng!", AccentGreen, 110);
                                }
                            });
                        }
                    }
                    else
                    {
                        _lastPowerOnline = online;
                        if (!online && ps.BatteryLifePercent > 0f && ps.BatteryLifePercent <= 0.15f &&
                            (DateTime.UtcNow - _lastLowBatWarnUtc).TotalMinutes >= 15)
                        {
                            _lastLowBatWarnUtc = DateTime.UtcNow;
                            if (!IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((MethodInvoker)delegate
                                {
                                    string msg = string.Format("Pin laptop còn {0}% — hãy cắm sạc và ưu tiên việc quan trọng nhé!", (int)(ps.BatteryLifePercent * 100));
                                    UpdateTopSpeechBanner(msg, Color.FromArgb(251, 191, 36));
                                    if (_buddyForm != null && !_buddyForm.IsDisposed)
                                        _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(251, 191, 36), 120);
                                });
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
                _isSessionLocked = true;
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                _isSessionLocked = false;
                _staticStreak = 0;
            }
        }

        private void EnsureAtLeastOneOledVisible()
        {
            if (_isSystemSuspended || _allowExit || IsDisposed) return;
            // Only force floating OLED visible when main window is closed/hidden via X (!Visible), NOT when minimized to taskbar.
            if (!Visible && (_floatingBuddyHiddenByUser || _buddyForm == null || _buddyForm.IsDisposed || !_buddyForm.Visible))
            {
                _floatingBuddyHiddenByUser = false;
                SyncFloatingWidget();
            }
        }

        private void SyncFloatingWidget()
        {
            RobotCharacter ch;
            lock (_configLock) { _config.ShowFloatingOledWidget = true; ch = _config.GetCharacter(); }

            if (!Visible && !_isSystemSuspended && !_allowExit)
                _floatingBuddyHiddenByUser = false;

            bool shouldShow = !_isSystemSuspended && !_allowExit && !_floatingBuddyHiddenByUser;
            if (shouldShow)
            {
                if (_buddyForm == null || _buddyForm.IsDisposed)
                {
                    _buddyForm = new OledBuddyForm();
                    int bw, bh;
                    lock (_configLock) { bw = _config.FloatingBuddyWidth; bh = _config.FloatingBuddyHeight; }
                    if (bw >= 210 && bh >= 190)
                    {
                        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                        _buddyForm.Size = new Size(bw, bh);
                        _buddyForm.Location = new Point(Math.Max(wa.Left + 4, wa.Right - bw - 12), Math.Max(wa.Top + 4, wa.Bottom - bh - 12));
                    }
                    _buddyForm.BuddyClicked += InteractWithRobot;
                    _buddyForm.OpenDashboardRequested += RestoreFromTray;
                    _buddyForm.CloseBuddyRequested += OnFloatingBuddyCloseToDashboard;
                    _buddyForm.PermanentExitRequested += ExecutePaidPermanentExit;
                    _buddyForm.SosCameraRequested += OnSosCameraTriggered;
                    _buddyForm.CalendarRequested += delegate { new CalendarForm(_plannerStore).Show(); };
                    _buddyForm.PlanGoalsRequested += delegate { new GoalsPlanForm(_plannerStore).Show(); };
                    _buddyForm.DeepBreatheRequested += delegate { new DeepBreatheForm().Show(); };
                    _buddyForm.PaintOverlayRequested += TogglePaintToolbarOverlay;
                    _buddyForm.BuddyMoved += delegate(Rectangle bounds)
                    {
                        for (int i = _openHabitPopups.Count - 1; i >= 0; i--)
                        {
                            if (_openHabitPopups[i].IsDisposed) { _openHabitPopups.RemoveAt(i); continue; }
                            _openHabitPopups[i].FollowAnchor(bounds);
                        }
                    };
                    _buddyForm.SetPermanentExitHidden(_recovery.IsNoExitLockedAt(DateTime.UtcNow));
                    _buddyForm.CuteAnimalsRequested += OpenCuteAnimalsUi;
                    _buddyForm.ToggleSleepRequested += ToggleSleep5MinFromUi;
                    _buddyForm.ToggleMuteRequested += ToggleRobotMuted;
                    _buddyForm.VolumeChanged += OnFloatingVolumeChanged;
                    _buddyForm.TutorExplainSelectionRequested += ExplainExternalSelection;
                    _buddyForm.TutorSnipRequested += SnipAndExplainExternal;
                    _buddyForm.QrScanScreenRequested += ScanQrFromScreen;
                    _buddyForm.BuddyPetted += delegate
                    {
                        bool mutedPet;
                        string langPet;
                        lock (_configLock) { mutedPet = _config.RobotMuted; langPet = AppL10n.NormalizeCode(_config.PreferredLanguage); }
                        bool silentLock = mutedPet || IsSilenceLockedForMicOrAi();
                        int styleIdx = (_buddyForm != null && !_buddyForm.IsDisposed) ? (_buddyForm.LastPetStyleIndex % 7) : 0;
                        OledMood[] moods = new OledMood[]
                        {
                            OledMood.LoveHeart, OledMood.SparkleStar, OledMood.CheeringJoy,
                            OledMood.WinkLeft, OledMood.CoolSunglasses, OledMood.DeterminedFire, OledMood.ChillCalm
                        };
                        Color[] cols = new Color[]
                        {
                            Color.FromArgb(244, 114, 182), Color.FromArgb(250, 204, 21), Color.FromArgb(52, 211, 153),
                            Color.FromArgb(167, 139, 250), Color.FromArgb(0, 240, 255), Color.FromArgb(251, 146, 60), Color.FromArgb(56, 189, 248)
                        };
                        string petLine;
                        switch (styleIdx)
                        {
                            case 0: petLine = AppL10n.Pick(langPet, "Hehe thích quá! Xoa đầu nữa đi bạn ơi!", "Hehe that feels lovely! Keep petting me!", "嘿嘿好舒服呀！再多摸摸我的头吧！", "えへへ気持ちいい！もっと撫でて！", "헤헤 기분 좋아요! 더 쓰다듬어 주세요!", "Hehe wie schön! Weiter streicheln!", "Héhé c'est doux ! Continue !", "¡Jeje qué gusto! ¡Sigue acariciando!"); break;
                            case 1: petLine = AppL10n.Pick(langPet, "Sao sáng lấp lánh nè! Năng lượng tăng vọt!", "Sparkling bright! Focus energy boosted!", "亮晶晶的！专注能量瞬间充满！", "キラキラ！集中エネルギー全開！", "반짝반짝! 집중 에너지 충전!", "Funkelnd hell! Fokus-Energie voll!", "Étincelant ! Énergie focus au max !", "¡Brillante! ¡Energía al máximo!"); break;
                            case 2: petLine = AppL10n.Pick(langPet, "Cảm ơn cái xoa đầu ấm áp! Mình sẽ canh thật kỹ!", "Thank you for the warm head pat! I've got your back!", "谢谢你温柔的摸头！我会认真守护你的！", "なでなでありがとう！しっかり見守るよ！", "따뜻한 손길 고마워요! 잘 지켜볼게요!", "Danke fürs Streicheln! Ich passe auf dich auf!", "Merci pour la caresse ! Je veille sur toi !", "¡Gracias por la caricia! ¡Te cuidaré bien!"); break;
                            case 3: petLine = AppL10n.Pick(langPet, "Nhột quá hehe! Hôm nay giữ vững phong độ nha!", "Haha that tickles! Stay sharp today!", "哈哈好痒呀！今天也要稳稳保持好状态！", "くすぐったい笑！今日も頑張ろう！", "간지러워요 하하! 오늘도 파이팅!", "Haha das kitzelt! Bleib heute stark!", "Haha ça chatouille ! Reste concentré !", "¡Jaja qué cosquillas! ¡Sigue firme hoy!"); break;
                            case 4: petLine = AppL10n.Pick(langPet, "Quá ngầu luôn! Bộ đôi chiến thắng không đối thủ!", "Super cool! Unstoppable focus team!", "超酷！咱们是最强专注拍档！", "超クール！無敵の集中コンビだね！", "완전 멋져요! 무적의 집중 콤비!", "Super cool! Unschlagbares Fokus-Team!", "Trop cool ! Équipe focus imbattable !", "¡Genial! ¡Equipo de enfoque imparable!"); break;
                            case 5: petLine = AppL10n.Pick(langPet, "Sạc đầy 200% ý chí! Quái vật xao nhãng không có cửa!", "200% willpower charged! Boss stands no chance!", "意志力已充能 200%！懒惰大魔王完全没机会！", "意志力200%充電！ボスに勝てるよ！", "의지력 200% 충전! 보스도 문제없어요!", "200% Willenskraft geladen! Boss chancenlos!", "Volonté à 200% ! Le Boss n'a aucune chance !", "¡Voluntad al 200%! ¡El Jefe no podrá!"); break;
                            default: petLine = AppL10n.Pick(langPet, "Thư giãn nhẹ một nhịp rồi mình làm việc tiếp nhé!", "Nice calm breather — ready for deep work!", "轻轻放松一下，然后继续高效工作吧！", "深呼吸してまた一緒に集中しよう！", "잠깐 쉬고 다시 힘내서 일해 봐요!", "Schöne Pause — bereit für Fokus!", "Petite pause calme — prêt à travailler !", "Buen respiro — ¡listos para seguir!"); break;
                        }
                        int[] burstStyles = new int[] { 2, 1, 3, 2, 1, 0, 3 };
                        Color pCol = cols[styleIdx];
                        _mainOled.ShowExpression(moods[styleIdx], pCol, 140);
                        _mainOled.TriggerCelebrationBurst(pCol, 18, burstStyles[styleIdx]);
                        if (_buddyForm != null && !_buddyForm.IsDisposed && !silentLock)
                            _buddyForm.ShowSpeechBubble(petLine, pCol, 95);
                        if (!silentLock) UpdateTopSpeechBanner(petLine, pCol);
                    };
                    _buddyForm.BuddyShaken += delegate
                    {
                        bool mutedShake;
                        string langShake;
                        lock (_configLock) { mutedShake = _config.RobotMuted; langShake = AppL10n.NormalizeCode(_config.PreferredLanguage); }
                        bool silentLock = mutedShake || IsSilenceLockedForMicOrAi();
                        _mainOled.ShowExpression(OledMood.Dizzy, Color.FromArgb(250, 204, 21), 130);
                        if (_buddyForm != null && !_buddyForm.IsDisposed)
                        {
                            _buddyForm.ShowExpression(OledMood.Dizzy, Color.FromArgb(250, 204, 21), 130);
                            if (!silentLock) _buddyForm.ShowSpeechBubble(langShake == "en" ? "Whoa dizzy @ @ easy there my friend!" : "Uiii chóng mặt quá @ @ nhẹ tay thôi bạn ơi!", Color.FromArgb(250, 204, 21), 95);
                        }
                    };
                    _buddyForm.BuddyResized += delegate(int nw, int nh)
                    {
                        lock (_configLock) { _config.FloatingBuddyWidth = nw; _config.FloatingBuddyHeight = nh; _config.Save(); }
                        RefreshCachedOwnBounds();
                    };
                    _buddyForm.LocationChanged += delegate { RefreshCachedOwnBounds(); };
                    _buddyForm.SizeChanged += delegate { RefreshCachedOwnBounds(); };
                    _buddyForm.VisibleChanged += delegate { RefreshCachedOwnBounds(); };
                    _buddyForm.FormClosed += delegate { RefreshCachedOwnBounds(); };
                    bool mutedNow;
                    string langNow;
                    int volNow;
                    lock (_configLock) { mutedNow = _config.RobotMuted; langNow = _config.PreferredLanguage; volNow = _config.AudioVolumePercent; }
                    _buddyForm.SetMutedUi(mutedNow);
                    _buddyForm.SetSilentAnimationBoost(mutedNow);
                    _buddyForm.SetVolumePercent(volNow);
                    _buddyForm.ApplyLanguage(langNow);
                }
                bool sleepingNow = _recovery.IsSleepingAt(DateTime.UtcNow) || DateTime.UtcNow < _pausedUntilUtc;
                _buddyForm.SetCharacter(ch);
                _buddyForm.SetMood(sleepingNow ? OledMood.Sleeping : OledMood.Guarding);
                _buddyForm.SetAuraAndAccessory(_recovery.AuraDay, _recovery.EquippedAccessoryId);
                RefreshSleepCycleUi();
                RefreshGameLockUi();
                if (_pomodoroSecondsLeft > 0)
                    _buddyForm.SetPomodoroText(string.Format("POMO {0:00}:{1:00}", _pomodoroSecondsLeft / 60, _pomodoroSecondsLeft % 60));
                        if (!_buddyForm.Visible)
                        {
                            _buddyForm.WindowState = FormWindowState.Normal;
                            _buddyForm.TopMost = true;
                            _buddyForm.Show();
                            _buddyForm.BringToFront();
                        }
                RefreshCachedOwnBounds();
            }
            else if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.AllowClose();
                _buddyForm.Close();
                _buddyForm.Dispose();
                _buddyForm = null;
                RefreshCachedOwnBounds();
            }
            UpdateFloatingToggleUi();
        }

        private void OnFloatingBuddyCloseToDashboard()
        {
            RestoreFromTray();
            Activate();
            _floatingBuddyHiddenByUser = true;
            SyncFloatingWidget();
        }

        private void ToggleFloatingOledVisibilityFromUi()
        {
            if (!_floatingBuddyHiddenByUser && (!Visible || WindowState == FormWindowState.Minimized))
                RestoreFromTray();
            _floatingBuddyHiddenByUser = !_floatingBuddyHiddenByUser;
            SyncFloatingWidget();
            if (_floatingBuddyHiddenByUser)
                UpdateTopSpeechBanner("Đã ẩn OLED nổi — luôn giữ màn hình chính hoặc OLED nổi bật!", TextMuted);
            else
                UpdateTopSpeechBanner("Đã bật lại OLED nổi trên màn hình!", AccentCyan);
        }

        private void UpdateFloatingToggleUi()
        {
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            bool visibleNow = !_floatingBuddyHiddenByUser && !_isSystemSuspended && !_allowExit;
            if (_btnFloatingOled != null && !_btnFloatingOled.IsDisposed)
            {
                _btnFloatingOled.Text = AppL10n.T(langNow, visibleNow ? "btn_hide_oled" : "btn_show_oled");
                _btnFloatingOled.BackColor = visibleNow ? Color.FromArgb(30, 58, 138) : Color.FromArgb(14, 116, 144);
                FitFlatButton(_btnFloatingOled, 84);
            }
            if (_trayFloatingMenuItem != null)
                _trayFloatingMenuItem.Text = langNow == "en"
                    ? (visibleNow ? "Hide Floating OLED" : "Show Floating OLED")
                    : (visibleNow ? "Ẩn OLED nổi (Góc màn hình)" : "Hiện lại OLED nổi (Góc màn hình)");
        }

        private void InteractWithRobot()
        {
            bool enabled, muted;
            lock (_configLock) { enabled = _config.MonitoringEnabled; muted = _config.RobotMuted; }

            DateTime nowUtc = DateTime.UtcNow;
            if (muted || IsSilenceLockedForMicOrAi())
            {
                _mainOled.TriggerHappyWink();
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.TriggerHappyWink();
                return;
            }
            if (!enabled || _recovery.IsSleepingAt(nowUtc) || nowUtc < _pausedUntilUtc)
            {
                TimeSpan rem = _recovery.IsSleepingAt(nowUtc)
                    ? _recovery.GetSleepRemaining(nowUtc)
                    : (_pausedUntilUtc > nowUtc ? (_pausedUntilUtc - nowUtc) : TimeSpan.Zero);
                string sleepTxt = string.Format("😴 Mình đang ngủ tạm ({0:00}:{1:00}). Bấm nút 'Bật' để bật lại bảo vệ ngay nhé!",
                    (int)Math.Max(0, rem.TotalMinutes), Math.Max(0, rem.Seconds));
                _mainOled.Mood = OledMood.Sleeping;
                UpdateTopSpeechBanner(sleepTxt, Color.FromArgb(251, 191, 36));
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Sleeping);
                    _buddyForm.ShowSpeechBubble(sleepTxt, Color.FromArgb(251, 191, 36), 95);
                }
                SpeakVoiceClip(VoiceClip.Paused, sleepTxt);
                return;
            }

            RobotSpeechStyle style = NextExpressiveSpeech();
            _mainOled.ShowExpression(style.Mood, style.AccentColor, 220);
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.ShowExpression(style.Mood, style.AccentColor, 220);
                _buddyForm.ShowSpeechBubble(style.Caption, style.AccentColor, 130);
            }
            UpdateTopSpeechBanner(style.Caption, style.AccentColor);
            SpeakVoiceClip(style.Clip, style.Caption);
        }

        private void SpeakUrgentAlarm(string captionText)
        {
            RobotCharacter ch;
            VoiceProfile prof;
            string lang;
            lock (_configLock)
            {
                ch = _config.GetCharacter();
                prof = _config.GetVoiceProfile();
                lang = _config.PreferredLanguage ?? "vi";
            }
            if (!IsDisposed && IsHandleCreated)
                BeginInvoke((MethodInvoker)delegate { _mainOled.SpeechCaption = captionText; });
            // Always speak exact theft alert text ("Có trộm! Có trộm!") even if robot is muted or in silent mode
            _voice.SpeakUrgentTextAsync(captionText, ch, prof, lang);
        }

        private void SpeakVoiceClip(VoiceClip clip, string captionText)
        {
            bool isUrgent = (clip == VoiceClip.AlertBlock || clip == VoiceClip.AlertImage);
            if (!isUrgent && IsSilenceLockedForMicOrAi())
                return;

            bool voiceOn, muted;
            RobotCharacter ch;
            VoiceProfile prof;
            string lang;
            lock (_configLock)
            {
                voiceOn = _config.EnableRobotVoice;
                muted = _config.RobotMuted;
                ch = _config.GetCharacter();
                prof = _config.GetVoiceProfile();
                lang = _config.PreferredLanguage ?? "vi";
            }

            if (!IsDisposed && IsHandleCreated && !muted)
                BeginInvoke((MethodInvoker)delegate { _mainOled.SpeechCaption = captionText; });

            if (voiceOn && !muted) _voice.PlayClipAsync(clip, ch, prof, lang, captionText);
        }

        private void OnVoiceSpeakingChanged(bool speaking)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (_mainOled != null && !_mainOled.IsDisposed) _mainOled.IsSpeaking = speaking;
                    if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.SetSpeaking(speaking);
                    if (_currentAlertForm != null && !_currentAlertForm.IsDisposed) _currentAlertForm.SetSpeaking(speaking);
                });
            }
            catch { }
        }

        private void LoadRecoveryToUi()
        {
            _recovery.EvaluateAchievements();
            int days = Math.Max(_recovery.GetCurrentCleanDays(), _recovery.TotalCleanDaysCheckedIn);
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }

            _lblRankXp.Text = _recovery.GetRankTitle(lang);
            _lblStreakMain.Text = string.Format(AppL10n.Pick(lang,
                "🔥 Chuỗi sạch: {0} ngày (Kỷ lục: {1})",
                "🔥 Streak: {0}d (Best: {1})",
                "🔥 连续清醒：{0} 天（最高：{1} 天）",
                "🔥 連続記録：{0}日（最高：{1}日）",
                "🔥 연속 기록: {0}일 (최고: {1}일)",
                "🔥 Serie: {0}T (Rekord: {1}T)",
                "🔥 Série : {0}j (Record : {1}j)",
                "🔥 Racha: {0}d (Mejor: {1}d)"), days, Math.Max(days, _recovery.BestStreakDays));
            _lblCoinsTop.Text = string.Format(AppL10n.Pick(lang,
                "💰 Tiền: {0} Gold", "💰 Gold: {0}", "💰 金币：{0}", "💰 所持：{0} G", "💰 골드: {0}", "💰 Gold: {0}", "💰 Or : {0}", "💰 Oro: {0}"), _recovery.Coins);
            AuraVisualSpec aura = RpgCatalog.GetAuraForDay(_recovery.AuraDay, lang);
            _lblAuraTop.Text = string.Format("🌟 {0}", aura.TierName);
            _lblAuraTop.ForeColor = _recovery.AuraDay > 0 ? aura.Primary : TextMuted;
            if (_pnlExpBar != null) _pnlExpBar.Invalidate();
            if (_lblAchievements != null) _lblAchievements.Text = FormatAchievementBadgeNames(_recovery.UnlockedAchievements, lang);
            if (_lblTriggerAnalytics != null) _lblTriggerAnalytics.Text = _recovery.GetTriggerInsightSummary();
            if (_lblUsageAnalytics != null) _lblUsageAnalytics.Text = _usageTracker.GetSummaryText();

            JournalEntry today = _recovery.GetOrCreateTodayEntry();
            if (_bossControl != null)
            {
                _bossControl.SetLanguage(lang);
                _bossControl.SetDailyBoss(RpgCatalog.GetDailyBossSpec(DateTime.Now, lang));
                _bossControl.BossHp = today.BossHpRemaining;
            }

            string qSig = string.Format("{0:yyyyMMdd}|{1}|{2}", DateTime.Now, lang, string.Join(",", today.CompletedQuests));
            if (_pnlQuestsList != null && !string.Equals(qSig, _lastQuestsSig, StringComparison.Ordinal))
            {
                _lastQuestsSig = qSig;
                _pnlQuestsList.SuspendLayout();
                _pnlQuestsList.Controls.Clear();
                List<DailyQuestDef> quests = RpgCatalog.GetDailyQuestsForDate(DateTime.Now);
                var fMark = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                var fRew = new Font("Segoe UI", 8f, FontStyle.Bold);
                var fTxtDone = new Font("Segoe UI", 8.6f, FontStyle.Bold);
                var fTxtPend = new Font("Segoe UI", 8.6f, FontStyle.Regular);

                for (int i = quests.Count - 1; i >= 0; i--)
                {
                    DailyQuestDef q = quests[i];
                    bool done = today.CompletedQuests.Contains(q.Id);

                    Color diffCol = q.Difficulty == QuestDifficulty.Easy ? Color.FromArgb(52, 211, 153)
                        : (q.Difficulty == QuestDifficulty.Medium ? Color.FromArgb(250, 204, 21) : Color.FromArgb(248, 113, 113));
                    string diffTag = q.Difficulty == QuestDifficulty.Easy
                        ? AppL10n.Pick(lang, "[DỄ]", "[EASY]", "[简单]", "[簡単]", "[쉬움]", "[LEICHT]", "[FACILE]", "[FÁCIL]")
                        : (q.Difficulty == QuestDifficulty.Medium
                            ? AppL10n.Pick(lang, "[VỪA]", "[MED]", "[中等]", "[普通]", "[보통]", "[MITTEL]", "[MOYEN]", "[MEDIO]")
                            : AppL10n.Pick(lang, "[KHÓ]", "[HARD]", "[困难]", "[難関]", "[어려움]", "[SCHWER]", "[DIFFICILE]", "[DIFÍCIL]"));
                    string fullText = string.Format("{0} {1}", diffTag, RpgCatalog.GetDailyQuestTitle(q, lang));
                    Size measured = TextRenderer.MeasureText(fullText, done ? fTxtDone : fTxtPend, new Size(218, 400), TextFormatFlags.WordBreak);
                    int cardHeight = Math.Max(52, measured.Height + 16);

                    var card = new Panel
                    {
                        Dock = DockStyle.Top,
                        Height = cardHeight,
                        BackColor = done ? Color.FromArgb(18, 42, 34) : Color.FromArgb(26, 33, 48),
                        Padding = new Padding(2, 4, 2, 4),
                        Cursor = done ? Cursors.Default : Cursors.Hand
                    };
                    card.Paint += delegate(object s, PaintEventArgs e)
                    {
                        using (var p = new Pen(done ? AccentGreen : Color.FromArgb(110, diffCol), 1.3f))
                            e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                    };

                    var lblMark = new Label
                    {
                        Text = done ? "✅" : "⬜",
                        Font = fMark,
                        ForeColor = done ? AccentGreen : diffCol,
                        Dock = DockStyle.Left,
                        Width = 30,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Cursor = card.Cursor,
                        UseMnemonic = false
                    };
                    var lblReward = new Label
                    {
                        Text = done ? "XONG" : string.Format("+{0} XP\n+{1} 💰\n-{2} HP", q.XpReward, q.CoinReward, q.BossDamage),
                        Font = fRew,
                        ForeColor = done ? AccentGreen : Color.FromArgb(250, 204, 21),
                        Dock = DockStyle.Right,
                        Width = 68,
                        TextAlign = ContentAlignment.MiddleRight,
                        Padding = new Padding(0, 0, 6, 0),
                        Cursor = card.Cursor,
                        UseMnemonic = false
                    };
                    var lblText = new Label
                    {
                        Text = fullText,
                        Font = done ? fTxtDone : fTxtPend,
                        ForeColor = done ? Color.FromArgb(110, 231, 183) : Color.White,
                        Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Cursor = card.Cursor,
                        UseMnemonic = false
                    };

                    if (!done)
                    {
                        EventHandler completeHandler = delegate
                        {
                            if (_recovery.CompleteQuestToday(q.Id, q.XpReward, q.CoinReward, q.BossDamage))
                            {
                                SoundFx.PlayBossHit();
                                JournalEntry latest = _recovery.GetOrCreateTodayEntry();
                                if (_bossControl != null) _bossControl.TriggerBossHit(q.BossDamage, latest.BossHpRemaining);
                                LoadRecoveryToUi();
                                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                                _mainOled.TriggerBurst(AccentGreen, 16);
                                if (latest.BossHpRemaining == 0)
                                {
                                    SoundFx.PlayWin();
                                    SpeakVoiceClip(VoiceClip.SosVictory, "Xuất sắc! Bạn đã tiêu diệt Boss hôm nay (+50 XP & +60 Gold)!");
                                }
                                else
                                {
                                    SpeakVoiceClip(VoiceClip.QuestDone, string.Format("Tấn công Boss -{0} HP! (+{1} XP, +{2} Gold)", q.BossDamage, q.XpReward, q.CoinReward));
                                }
                            }
                        };
                        card.Click += completeHandler;
                        lblMark.Click += completeHandler;
                        lblText.Click += completeHandler;
                        lblReward.Click += completeHandler;
                    }

                    card.Controls.Add(lblText);
                    card.Controls.Add(lblReward);
                    card.Controls.Add(lblMark);

                    var gap = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = BgPanel };
                    _pnlQuestsList.Controls.Add(gap);
                    _pnlQuestsList.Controls.Add(card);
                }
                _pnlQuestsList.ResumeLayout(true);
            }

            if (_cboMood.Items.Contains(today.Mood)) _cboMood.SelectedItem = today.Mood;
            else if (_cboMood.Items.Count > 0 && _cboMood.SelectedIndex < 0) _cboMood.SelectedIndex = 1;

            if (_cboTrigger.Items.Contains(today.TriggerTag)) _cboTrigger.SelectedItem = today.TriggerTag;
            else if (_cboTrigger.Items.Count > 0 && _cboTrigger.SelectedIndex < 0) _cboTrigger.SelectedIndex = 0;

            _txtJournalNote.Text = today.Note ?? "";
            if (_pnlCalendar != null) _pnlCalendar.Invalidate();
            LoadShopToUi();
        }

        private void LoadConfigToUi()
        {
            lock (_configLock)
            {
                _chkOcr.Checked = _config.EnableOcrFullScreen;
                _chkUrl.Checked = _config.EnableBrowserUrlCheck;
                _chkVisual.Checked = _config.EnableVisual18PlusCheck;
                _cboImgSensitivity.SelectedIndex = _config.ImageSensitivity == 0 ? 0 : 1;
                _numVisualCorr.Value = Math.Max(10, Math.Min(65, (decimal)(_config.VisualCorroborationThreshold * 100)));
                _numVisualStandalone.Value = Math.Max(18, Math.Min(80, (decimal)(_config.VisualStandaloneThreshold * 100)));
                _chkAllMonitors.Checked = _config.ScanAllMonitors;
                _chkBlockSocial.Checked = _config.BlockSocialMediaDistractions;
                _chkWaitEnter.Checked = _config.WaitForEnterBeforeClosing;
                _chkAutoClose.Checked = _config.AutoCloseTab;
                _chkAltF4.Checked = _config.CloseNonBrowserWithAltF4;
                _chkOverlay.Checked = _config.ShowOledAlertPopup;
                _chkVoice.Checked = _config.EnableRobotVoice;
                _chkRandomMotivation.Checked = _config.EnableRandomMotivation;
                _chkStartup.Checked = IsStartupEnabled();
                _chkHighRisk.Checked = _config.EnableHighRiskHours;
                _numRiskStartH.Value = Math.Max(0, Math.Min(23, _config.HighRiskStartHour));
                _numRiskEndH.Value = Math.Max(0, Math.Min(23, _config.HighRiskEndHour));
                _chkSafeSearch.Checked = _config.EnforceSafeSearchUrl;
                _chkEye20.Checked = _config.EnableEye202020;
                _chkHydration.Checked = _config.EnableHydrationReminder;
                if (_musicVolSlider != null && !_musicVolSlider.IsDisposed) _musicVolSlider.Value = _config.MusicVolumePercent;
                if (_lblMusicVolPct != null && !_lblMusicVolPct.IsDisposed) _lblMusicVolPct.Text = string.Format("♫ {0}%", _config.MusicVolumePercent);
                int profIdx = ProfileKeyToIndex(_config.ActiveProfileMode);
                if (profIdx >= 0 && profIdx < _cboProfile.Items.Count)
                {
                    _cboProfile.Tag = "loading";
                    _cboProfile.SelectedIndex = profIdx;
                    _cboProfile.Tag = null;
                }
                int sfxIdx = !_config.EnableSfx ? 2 : Math.Max(0, Math.Min(2, _config.SfxStyle));
                if (sfxIdx < _cboSfxStyle.Items.Count) _cboSfxStyle.SelectedIndex = sfxIdx;
                _config.PreferredLanguage = AppL10n.NormalizeCode(_config.PreferredLanguage);
                _numInterval.Value = Math.Max(500, Math.Min(10000, _config.ScanIntervalMs));
                _txtPin.Text = _config.PinCode ?? "";

                int chIdx = (int)_config.GetCharacter();
                SelectCharacterExclusive(chIdx, false);
                int vpIdx = (int)_config.GetVoiceProfile();
                if (vpIdx >= 0 && vpIdx < _cboVoiceProfile.Items.Count) _cboVoiceProfile.SelectedIndex = vpIdx;

                _lstKeywords.Items.Clear();
                foreach (var kw in _config.CustomBlockedKeywords) _lstKeywords.Items.Add(kw);
                _lstWhitelist.Items.Clear();
                foreach (var wl in _config.WhitelistedDomainsOrTitles) _lstWhitelist.Items.Add(wl);
            }
            SyncMuteUi();
            ApplyLanguageUi();
        }

        private void PersistKeywordLists()
        {
            lock (_configLock)
            {
                _config.CustomBlockedKeywords.Clear();
                foreach (var item in _lstKeywords.Items) _config.CustomBlockedKeywords.Add(item.ToString());
                _config.WhitelistedDomainsOrTitles.Clear();
                foreach (var item in _lstWhitelist.Items) _config.WhitelistedDomainsOrTitles.Add(item.ToString());
                _config.Save();
            }
            _inspector.InvalidateFrameCache();
        }

        private void OnSaveSettingsClick(object sender, EventArgs e)
        {
            if (!PromptPinIfNeeded()) return;

            lock (_configLock)
            {
                _config.EnableOcrFullScreen = _chkOcr.Checked;
                _config.EnableBrowserUrlCheck = _chkUrl.Checked;
                _config.EnableVisual18PlusCheck = _chkVisual.Checked;
                _config.ImageSensitivity = _cboImgSensitivity.SelectedIndex == 0 ? 0 : 1;
                _config.VisualCorroborationThreshold = (double)_numVisualCorr.Value / 100.0;
                _config.VisualStandaloneThreshold = (double)_numVisualStandalone.Value / 100.0;
                _config.ScanAllMonitors = _chkAllMonitors.Checked;
                _config.BlockSocialMediaDistractions = _chkBlockSocial.Checked;
                _config.WaitForEnterBeforeClosing = _chkWaitEnter.Checked;
                _config.AutoCloseTab = _chkAutoClose.Checked;
                _config.CloseNonBrowserWithAltF4 = _chkAltF4.Checked;
                _config.ShowOledAlertPopup = _chkOverlay.Checked;
                _config.EnableRobotVoice = _chkVoice.Checked;
                _config.EnableRandomMotivation = _chkRandomMotivation.Checked;
                _config.ShowFloatingOledWidget = true;
                _config.EnableHighRiskHours = _chkHighRisk.Checked;
                _config.HighRiskStartHour = (int)_numRiskStartH.Value;
                _config.HighRiskEndHour = (int)_numRiskEndH.Value;
                _config.EnforceSafeSearchUrl = _chkSafeSearch.Checked;
                _config.EnableEye202020 = _chkEye20.Checked;
                _config.EnableHydrationReminder = _chkHydration.Checked;
                _config.AutoHideDuringMeeting = false;
                _config.ActiveProfileMode = ProfileIndexToKey(_cboProfile.SelectedIndex);
                _config.SfxStyle = _cboSfxStyle.SelectedIndex >= 0 ? _cboSfxStyle.SelectedIndex : 0;
                _config.EnableSfx = (_config.SfxStyle != 2);
                SoundFx.StyleMode = _config.SfxStyle;
                SoundFx.Enabled = _config.EnableSfx;
                _config.PreferredLanguage = AppL10n.NormalizeCode(_config.PreferredLanguage);
                _config.ScanIntervalMs = (int)_numInterval.Value;
                _config.PinCode = _txtPin.Text.Trim();
                _config.Save();
            }

            int savedProfIdx = 0;
            lock (_configLock) { savedProfIdx = ProfileKeyToIndex(_config.ActiveProfileMode); }
            _inspector.InvalidateFrameCache();
            SetStartupEnabled(_chkStartup.Checked);
            ApplySelectedProfile(savedProfIdx, true);
            ApplyLanguageUi();
            SyncFloatingWidget();
            SpeakVoiceClip(VoiceClip.Safe1, "Đã lưu tất cả cài đặt bảo vệ!");
        }

        private void OnTestVoiceClick(object sender, EventArgs e)
        {
            _mainOled.TriggerHappyWink();
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            SpeakVoiceClip(VoiceClip.TestVoice, AppL10n.Pick(langNow,
                "Giọng nói tiếng Việt đang phát to và rõ ràng!",
                "Hi! My warm English voice is crystal clear and ready to support you.",
                "你好！温暖的中文女声清晰悦耳，随时准备陪伴并支持你！",
                "こんにちは！日本語の音声テスト、クリアに聞こえていますか？",
                "안녕하세요! 따뜻한 한국어 목소리가 또렷하게 들리고 있어요!",
                "Hallo! Meine deutsche Stimme ist klar und jederzeit für dich bereit!",
                "Coucou ! Ma voix française est claire et prête à t'accompagner !",
                "¡Hola! Mi voz en español suena nítida y lista para apoyarte siempre."));
        }

        private void OnTestAlertPopupClick(object sender, EventArgs e)
        {
            SpeakVoiceClip(VoiceClip.AlertBlock, "Mô phỏng cảnh báo phát hiện nội dung nhạy cảm!");
            ShowAlertAndNotify("Trình duyệt thử nghiệm (Demo)", "Lớp chữ OCR + Ảnh nhạy cảm (Mô phỏng)", "demo***", "Mô phỏng cảnh báo an toàn (không đóng cửa sổ)", true);
        }

        private void OnClearLogClick(object sender, EventArgs e)
        {
            if (!PromptPinIfNeeded()) return;
            if (_lvIncidents != null) _lvIncidents.Items.Clear();
            if (_lblTelemetryBlocked != null) _lblTelemetryBlocked.Text = "Số lần đã chặn & đóng tab 18+: 0";
            try { string logPath = AppConfig.GetLogPath(); if (File.Exists(logPath)) File.Delete(logPath); }
            catch { }
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            MarkCleanExitFiles();
            _allowExit = true;
        }

        private void UpdateStatusUi()
        {
            RobotCharacter ch;
            bool guardOn;
            lock (_configLock) { guardOn = _config.MonitoringEnabled; ch = _config.GetCharacter(); }

            bool noExitLocked = _recovery.IsNoExitLockedAt(DateTime.UtcNow);
            if (_btnMainPermanentExit != null)
            {
                _btnMainPermanentExit.Visible = !noExitLocked && _mainOled.Visible;
                _btnMainPermanentExit.Enabled = !noExitLocked;
            }
            if (_btnNoExit24h != null && !_btnNoExit24h.IsDisposed)
            {
                if (noExitLocked)
                {
                    TimeSpan rem = _recovery.GetNoExitRemaining(DateTime.UtcNow);
                    _btnNoExit24h.Text = string.Format("Khóa X: {0}g{1:00}p", (int)rem.TotalHours, rem.Minutes);
                    _btnNoExit24h.BackColor = Color.FromArgb(16, 185, 129);
                }
                else
                {
                    _btnNoExit24h.Text = "Bỏ thoát (1 ngày)";
                    _btnNoExit24h.BackColor = Color.FromArgb(37, 99, 235);
                }
            }
            if (_btnGuardToggle != null && !_btnGuardToggle.IsDisposed)
            {
                _btnGuardToggle.Text = guardOn ? "Canh gác: BẬT" : "Canh gác: TẮT";
                _btnGuardToggle.BackColor = guardOn ? Color.FromArgb(16, 185, 129) : Color.FromArgb(185, 28, 28);
            }

            bool sleepingNow = _recovery.IsSleepingAt(DateTime.UtcNow) || DateTime.UtcNow < _pausedUntilUtc;
            bool mutedNow;
            lock (_configLock) { mutedNow = _config.RobotMuted; }
            _mainOled.Character = ch;
            _mainOled.Mood = sleepingNow ? OledMood.Sleeping : OledMood.Guarding;
            _mainOled.AuraDay = _recovery.AuraDay;
            _mainOled.EquippedAccessoryId = _recovery.EquippedAccessoryId;
            _mainOled.BadgeText = string.Format("{0} • Cấp {1} • Ngày {2}/365",
                ch.ToString().ToUpperInvariant(), _recovery.GetLevel(), _recovery.AuraDay);

            if (mutedNow)
                _mainOled.SpeechCaption = "[Im lặng] Bấm 'Bật thoại' để trò chuyện lại";
            else if (string.IsNullOrEmpty(_mainOled.SpeechCaption))
                _mainOled.SpeechCaption = "Chạm vào mình để trò chuyện • Đồng hành tập trung 24/7";
            if (_trayIcon != null)
            {
                _trayIcon.Icon = CreateOledTrayIcon(!sleepingNow);
                _trayIcon.Text = sleepingNow ? "RoboGuard OLED - Đang ngủ tạm (5p)" : "RoboGuard OLED - Đang bảo vệ 24/7";
            }
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.SetMood(sleepingNow ? OledMood.Sleeping : OledMood.Guarding);
                _buddyForm.SetAuraAndAccessory(_recovery.AuraDay, _recovery.EquippedAccessoryId);
                _buddyForm.SetPermanentExitHidden(noExitLocked);
            }
            RefreshSleepCycleUi();
            if (_pnlOledStage != null) _pnlOledStage.Invalidate();
        }

        private void StartWakeListenerThread()
        {
            try
            {
                _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "RoboGuardOLED_WakeUp_Event");
                _wakeListenerThread = new Thread(delegate()
                {
                    while (_isRunning)
                    {
                        try
                        {
                            if (_wakeEvent.WaitOne() && _isRunning && !IsDisposed && IsHandleCreated)
                            {
                                BeginInvoke((MethodInvoker)delegate
                                {
                                    RestoreFromTray();
                                    SyncFloatingWidget();
                                });
                            }
                        }
                        catch { break; }
                    }
                })
                { IsBackground = true, Name = "RoboGuardWakeListener" };
                _wakeListenerThread.Start();
            }
            catch { }
        }

        private void StartMonitorThread()
        {
            _workerThread = new Thread(MonitorLoop) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "RoboGuardOledWorker" };
            _workerThread.SetApartmentState(ApartmentState.STA);
            _workerThread.Start();
        }

        private void MonitorLoop()
        {
            int guardianCheckTicks = 0;
            while (_isRunning)
            {
                int sleepMs = 1000;
                bool enabled = false;
                AppConfig snapshot = null;

                lock (_configLock) { enabled = _config.MonitoringEnabled; sleepMs = _config.ScanIntervalMs; snapshot = _config; }

                guardianCheckTicks++;
                if (guardianCheckTicks >= 3 && !_allowExit)
                {
                    guardianCheckTicks = 0;
                    if (!Program.IsGuardianAlive()) SpawnInstantGuardian();
                }

                if (_isSessionLocked || _isSystemSuspended)
                {
                    _inspector.ReleaseTemporaryBuffers();
                    Thread.Sleep(2500);
                    continue;
                }

                PowerStatus power = SystemInformation.PowerStatus;
                bool onBattery = (power.PowerLineStatus == PowerLineStatus.Offline);
                bool lowBattery = onBattery && power.BatteryLifePercent > 0f && power.BatteryLifePercent <= 0.25f;
                int baseInterval = onBattery ? Math.Max(sleepMs, lowBattery ? 2600 : 1800) : sleepMs;

                if (!enabled || DateTime.UtcNow < _cooldownUntilUtc || DateTime.UtcNow < _pausedUntilUtc)
                {
                    if (!enabled || DateTime.UtcNow < _pausedUntilUtc)
                        _inspector.ReleaseTemporaryBuffers();
                    if (DateTime.UtcNow < _pausedUntilUtc)
                    {
                        TimeSpan left = _pausedUntilUtc - DateTime.UtcNow;
                        UpdateTelemetryUi(new ForegroundInfo { ProcessName = "Paused", WindowTitle = "Tạm nghỉ hợp lệ" }, 0,
                            string.Format("Tạm nghỉ (tự bật lại sau {0:mm\\:ss})", left));
                    }
                    Thread.Sleep(Math.Min(baseInterval, 1000));
                    continue;
                }

                var sw = Stopwatch.StartNew();
                try
                {
                    ForegroundInfo fg = _inspector.GetForegroundInfo(snapshot.EnableBrowserUrlCheck);
                    if (!fg.IsOwnProcess && fg.Hwnd != IntPtr.Zero) _lastExternalHwnd = fg.Hwnd;
                    _usageTracker.RecordSlice(fg);

                    if (fg.IsOwnProcess || fg.Hwnd == IntPtr.Zero || ScreenInspector.IsRoboGuardCameraArena(fg))
                    {
                        _workStreakTicks = 0;
                        _staticStreak++;
                        if (_staticStreak == 6) _inspector.ReleaseTemporaryBuffers();
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds,
                            fg.Hwnd == IntPtr.Zero ? "Desktop tĩnh (0% GPU/OCR)" :
                            (ScreenInspector.IsRoboGuardCameraArena(fg) ? "Đang chơi Camera AI 5p (An toàn)" : "Bỏ qua (cửa sổ RoboGuard)"));
                        Thread.Sleep(Math.Min(3500, baseInterval + 600));
                        continue;
                    }

                    if (_inspector.ShouldDeferScanUntilEnter(fg, snapshot))
                    {
                        _staticStreak = 0;
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds, "Đang gõ tìm kiếm (chờ Enter)...");
                        Thread.Sleep(Math.Min(baseInterval, onBattery ? 700 : 450));
                        continue;
                    }

                    // Tier-1 fast path: check Window Title & Browser URL BEFORE taking any screenshot/OCR
                    DetectionResult tier1Res = _detector.Analyze(snapshot, fg, "", null);
                    if (tier1Res.IsDetected)
                    {
                        _workStreakTicks = 0;
                        _staticStreak = 0;
                        sw.Stop();
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds, "Chặn nhanh Tầng 1 (0% OCR/GPU)");
                        HandleViolation(fg, tier1Res, snapshot);
                        Thread.Sleep(baseInterval);
                        continue;
                    }

                    // Safe productivity IDE/Office/Desktop shell fast path: skip CopyFromScreen, OCR & Visual scan
                    if (ScreenInspector.IsProtectedWorkWindow(fg))
                    {
                        _workStreakTicks++;
                        if (_workStreakTicks == 120)
                        {
                            try
                            {
                                if (!IsDisposed && IsHandleCreated)
                                {
                                    BeginInvoke((MethodInvoker)delegate
                                    {
                                        _mainOled.ShowExpression(OledMood.CodingFocus, Color.FromArgb(56, 189, 248), 240);
                                        if (_buddyForm != null && !_buddyForm.IsDisposed)
                                            _buddyForm.ShowExpression(OledMood.CodingFocus, Color.FromArgb(56, 189, 248), 240);
                                    });
                                }
                            }
                            catch { }
                        }
                        _staticStreak++;
                        if (_staticStreak == 6) _inspector.ReleaseTemporaryBuffers();
                        sw.Stop();
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds, "Ứng dụng làm việc an toàn (Tiết kiệm pin 0% GPU/OCR)");
                        int prodSleep = onBattery ? Math.Max(baseInterval, 2800) : Math.Max(baseInterval, 1800);
                        Thread.Sleep(prodSleep);
                        continue;
                    }
                    _workStreakTicks = 0;

                    string ocrText = "";
                    Bitmap screenshot = null;
                    bool skippedStatic = false;

                    if (snapshot.EnableOcrFullScreen || snapshot.EnableVisual18PlusCheck)
                    {
                        List<Rectangle> masks = GetOwnWindowBoundsSafe();
                        bool multiMon = snapshot.ScanAllMonitors && Screen.AllScreens.Length > 1;
                        screenshot = _inspector.CaptureScreenReused(multiMon, masks);

                        if (!_inspector.HasSignificantScreenChange(screenshot, fg))
                        {
                            skippedStatic = true;
                            _staticStreak = Math.Min(12, _staticStreak + 1);
                            if (_staticStreak == 10) _inspector.ReleaseTemporaryBuffers();
                        }
                        else
                        {
                            _staticStreak = 0;
                            bool sameOcrWin = (fg.Hwnd == _lastOcrHwnd && string.Equals(fg.WindowTitle, _lastOcrTitle, StringComparison.Ordinal));
                            double minOcrGapMs = onBattery ? 2800.0 : 2000.0;
                            if (snapshot.EnableOcrFullScreen && _inspector.IsOcrAvailable &&
                                (!sameOcrWin || (DateTime.UtcNow - _lastOcrRunUtc).TotalMilliseconds >= minOcrGapMs))
                            {
                                ocrText = _inspector.ExtractTextViaOcr(screenshot);
                                _lastOcrHwnd = fg.Hwnd;
                                _lastOcrTitle = fg.WindowTitle ?? "";
                                _lastOcrRunUtc = DateTime.UtcNow;
                            }
                        }
                    }

                    if (skippedStatic)
                    {
                        sw.Stop();
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds, "Màn hình tĩnh (Tiết kiệm pin ~0% CPU)");
                        int idleStretch = _staticStreak >= 2
                            ? Math.Min(onBattery ? 4500 : 3200, baseInterval + _staticStreak * 350)
                            : baseInterval;
                        Thread.Sleep(idleStretch);
                        continue;
                    }
                    else
                    {
                        DetectionResult detection = _detector.Analyze(snapshot, fg, ocrText, screenshot);
                        sw.Stop();
                        UpdateTelemetryUi(fg, sw.ElapsedMilliseconds, onBattery ? "Đã quét (Chế độ Pin)" : "Đã quét chữ + ảnh");
                        if (detection.IsDetected) HandleViolation(fg, detection, snapshot);
                    }
                }
                catch { }

                int effectiveWait = _staticStreak >= 2
                    ? Math.Min(onBattery ? 4500 : 3200, baseInterval + _staticStreak * 300)
                    : baseInterval;
                int remaining = effectiveWait - (int)sw.ElapsedMilliseconds;
                Thread.Sleep(remaining > 80 ? remaining : 80);
            }
        }

        private void HandleViolation(ForegroundInfo fg, DetectionResult detection, AppConfig snapshot)
        {
            _cooldownUntilUtc = DateTime.UtcNow.AddMilliseconds(snapshot.CooldownAfterTriggerMs);
            _recovery.RecordTriggerHour(DateTime.Now.Hour);

            string actionMsg = "Chỉ hiển thị cảnh báo";
            if (snapshot.AutoCloseTab)
            {
                ShowAlertUiAsync(fg.WindowTitle, detection.DetectionSource, detection.ReasonMasked,
                    "Đang đóng tab ngay lập tức...", snapshot.ShowOledAlertPopup, snapshot.EnableRobotVoice, detection.IsImageDominant, detection.IsSocialDistraction);
                Thread.Sleep(55);
                actionMsg = TabCloser.CloseOffendingTab(fg, snapshot);
                _inspector.InvalidateFrameCache();
            }
            else
            {
                ShowAlertUiAsync(fg.WindowTitle, detection.DetectionSource, detection.ReasonMasked,
                    actionMsg, snapshot.ShowOledAlertPopup, snapshot.EnableRobotVoice, detection.IsImageDominant, detection.IsSocialDistraction);
            }

            RecordIncident(new IncidentRecord
            {
                Timestamp = DateTime.Now,
                AppName = string.IsNullOrEmpty(fg.ProcessName) ? "unknown" : fg.ProcessName,
                WindowTitle = fg.WindowTitle ?? "",
                DetectionSource = detection.DetectionSource,
                ReasonMasked = detection.ReasonMasked,
                ActionTaken = actionMsg
            });
        }

        private void SyncStageTimerState()
        {
            if (_stageExteriorTimer == null || IsDisposed) return;
            bool shouldRun = Visible && WindowState != FormWindowState.Minimized && !_allowExit;
            if (shouldRun && !_stageExteriorTimer.Enabled) _stageExteriorTimer.Start();
            else if (!shouldRun && _stageExteriorTimer.Enabled) _stageExteriorTimer.Stop();
        }

        private void RefreshCachedOwnBounds()
        {
            if (IsDisposed) return;
            try
            {
                var next = new List<Rectangle>(4);
                if (Visible && WindowState != FormWindowState.Minimized) next.Add(Bounds);
                if (_currentAlertForm != null && !_currentAlertForm.IsDisposed && _currentAlertForm.Visible) next.Add(_currentAlertForm.Bounds);
                if (_buddyForm != null && !_buddyForm.IsDisposed && _buddyForm.Visible) next.Add(_buddyForm.Bounds);
                if (_currentAnimalForm != null && !_currentAnimalForm.IsDisposed && _currentAnimalForm.Visible) next.Add(_currentAnimalForm.Bounds);
                lock (_boundsLock)
                {
                    _cachedOwnBounds.Clear();
                    _cachedOwnBounds.AddRange(next);
                }
            }
            catch { }
        }

        private List<Rectangle> GetOwnWindowBoundsSafe()
        {
            lock (_boundsLock)
            {
                return new List<Rectangle>(_cachedOwnBounds);
            }
        }

        private void UpdateTelemetryUi(ForegroundInfo fg, long elapsedMs, string note)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated || !Visible || !_drawerOpen) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    string appLabel = string.IsNullOrEmpty(fg.ProcessName) ? "Desktop" : fg.ProcessName;
                    string titleLabel = string.IsNullOrEmpty(fg.WindowTitle) ? "(Không tiêu đề)" : fg.WindowTitle;
                    if (titleLabel.Length > 72) titleLabel = titleLabel.Substring(0, 69) + "...";

                    if (_lblTelemetryApp != null) _lblTelemetryApp.Text = string.Format("Cửa sổ hiện tại: [{0}] {1}", appLabel, titleLabel);
                    if (_lblTelemetryScan != null) _lblTelemetryScan.Text = string.Format("Hiệu năng quét: {0} ms ({1})", elapsedMs, note);
                    if (_lblUsageAnalytics != null) _lblUsageAnalytics.Text = _usageTracker.GetSummaryText();
                    if (_lblTriggerAnalytics != null) _lblTriggerAnalytics.Text = _recovery.GetTriggerInsightSummary();
                });
            }
            catch { }
        }

        private void ShowAlertUiAsync(string windowTitle, string source, string reason, string action, bool showOverlay, bool useVoice, bool imageDominant, bool socialDistraction)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (useVoice)
                    {
                        VoiceClip clip = socialDistraction ? VoiceClip.Mot3 : (imageDominant ? VoiceClip.AlertImage : VoiceClip.AlertBlock);
                        string speech = socialDistraction
                            ? "Đã đóng trang mạng xã hội giải trí giúp bạn giữ tập trung!"
                            : "Cảnh báo! Đã chặn và đóng nội dung nhạy cảm.";
                        SpeakVoiceClip(clip, speech);
                    }
                    ShowAlertAndNotify(windowTitle, source, reason, action, showOverlay, socialDistraction);
                });
            }
            catch { }
        }

        private void ShowAlertAndNotify(string windowTitle, string source, string reason, string action, bool showOverlay, bool socialDistraction = false)
        {
            if (_trayIcon != null)
            {
                string tipTitle = socialDistraction ? "RoboGuard OLED: Đã đóng MXH giải trí!" : "RoboGuard OLED: Đã chặn nội dung nhạy cảm!";
                _trayIcon.ShowBalloonTip(3800, tipTitle, string.Format("Phát hiện: {0}\nXử lý: {1}", source, action), ToolTipIcon.Warning);
            }

            if (showOverlay)
            {
                if (_currentAlertForm != null && !_currentAlertForm.IsDisposed) _currentAlertForm.Close();
                _currentAlertForm = new OledAlertForm(_config.GetCharacter(), windowTitle, source, reason, action);
                _currentAlertForm.DefenseBreathingRequested += delegate
                {
                    RestoreFromTray();
                    OpenGameChooserUi();
                };
                _currentAlertForm.DefenseCuteAnimalsRequested += delegate
                {
                    RestoreFromTray();
                    OpenCuteAnimalsUi();
                };
                _currentAlertForm.DefenseChatRequested += delegate
                {
                    RestoreFromTray();
                    SetDrawerOpen(true);
                    if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                    if (_txtChatInput != null && !_txtChatInput.IsDisposed) _txtChatInput.Focus();
                };
                _currentAlertForm.VisibleChanged += delegate { RefreshCachedOwnBounds(); };
                _currentAlertForm.FormClosed += delegate { RefreshCachedOwnBounds(); };
                _currentAlertForm.Show();
                RefreshCachedOwnBounds();
            }
        }

        private void RecordIncident(IncidentRecord record)
        {
            try
            {
                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss}\t{1}\t{2}\t{3}\t{4}",
                    record.Timestamp, SanitizeTab(record.AppName), SanitizeTab(record.DetectionSource),
                    SanitizeTab(record.ReasonMasked), SanitizeTab(record.ActionTaken));
                File.AppendAllText(AppConfig.GetLogPath(), line + Environment.NewLine);
            }
            catch { }

            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    _recovery.IncrementBlockedAttempt();
                    if (_lvIncidents != null) AddIncidentToListView(record, true);
                    if (_lblTelemetryBlocked != null) _lblTelemetryBlocked.Text = "Số lần đã chặn & đóng tab 18+: " + _recovery.BlockedAttemptsCount;
                    LoadRecoveryToUi();
                });
            }
            catch { }
        }

        private void LoadExistingIncidents()
        {
            try
            {
                string logPath = AppConfig.GetLogPath();
                if (!File.Exists(logPath)) return;

                string[] lines = File.ReadAllLines(logPath);
                for (int i = lines.Length - 1; i >= 0; i--)
                {
                    string[] parts = lines[i].Split('\t');
                    if (parts.Length >= 5)
                    {
                        DateTime dt;
                        DateTime.TryParse(parts[0], out dt);
                        AddIncidentToListView(new IncidentRecord
                        {
                            Timestamp = dt, AppName = parts[1], DetectionSource = parts[2],
                            ReasonMasked = parts[3], ActionTaken = parts[4]
                        }, false);
                    }
                }
                if (_lblTelemetryBlocked != null)
                    _lblTelemetryBlocked.Text = "Số lần đã chặn & đóng tab 18+: " + _recovery.BlockedAttemptsCount;
            }
            catch { }
        }

        private void AddIncidentToListView(IncidentRecord r, bool insertTop)
        {
            if (_lvIncidents == null) return;
            var item = new ListViewItem(r.Timestamp.ToString("dd/MM HH:mm:ss"));
            item.SubItems.Add(r.AppName);
            item.SubItems.Add(r.DetectionSource);
            item.SubItems.Add(r.ReasonMasked);
            item.SubItems.Add(r.ActionTaken);

            if (insertTop) _lvIncidents.Items.Insert(0, item);
            else _lvIncidents.Items.Add(item);
        }

        private static string SanitizeTab(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

        private bool PromptPinIfNeeded()
        {
            string pin;
            lock (_configLock) { pin = _config.PinCode ?? ""; }
            if (string.IsNullOrEmpty(pin)) return true;

            using (var dlg = new Form())
            {
                dlg.Text = "Xác thực mã PIN";
                dlg.Size = new Size(340, 155);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = BgPanel;
                dlg.ForeColor = TextPrimary;

                var lbl = new Label { Text = "Nhập mã PIN để tiếp tục:", Location = new Point(16, 16), AutoSize = true };
                var txt = new TextBox { Location = new Point(16, 42), Size = new Size(290, 26), UseSystemPasswordChar = true, BackColor = BgInput, ForeColor = TextPrimary };
                var ok = CreateFlatButton("Xác nhận", AccentCyan, 95, 30);
                ok.Location = new Point(211, 78);
                ok.DialogResult = DialogResult.OK;
                dlg.AcceptButton = ok;

                dlg.Controls.Add(lbl); dlg.Controls.Add(txt); dlg.Controls.Add(ok);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (txt.Text.Trim() == pin) return true;
                    MessageBox.Show("Mã PIN không đúng!", "RoboGuard OLED", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }
        }

        private static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                    return key != null && key.GetValue("RoboGuardOLED") != null;
            }
            catch { return false; }
        }

        private static void SetStartupEnabled(bool enable)
        {
            try
            {
                string startupExe = Application.ExecutablePath;
                try
                {
                    string localExe = Path.Combine(AppConfig.GetAppDataDir(), "RoboGuardOLED.exe");
                    CameraGameServer.SyncAssetsToLocalAppDataIfAvailable();
                    if (enable)
                    {
                        if (!string.Equals(Path.GetFullPath(startupExe), Path.GetFullPath(localExe), StringComparison.OrdinalIgnoreCase))
                            File.Copy(startupExe, localExe, true);
                        startupExe = localExe;
                    }
                }
                catch { }

                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable) key.SetValue("RoboGuardOLED", "\"" + startupExe + "\"");
                        else if (key.GetValue("RoboGuardOLED") != null) key.DeleteValue("RoboGuardOLED");
                    }
                }

                if (enable)
                {
                    using (RegistryKey saKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"))
                    {
                        if (saKey != null)
                            saKey.SetValue("RoboGuardOLED", new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
                    }
                }
            }
            catch { }
        }

        private static Icon CreateOledTrayIcon(bool active)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Black);
                Color eyeColor = active ? Color.FromArgb(0, 240, 255) : Color.FromArgb(255, 176, 32);
                using (var pen = new Pen(eyeColor, 2f)) g.DrawRectangle(pen, 2, 4, 28, 24);
                using (var brush = new SolidBrush(eyeColor)) { g.FillRectangle(brush, 7, 11, 6, 8); g.FillRectangle(brush, 19, 11, 6, 8); }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private bool CheckAndResetHeartbeatLocks()
        {
            bool abnormal = false;
            try
            {
                string activePath = AppConfig.GetActiveLockPath();
                string cleanPath = AppConfig.GetCleanExitFlagPath();
                bool hadActive = File.Exists(activePath);
                bool hadClean = File.Exists(cleanPath);
                if (hadActive && !hadClean)
                {
                    _recovery.ApplyAbnormalTerminationPenalty();
                    abnormal = true;
                }
                if (hadClean) File.Delete(cleanPath);
                File.WriteAllText(activePath, Process.GetCurrentProcess().Id.ToString());
            }
            catch { }
            return abnormal;
        }

        private static void MarkCleanExitFiles()
        {
            try
            {
                File.WriteAllText(AppConfig.GetCleanExitFlagPath(), DateTime.UtcNow.ToString("o"));
                string activePath = AppConfig.GetActiveLockPath();
                if (File.Exists(activePath)) File.Delete(activePath);
            }
            catch { }
        }

        private static void SpawnInstantGuardian()
        {
            try
            {
                if (Program.IsGuardianAlive()) return;
                int myPid = Process.GetCurrentProcess().Id;
                string mainExe = Application.ExecutablePath;
                string guardianExe = AppConfig.GetGuardianExePath();
                try
                {
                    var srcInfo = new FileInfo(mainExe);
                    bool needCopy = !File.Exists(guardianExe);
                    if (!needCopy)
                    {
                        var dstInfo = new FileInfo(guardianExe);
                        needCopy = (dstInfo.Length != srcInfo.Length);
                    }
                    if (needCopy) File.Copy(mainExe, guardianExe, true);
                }
                catch { guardianExe = mainExe; }

                string args = string.Format("--guardian {0} \"{1}\"", myPid, mainExe);
                Program.StartDetachedProcess(guardianExe, args, true);
            }
            catch { }
        }

        private void RefreshSleepCycleUi()
        {
            if (IsDisposed) return;
            DateTime nowUtc = DateTime.UtcNow;
            bool sleeping = _recovery.IsSleepingAt(nowUtc);
            bool locked = _recovery.IsSleepLockedAt(nowUtc);
            TimeSpan rem = sleeping ? _recovery.GetSleepRemaining(nowUtc) : _recovery.GetSleepLockRemaining(nowUtc);
            string mmss = string.Format("{0:00}:{1:00}", (int)Math.Max(0, rem.TotalMinutes), Math.Max(0, rem.Seconds));

            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }

            if (_btnSleepToggle != null && !_btnSleepToggle.IsDisposed)
            {
                if (sleeping)
                {
                    _btnSleepToggle.Text = string.Format(AppL10n.T(lang, "btn_sleep_wake"), mmss);
                    _btnSleepToggle.BackColor = AccentGreen;
                    _btnSleepToggle.ForeColor = Color.White;
                }
                else if (locked)
                {
                    _btnSleepToggle.Text = string.Format(AppL10n.T(lang, "btn_sleep_locked"), mmss);
                    _btnSleepToggle.BackColor = Color.FromArgb(60, 32, 42);
                    _btnSleepToggle.ForeColor = Color.FromArgb(252, 165, 165);
                }
                else
                {
                    _btnSleepToggle.Text = AppL10n.T(lang, "btn_sleep_ready");
                    _btnSleepToggle.BackColor = Color.FromArgb(180, 83, 9);
                    _btnSleepToggle.ForeColor = Color.White;
                }
                FitFlatButton(_btnSleepToggle, 84);
            }

            if (_traySleepMenuItem != null)
            {
                if (sleeping) _traySleepMenuItem.Text = string.Format(AppL10n.T(lang, "buddy_sleep_wake"), mmss);
                else if (locked) _traySleepMenuItem.Text = string.Format(AppL10n.T(lang, "buddy_sleep_locked"), mmss);
                else _traySleepMenuItem.Text = AppL10n.T(lang, "buddy_sleep_ready");
            }

            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.SetSleepMenuState(lang, sleeping, locked, rem);
        }

        private void ToggleSleep5MinFromUi()
        {
            DateTime nowUtc = DateTime.UtcNow;
            RecoveryData.SleepToggleOutcome outcome = _recovery.ToggleTemporarySleep(nowUtc);
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }

            if (outcome == RecoveryData.SleepToggleOutcome.StartedSleep5Min)
            {
                _pausedUntilUtc = _recovery.GetSleepUntilUtc();
                _pauseCountdownTimer.Start();
                _mainOled.Mood = OledMood.Sleeping;
                string msg = lang == "vi"
                    ? "😴 Robot đang ngủ tạm 5 phút — Hết 5p sẽ tự bật bảo vệ & khóa nút ngủ trong 30 phút!"
                    : "😴 Sleeping for 5 minutes — Auto-resumes after 5m and locks sleep for 30 minutes!";
                UpdateTopSpeechBanner(msg, Color.FromArgb(251, 191, 36));
                if (_trayIcon != null) { _trayIcon.Icon = CreateOledTrayIcon(false); _trayIcon.Text = "RoboGuard OLED - Đang ngủ tạm (5p)"; }
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Sleeping);
                    _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(251, 191, 36), 120);
                }
                SpeakVoiceClip(VoiceClip.Paused, msg);
            }
            else if (outcome == RecoveryData.SleepToggleOutcome.WokeUpEarlyLocked30Min)
            {
                _pausedUntilUtc = DateTime.MinValue;
                _pauseCountdownTimer.Start();
                _mainOled.Mood = OledMood.Guarding;
                string msg = lang == "vi"
                    ? "🛡 Đã bật bảo vệ lại! Tính năng ngủ tạm được khóa 30 phút."
                    : "🛡 Protection resumed! Sleep button is now locked for 30 minutes.";
                UpdateTopSpeechBanner(msg, AccentGreen);
                if (_trayIcon != null) { _trayIcon.Icon = CreateOledTrayIcon(true); _trayIcon.Text = "RoboGuard OLED - Đang bảo vệ 24/7"; }
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Guarding);
                    _buddyForm.ShowSpeechBubble(msg, AccentGreen, 120);
                }
                SpeakVoiceClip(VoiceClip.Resumed, msg);
            }
            else
            {
                TimeSpan rem = _recovery.GetSleepLockRemaining(nowUtc);
                string mmss = string.Format("{0:00}:{1:00}", (int)Math.Max(0, rem.TotalMinutes), Math.Max(0, rem.Seconds));
                string msg = lang == "vi"
                    ? string.Format("🔒 Nút ngủ đang bị khóa còn {0} — giữ vững tập trung nhé!", mmss)
                    : string.Format("🔒 Sleep is locked for {0} more — stay focused!", mmss);
                _mainOled.TriggerBurst(Color.FromArgb(248, 113, 113), 10);
                UpdateTopSpeechBanner(msg, Color.FromArgb(248, 113, 113));
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.TriggerBurst(Color.FromArgb(248, 113, 113), 8);
                    _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(248, 113, 113), 100);
                }
                SpeakVoiceClip(VoiceClip.AlertBlock, msg);
            }
            RefreshSleepCycleUi();
        }

        private void RefreshGameLockUi()
        {
            if (IsDisposed) return;
            if (_btnPlayGame != null && !_btnPlayGame.IsDisposed)
            {
                _btnPlayGame.Text = "Trò chơi";
                _btnPlayGame.BackColor = AccentPurple;
                _btnPlayGame.ForeColor = Color.White;
            }
            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.SetSosLockedStyle(false);
        }

        private void OnPauseCountdownTick(object sender, EventArgs e)
        {
            DateTime nowUtc = DateTime.UtcNow;

            if (_recovery.TryCompleteExpiredSleep(nowUtc))
            {
                _pausedUntilUtc = DateTime.MinValue;
                _mainOled.Mood = OledMood.Guarding;
                string wakeMsg = "🛡 Đã hết 5 phút ngủ tạm — Tự động bật bảo vệ lại & Khóa nút ngủ 30 phút!";
                UpdateTopSpeechBanner(wakeMsg, AccentGreen);
                if (_trayIcon != null) { _trayIcon.Icon = CreateOledTrayIcon(true); _trayIcon.Text = "RoboGuard OLED - Đang bảo vệ 24/7"; }
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Guarding);
                    _buddyForm.ShowSpeechBubble("🛡 Hết 5p ngủ — Bảo vệ đã bật & Khóa ngủ 30p!", AccentGreen, 130);
                }
                SpeakVoiceClip(VoiceClip.Resumed, "Đã hết 5 phút ngủ tạm! Bảo vệ tự động bật lại và khóa tính năng ngủ trong 30 phút.");
                RefreshSleepCycleUi();
                return;
            }

            if (_recovery.IsSleepingAt(nowUtc))
            {
                _pausedUntilUtc = _recovery.GetSleepUntilUtc();
                TimeSpan sRem = _recovery.GetSleepRemaining(nowUtc);
                string txt = string.Format("😴 Đang ngủ tạm 5p — tự bật lại sau {0:00}:{1:00} (bấm 'Bật' để mở bảo vệ sớm)",
                    (int)Math.Max(0, sRem.TotalMinutes), Math.Max(0, sRem.Seconds));
                if (_lblTopSpeech != null) { _lblTopSpeech.Text = "» " + txt; _lblTopSpeech.ForeColor = Color.FromArgb(251, 191, 36); }
                RefreshSleepCycleUi();
                return;
            }

            if (_recovery.IsSleepLockedAt(nowUtc))
            {
                if (_pausedUntilUtc == DateTime.MinValue)
                {
                    RefreshSleepCycleUi();
                    return;
                }
            }
            else if (_recovery.TryClearExpiredSleepLock(nowUtc))
            {
                string unlockMsg = "🔓 Đã hết 30 phút khóa — Nút Ngủ 5p đã sẵn sàng khi cần!";
                UpdateTopSpeechBanner(unlockMsg, AccentCyan);
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                    _buddyForm.ShowSpeechBubble("🔓 Đã mở khóa nút Ngủ 5p!", AccentCyan, 100);
                RefreshSleepCycleUi();
                if (_pausedUntilUtc == DateTime.MinValue && !_recovery.IsGameLockedAt(nowUtc))
                {
                    _pauseCountdownTimer.Stop();
                    return;
                }
            }

            if (_pausedUntilUtc == DateTime.MinValue)
            {
                RefreshSleepCycleUi();
                if (!_recovery.IsGameLockedAt(nowUtc) && !_recovery.IsSleepLockedAt(nowUtc))
                    _pauseCountdownTimer.Stop();
                return;
            }

            TimeSpan rem = _pausedUntilUtc - nowUtc;
            if (rem.TotalSeconds <= 0)
            {
                _pausedUntilUtc = DateTime.MinValue;
                if (!_recovery.IsSleepLockedAt(nowUtc) && !_recovery.IsGameLockedAt(nowUtc)) _pauseCountdownTimer.Stop();
                _mainOled.Mood = OledMood.Guarding;
                UpdateTopSpeechBanner("🛡 Đã hết 15 phút tạm nghỉ — Hệ thống bảo vệ tự động bật lại!", AccentGreen);
                if (_trayIcon != null) { _trayIcon.Icon = CreateOledTrayIcon(true); _trayIcon.Text = "RoboGuard OLED - Đang bảo vệ 24/7"; }
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Guarding);
                    _buddyForm.ShowSpeechBubble("🛡 Đã hết 15p nghỉ — Tiếp tục tập trung thôi!", AccentGreen, 120);
                }
                SpeakVoiceClip(VoiceClip.Resumed, "Đã hết 15 phút tạm nghỉ! Tiếp tục bảo vệ cùng bạn.");
            }
            else
            {
                string txt = string.Format("⏸ Đang tạm nghỉ hợp lệ — tự bật lại sau {0:mm\\:ss}", rem);
                if (_lblTopSpeech != null) _lblTopSpeech.Text = txt;
            }
            RefreshSleepCycleUi();
        }

        private void OnRequestSafeExitOrPauseClick()
        {
            RobotCharacter ch;
            lock (_configLock) { ch = _config.GetCharacter(); }

            int waitSec = _recovery.RegisterRepeatKillCooldownSeconds();
            SpeakVoiceClip(VoiceClip.ExitPlea, string.Format("Khoan đã bạn ơi! Hãy chờ {0} giây để chắc chắn quyết định nhé.", waitSec));
            ExitDecision decision;
            using (var dlg = new ExitConfirmForm(ch, _recovery.GetCurrentCleanDays(), _recovery.Xp, _recovery.Coins))
            {
                dlg.SetInitialCooldownSeconds(waitSec);
                dlg.ShowDialog(Visible && WindowState != FormWindowState.Minimized ? (IWin32Window)this : null);
                decision = dlg.Decision;
            }

            if (decision == ExitDecision.StayAndPlayGame)
            {
                RestoreFromTray();
                OpenGameChooserUi();
                return;
            }
            if (decision == ExitDecision.TimedPause15Min)
            {
                _pausedUntilUtc = DateTime.UtcNow.AddMinutes(15);
                _pauseCountdownTimer.Start();
                _mainOled.Mood = OledMood.Sleeping;
                UpdateTopSpeechBanner("⏸ Đang tạm nghỉ hợp lệ — tự bật lại sau 15:00", Color.FromArgb(251, 191, 36));
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(OledMood.Sleeping);
                    _buddyForm.ShowSpeechBubble("⏸ Nghỉ 15 phút rồi tự bật lại nhé!", Color.FromArgb(251, 191, 36), 110);
                }
                return;
            }
            if (decision == ExitDecision.ConfirmExit)
            {
                if (!PromptPinIfNeeded()) return;
                MarkCleanExitFiles();
                StopGuardianProcessesCleanly();
                _allowExit = true;
                Close();
                return;
            }
            if (decision == ExitDecision.PermanentPaidExit)
            {
                ExecutePaidPermanentExit();
            }
        }

        private void ExecutePaidPermanentExit()
        {
            if (_recovery.IsNoExitLockedAt(DateTime.UtcNow))
            {
                TimeSpan rem = _recovery.GetNoExitRemaining(DateTime.UtcNow);
                MessageBox.Show(this, string.Format("Bạn đã cam kết Bỏ thoát hẳn (1 ngày)!\nCòn lại: {0:00} giờ {1:00} phút nữa nút thoát mới mở lại.", (int)rem.TotalHours, rem.Minutes), "Đang khóa bảo vệ 24 giờ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!PromptPinIfNeeded()) return;

            // Show SAD pleading expression on both main OLED and floating OLED while asking
            Color sadCol = Color.FromArgb(251, 146, 60);
            string sadMsg = "Bạn xác nhận bỏ cuộc sao? Đừng bỏ rơi mình nhé...";
            _mainOled.Mood = OledMood.Pleading;
            _mainOled.SpeechCaption = sadMsg;
            UpdateTopSpeechBanner("😢 " + sadMsg, sadCol);
            if (_buddyForm != null && !_buddyForm.IsDisposed)
            {
                _buddyForm.SetMood(OledMood.Pleading);
                _buddyForm.ShowSpeechBubble(sadMsg, sadCol, 200);
            }

            var dr = MessageBox.Show(
                string.Format(
                    "Bạn xác nhận bỏ cuộc chứ?\n\n" +
                    "Thoát hẳn RoboGuard ngay bây giờ sẽ KHÔNG tự mở lại, NHƯNG bạn phải trả giá:\n" +
                    "• Tương đương lỡ trượt chân hôm nay (ô lịch hôm nay chuyển ĐỎ)\n" +
                    "• Lùi 1 ngày chuỗi sạch & lùi 1 ngày Hào quang (từ {0} → {1} ngày)\n" +
                    "• MẤT SẠCH toàn bộ tiền ({2} Gold → 0 Gold)\n" +
                    "• KHÓA CỬA HÀNG hết ngày hôm nay (ngày mai mở lại mới mua được đồ)\n\n" +
                    "Bạn chắc chắn muốn bỏ cuộc & thoát hẳn ngay bây giờ?",
                    _recovery.AuraDay, Math.Max(0, _recovery.AuraDay - 1), _recovery.Coins),
                "Bạn xác nhận bỏ cuộc?",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dr != DialogResult.Yes)
            {
                bool sleepingNow = _recovery.IsSleepingAt(DateTime.UtcNow) || DateTime.UtcNow < _pausedUntilUtc;
                OledMood restoreMood = sleepingNow ? OledMood.Sleeping : OledMood.Guarding;
                _mainOled.Mood = restoreMood;
                _mainOled.TriggerHappyWink();
                string happyBack = "Cảm ơn bạn đã không bỏ cuộc! Tiếp tục giữ vững phong độ nhé!";
                _mainOled.SpeechCaption = happyBack;
                UpdateTopSpeechBanner("💚 " + happyBack, AccentGreen);
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                {
                    _buddyForm.SetMood(restoreMood);
                    _buddyForm.TriggerHappyWink();
                    _buddyForm.ShowSpeechBubble(happyBack, AccentGreen, 110);
                }
                return;
            }

            _recovery.ApplyPaidPermanentExitPenalty();
            _lastShopSig = "";
            LoadRecoveryToUi();
            LoadShopToUi();
            MarkCleanExitFiles();
            StopGuardianProcessesCleanly();
            _allowExit = true;
            Close();
        }

        private static void StopGuardianProcessesCleanly()
        {
            try
            {
                var gps = Process.GetProcessesByName("RoboGuardGuardian");
                for (int i = 0; i < gps.Length; i++)
                {
                    try { gps[i].Kill(); } catch { }
                    try { gps[i].Dispose(); } catch { }
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.WindowsShutDown)
            {
                MarkCleanExitFiles();
                _allowExit = true;
            }
            if (!_allowExit)
            {
                e.Cancel = true;
                if (e.CloseReason != CloseReason.TaskManagerClosing)
                {
                    NativeMethods.SetChatMouseVanishSuppressed(false);
                    Hide();
                    ShowInTaskbar = false;
                    EnsureAtLeastOneOledVisible();
                }
                return;
            }

            NativeMethods.SetChatMouseVanishSuppressed(false);
            MarkCleanExitFiles();
            SystemEvents.SessionEnding -= OnSessionEnding;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            _isRunning = false;
            UnregisterMainHotKeys();
            if (_pauseCountdownTimer != null) { _pauseCountdownTimer.Stop(); _pauseCountdownTimer.Dispose(); }
            if (_pomodoroTimer != null) { _pomodoroTimer.Stop(); _pomodoroTimer.Dispose(); }
            if (_wellnessTimer != null) { _wellnessTimer.Stop(); _wellnessTimer.Dispose(); }
            if (_downloadsWatcher != null) { _downloadsWatcher.EnableRaisingEvents = false; _downloadsWatcher.Dispose(); }
            FocusSoundEngine.Stop();
            _usageTracker.Save();
            try { if (_wakeEvent != null) _wakeEvent.Set(); } catch { }
            try { if (_wakeEvent != null) _wakeEvent.Close(); } catch { }
            if (_motivationTimer != null) { _motivationTimer.Stop(); _motivationTimer.Dispose(); }
            if (_stageExteriorTimer != null) { _stageExteriorTimer.Stop(); _stageExteriorTimer.Dispose(); }
            if (_micElapsedTimer != null) { _micElapsedTimer.Stop(); _micElapsedTimer.Dispose(); }
            MicWavRecorder.CancelRecording();
            try { if (_workerThread != null && _workerThread.IsAlive) _workerThread.Join(500); }
            catch { }

            if (_buddyForm != null && !_buddyForm.IsDisposed) { _buddyForm.AllowClose(); _buddyForm.Close(); _buddyForm.Dispose(); }
            if (_currentAnimalForm != null && !_currentAnimalForm.IsDisposed) { _currentAnimalForm.Close(); _currentAnimalForm.Dispose(); }
            if (_currentAlertForm != null && !_currentAlertForm.IsDisposed) { _currentAlertForm.Close(); _currentAlertForm.Dispose(); }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            if (_cameraGameServer != null) _cameraGameServer.Dispose();
            if (_ytMusicHost != null) _ytMusicHost.Dispose();
            for (int hi = _openHabitPopups.Count - 1; hi >= 0; hi--)
            {
                try { if (!_openHabitPopups[hi].IsDisposed) _openHabitPopups[hi].Dispose(); } catch { }
            }
            _openHabitPopups.Clear();
            _voice.Dispose();
            _inspector.Dispose();
            base.OnFormClosing(e);
        }

        private void UpdateGlobalHotkeysState()
        {
            bool shouldRegister = !IsDisposed && IsHandleCreated && Visible && WindowState != FormWindowState.Minimized && !_allowExit;
            if (shouldRegister && !_hotkeysRegistered)
            {
                const uint MOD_CTRL_SHIFT = 0x0002 | 0x0004 | 0x4000;
                NativeMethods.RegisterHotKey(Handle, 101, MOD_CTRL_SHIFT, (uint)Keys.E);
                NativeMethods.RegisterHotKey(Handle, 102, MOD_CTRL_SHIFT, (uint)Keys.S);
                NativeMethods.RegisterHotKey(Handle, 103, MOD_CTRL_SHIFT, (uint)Keys.Q);
                _hotkeysRegistered = true;
            }
            else if (!shouldRegister && _hotkeysRegistered)
            {
                UnregisterMainHotKeys();
            }
        }

        private void UnregisterMainHotKeys()
        {
            if (!_hotkeysRegistered || !IsHandleCreated) return;
            try
            {
                NativeMethods.UnregisterHotKey(Handle, 101);
                NativeMethods.UnregisterHotKey(Handle, 102);
                NativeMethods.UnregisterHotKey(Handle, 103);
            }
            catch { }
            _hotkeysRegistered = false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && Visible && WindowState != FormWindowState.Minimized) // WM_HOTKEY
            {
                int id = m.WParam.ToInt32();
                if (id == 101) { ExplainExternalSelection(); return; }
                if (id == 102) { SnipAndExplainExternal(); return; }
                if (id == 103) { ScanQrFromScreen(); return; }
            }
            base.WndProc(ref m);
        }

        // Shortcuts use Ctrl+Shift+<Key> and are ONLY active when Main RoboGuard OLED window is open!
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Space) || keyData == (Keys.Alt | Keys.Q))
            {
                OpenQuickCommandPalette();
                return true;
            }
            if (keyData == Keys.P && _oledGame != null && _oledGame.Visible)
            {
                _oledGame.TogglePause();
                return true;
            }
            if (Visible && WindowState != FormWindowState.Minimized)
            {
                if (keyData == (Keys.Control | Keys.Shift | Keys.C))
                {
                    SetDrawerOpen(true);
                    if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                    if (_txtChatInput != null && !_txtChatInput.IsDisposed) _txtChatInput.Focus();
                    return true;
                }
                if (keyData == (Keys.Control | Keys.Shift | Keys.S)) { SnipAndExplainExternal(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.E)) { ExplainExternalSelection(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.Q)) { ScanQrFromScreen(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.D)) { OnTranslateClipboardClick(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.A)) { OpenCuteAnimalsUi(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.P)) { TogglePomodoro25(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.Z)) { ToggleSleep5MinFromUi(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.M)) { ToggleRobotMuted(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.R)) { CycleFocusSound(); return true; }
                if (keyData == (Keys.Control | Keys.Shift | Keys.G)) { SetDrawerOpen(!_drawerOpen); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void StartDownloadsWatcher()
        {
            try
            {
                string dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                if (!Directory.Exists(dl)) return;
                _downloadsWatcher = new FileSystemWatcher(dl)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName
                };
                FileSystemEventHandler onFile = delegate(object s, FileSystemEventArgs ev)
                {
                    try
                    {
                        string name = ev.Name ?? "";
                        string lower = name.ToLowerInvariant();
                        if (lower.EndsWith(".tmp") || lower.EndsWith(".crdownload") || lower.EndsWith(".part")) return;
                        DetectionResult dr = _detector.Analyze(
                            _config,
                            new ForegroundInfo { ProcessName = "explorer", WindowTitle = name },
                            name,
                            null);
                        if (dr.IsDetected && (DateTime.UtcNow - _lastDownloadsWarnUtc).TotalSeconds >= 8)
                        {
                            _lastDownloadsWarnUtc = DateTime.UtcNow;
                            ShowAlertUiAsync("Downloads: " + name, "Cảnh báo Tệp Tải Xuống", dr.ReasonMasked,
                                "Phát hiện tệp nghi vấn trong thư mục Downloads!", true, _config.EnableRobotVoice, false, false);
                        }
                    }
                    catch { }
                };
                _downloadsWatcher.Created += onFile;
                _downloadsWatcher.Renamed += delegate(object s, RenamedEventArgs ev) { onFile(s, ev); };
                _downloadsWatcher.EnableRaisingEvents = true;
            }
            catch { }
        }

        private void OnRollGachaClick()
        {
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            if (_recovery.IsShopLockedToday(DateTime.Now))
            {
                SoundFx.PlayMiss();
                MessageBox.Show(AppL10n.Pick(langNow,
                    "Cửa hàng đã bị khóa hôm nay! Hãy quay lại vào ngày mai nhé.",
                    "Shop is locked today! Come back tomorrow!",
                    "商店今日已锁定！明天再来吧！",
                    "本日のショップはロック中です！明日またどうぞ！",
                    "오늘 상점이 잠겼습니다! 내일 다시 오세요!",
                    "Shop ist heute gesperrt! Komm morgen wieder!",
                    "Boutique verrouillée aujourd'hui ! Reviens demain !",
                    "¡Tienda bloqueada hoy! ¡Vuelve mañana!"), "Gacha 500 Gold", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_recovery.Coins < 500)
            {
                SoundFx.PlayMiss();
                MessageBox.Show(string.Format(AppL10n.Pick(langNow,
                    "Cần 500 Gold để mở Hộp Gacha Bí Ẩn (bạn đang có {0} Gold).\nHoàn thành thêm nhiệm vụ hằng ngày để tích vàng nhé!",
                    "You need 500 Gold to open the Mystery Gacha Box (you have {0} Gold).",
                    "开启神秘盲盒需要 500 金币（当前拥有 {0} 金币）。",
                    "ガチャには 500 G 必要です（所持：{0} G）。",
                    "가챠를 열려면 500 골드가 필요합니다 (보유: {0} G).",
                    "Du brauchst 500 Gold für die Gacha-Box (aktuell: {0} Gold).",
                    "Il faut 500 Or pour ouvrir le coffre Gacha (tu as {0} Or).",
                    "Necesitas 500 Oro para abrir la caja Gacha (tienes {0} Oro)."), _recovery.Coins),
                    "Gacha 500 Gold", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult confirm = MessageBox.Show(this,
                AppL10n.Pick(langNow,
                    "🎲 Xác nhận dùng 500 Gold để quay Hộp Gacha Bí Ẩn?\n\n• Có thể trúng từ Common → Null cực hiếm!\n• Sau khi quay Gacha, Cửa hàng sẽ KHÓA đến ngày mai mới mở lại.",
                    "🎲 Spend 500 Gold to open a Mystery Gacha Box?\n\n• Win from Common → Ultra-rare Null items!\n• The Shop will lock until tomorrow after rolling.",
                    "🎲 确认花费 500 金币开启神秘盲盒吗？\n\n• 可开出 Common → Null 超稀有装备！\n• 开启后商店将锁定至明天。",
                    "🎲 500 G を消費してガチャを開きますか？\n\n• Common〜Nullのアイテムが出現！\n• 開封後、ショップは明日までロックされます。",
                    "🎲 500 골드로 가챠 상자를 여시겠습니까?\n\n• Common ~ Null 등급 획득 가능!\n• 개봉 후 상점은 내일까지 잠깁니다.",
                    "🎲 500 Gold für die Gacha-Box ausgeben?\n\n• Chance auf Common bis Null!\n• Der Shop wird danach bis morgen gesperrt.",
                    "🎲 Dépenser 500 Or pour un coffre Gacha ?\n\n• De Common à Null rarissime !\n• La boutique sera fermée jusqu'à demain.",
                    "🎲 ¿Gastar 500 Oro en una caja Gacha?\n\n• ¡Desde Common hasta Null!\n• La tienda se cerrará hasta mañana."),
                "Gacha 500 Gold", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            GachaRollResult roll = _recovery.RollShopGacha(500, _rng);
            if (!roll.Success)
            {
                SoundFx.PlayMiss();
                MessageBox.Show(roll.ErrorMessage, "Gacha", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (var reveal = new GachaOpenForm(roll, langNow))
            {
                reveal.ShowDialog(this);
            }
            _lastShopSig = "";
            LoadShopToUi();
            LoadRecoveryToUi();
            UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
        }

        private void TogglePomodoro25()
        {
            string langNow;
            lock (_configLock) { langNow = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            using (var hub = new PomodoroFocusForm(_focusStats, _pomodoroSecondsLeft > 0, _pomodoroSecondsLeft, _pomodoroIsBreakPhase, langNow))
            {
                DialogResult dr = hub.ShowDialog(this);
                if (dr == DialogResult.Abort && hub.StopCurrentRequested)
                {
                    _pomodoroTimer.Stop();
                    _pomodoroSecondsLeft = 0;
                    _pomodoroIsBreakPhase = false;
                    _mainOled.PomodoroText = "";
                    if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.SetPomodoroText("");
                    if (_btnPomodoro != null && !_btnPomodoro.IsDisposed)
                    {
                        _btnPomodoro.Text = AppL10n.T(langNow, "btn_pomo");
                        _btnPomodoro.BackColor = Color.FromArgb(234, 88, 12);
                    }
                    UpdateTopSpeechBanner("Đã dừng phiên tập trung.", TextMuted);
                }
                else if (dr == DialogResult.OK && hub.StartRequest != null)
                {
                    _pomodoroBreakMinutes = hub.StartRequest.BreakMinutes;
                    _pomodoroAutoBreak = hub.StartRequest.AutoCycleBreak;
                    _pomodoroGoalText = hub.StartRequest.GoalText ?? "";
                    _pomodoroIsBreakPhase = false;
                    if (hub.StartRequest.StrictShield)
                        lock (_configLock) { _config.BlockSocialMediaDistractions = true; }
                    StartPomodoroSession(hub.StartRequest.FocusMinutes);
                }
            }
        }

        private void StartPomodoroSession(int minutes)
        {
            _pomodoroTotalMinutes = Math.Max(5, Math.Min(120, minutes));
            _pomodoroSecondsLeft = _pomodoroTotalMinutes * 60;
            _pomodoroIsBreakPhase = false;
            string hud = string.Format("POMO {0:00}:00", _pomodoroTotalMinutes);
            _mainOled.PomodoroText = hud;
            _mainOled.ShowExpression(OledMood.DeterminedFire, Color.FromArgb(251, 146, 60), 180);
            if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.SetPomodoroText(hud);
            if (_btnPomodoro != null && !_btnPomodoro.IsDisposed)
            {
                _btnPomodoro.Text = string.Format("Dừng {0:00}:00", _pomodoroTotalMinutes);
                _btnPomodoro.BackColor = AccentGreen;
            }
            _pomodoroTimer.Start();
            string goalNote = string.IsNullOrEmpty(_pomodoroGoalText) ? "" : (" — Mục tiêu: " + _pomodoroGoalText);
            UpdateTopSpeechBanner(string.Format("Bắt đầu phiên tập trung {0} phút{1}!", _pomodoroTotalMinutes, goalNote), AccentCyan);
        }

        private void OnPomodoroTick(object sender, EventArgs e)
        {
            if (_pomodoroSecondsLeft <= 0)
            {
                _pomodoroTimer.Stop();
                return;
            }
            _pomodoroSecondsLeft--;
            int mm = _pomodoroSecondsLeft / 60;
            int ss = _pomodoroSecondsLeft % 60;
            string prefix = _pomodoroIsBreakPhase ? "NGHỈ" : "POMO";
            string hud = string.Format("{0} {1:00}:{2:00}", prefix, mm, ss);
            _mainOled.PomodoroText = _pomodoroSecondsLeft > 0 ? hud : "";
            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.SetPomodoroText(_pomodoroSecondsLeft > 0 ? hud : "");
            if (_btnPomodoro != null && !_btnPomodoro.IsDisposed)
            {
                _btnPomodoro.Text = _pomodoroSecondsLeft > 0 ? string.Format("{0} {1:00}:{2:00}", _pomodoroIsBreakPhase ? "Nghỉ" : "Dừng", mm, ss) : "Pomodoro Pro";
                if (_pomodoroSecondsLeft <= 0) _btnPomodoro.BackColor = Color.FromArgb(234, 88, 12);
            }

            if (_pomodoroSecondsLeft <= 0)
            {
                if (!_pomodoroIsBreakPhase)
                {
                    SoundFx.PlayWin();
                    _recovery.RecordPomodoroCompleted();
                    _focusStats.RecordCompleted(_pomodoroTotalMinutes);
                    _usageTracker.AddPomodoroMinutes(_pomodoroTotalMinutes);
                    LoadRecoveryToUi();
                    UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                    _mainOled.ShowExpression(OledMood.CheeringJoy, AccentGreen, 220);

                    if (_pomodoroAutoBreak && _pomodoroBreakMinutes > 0)
                    {
                        _pomodoroIsBreakPhase = true;
                        _pomodoroSecondsLeft = _pomodoroBreakMinutes * 60;
                        new PomodoroTransitionForm(true, _pomodoroBreakMinutes).Show();
                        UpdateTopSpeechBanner(string.Format("🎉 Hoàn thành {0}p! (+35 XP, +25 Gold) — Nghỉ {1} phút, đứng dậy uống nước nhé!", _pomodoroTotalMinutes, _pomodoroBreakMinutes), AccentGreen);
                        SpeakVoiceClip(VoiceClip.QuestDone, "Xuất sắc! Đã hoàn thành phiên tập trung, hãy nghỉ ngơi vài phút nhé!");
                        return;
                    }
                    _pomodoroTimer.Stop();
                    UpdateTopSpeechBanner(string.Format("Hoàn thành Pomodoro {0} phút! (+35 XP, +25 Gold)!", _pomodoroTotalMinutes), AccentGreen);
                    SpeakVoiceClip(VoiceClip.QuestDone, "Xuất sắc! Đã hoàn thành phiên tập trung Pomodoro!");
                }
                else
                {
                    _pomodoroIsBreakPhase = false;
                    _pomodoroSecondsLeft = _pomodoroTotalMinutes * 60;
                    new PomodoroTransitionForm(false, _pomodoroTotalMinutes).Show();
                    _mainOled.ShowExpression(OledMood.SparkleStar, AccentCyan, 180);
                    UpdateTopSpeechBanner(string.Format("⛩ Hết giờ nghỉ rồi! Tự động quay lại phiên tập trung {0} phút!", _pomodoroTotalMinutes), AccentCyan);
                }
            }
        }

        private void OnMusicVolumeChanged(int percent, bool saveNow)
        {
            int p = Math.Max(0, Math.Min(100, percent));
            FocusSoundEngine.SetMusicVolume(p);
            if (_ytMusicHost != null) _ytMusicHost.SetVolumePercent(p);
            if (_lblMusicVolPct != null && !_lblMusicVolPct.IsDisposed)
                _lblMusicVolPct.Text = string.Format("♫ {0}%", p);
            if (_musicVolSlider != null && !_musicVolSlider.IsDisposed && _musicVolSlider.Value != p)
                _musicVolSlider.Value = p;
            if (_lblMusicMenuVol != null && !_lblMusicMenuVol.IsDisposed)
                _lblMusicMenuVol.Text = string.Format("ÂM LƯỢNG NHẠC: {0}%", p);
            if (_musicMenuSlider != null && !_musicMenuSlider.IsDisposed && _musicMenuSlider.Value != p)
                _musicMenuSlider.Value = p;
            if (saveNow)
            {
                lock (_configLock)
                {
                    _config.MusicVolumePercent = p;
                    _config.Save();
                }
            }
        }

        private void ShowFocusMusicMenu()
        {
            if (_musicMenu == null || _btnFocusSound == null) return;
            string lang;
            int musicVol;
            lock (_configLock)
            {
                lang = _config.PreferredLanguage ?? "vi";
                musicVol = _config.MusicVolumePercent;
            }
            _musicMenu.Items.Clear();

            var volPanel = new Panel { Size = new Size(216, 72), BackColor = Color.FromArgb(14, 20, 34), Padding = new Padding(8, 6, 8, 4) };
            _lblMusicMenuVol = new Label
            {
                Location = new Point(8, 4), Size = new Size(200, 16),
                ForeColor = Color.FromArgb(125, 249, 255),
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Text = string.Format("ÂM LƯỢNG NHẠC: {0}%", musicVol)
            };
            _musicMenuSlider = new OledVolumeSlider { Location = new Point(8, 22), Size = new Size(200, 22), BackColor = Color.FromArgb(14, 20, 34), Value = musicVol };
            _musicMenuSlider.ValueChanged += delegate(int val, bool finalCommit) { OnMusicVolumeChanged(val, finalCommit); };

            var presetRow = new FlowLayoutPanel { Location = new Point(6, 46), Size = new Size(204, 24), WrapContents = false, BackColor = Color.Transparent };
            int[] presets = new int[] { 20, 45, 75, 100 };
            for (int pi = 0; pi < presets.Length; pi++)
            {
                int pv = presets[pi];
                var pb = new Button
                {
                    Text = pv + "%", Size = new Size(46, 20), Margin = new Padding(2, 0, 2, 0),
                    FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(24, 36, 56), ForeColor = TextPrimary,
                    Font = new Font("Segoe UI", 7.4f, FontStyle.Bold), Cursor = Cursors.Hand, TabStop = false
                };
                pb.FlatAppearance.BorderSize = 1;
                pb.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
                pb.Click += delegate { OnMusicVolumeChanged(pv, true); SoundFx.PlayClick(); };
                presetRow.Controls.Add(pb);
            }
            volPanel.Controls.Add(_lblMusicMenuVol);
            volPanel.Controls.Add(_musicMenuSlider);
            volPanel.Controls.Add(presetRow);
            _musicMenu.Items.Add(new ToolStripControlHost(volPanel) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = volPanel.Size });
            _musicMenu.Items.Add(new ToolStripSeparator());

            var mixItem = new ToolStripMenuItem((FocusSoundEngine.AutoMixEnabled ? "✓ " : "   ") + "🎲 " + AppL10n.T(lang, "btn_automix_on"))
            {
                BackColor = Color.FromArgb(14, 20, 34), ForeColor = TextPrimary
            };
            mixItem.Click += delegate { ToggleFocusAutoMixUi(); };
            _musicMenu.Items.Add(mixItem);
            _musicMenu.Items.Add(new ToolStripSeparator());
            for (int i = 0; i <= 8; i++)
            {
                FocusSoundKind k = (FocusSoundKind)i;
                var item = new ToolStripMenuItem((FocusSoundEngine.Current == k ? "✓ " : "   ") + AppL10n.GetFocusSoundLabel(lang, k))
                {
                    BackColor = Color.FromArgb(14, 20, 34), ForeColor = TextPrimary
                };
                item.Click += delegate { StartFocusSoundTrack(k); };
                _musicMenu.Items.Add(item);
            }
            _musicMenu.Show(_btnFocusSound, new Point(0, _btnFocusSound.Height));
        }

        private void ToggleFocusAutoMixUi()
        {
            FocusSoundKind track = FocusSoundEngine.ToggleAutoMix();
            string lang;
            lock (_configLock) { lang = _config.PreferredLanguage ?? "vi"; }
            UpdateMusicButtonText(lang);
            if (track == FocusSoundKind.Off)
                UpdateTopSpeechBanner(lang == "en" ? "Auto-Mix turned off." : "Đã tắt Tự động trộn nhạc.", TextMuted);
            else
                UpdateTopSpeechBanner("Auto-Mix ♫ " + AppL10n.GetFocusSoundLabel(lang, track), AccentCyan);
        }

        private void CycleFocusSound()
        {
            int next = ((int)FocusSoundEngine.Current + 1) % 9;
            StartFocusSoundTrack((FocusSoundKind)next);
        }

        private void StartFocusSoundTrack(FocusSoundKind kind)
        {
            bool started = FocusSoundEngine.Start(kind, false);
            string lang;
            lock (_configLock) { lang = _config.PreferredLanguage ?? "vi"; }
            UpdateMusicButtonText(lang);
            if (kind == FocusSoundKind.Off)
            {
                UpdateTopSpeechBanner(lang == "en" ? "Focus music turned off." : "Đã tắt nhạc tập trung.", TextMuted);
            }
            else if (started)
            {
                UpdateTopSpeechBanner("♫ " + AppL10n.GetFocusSoundLabel(lang, kind), AccentCyan);
            }
            else
            {
                UpdateTopSpeechBanner("Không phát được nhạc nền trên thiết bị âm thanh hiện tại.", Color.FromArgb(248, 113, 113));
            }
        }

        private void UpdateMusicButtonText(string lang)
        {
            if (_btnFocusSound != null && !_btnFocusSound.IsDisposed)
            {
                FocusSoundKind cur = FocusSoundEngine.Current;
                string prefix = AppL10n.T(lang, "btn_music_prefix");
                string name = cur == FocusSoundKind.Off
                    ? (lang == "en" ? "Off" : (lang == "ja" ? "オフ" : (lang == "ko" ? "꺼짐" : (lang == "zh" ? "关闭" : "Tắt"))))
                    : AppL10n.GetFocusSoundLabel(lang, cur);
                if (name.Length > 26) name = name.Substring(0, 24) + "...";
                _btnFocusSound.Text = prefix + name + " ▾";
                _btnFocusSound.BackColor = cur == FocusSoundKind.Off ? Color.FromArgb(51, 65, 85) : AccentCyan;
                FitFlatButton(_btnFocusSound, 146);
            }
            if (_btnAutoMix != null && !_btnAutoMix.IsDisposed)
            {
                bool mixOn = FocusSoundEngine.AutoMixEnabled;
                _btnAutoMix.Text = AppL10n.T(lang, mixOn ? "btn_automix_on" : "btn_automix_off");
                _btnAutoMix.BackColor = mixOn ? AccentPurple : Color.FromArgb(30, 41, 59);
                FitFlatButton(_btnAutoMix, 124);
            }
        }

        private void ShowLanguageDropdownMenu()
        {
            SoundFx.PlayClick();
            string cur;
            lock (_configLock) { cur = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            var menu = new ContextMenuStrip
            {
                BackColor = Color.FromArgb(16, 22, 34),
                ForeColor = Color.White,
                ShowImageMargin = true
            };
            string[] labels = new string[]
            {
                "🇻🇳 Tiếng Việt (Hoài My)",
                "🇺🇸 English (Female)",
                "🇨🇳 中文 (Mandarin)",
                "🇯🇵 日本語 (Japanese)",
                "🇰🇷 한국어 (Korean)",
                "🇩🇪 Deutsch (German)",
                "🇫🇷 Français (French)",
                "🇪🇸 Español (Spanish)"
            };
            for (int i = 0; i < AppL10n.SupportedCodes.Length && i < labels.Length; i++)
            {
                string code = AppL10n.SupportedCodes[i];
                var item = new ToolStripMenuItem(labels[i])
                {
                    Checked = string.Equals(cur, code, StringComparison.OrdinalIgnoreCase),
                    BackColor = string.Equals(cur, code, StringComparison.OrdinalIgnoreCase) ? Color.FromArgb(20, 48, 76) : Color.FromArgb(16, 22, 34),
                    ForeColor = string.Equals(cur, code, StringComparison.OrdinalIgnoreCase) ? AccentCyan : Color.White
                };
                item.Click += delegate
                {
                    SoundFx.PlayClick();
                    SetLanguageAndSave(code, true);
                };
                menu.Items.Add(item);
            }
            if (_btnLangToggle != null)
                menu.Show(_btnLangToggle, new Point(0, _btnLangToggle.Height + 2));
        }

        private void SetLanguageAndSave(string targetLang, bool announce)
        {
            string norm = AppL10n.NormalizeCode(targetLang);
            if (_voice != null) _voice.StopImmediate();
            lock (_configLock)
            {
                _config.PreferredLanguage = norm;
                _config.Save();
            }
            _lastShopSig = "";
            _lastQuestsSig = "";
            ApplyLanguageUi();
            LoadRecoveryToUi();
            UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
            if (announce && !IsSilenceLockedForMicOrAi())
            {
                string msg = AppL10n.Pick(norm,
                    "Đã chuyển sang Tiếng Việt ấm áp!",
                    "Switched to English with warm female voice!",
                    "已切换为中文界面与温暖女声！",
                    "日本語と優しい音声に切り替えました！",
                    "한국어 인터페이스와 따뜻한 음성으로 전환했어요!",
                    "Auf Deutsch mit warmer Frauenstimme umgestellt!",
                    "Passé au français avec voix féminine douce !",
                    "¡Cambiado a español con voz femenina cálida!");
                UpdateTopSpeechBanner(msg, AccentCyan);
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.ShowSpeechBubble(msg, AccentCyan, 95);
                SpeakVoiceClip(VoiceClip.TestVoice, msg);
            }
        }

        private void ApplyLanguageUi()
        {
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            _voice.SetPreferredLanguage(lang);
            if (_bossControl != null) _bossControl.SetLanguage(lang);
            if (_oledGame != null) _oledGame.SetLanguage(lang);

            if (_btnLangToggle != null)
            {
                _btnLangToggle.Text = "🌐 " + AppL10n.GetShortCode(lang) + " ▾";
                FitFlatButton(_btnLangToggle, 80);
            }
            if (_cboLangChars != null && !_cboLangChars.IsDisposed)
            {
                _cboLangChars.Tag = "sync";
                int selIdx = Array.IndexOf(AppL10n.SupportedCodes, lang);
                _cboLangChars.SelectedIndex = selIdx >= 0 && selIdx < _cboLangChars.Items.Count ? selIdx : 0;
                _cboLangChars.Tag = null;
            }

            Text = AppL10n.T(lang, "window_title");
            if (_btnChat != null) { _btnChat.Text = AppL10n.T(lang, "btn_chat"); FitFlatButton(_btnChat, 86); }
            if (_btnShop != null) { _btnShop.Text = AppL10n.T(lang, "btn_shop"); FitFlatButton(_btnShop, 84); }
            if (_btnPlayGame != null) { _btnPlayGame.Text = AppL10n.T(lang, "btn_games"); FitFlatButton(_btnPlayGame, 82); }
            if (_btnCuteAnimals != null) { _btnCuteAnimals.Text = AppL10n.T(lang, "btn_animals"); FitFlatButton(_btnCuteAnimals, 84); }
            if (_btnGear != null) { _btnGear.Text = AppL10n.T(lang, "btn_drawer"); FitFlatButton(_btnGear, 96); }
            if (_lblDrawerTitle != null) _lblDrawerTitle.Text = AppL10n.T(lang, "drawer_header");
            if (_btnCloseDrawer != null) { _btnCloseDrawer.Text = AppL10n.T(lang, "btn_close"); FitFlatButton(_btnCloseDrawer, 86); }

            if (_journeyPage != null) _journeyPage.Text = AppL10n.T(lang, "tab_journey");
            if (_chatTabPage != null) _chatTabPage.Text = AppL10n.T(lang, "tab_chat");
            if (_shopTabPage != null) _shopTabPage.Text = AppL10n.T(lang, "tab_shop");
            if (_charsPage != null) _charsPage.Text = AppL10n.T(lang, "tab_chars");
            if (_settingsPage != null) _settingsPage.Text = AppL10n.T(lang, "tab_settings");
            if (_keywordsPage != null) _keywordsPage.Text = AppL10n.T(lang, "tab_keywords");

            if (_lblShopDailyHdr != null)
                _lblShopDailyHdr.Text = AppL10n.Pick(lang,
                    "🎁 CỬA HÀNG HÔM NAY (8 Ô • Đủ bậc Common → Null + Huy hiệu đeo OLED nổi):",
                    "🎁 TODAY'S SHOP (8 SLOTS • Common → Null + Wearable OLED Badges):",
                    "🎁 今日商店（8 格 • Common → Null 稀有度 + 悬浮 OLED 可佩戴徽章）：",
                    "🎁 本日のショップ（8枠 • Common → Null + 装着可能バッジ）：",
                    "🎁 오늘의 상점 (8칸 • Common → Null + 착용 가능 배지):",
                    "🎁 HEUTIGER SHOP (8 SLOTS • Common → Null + Tragbare Abzeichen):",
                    "🎁 BOUTIQUE DU JOUR (8 CASES • Common → Null + Badges portables) :",
                    "🎁 TIENDA DE HOY (8 ESPACIOS • Common → Null + Insignias OLED):");
            if (_lblShopInvHdr != null)
                _lblShopInvHdr.Text = AppL10n.Pick(lang,
                    "🎒 KHO PHỤ KIỆN & HUY HIỆU ĐÃ SỞ HỮU (Cuộn xuống để xem & bấm để đeo lên OLED nổi):",
                    "🎒 OWNED GEAR & BADGES (Scroll down & click to equip on Main & Floating OLED):",
                    "🎒 已拥有的配饰与徽章库（向下滚动点击即可佩戴在悬浮 OLED 上）：",
                    "🎒 所持ギア＆実績バッジ（下にスクロールしてクリックで装着）：",
                    "🎒 보유 장비 및 배지 보관함 (스크롤 후 클릭하여 OLED에 착용):",
                    "🎒 EIGENES GEAR & ABZEICHEN (Scrollen & zum Anlegen klicken):",
                    "🎒 ÉQUIPEMENTS & BADGES POSSÉDÉS (Fais défiler et clique pour équiper) :",
                    "🎒 EQUIPO E INSIGNIAS PROPIOS (Desplaza y haz clic para equipar):");
            if (_lblCharsHdr != null)
                _lblCharsHdr.Text = AppL10n.Pick(lang,
                    "Bấm vào thẻ nhân vật bên dưới để chọn bạn đồng hành OLED & màu chủ đạo:",
                    "Click a character card below to choose your OLED companion & theme color:",
                    "点击下方角色卡片切换你的 OLED 守护伙伴与主题色：",
                    "下のキャラカードをクリックしてOLEDパートナーとカラーを選択：",
                    "아래 캐릭터 카드를 클릭해 OLED 파트너와 테마 색상을 선택하세요:",
                    "Klicke auf eine Charakterkarte für deinen OLED-Begleiter & Farben:",
                    "Clique sur une carte ci-dessous pour choisir ton compagnon OLED :",
                    "Haz clic en una tarjeta para elegir tu compañero OLED y color:");
            if (_lblVoiceProf != null)
                _lblVoiceProf.Text = AppL10n.Pick(lang, "Sắc thái giọng nói:", "Voice Pace Style:", "语音风格与语速：", "声のスタイル：", "음성 스타일:", "Stimmstil:", "Style de voix :", "Estilo de voz:");
            if (_btnTestVoiceChars != null)
            {
                _btnTestVoiceChars.Text = AppL10n.Pick(lang, "Thử giọng nói ngay", "Test Voice Now", "立即试听语音", "音声テスト", "음성 테스트", "Stimme testen", "Tester voix", "Probar voz");
                FitFlatButton(_btnTestVoiceChars, 145);
            }
            if (_btnMotivateChars != null)
            {
                _btnMotivateChars.Text = AppL10n.Pick(lang, "Nghe động viên ngay", "Hear Motivation Now", "立即收听鼓励", "応援メッセージを聴く", "응원 듣기", "Motivation hören", "Écouter motivation", "Oír motivación");
                FitFlatButton(_btnMotivateChars, 155);
            }
            if (_lblSendWays != null)
                _lblSendWays.Text = AppL10n.Pick(lang,
                    "Khung nhập không giới hạn (Enter: Gửi • Shift+Enter: Xuống dòng • Kéo thanh chia ngang để kéo khung chữ to tùy thích) • Dán Ctrl+V / Kéo thả / Tải tệp",
                    "Unlimited input box (Enter: Send • Shift+Enter: Newline • Drag divider to resize) • Paste Ctrl+V / Drag & Drop / Upload",
                    "无限输入框（Enter 发送 • Shift+Enter 换行 • 拖动分隔条调整高度）• 粘贴 Ctrl+V / 拖拽 / 上传文件",
                    "入力欄は無制限 (Enter: 送信 • Shift+Enter: 改行) • Ctrl+V貼り付け / ドラッグ＆ドロップ / ファイル追加",
                    "무제한 입력창 (Enter: 전송 • Shift+Enter: 줄바꿈) • Ctrl+V 붙여넣기 / 드래그 앤 드롭 / 파일 업로드",
                    "Unbegrenztes Eingabefeld (Enter: Senden • Shift+Enter: Neue Zeile) • Strg+V / Drag & Drop / Datei",
                    "Champ illimité (Entrée : Envoyer • Maj+Entrée : Ligne) • Coller Ctrl+V / Glisser-déposer / Fichier",
                    "Entrada ilimitada (Enter: Enviar • Shift+Enter: Salto) • Pegar Ctrl+V / Arrastrar / Subir");

            if (_btnMicChat != null && !_micWavRecording && !_micListening) { _btnMicChat.Text = AppL10n.T(lang, "btn_mic"); FitFlatButton(_btnMicChat, 90); }
            if (_btnCamChat != null) _btnCamChat.Text = AppL10n.T(lang, "btn_cam");
            if (_btnImgChat != null) _btnImgChat.Text = AppL10n.T(lang, "btn_file");
            if (_btnSendChat != null) _btnSendChat.Text = AppL10n.T(lang, "btn_send");
            if (_btnSnipChat != null) _btnSnipChat.Text = AppL10n.T(lang, "btn_snip");
            if (_btnQrChat != null) _btnQrChat.Text = AppL10n.T(lang, "btn_qr_chat");
            if (_btnQuizChat != null) _btnQuizChat.Text = AppL10n.T(lang, "btn_quiz");
            if (_btnClearChat != null) _btnClearChat.Text = AppL10n.T(lang, "btn_clearchat");

            if (_btnPomodoro != null && _pomodoroSecondsLeft <= 0) { _btnPomodoro.Text = AppL10n.T(lang, "btn_pomo"); FitFlatButton(_btnPomodoro, 114); }
            if (_btnEod != null) { _btnEod.Text = AppL10n.T(lang, "btn_eod"); FitFlatButton(_btnEod, 142); }
            if (_btnAchTasks != null) { _btnAchTasks.Text = AppL10n.T(lang, "btn_achtasks"); FitFlatButton(_btnAchTasks, 132); }
            if (_btnExport != null) { _btnExport.Text = AppL10n.T(lang, "btn_export"); FitFlatButton(_btnExport, 78); }
            if (_btnImport != null) { _btnImport.Text = AppL10n.T(lang, "btn_import"); FitFlatButton(_btnImport, 86); }
            if (_btnSaveSettings != null) { _btnSaveSettings.Text = AppL10n.T(lang, "btn_save_set"); FitFlatButton(_btnSaveSettings, 130); }
            if (_btnSaveJournal != null) _btnSaveJournal.Text = AppL10n.T(lang, "btn_save_journal");
            if (_btnViewJournal != null) _btnViewJournal.Text = AppL10n.T(lang, "btn_view_journal");
            if (_btnSlipJournal != null) _btnSlipJournal.Text = AppL10n.T(lang, "btn_slip_journal");
            if (_lblQuestsHdr != null) _lblQuestsHdr.Text = AppL10n.T(lang, "lbl_quests_hdr");
            if (_lblJournalHdr != null) _lblJournalHdr.Text = AppL10n.T(lang, "lbl_journal_hdr");
            if (_lblCalLegend != null) _lblCalLegend.Text = AppL10n.T(lang, "lbl_cal_legend");
            UpdateMusicButtonText(lang);
            UpdateFloatingToggleUi();

            bool mutedNow;
            lock (_configLock) { mutedNow = _config.RobotMuted; }
            if (_btnMuteSpeech != null) { _btnMuteSpeech.Text = AppL10n.T(lang, mutedNow ? "btn_unmute" : "btn_mute"); FitFlatButton(_btnMuteSpeech, 74); }
            if (_btnMuteChat != null) _btnMuteChat.Text = AppL10n.T(lang, mutedNow ? "btn_unmute" : "btn_mute");

            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.ApplyLanguage(lang);
            RefreshSleepCycleUi();
            RefreshGameLockUi();
            if (_tabs != null) _tabs.Invalidate();
        }

        private void OpenJournalHistoryDialog(string focusDateKey)
        {
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            using (var dlg = new JournalHistoryForm(_recovery, lang, focusDateKey))
            {
                dlg.ShowDialog(Visible ? (IWin32Window)this : null);
            }
        }

        private void ExplainExternalSelection()
        {
            string lang;
            bool socratic;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); socratic = _config.SocraticTutorMode; }

            if (_lastExternalHwnd != IntPtr.Zero)
            {
                try { NativeMethods.SetForegroundWindow(_lastExternalHwnd); Thread.Sleep(85); }
                catch { }
            }
            NativeMethods.SendCtrlC();
            Thread.Sleep(110);

            string clipText = "";
            try { if (Clipboard.ContainsText()) clipText = (Clipboard.GetText() ?? "").Trim(); }
            catch { }

            if (string.IsNullOrWhiteSpace(clipText))
            {
                MessageBox.Show(lang == "en"
                    ? "Highlight any text in your PDF/Web/Word doc (or Ctrl+C it), then press Ctrl+Shift+E or click AI Tutor on the floating OLED!"
                    : "Hãy bôi đen đoạn chữ trong tài liệu đang đọc (PDF/Web/Word), rồi bấm Ctrl+Shift+E hoặc chọn Gia sư AI trên OLED nổi!",
                    AppL10n.T(lang, "tutor_popup_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (clipText.Length > 20000) clipText = clipText.Substring(0, 20000);
            string prompt = AppL10n.GetExternalTutorTextPrompt(lang, clipText, socratic);
            ShowExternalTutorWithPrompt(AppL10n.T(lang, "buddy_tutor_sel"), clipText, prompt, null);
        }

        private void SnipAndExplainExternal()
        {
            string lang;
            bool socratic;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); socratic = _config.SocraticTutorMode; }

            byte[] captured = null;
            using (var snip = new ScreenSnipForm())
            {
                if (snip.ShowDialog() == DialogResult.OK)
                    captured = snip.CapturedJpegBytes;
            }
            if (captured == null || captured.Length == 0) return;

            var att = new AiAttachment
            {
                DisplayName = string.Format("TutorSnip_{0:HHmmss}.jpg", DateTime.Now),
                KindLabel = "Tutor Screen Snip",
                MimeType = "image/jpeg",
                BinaryData = captured
            };
            string prompt = AppL10n.GetExternalTutorImagePrompt(lang, socratic);
            ShowExternalTutorWithPrompt(AppL10n.T(lang, "buddy_tutor_snip"), "[Screen Snip JPEG]", prompt, att);
        }

        private void ShowExternalTutorWithPrompt(string titleLabel, string preview, string prompt, AiAttachment att)
        {
            string lang;
            RobotCharacter ch;
            VoiceProfile vp;
            AppConfig cfgSnap;
            List<ChatTurn> histSnap;
            lock (_configLock)
            {
                lang = AppL10n.NormalizeCode(_config.PreferredLanguage);
                ch = _config.GetCharacter();
                vp = _config.GetVoiceProfile();
                cfgSnap = _config;
            }
            lock (_chatHistory) { histSnap = new List<ChatTurn>(_chatHistory); }

            var popup = new TutorPopupForm(lang, titleLabel, preview);
            popup.ReadAloudRequested += delegate(string ans)
            {
                SpeakChatReplyAndPauseMotivation(ans, ch, vp, VoiceClip.Safe1, lang);
            };
            popup.OpenInChatRequested += delegate
            {
                RestoreFromTray();
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
            };
            popup.NextHintRequested += delegate
            {
                string followPrompt = lang == "en"
                    ? "Give me the next step hint or a concrete example to understand this better."
                    : "Cho mình gợi ý bước tiếp theo hoặc 1 ví dụ cụ thể thật dễ hiểu nhé!";
                ThreadPool.QueueUserWorkItem(delegate
                {
                    List<ChatTurn> h2;
                    lock (_chatHistory) { h2 = new List<ChatTurn>(_chatHistory); }
                    ChatReplyResult r2 = RobotChatEngine.GenerateSmartReply(followPrompt, ch, _recovery, cfgSnap, h2, _rng, true);
                    lock (_chatHistory)
                    {
                        _chatHistory.Add(new ChatTurn { Role = "user", Text = followPrompt });
                        _chatHistory.Add(new ChatTurn { Role = "model", Text = r2.ReplyText });
                        if (_chatHistory.Count > 12) _chatHistory.RemoveRange(0, _chatHistory.Count - 12);
                    }
                    try
                    {
                        if (!popup.IsDisposed && popup.IsHandleCreated)
                            popup.BeginInvoke((MethodInvoker)delegate
                            {
                                popup.SetAnswer(r2.ReplyText, r2.AccentColor);
                                AppendChatMessage("Gia sư AI", r2.ReplyText, r2.AccentColor);
                            });
                    }
                    catch { }
                });
            };
            popup.Show();

            AppendChatMessage("Bạn (Ngoài App)", preview, Color.FromArgb(52, 211, 153));
            ThreadPool.QueueUserWorkItem(delegate
            {
                ChatReplyResult res = att != null
                    ? RobotChatEngine.GenerateAttachmentReply(prompt, att, ch, _recovery, cfgSnap, histSnap, true)
                    : RobotChatEngine.GenerateSmartReply(prompt, ch, _recovery, cfgSnap, histSnap, _rng, true);

                lock (_chatHistory)
                {
                    _chatHistory.Add(new ChatTurn { Role = "user", Text = preview });
                    _chatHistory.Add(new ChatTurn { Role = "model", Text = res.ReplyText });
                    if (_chatHistory.Count > 12) _chatHistory.RemoveRange(0, _chatHistory.Count - 12);
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            AppendChatMessage("Gia sư AI", res.ReplyText, res.AccentColor);
                            if (!popup.IsDisposed && popup.IsHandleCreated)
                                popup.SetAnswer(res.ReplyText, res.AccentColor);
                            if (_buddyForm != null && !_buddyForm.IsDisposed && !_config.RobotMuted)
                                _buddyForm.ShowSpeechBubble(res.ReplyText, res.AccentColor, 140);
                        });
                    }
                }
                catch { }
            });
        }

        private void ShowQrChatMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Quét QR trên màn hình (Khoanh vùng)", null, delegate { ScanQrFromScreen(); });
            menu.Items.Add("Quét QR bằng Camera", null, delegate { ScanQrFromCamera(); });
            menu.Items.Add("Quét QR từ Tệp ảnh", null, delegate
            {
                using (var ofd = new OpenFileDialog { Filter = "Ảnh QR|*.png;*.jpg;*.jpeg;*.bmp;*.webp" })
                {
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        using (var img = Image.FromFile(ofd.FileName))
                        using (var bmp = new Bitmap(img))
                            HandleDecodedQrBitmap(bmp, "Tệp ảnh");
                    }
                }
            });
            menu.Items.Add("Quét QR từ Clipboard (Ctrl+V)", null, delegate
            {
                try
                {
                    if (Clipboard.ContainsImage())
                    {
                        using (Image img = Clipboard.GetImage())
                        using (var bmp = new Bitmap(img))
                            HandleDecodedQrBitmap(bmp, "Clipboard");
                    }
                    else MessageBox.Show("Chưa có ảnh QR trong Clipboard.", "Quét mã QR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch { }
            });
            menu.Show(_btnQrChat, new Point(0, _btnQrChat.Height));
        }

        private void ToggleExpandChatMode()
        {
            _chatExpandedMode = !_chatExpandedMode;
            SuspendLayout();
            try
            {
                if (!_drawerOpen) SetDrawerOpen(true);
                if (_pnlOledStage != null) _pnlOledStage.Visible = !_chatExpandedMode;
                if (_pnlTopSpeech != null) _pnlTopSpeech.Visible = !_chatExpandedMode;
                if (_chatTabPage != null && _tabs != null) _tabs.SelectedTab = _chatTabPage;
                if (_btnExpandChat != null)
                {
                    _btnExpandChat.Text = _chatExpandedMode ? "Thu gọn OLED" : "Phóng to Chat";
                    _btnExpandChat.BackColor = _chatExpandedMode ? Color.FromArgb(234, 88, 12) : Color.FromArgb(14, 165, 233);
                }
                if (_chatExpandedMode && WindowState == FormWindowState.Normal)
                    WindowState = FormWindowState.Maximized;
                else if (!_chatExpandedMode && WindowState == FormWindowState.Maximized)
                    WindowState = FormWindowState.Normal;
            }
            finally { ResumeLayout(true); }
        }

        private void AdjustChatInputBoxHeight()
        {
            if (_chatSplit == null || _txtChatInput == null || _chatSplit.IsDisposed || _chatSplit.Height < 150) return;
            try
            {
                if (MouseButtons != MouseButtons.None) return;
                if (_chatInputBar != null && !_chatInputBar.IsDisposed &&
                    _chatInputBar.ClientRectangle.Contains(_chatInputBar.PointToClient(Cursor.Position)))
                    return;

                int availW = Math.Max(140, _txtChatInput.ClientSize.Width - 10);
                string txt = string.IsNullOrEmpty(_txtChatInput.Text) ? "A" : _txtChatInput.Text;
                Size measured = TextRenderer.MeasureText(txt, _txtChatInput.Font, new Size(availW, 4000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                int desiredPanel2 = Math.Max(58, Math.Min(Math.Max(180, _chatSplit.Height / 2), measured.Height + 24));
                int currentPanel2 = _chatSplit.Height - _chatSplit.SplitterDistance - _chatSplit.SplitterWidth;
                // Auto-expand when user pastes/types more lines; never shrink below manual drag size unless cleared
                if (desiredPanel2 > currentPanel2 + 4 || (_txtChatInput.TextLength == 0 && Math.Abs(desiredPanel2 - currentPanel2) > 4))
                {
                    int targetDist = Math.Max(_chatSplit.Panel1MinSize, _chatSplit.Height - desiredPanel2 - _chatSplit.SplitterWidth);
                    if (targetDist <= _chatSplit.Height - _chatSplit.Panel2MinSize - _chatSplit.SplitterWidth)
                        _chatSplit.SplitterDistance = targetDist;
                }
            }
            catch { }
        }

        private void ScanQrFromScreen()
        {
            byte[] captured = null;
            using (var snip = new ScreenSnipForm())
            {
                if (snip.ShowDialog() == DialogResult.OK)
                    captured = snip.CapturedJpegBytes;
            }
            if (captured == null || captured.Length == 0) return;
            using (var ms = new MemoryStream(captured))
            using (var img = Image.FromStream(ms))
            using (var bmp = new Bitmap(img))
                HandleDecodedQrBitmap(bmp, "Màn hình");
        }

        private void ScanQrFromCamera()
        {
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            if (_cameraGameServer != null && _cameraGameServer.LaunchCaptureWindow("qr", lang))
            {
                UpdateTopSpeechBanner("📷 Đã mở Camera Google Meet HD để quét mã QR!", AccentCyan);
                return;
            }
            using (var cam = new CameraAiForm(lang))
            {
                if (cam.ShowDialog(this) == DialogResult.OK && cam.CapturedJpegBytes != null)
                {
                    using (var ms = new MemoryStream(cam.CapturedJpegBytes))
                    using (var img = Image.FromStream(ms))
                    using (var bmp = new Bitmap(img))
                        HandleDecodedQrBitmap(bmp, "Camera");
                }
            }
        }

        private void HandleDecodedQrBitmap(Bitmap bmp, string srcLabel)
        {
            string decoded;
            if (QrCodeDecoder.TryDecode(bmp, out decoded) && !string.IsNullOrWhiteSpace(decoded))
            {
                SoundFx.PlayCoin();
                string val = decoded.Trim();
                if (QrCodeDecoder.LooksLikeApiKey(val))
                {
                    string prov = QrCodeDecoder.DetectProviderFromKey(val);
                    if (MessageBox.Show(
                        string.Format("Phát hiện mã QR chứa API Key [{0}] ({1} ký tự). Bạn có muốn lưu làm AI Key ngay không?", prov, val.Length),
                        "Quét mã QR API Key", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        lock (_configLock)
                        {
                            if (prov == "Groq" || prov == "OpenAI") { _config.BackupAiProvider = prov; _config.BackupAiApiKey = val; }
                            else { _config.GeminiApiKey = val; }
                            _config.Save();
                        }
                        SyncMuteUi();
                        RestoreFromTray();
                        SetDrawerOpen(true);
                        if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                        AppendChatMessage("Quét QR AI Key", string.Format("Đã nạp thành công API Key [{0}] từ mã QR ({1})!", prov, srcLabel), AccentGreen, false);
                        return;
                    }
                }

                // Safety check decoded QR URL/content through ContentDetector
                DetectionResult safety = _detector.Analyze(_config, new ForegroundInfo { ProcessName = "qr", IsBrowser = true, BrowserUrl = val, WindowTitle = val }, val, null);
                if (safety.IsDetected)
                {
                    ShowAlertUiAsync("QR Code (" + srcLabel + ")", "Cảnh báo Mã QR Độc hại/18+", safety.ReasonMasked,
                        "Đã chặn không mở nội dung QR vi phạm!", true, _config.EnableRobotVoice, false, safety.IsSocialDistraction);
                    return;
                }

                RestoreFromTray();
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                AppendChatMessage("Quét mã QR (" + srcLabel + ")", val, AccentCyan);
                if (Uri.IsWellFormedUriString(val, UriKind.Absolute) &&
                    (val.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || val.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                {
                    if (MessageBox.Show("Nội dung QR (Đã kiểm tra an toàn):\r\n\r\n" + val + "\r\n\r\nBạn có muốn mở liên kết này không?",
                        "Quét mã QR thành công", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        try { Process.Start(new ProcessStartInfo { FileName = val, UseShellExecute = true }); }
                        catch { }
                    }
                }
            }
            else
            {
                // Fallback: ask Vision AI to read skewed QR if Gemini Key is configured
                RestoreFromTray();
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                    var att = new AiAttachment { DisplayName = "QR_" + srcLabel + ".jpg", KindLabel = "Mã QR", MimeType = "image/jpeg", BinaryData = ms.ToArray() };
                    SendChatMessageWithAttachment("[Quét mã QR từ " + srcLabel + "] Đọc chính xác nội dung mã QR trong ảnh giúp mình!", "Hãy giải mã hoặc đọc chính xác text/link trong ảnh mã QR đính kèm.", att);
                }
            }
        }

        private void OnYtMusicStateChanged(string title, bool playing)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (_lblYtNowPlaying == null || _lblYtNowPlaying.IsDisposed) return;
                        if (string.IsNullOrEmpty(title))
                        {
                            _lblYtNowPlaying.Text = "Nhập tên bài hát rồi nhấn Enter để tự phát nhạc";
                            _lblYtNowPlaying.ForeColor = Color.FromArgb(148, 163, 184);
                        }
                        else
                        {
                            _lblYtNowPlaying.Text = (playing ? "♪ Đang phát: " : "⏸ Tạm dừng: ") + title;
                            _lblYtNowPlaying.ForeColor = playing ? AccentGreen : Color.FromArgb(250, 204, 21);
                        }
                    });
                }
            }
            catch { }
        }

        private void SearchAndPlayYouTubeMusic()
        {
            if (_ytSearching || _txtMusicSearch == null || _ytMusicHost == null) return;
            string query = (_txtMusicSearch.Text ?? "").Trim();
            if (string.IsNullOrEmpty(query))
            {
                _txtMusicSearch.Focus();
                return;
            }

            _ytSearching = true;
            if (_lblYtNowPlaying != null)
            {
                _lblYtNowPlaying.Text = "🔎 Đang tìm trên YouTube: " + query + "...";
                _lblYtNowPlaying.ForeColor = AccentCyan;
            }
            SoundFx.PlayClick();

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<YouTubeTrackInfo> tracks = YouTubeMusicHost.SearchTracks(query, 6);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            _ytSearching = false;
                            if (tracks == null || tracks.Count == 0)
                            {
                                if (_lblYtNowPlaying != null)
                                {
                                    _lblYtNowPlaying.Text = "⚠ Không tìm thấy bài hát (kiểm tra mạng hoặc đổi từ khóa).";
                                    _lblYtNowPlaying.ForeColor = Color.FromArgb(251, 113, 133);
                                }
                                SoundFx.PlayMiss();
                                return;
                            }
                            int mVol;
                            lock (_configLock) { mVol = _config.MusicVolumePercent; }
                            _ytMusicHost.SetVolumePercent(mVol);
                            _ytMusicHost.StartPlaylistAndOpenPlayer(tracks);
                            UpdateTopSpeechBanner("🎵 Đang phát nhạc YouTube: " + tracks[0].Title, AccentGreen);
                            SoundFx.PlayCoin();
                        });
                    }
                    else _ytSearching = false;
                }
                catch { _ytSearching = false; }
            });
        }

        private void OnYtDownloadRequested(YouTubeTrackInfo track)
        {
            if (track == null || IsDisposed) return;
            try
            {
                if (IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        DownloadTrackWithFolderPicker(track);
                    });
                }
            }
            catch { }
        }

        private void OnYtSaveToLibraryRequested(YouTubeTrackInfo track)
        {
            if (track == null || IsDisposed) return;
            try
            {
                if (IsHandleCreated)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        SaveTrackToOfflineLibrary(track);
                    });
                }
            }
            catch { }
        }

        private void OpenOfflineMusicLibrary()
        {
            SoundFx.PlayClick();
            if (_offlineMusicForm != null && !_offlineMusicForm.IsDisposed)
            {
                if (_offlineMusicForm.WindowState == FormWindowState.Minimized)
                    _offlineMusicForm.WindowState = FormWindowState.Normal;
                _offlineMusicForm.BringToFront();
                _offlineMusicForm.Focus();
                return;
            }
            // Show modeless (non-blocking) so user can freely interact with Main OLED and Floating OLED while library is open!
            _offlineMusicForm = new OfflineMusicLibraryForm(delegate
            {
                return _ytMusicHost != null ? _ytMusicHost.GetCurrentTrack() : null;
            });
            _offlineMusicForm.FormClosed += delegate { _offlineMusicForm = null; };
            _offlineMusicForm.Show();
        }

        private void SaveTrackToOfflineLibrary(YouTubeTrackInfo track)
        {
            if (track == null) return;
            SoundFx.PlayClick();
            Action<string> statusCb = delegate(string msg)
            {
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                            {
                                _lblYtNowPlaying.Text = msg;
                                _lblYtNowPlaying.ForeColor = Color.FromArgb(216, 180, 254);
                            }
                        });
                    }
                }
                catch { }
            };
            statusCb("💾 Đang lưu vào Kho nhạc OLED Offline: " + track.Title + "...");
            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                bool ok = OfflineMusicLibrary.SaveTrackToLibrary(track, statusCb, out err);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (ok)
                            {
                                if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                                {
                                    _lblYtNowPlaying.Text = "✔ Đã lưu vào Kho Offline: " + track.Title;
                                    _lblYtNowPlaying.ForeColor = AccentGreen;
                                }
                                UpdateTopSpeechBanner("💾 Đã lưu bài hát vào Kho nhạc OLED Offline (nghe không cần mạng)!", AccentGreen);
                                SoundFx.PlayCoin();
                            }
                            else
                            {
                                if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                                {
                                    _lblYtNowPlaying.Text = "⚠ Lỗi lưu Kho: " + (err ?? "Không rõ");
                                    _lblYtNowPlaying.ForeColor = Color.FromArgb(251, 113, 133);
                                }
                                SoundFx.PlayMiss();
                            }
                        });
                    }
                }
                catch { }
            });
        }

        private void DownloadCurrentYouTubeSong()
        {
            YouTubeTrackInfo currentTrack = _ytMusicHost != null ? _ytMusicHost.GetCurrentTrack() : null;
            DownloadTrackWithFolderPicker(currentTrack);
        }

        private void DownloadTrackWithFolderPicker(YouTubeTrackInfo presetTrack)
        {
            YouTubeTrackInfo currentTrack = presetTrack;
            string query = _txtMusicSearch != null ? (_txtMusicSearch.Text ?? "").Trim() : "";
            if (currentTrack == null && string.IsNullOrEmpty(query))
            {
                if (_lblYtNowPlaying != null)
                {
                    _lblYtNowPlaying.Text = "⚠ Hãy nhập tên bài hát hoặc phát 1 bài trước khi tải.";
                    _lblYtNowPlaying.ForeColor = Color.FromArgb(251, 191, 36);
                }
                if (_txtMusicSearch != null) _txtMusicSearch.Focus();
                return;
            }

            string initialDir;
            lock (_configLock) { initialDir = _config.LastMusicDownloadDir; }
            if (string.IsNullOrEmpty(initialDir) || !Directory.Exists(initialDir))
                initialDir = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);

            string chosenDir = null;
            // Use a topmost hidden owner so the File Explorer folder picker ALWAYS opens in front, even when clicked from the mini-player popup!
            using (var topOwner = new Form { TopMost = true, ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, Size = new Size(1, 1), StartPosition = FormStartPosition.CenterScreen, Opacity = 0 })
            {
                topOwner.Show();
                topOwner.Activate();
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Chọn thư mục lưu bài hát tải về máy" + (currentTrack != null ? (": " + currentTrack.Title) : "");
                    fbd.ShowNewFolderButton = true;
                    fbd.SelectedPath = initialDir;
                    if (fbd.ShowDialog(topOwner) != DialogResult.OK || string.IsNullOrEmpty(fbd.SelectedPath))
                        return;
                    chosenDir = fbd.SelectedPath;
                }
            }

            lock (_configLock)
            {
                _config.LastMusicDownloadDir = chosenDir;
                _config.Save();
            }

            SoundFx.PlayClick();
            if (_btnYtDownload != null) _btnYtDownload.Enabled = false;
            Action<string> statusCb = delegate(string msg)
            {
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                            {
                                _lblYtNowPlaying.Text = msg;
                                _lblYtNowPlaying.ForeColor = AccentCyan;
                            }
                        });
                    }
                }
                catch { }
            };
            statusCb("⬇ Đang chuẩn bị tải thẳng về máy...");

            ThreadPool.QueueUserWorkItem(delegate
            {
                YouTubeTrackInfo target = currentTrack;
                string err = null;
                bool ok = false;
                try
                {
                    if (target == null)
                    {
                        statusCb("🔎 Đang tìm bài hát để tải: " + query + "...");
                        List<YouTubeTrackInfo> found = YouTubeMusicHost.SearchTracks(query, 3);
                        if (found != null && found.Count > 0) target = found[0];
                    }
                    if (target == null)
                    {
                        err = "Không tìm thấy bài hát để tải.";
                    }
                    else
                    {
                        ok = YouTubeMusicHost.DownloadTrackToFolder(target, chosenDir, statusCb, out err);
                    }
                }
                catch (Exception ex)
                {
                    err = ex.Message;
                }

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (_btnYtDownload != null && !_btnYtDownload.IsDisposed)
                                _btnYtDownload.Enabled = true;
                            if (ok)
                            {
                                if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                                {
                                    _lblYtNowPlaying.Text = "✔ Đã tải xong về máy: " + (target != null ? target.Title : query);
                                    _lblYtNowPlaying.ForeColor = AccentGreen;
                                }
                                UpdateTopSpeechBanner("⬇ Đã tải bài hát vào: " + chosenDir, AccentGreen);
                                SoundFx.PlayCoin();
                            }
                            else
                            {
                                if (_lblYtNowPlaying != null && !_lblYtNowPlaying.IsDisposed)
                                {
                                    _lblYtNowPlaying.Text = "⚠ Lỗi tải nhạc: " + (err ?? "Không rõ");
                                    _lblYtNowPlaying.ForeColor = Color.FromArgb(251, 113, 133);
                                }
                                SoundFx.PlayMiss();
                            }
                        });
                    }
                }
                catch { }
            });
        }

        private void OpenHabitDashboard()
        {
            if (_habitService == null) return;
            string lang;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); }
            using (var dlg = new HabitDashboardForm(_habitService, lang))
            {
                dlg.TriggerReminderNowRequested += delegate(HabitDefinition def)
                {
                    ShowPersistentHabitPopup(def, true);
                };
                dlg.ShowDialog(this);
            }
            RefreshHabitBadgeUi();
        }

        private void RefreshHabitBadgeUi()
        {
            if (_btnHabits != null && !_btnHabits.IsDisposed && _habitService != null)
            {
                _btnHabits.Text = _habitService.GetWaterSummaryText();
                FitFlatButton(_btnHabits, 68);
            }
        }

        private void ShowPersistentHabitPopup(HabitDefinition def, bool forceShow)
        {
            if (def == null || _habitService == null || IsDisposed) return;
            for (int i = _openHabitPopups.Count - 1; i >= 0; i--)
            {
                if (_openHabitPopups[i].IsDisposed) { _openHabitPopups.RemoveAt(i); continue; }
                if (!forceShow && string.Equals(_openHabitPopups[i].Habit.Id, def.Id, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            string lang;
            bool muted;
            lock (_configLock) { lang = AppL10n.NormalizeCode(_config.PreferredLanguage); muted = _config.RobotMuted; }
            Rectangle? anchor = (_buddyForm != null && !_buddyForm.IsDisposed && _buddyForm.Visible)
                ? (Rectangle?)_buddyForm.Bounds
                : null;
            var popup = new HabitReminderPopupForm(def, _habitService.GetTodayCount(def.Id), lang, anchor);
            popup.HabitCompleted += delegate(HabitDefinition doneHabit)
            {
                int countNow = _habitService.MarkHabitDone(doneHabit.Id);
                RefreshHabitBadgeUi();
                _mainOled.TriggerCelebrationBurst(doneHabit.Accent, 16, 2);
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                    _buddyForm.TriggerCelebrationBurst(doneHabit.Accent, 12, 2);
                UpdateTopSpeechBanner(string.Format("✓ Đã hoàn thành {0} {1} ({2}/{3} hôm nay)!", doneHabit.Icon, doneHabit.GetTitle(lang), countNow, doneHabit.DailyTarget), doneHabit.Accent);
            };
            popup.FormClosed += delegate { _openHabitPopups.Remove(popup); };
            _openHabitPopups.Add(popup);
            popup.Show();
            if (!muted && !IsSilenceLockedForMicOrAi())
            {
                SoundFx.PlaySelect();
                _mainOled.ShowExpression(OledMood.HappyWink, def.Accent, 130);
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                    _buddyForm.ShowSpeechBubble(def.Icon + " " + def.GetTitle(lang), def.Accent, 120);
            }
        }

        private void OnWellnessMinuteTick(object sender, EventArgs e)
        {
            if (_isSessionLocked || _isSystemSuspended) return;
            _usageSaveTicks++;
            if (_usageSaveTicks >= 5)
            {
                _usageSaveTicks = 0;
                _usageTracker.Save();
            }

            if (_habitService != null)
            {
                List<HabitDefinition> dueHabits = _habitService.AdvanceOneMinuteAndGetDue();
                for (int hi = 0; hi < dueHabits.Count; hi++)
                    ShowPersistentHabitPopup(dueHabits[hi], false);
            }

            bool riskOn, muted;
            lock (_configLock)
            {
                riskOn = _config.IsCurrentlyHighRiskTime(DateTime.Now);
                muted = _config.RobotMuted;
            }
            bool silentWellness = muted || IsSilenceLockedForMicOrAi();

            if (riskOn && DateTime.Now.Minute % 30 == 0 && !silentWellness)
            {
                _mainOled.ShowExpression(OledMood.Sleeping, Color.FromArgb(251, 191, 36), 140);
                UpdateTopSpeechBanner("Đang trong khung giờ nguy hiểm ban đêm — hãy giữ kỷ luật và ngủ sớm nhé!", Color.FromArgb(251, 191, 36));
            }

            string nowHm = DateTime.Now.ToString("HH:mm");
            if (_plannerStore != null && _plannerStore.Events != null && !silentWellness)
            {
                string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
                string in2dKey = DateTime.Now.AddDays(2).ToString("yyyy-MM-dd");
                string in5m = DateTime.Now.AddMinutes(5).ToString("HH:mm");
                for (int ei = 0; ei < _plannerStore.Events.Count; ei++)
                {
                    CalendarEventItem ev = _plannerStore.Events[ei];
                    if (ev.ReminderRule == "Không nhắc") continue;
                    bool hit = (ev.DateKey == todayKey && (ev.TimeHm == nowHm || (ev.ReminderRule == "5 phút trước" && ev.TimeHm == in5m)))
                               || (ev.ReminderRule == "2 ngày nữa" && ev.DateKey == in2dKey && ev.TimeHm == nowHm)
                               || (ev.ReminderRule == "Hằng ngày" && ev.TimeHm == nowHm);
                    if (hit)
                    {
                        string prefix = (ev.ReminderRule == "2 ngày nữa" && ev.DateKey == in2dKey) ? "📅 Nhắc trước 2 ngày: " : "📅 Nhắc lịch: ";
                        string evMsg = prefix + ev.Title + " (" + ev.TimeHm + ")";
                        UpdateTopSpeechBanner(evMsg, AccentCyan);
                        if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.ShowSpeechBubble(evMsg, AccentCyan, 140, true);
                        SoundFx.PlaySelect();
                    }
                }
            }
            // Refresh No-Exit 24h countdown & auto-unlock red X when 24h expires
            UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
            bool tasksChanged = false;
            for (int i = 0; i < _voiceTasks.Count; i++)
            {
                VoiceTaskItem t = _voiceTasks[i];
                if (!t.Done && !t.RemindedToday && !string.IsNullOrEmpty(t.DueTimeHm) && string.Equals(t.DueTimeHm, nowHm, StringComparison.Ordinal))
                {
                    t.RemindedToday = true;
                    tasksChanged = true;
                    if (!silentWellness)
                    {
                        string rMsg = "Nhắc việc đến giờ: " + t.Title;
                        UpdateTopSpeechBanner(rMsg, AccentCyan);
                        if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.ShowSpeechBubble(rMsg, AccentCyan, 150);
                        SpeakVoiceClip(VoiceClip.Mot2, rMsg);
                    }
                }
            }
            if (tasksChanged) TaskListStore.Save(_voiceTasks);
            CheckSpecialDayGreeting();
        }

        private void CheckSpecialDayGreeting()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (string.Equals(_lastHolidayCheckDate, today, StringComparison.Ordinal)) return;
            _lastHolidayCheckDate = today;

            bool muted;
            string bday;
            lock (_configLock) { muted = _config.RobotMuted; bday = _config.UserBirthdayMmDd ?? ""; }
            if (muted) return;
            string mmdd = DateTime.Now.ToString("dd/MM");
            if (!string.IsNullOrEmpty(bday) && string.Equals(mmdd, bday, StringComparison.Ordinal))
            {
                string bMsg = "Chúc mừng sinh nhật bạn!! Hôm nay mình chúc bạn thật nhiều sức khỏe và bản lĩnh!";
                UpdateTopSpeechBanner(bMsg, Color.FromArgb(244, 114, 182));
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.ShowSpeechBubble(bMsg, Color.FromArgb(244, 114, 182), 180);
            }
            else if (mmdd == "01/01" || mmdd == "25/12")
            {
                string hMsg = mmdd == "25/12" ? "Giáng Sinh an lành! Giữ tập trung và ấm áp nhé!" : "Chúc mừng năm mới! Hành trình rực rỡ phía trước!";
                UpdateTopSpeechBanner(hMsg, AccentGreen);
            }
        }

        private static int ProfileKeyToIndex(string key)
        {
            if (string.Equals(key, "DeepFocus", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(key, "RelaxSafe", StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(key, "MeetingMode", StringComparison.OrdinalIgnoreCase)) return 3;
            return 0;
        }

        private static string ProfileIndexToKey(int idx)
        {
            if (idx == 1) return "DeepFocus";
            if (idx == 2) return "RelaxSafe";
            if (idx == 3) return "MeetingMode";
            return "Balanced";
        }

        private void ApplySelectedProfile(int idx, bool silent)
        {
            if (idx < 0 || idx > 3) return;
            lock (_configLock)
            {
                _config.ActiveProfileMode = ProfileIndexToKey(idx);
                if (idx == 1) // DeepFocus
                {
                    _config.BlockSocialMediaDistractions = true;
                    _config.ImageSensitivity = 1;
                    _config.RobotMuted = true;
                }
                else if (idx == 2) // RelaxSafe
                {
                    _config.BlockSocialMediaDistractions = false;
                    _config.ImageSensitivity = 0;
                    _config.RobotMuted = false;
                }
                else if (idx == 3) // MeetingMode (Silent voice only; floating OLED stays open unless user clicks X)
                {
                    _config.RobotMuted = true;
                    _config.AutoHideDuringMeeting = false;
                }
                _config.Save();
            }
            if (!silent)
            {
                if (idx == 1 && FocusSoundEngine.Current == FocusSoundKind.Off)
                    FocusSoundEngine.Start(FocusSoundKind.LoFiStudy);
                if (idx == 3) FocusSoundEngine.Stop();
                LoadConfigToUi();
                UpdateTopSpeechBanner("Đã kích hoạt Profile: " + (_cboProfile.SelectedItem != null ? _cboProfile.SelectedItem.ToString() : "Mới"), AccentCyan);
            }
        }

        private void OnSnipScreenAiClick()
        {
            byte[] captured = null;
            bool wasVisible = Visible;
            if (wasVisible) Hide();
            try
            {
                Thread.Sleep(160);
                using (var snip = new ScreenSnipForm())
                {
                    if (snip.ShowDialog() == DialogResult.OK)
                        captured = snip.CapturedJpegBytes;
                }
            }
            finally
            {
                if (wasVisible) RestoreFromTray();
            }

            if (captured != null && captured.Length > 0)
            {
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                SetPendingAttachment(new AiAttachment
                {
                    DisplayName = string.Format("Snip_{0:HHmmss}.jpg", DateTime.Now),
                    KindLabel = "Ảnh khoanh vùng",
                    MimeType = "image/jpeg",
                    BinaryData = captured
                });
            }
        }

        private void OnTranslateClipboardClick()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    MessageBox.Show("Hãy bôi đen & Ctrl+C đoạn văn bản/code muốn dịch hoặc giải thích trước, rồi bấm Ctrl+Shift+D!",
                        "Dịch & Giải thích nhanh", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string clip = (Clipboard.GetText() ?? "").Trim();
                if (clip.Length == 0) return;
                if (clip.Length > 20000) clip = clip.Substring(0, 20000);
                SetDrawerOpen(true);
                if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
                SendChatMessage("Hãy dịch ngắn gọn sang tiếng Việt (nếu là code/lỗi thì giải thích nguyên nhân và cách sửa trọng tâm) đoạn sau:\n\n" + clip);
            }
            catch { }
        }

        private void OnSosCameraTriggered()
        {
            OpenGameChooserUi();
        }

        private void StartCameraArenaGameUi()
        {
            SoundFx.PlaySelect();
            bool ok = _cameraGameServer != null && _cameraGameServer.LaunchAppWindow();
            if (ok)
            {
                string msg = "📹 Đã mở Camera HD (kiểu Meet)! Bấm 'Bắt đầu' → Đếm ngược 3-2-1 và làm theo động tác để nhận Gold!";
                UpdateTopSpeechBanner(msg, AccentCyan);
                if (_buddyForm != null && !_buddyForm.IsDisposed)
                    _buddyForm.ShowSpeechBubble("📹 Mở Thử Thách Camera 5p rồi! Cố lên!", AccentCyan, 120);
            }
            else
            {
                MessageBox.Show("Không mở được trình duyệt Edge/Chrome để chạy Camera Game!", "RoboGuard OLED", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnCameraGameRewardReceived(CameraGameRewardPayload reward)
        {
            if (reward == null || IsDisposed) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (IsDisposed) return;
                    _recovery.Coins += Math.Max(0, reward.Gold);
                    _recovery.GamesPlayedCount++;
                    if (reward.Score > _recovery.HighScoreFocusGame) _recovery.HighScoreFocusGame = reward.Score;
                    _recovery.Save();
                    _lastShopSig = "";
                    LoadRecoveryToUi();
                    UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                    RefreshGameLockUi();
                    if (reward.Gold > 0) SoundFx.PlayCoin();

                    _mainOled.TriggerHappyWink();
                    _mainOled.TriggerBurst(Color.FromArgb(251, 191, 36), 18);
                    string msg = string.Format("🏆 Camera AI 5p: {0} điểm ({1} đúng, Combo x{2}) → Thưởng +{3} Gold!",
                        reward.Score, reward.Correct, reward.BestCombo, reward.Gold);
                    UpdateTopSpeechBanner(msg, Color.FromArgb(251, 191, 36));
                    if (_buddyForm != null && !_buddyForm.IsDisposed)
                    {
                        _buddyForm.TriggerHappyWink();
                        _buddyForm.TriggerBurst(Color.FromArgb(251, 191, 36), 14);
                        _buddyForm.ShowSpeechBubble(msg, Color.FromArgb(251, 191, 36), 140);
                    }
                    SpeakVoiceClip(VoiceClip.GameWin, string.Format("Tuyệt vời! Bạn đạt {0} điểm và nhận thưởng {1} Gold!", reward.Score, reward.Gold));
                });
            }
            catch { }
        }

        private void OnEndOfDaySummaryClick()
        {
            SetDrawerOpen(true);
            if (_chatTabPage != null) _tabs.SelectedTab = _chatTabPage;
            AppendChatMessage("Hệ thống RPG", "Đang tổng hợp nhật ký cuối ngày...", TextMuted, false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string summary = RobotChatEngine.GenerateEndOfDaySummary(_recovery, _usageTracker, _config);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)delegate { AppendChatMessage("Tổng kết cuối ngày", summary, AccentGreen); });
                }
                catch { }
            });
        }

        private void OnShowAchievementsAndTasksClick()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== HUY HIỆU ĐÃ MỞ KHÓA ===");
            sb.AppendLine(FormatAchievementBadgeNames(_recovery.UnlockedAchievements));
            sb.AppendLine();
            sb.AppendLine("=== VIỆC CẦN LÀM ĐÃ NHẮC ROBOT (Gõ 'nhắc mình 16:30 ...' ở Chat để thêm) ===");
            if (_voiceTasks.Count == 0) sb.AppendLine("(Chưa có việc nào — vào Chat nhắn 'thêm việc ôn Toán' hoặc 'nhắc mình 20h học bài')");
            for (int i = 0; i < _voiceTasks.Count; i++)
            {
                VoiceTaskItem t = _voiceTasks[i];
                sb.AppendLine(string.Format("{0}. [{1}] {2} {3}",
                    i + 1, t.Done ? "XONG" : "CHỜ", t.Title, string.IsNullOrEmpty(t.DueTimeHm) ? "" : ("(" + t.DueTimeHm + ")")));
            }
            MessageBox.Show(sb.ToString(), "Thành tựu & Danh sách Việc cần làm", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnExportRecoveryClick()
        {
            using (var sfd = new SaveFileDialog { Filter = "JSON Backup (*.json)|*.json", FileName = string.Format("RoboGuard_Backup_{0:yyyyMMdd}.json", DateTime.Now) })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    bool ok = _recovery.ExportToFile(sfd.FileName);
                    MessageBox.Show(ok ? "Đã xuất bản sao lưu thành công!" : "Không thể xuất tệp sao lưu.", "Sao lưu RPG", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
            }
        }

        private void OnImportRecoveryClick()
        {
            if (!PromptPinIfNeeded()) return;
            using (var ofd = new OpenFileDialog { Filter = "JSON Backup (*.json)|*.json" })
            {
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    RecoveryData imported = RecoveryData.ImportFromFile(ofd.FileName);
                    if (imported == null)
                    {
                        MessageBox.Show("Tệp sao lưu không hợp lệ!", "Khôi phục RPG", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    MessageBox.Show("Đã khôi phục tiến trình RPG & Chuỗi sạch! Khởi động lại giao diện dữ liệu...", "Khôi phục RPG", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    RecoveryData fresh = RecoveryData.Load();
                    _recovery.Coins = fresh.Coins;
                    _recovery.Xp = fresh.Xp;
                    _recovery.AuraDay = fresh.AuraDay;
                    _recovery.BestStreakDays = fresh.BestStreakDays;
                    _recovery.CurrentStreakStartIso = fresh.CurrentStreakStartIso;
                    _recovery.TotalCleanDaysCheckedIn = fresh.TotalCleanDaysCheckedIn;
                    _recovery.UrgesOvercomeCount = fresh.UrgesOvercomeCount;
                    _recovery.PomodoroCompletedCount = fresh.PomodoroCompletedCount;
                    _recovery.EquippedAccessoryId = fresh.EquippedAccessoryId;
                    _recovery.OwnedAccessoryIds = fresh.OwnedAccessoryIds ?? new List<string>();
                    _recovery.UnlockedAchievements = fresh.UnlockedAchievements ?? new List<string>();
                    _recovery.Entries = fresh.Entries ?? new List<JournalEntry>();
                    _lastQuestsSig = "";
                    _lastShopSig = "";
                    LoadRecoveryToUi();
                    UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                }
            }
        }

        private static string FormatAchievementBadgeNames(List<string> ids, string lang = "vi")
        {
            string norm = AppL10n.NormalizeCode(lang);
            if (ids == null || ids.Count == 0)
                return AppL10n.Pick(norm,
                    "Huy hiệu: Chưa mở khóa — hãy giữ chuỗi sạch và hoàn thành nhiệm vụ!",
                    "Badges: None unlocked yet — keep your streak clean & finish quests!",
                    "成就徽章：暂未解锁 — 保持清醒天数并完成今日任务即可解锁！",
                    "実績バッジ：未解除 — クリーン継続とクエスト完了で獲得！",
                    "업적 배지: 아직 없음 — 연속 기록과 퀘스트를 완료해 보세요!",
                    "Abzeichen: Noch keins — halte deine Serie & schließe Quests ab!",
                    "Badges : Aucun — garde ta série propre et finis tes quêtes !",
                    "Insignias: Ninguna aún — ¡mantén tu racha y completa misiones!");
            var names = new List<string>();
            for (int i = 0; i < ids.Count; i++)
                names.Add(RpgCatalog.GetAchievementDisplayName(ids[i], norm));
            return string.Format(AppL10n.Pick(norm,
                "Huy hiệu ({0}): ", "Badges ({0}): ", "已获徽章 ({0})：", "獲得バッジ ({0})：", "보유 배지 ({0}): ", "Abzeichen ({0}): ", "Badges ({0}) : ", "Insignias ({0}): "), names.Count) + string.Join(" • ", names);
        }

        private void ActivateNoExit24hFromUi()
        {
            if (_recovery.IsNoExitLockedAt(DateTime.UtcNow))
            {
                TimeSpan rem = _recovery.GetNoExitRemaining(DateTime.UtcNow);
                MessageBox.Show(this, string.Format("Chế độ Bỏ thoát hẳn (1 ngày) đang hoạt động!\nCòn {0:00} giờ {1:00} phút nữa nút thoát đỏ mới tự mở lại.", (int)rem.TotalHours, rem.Minutes), "Đang kích hoạt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult ans = MessageBox.Show(this,
                "Bạn xác nhận BỎ THOÁT HẲN trong 24 giờ tới?\n\n• Ẩn/vô hiệu hóa nút Thoát hẳn (dấu X đỏ) suốt 24 giờ (ngày mai tự mở lại).\n• THƯỞNG NGAY: +5.000 Đồng!\n• BUFF PHỤ: +15% XP nhiệm vụ trong cả ngày!",
                "Xác nhận Bỏ thoát hẳn (1 ngày)", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes) return;

            if (_recovery.ActivateNoExit24Hours(DateTime.UtcNow))
            {
                if (_btnMainPermanentExit != null) { _btnMainPermanentExit.Visible = false; _btnMainPermanentExit.Enabled = false; }
                if (_buddyForm != null && !_buddyForm.IsDisposed) _buddyForm.SetPermanentExitHidden(true);
                if (_btnNoExit24h != null) { _btnNoExit24h.Text = "Đã khóa 24h ✓"; _btnNoExit24h.BackColor = Color.FromArgb(16, 185, 129); }
                LoadRecoveryToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                SoundFx.PlayWin();
                UpdateTopSpeechBanner("🛡 Đã kích hoạt Bỏ thoát 24h! +5.000 Đồng & Buff +15% XP!", AccentGreen);
            }
        }

        private void ToggleGuardMonitoringFromUi()
        {
            bool cur;
            lock (_configLock) { cur = _config.MonitoringEnabled; }
            if (cur)
            {
                DialogResult ans = MessageBox.Show(this,
                    "Bạn muốn TẮT Canh gác tạm thời?\n\n⚠ Cảnh báo: Tắt Canh gác sẽ bị TRỪ 5.000 Đồng (được phép âm tiền)!\nKhi bật lại sẽ không bị trừ gì.",
                    "Xác nhận Tắt Canh gác", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (ans != DialogResult.Yes) return;
                lock (_configLock) { _config.MonitoringEnabled = false; _config.Save(); }
                int newBal = _recovery.ApplyGuardDisabledPenalty();
                if (_btnGuardToggle != null) { _btnGuardToggle.Text = "Canh gác: TẮT"; _btnGuardToggle.BackColor = Color.FromArgb(185, 28, 28); }
                LoadRecoveryToUi();
                UpdateStatusUi();
            if (!string.IsNullOrWhiteSpace(_config.SelectedAppVersion) && RpgCatalog.NormalizeVersion(_config.SelectedAppVersion) != RpgCatalog.LatestVersion)
                ApplyVersionFeatureMode(_config.SelectedAppVersion);
                SoundFx.PlayMiss();
                UpdateTopSpeechBanner("⚠ Đã tắt Canh gác (-5.000 Đồng). Số dư: " + CurrencyFormatter.Format(newBal), AccentRed);
            }
            else
            {
                lock (_configLock) { _config.MonitoringEnabled = true; _config.Save(); }
                if (_btnGuardToggle != null) { _btnGuardToggle.Text = "Canh gác: BẬT"; _btnGuardToggle.BackColor = Color.FromArgb(16, 185, 129); }
                SoundFx.PlayCoin();
                UpdateTopSpeechBanner("🛡 Đã BẬT lại Canh gác bảo vệ (miễn phí)!", AccentGreen);
            }
        }

        private void ShowSpotlightTutorial()
        {
            var steps = new List<SpotlightStep>
            {
                new SpotlightStep { Target = _btnChat, Title = "Chat Robot AI", Description = "Trò chuyện tâm sự sâu, nhập vai bạn thân/bạn gái/bố mẹ, gửi ảnh/mic và giải đáp bài tập." },
                new SpotlightStep { Target = _btnShop, Title = "Cửa hàng & Gacha", Description = "Tiền tự quy đổi bậc 9.999 (Đồng → Bạc → Vàng → Master Coin). Quay Gacha theo tỷ lệ chuẩn!" },
                new SpotlightStep { Target = _btnPlayGame, Title = "11 Trò chơi OLED", Description = "Gồm Camera AI, Gõ chữ, Fruit Ninja, Alien, Flappy, Snake, 4096, Arkanoid, Asteroid, Cờ Vua & Cờ Tướng AI." },
                new SpotlightStep { Target = _btnYtLibrary, Title = "Kho nhạc Spotify Offline", Description = "Lặp/Trộn mượt mà, nhớ vị trí phát, lyrics, playlist, bài tủ & nghe không cần mạng." },
                new SpotlightStep { Target = _btnNoExit24h, Title = "Bỏ thoát hẳn (1 ngày)", Description = "Khóa nút thoát đỏ 24 giờ, thưởng ngay +5.000 Đồng & Buff +15% XP!" },
                new SpotlightStep { Target = _btnGuardToggle, Title = "Bật / Tắt Canh gác", Description = "Bật không mất phí. Tắt sẽ trừ 5.000 Đồng (cho phép âm tiền)." },
                new SpotlightStep { Target = _btnToolsMore, Title = "Tiện ích nâng cao", Description = "Mở Paint nổi, Lịch, Kế hoạch 10 năm, Thở sâu, Học ngôn ngữ, Chống trộm Cam AI, Quét Virus & Dev Admin!" }
            };
            using (var guide = new SpotlightGuideForm(this, steps))
            {
                guide.ShowDialog(this);
            }
        }

        private void ShowVersionDropdownMenu()
        {
            var menu = new ContextMenuStrip();
            string curVer = RpgCatalog.NormalizeVersion(_config.SelectedAppVersion);

            // Include auto-numbered versions (v8, v9...) created from Admin-approved Dev updates
            var allVersions = new List<AppVersionEntry>(RpgCatalog.VersionHistory);
            try
            {
                var devStore = DevAdminStore.Load();
                if (devStore != null && devStore.ApprovedVersions != null)
                    allVersions.AddRange(devStore.ApprovedVersions);
            }
            catch { }

            for (int i = allVersions.Count - 1; i >= 0; i--)
            {
                AppVersionEntry v = allVersions[i];
                var item = new ToolStripMenuItem("v" + v.Version + " — " + v.Title);
                if (string.Equals(curVer, v.Version, StringComparison.Ordinal)) item.Checked = true;
                AppVersionEntry cap = v;
                item.Click += delegate
                {
                    DialogResult ans = MessageBox.Show(this,
                        string.Format("Phiên bản: v{0} — {1}\n\nChi tiết cập nhật:\n{2}\n\nChuyển đổi giao diện & tính năng về đúng trạng thái phiên bản v{0}?\n(Chọn lại v{3} bất cứ lúc nào để mở đầy đủ 100% tính năng.)", cap.Version, cap.Title, cap.Notes, RpgCatalog.LatestVersion),
                        "Chuyển đổi phiên bản RoboGuard OLED", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (ans == DialogResult.Yes)
                    {
                        lock (_configLock) { _config.SelectedAppVersion = cap.Version; _config.Save(); }
                        ApplyVersionFeatureMode(cap.Version);
                        SoundFx.PlayCoin();
                    }
                };
                menu.Items.Add(item);
            }
            if (_btnVersionDrop != null) menu.Show(_btnVersionDrop, new Point(0, _btnVersionDrop.Height));
        }

        private void ApplyVersionFeatureMode(string version)
        {
            string v = RpgCatalog.NormalizeVersion(version);
            int verNum;
            int tier = 5;
            if (int.TryParse(v, out verNum))
            {
                if (verNum <= 1) tier = 1;
                else if (verNum == 2) tier = 2;
                else if (verNum == 3) tier = 3;
                else if (verNum == 4) tier = 4;
                else tier = 5;
            }

            if (_btnVersionDrop != null) _btnVersionDrop.Text = "v" + v + " ▾";
            Text = tier == 5
                ? "RoboGuard OLED v" + v + " - Người bạn đồng hành (Kéo góc để phóng to/thu nhỏ)"
                : string.Format("RoboGuard OLED [CHẾ ĐỘ v{0}] — Chọn v{1} để mở đủ tính năng", v, RpgCatalog.LatestVersion);

            // v1: OLED basic + guard toggle + mute + sleep + version selector only
            bool hasRpg = tier >= 2;
            bool hasAiLang = tier >= 3;
            bool hasMusic = tier >= 4;
            bool hasFull = tier >= 5;

            if (_btnShop != null) _btnShop.Visible = hasRpg;
            if (_btnCuteAnimals != null) _btnCuteAnimals.Visible = hasRpg;
            if (_btnPlayGame != null) _btnPlayGame.Visible = hasRpg;
            if (_btnGear != null) _btnGear.Visible = hasRpg;

            if (_btnChat != null) _btnChat.Visible = hasAiLang;
            if (_btnLangToggle != null) _btnLangToggle.Visible = hasAiLang;

            if (_pnlMusicBar != null) _pnlMusicBar.Visible = hasMusic;
            if (_btnHabits != null) _btnHabits.Visible = hasMusic;

            if (_btnToolsMore != null) _btnToolsMore.Visible = hasFull;
            if (_btnNoExit24h != null) _btnNoExit24h.Visible = hasFull;
            if (_btnGuideSpotlight != null) _btnGuideSpotlight.Visible = hasFull;

            if (_pnlDrawer != null && !hasRpg && _pnlDrawer.Visible)
                _pnlDrawer.Visible = false;

            if (_tabs != null)
            {
                if (_shopTabPage != null && !hasRpg && _tabs.SelectedTab == _shopTabPage && _tabs.TabPages.Count > 0)
                    _tabs.SelectedIndex = 0;
                if (_chatTabPage != null && !hasAiLang && _tabs.SelectedTab == _chatTabPage && _tabs.TabPages.Count > 0)
                    _tabs.SelectedIndex = 0;
            }

            if (_lblTopSpeech != null)
            {
                if (tier == 1) _lblTopSpeech.Text = "» [v1] Khởi đầu RoboGuard OLED — Bảo vệ cơ bản & mặt biểu cảm OLED";
                else if (tier == 2) _lblTopSpeech.Text = "» [v2] Chế độ RPG — 7 Boss, 365 Hào quang & Động vật cute";
                else if (tier == 3) _lblTopSpeech.Text = "» [v3] Chế độ AI Chat & Đa ngôn ngữ";
                else if (tier == 4) _lblTopSpeech.Text = "» [v4] Chế độ Kho nhạc Offline OLED";
            }

            if (_buddyForm != null && !_buddyForm.IsDisposed)
                _buddyForm.Invalidate();
            PerformLayout();
        }

        private void TogglePaintToolbarOverlay()
        {
            if (_paintToolbarForm != null && !_paintToolbarForm.IsDisposed)
            {
                _paintToolbarForm.Close();
                _paintToolbarForm = null;
                return;
            }
            Point loc = (_buddyForm != null && !_buddyForm.IsDisposed && _buddyForm.Visible)
                ? new Point(Math.Max(10, _buddyForm.Left - 20), Math.Max(10, _buddyForm.Top - 56))
                : new Point(120, 80);
            _paintToolbarForm = new OledPaintToolbarForm(loc);
            _paintToolbarForm.FormClosed += delegate { _paintToolbarForm = null; };
            _paintToolbarForm.Show();
        }

        private void ShowCharacterStatsDialog()
        {
            int lvl = _recovery.GetLevel();
            int streak = _recovery.GetCurrentCleanDays();
            string curMoney = CurrencyFormatter.Format(_recovery.Coins);
            double xpMult = _recovery.GetXpMultiplier(DateTime.UtcNow);
            string msg = string.Format(
                "📊 CHỈ SỐ NHÂN VẬT — {0}\n\n" +
                "• Cấp độ: {1} ({2})\n" +
                "• Kinh nghiệm (XP): {3} (Buff hiện tại: {4:0}%)\n" +
                "• Tài sản quy đổi: {5}\n" +
                "• Chuỗi ngày sạch: {6} ngày (Kỷ lục: {7} ngày)\n" +
                "• Hào quang OLED: Ngày {8}/365\n" +
                "• Số Boss đã hạ: {9}\n" +
                "• Phiên Pomodoro hoàn thành: {10}\n" +
                "• Cơn thèm đã vượt qua: {11}\n" +
                "• Vai trò AI đang bật: {12}\n" +
                "• Phụ kiện đang sở hữu: {13} món\n\n" +
                "{14}",
                _config.GetCharacter(), lvl, _recovery.GetRankTitle(_config.PreferredLanguage),
                _recovery.Xp, xpMult * 100.0, curMoney,
                streak, _recovery.BestStreakDays, _recovery.AuraDay,
                _recovery.BossDefeatedDaysCount, _recovery.PomodoroCompletedCount,
                _recovery.UrgesOvercomeCount, _config.ActiveRolePersona ?? "Bạn thân",
                _recovery.OwnedAccessoryIds != null ? _recovery.OwnedAccessoryIds.Count : 0,
                RpgCatalog.GachaRatesSummary);
            MessageBox.Show(this, msg, "📊 Quản lý Nhân vật & Chỉ số RPG", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenCustomizeFolders()
        {
            using (var dlg = new CustomizeModForm())
            {
                dlg.ShowDialog(this);
            }
        }

        private void ShowPersonaPickerDialog()
        {
            string[] roles = new string[] { "Bạn thân", "Bạn gái", "Bố", "Mẹ", "Huấn luyện viên" };
            var menu = new ContextMenuStrip();
            for (int i = 0; i < roles.Length; i++)
            {
                string r = roles[i];
                var it = new ToolStripMenuItem("🎭 " + r);
                if (string.Equals(_config.ActiveRolePersona, r, StringComparison.OrdinalIgnoreCase)) it.Checked = true;
                it.Click += delegate
                {
                    lock (_configLock) { _config.ActiveRolePersona = r; _config.Save(); }
                    UpdateTopSpeechBanner("🎭 AI đang đóng vai: " + r + " — hãy mở Chat Robot để tâm sự sâu nhé!", Color.FromArgb(244, 114, 182));
                    SoundFx.PlayCoin();
                };
                menu.Items.Add(it);
            }
            if (_btnToolsMore != null) menu.Show(_btnToolsMore, new Point(0, _btnToolsMore.Height));
        }

        private void ShowToolsMoreDropdown()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("🖍 Paint / Highlight nổi OLED", null, delegate { TogglePaintToolbarOverlay(); });
            menu.Items.Add("📅 Lịch sự kiện & nhắc nhở", null, delegate { new CalendarForm(_plannerStore).Show(); });
            menu.Items.Add("🎯 Kế hoạch & Mục tiêu (→ 10 năm)", null, delegate { new GoalsPlanForm(_plannerStore).Show(); });
            menu.Items.Add("🌬 Thở sâu 4-4-6", null, delegate { new DeepBreatheForm().Show(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("🎓 Học ngôn ngữ AI (4 kỹ năng theo tuổi)", null, delegate
            {
                new LanguageTutorForm(_config.LanguageLearnerAge, delegate(string txt) { SpeakVoiceClip(VoiceClip.Safe1, txt); }).Show();
            });
            menu.Items.Add("🎭 Đổi vai trò AI (Bạn gái/Bố/Mẹ/Bạn thân)...", null, delegate { ShowPersonaPickerDialog(); });
            menu.Items.Add("📊 Quản lý nhân vật (Stats & Tiền quy đổi)", null, delegate { ShowCharacterStatsDialog(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("🚨 Chống trộm Camera AI (Di chuyển laptop)", null, delegate
            {
                new AntiTheftCameraForm(delegate(string alarm) { SpeakUrgentAlarm(alarm); }).Show();
            });
            menu.Items.Add("🛡 Quét Virus cục bộ (SHA-256 & Startup)", null, delegate { new LocalAntivirusForm().Show(); });
            menu.Items.Add("🎨 Customize (Tự Mod tài nguyên)", null, delegate { OpenCustomizeFolders(); });
            menu.Items.Add("💻 Dev Studio (Tự code & AI Code)", null, delegate
            {
                new DevStudioForm("Dev_Phu_01", GenerateDevCodeViaAi, null, null).Show();
            });
            menu.Items.Add("🛠 Dev / Admin Patch Panel", null, delegate
            {
                new DevAdminPanelForm(GenerateDevCodeViaAi).Show();
            });
            menu.Items.Add("⌘ Quick Command Palette (Ctrl+Space)", null, delegate { OpenQuickCommandPalette(); });
            menu.Items.Add("🖼 Xuất Thẻ Thành Tích PNG", null, delegate { ExportAchievementCardUi(); });
            if (_btnToolsMore != null) menu.Show(_btnToolsMore, new Point(0, _btnToolsMore.Height));
        }

        private string GenerateDevCodeViaAi(string prompt)
        {
            AppConfig cfgCopy;
            RecoveryData recCopy;
            lock (_configLock)
            {
                cfgCopy = _config;
                recCopy = _recovery;
            }
            var reply = RobotChatEngine.GenerateSmartReply(
                prompt,
                cfgCopy != null ? cfgCopy.GetCharacter() : RobotCharacter.Mochi,
                recCopy,
                cfgCopy,
                new List<ChatTurn>(),
                new Random(),
                true);
            return reply != null ? (reply.ReplyText ?? "") : "";
        }

        private void OpenQuickCommandPalette()
        {
            var cmds = new List<QuickCommandItem>
            {
                new QuickCommandItem { Key = "lich", Label = "📅 Xem lịch", Description = "Lịch sự kiện & nhắc nhở", Run = delegate { new CalendarForm(_plannerStore).Show(); } },
                new QuickCommandItem { Key = "kehoach", Label = "🎯 Kế hoạch", Description = "Mục tiêu Hôm nay → 10 năm", Run = delegate { new GoalsPlanForm(_plannerStore).Show(); } },
                new QuickCommandItem { Key = "nhac", Label = "🎵 Kho nhạc", Description = "Spotify Offline Music", Run = delegate { OpenOfflineMusicLibrary(); } },
                new QuickCommandItem { Key = "tho", Label = "🌬 Thở sâu", Description = "Bài tập thở 4-4-6", Run = delegate { new DeepBreatheForm().Show(); } },
                new QuickCommandItem { Key = "snip", Label = "✂ Chụp AI", Description = "Khoanh vùng hỏi Gia sư AI", Run = delegate { SnipAndExplainExternal(); } },
                new QuickCommandItem { Key = "pomodoro", Label = "🍅 Pomodoro", Description = "Phiên tập trung Pro + chuông Nhật", Run = delegate { TogglePomodoro25(); } },
                new QuickCommandItem { Key = "game", Label = "🎮 Trò chơi", Description = "11 Game OLED (Pause: P)", Run = delegate { OpenGameChooserUi(); } },
                new QuickCommandItem { Key = "cam", Label = "🚨 Chống trộm", Description = "Camera AI phát hiện nghiêng/di chuyển laptop", Run = delegate { new AntiTheftCameraForm(delegate(string alarm) { SpeakUrgentAlarm(alarm); }).Show(); } },
                new QuickCommandItem { Key = "virus", Label = "🛡 Diệt virus", Description = "Quét SHA-256 & cách ly", Run = delegate { new LocalAntivirusForm().Show(); } },
                new QuickCommandItem { Key = "lang", Label = "🎓 Ngôn ngữ", Description = "Học Nhật/Hàn/Anh/Trung theo tuổi", Run = delegate { new LanguageTutorForm(_config.LanguageLearnerAge, delegate(string txt) { SpeakVoiceClip(VoiceClip.Safe1, txt); }).Show(); } },
                new QuickCommandItem { Key = "paint", Label = "🖍 Paint nổi", Description = "Highlight & vẽ trên OLED", Run = delegate { TogglePaintToolbarOverlay(); } },
                new QuickCommandItem { Key = "card", Label = "🖼 Thẻ PNG", Description = "Xuất thẻ thành tích offline", Run = delegate { ExportAchievementCardUi(); } }
            };
            using (var pal = new QuickCommandPaletteForm(cmds))
            {
                pal.ShowDialog(this);
            }
        }

        private void ExportAchievementCardUi()
        {
            using (var sfd = new SaveFileDialog { Title = "Xuất Thẻ Thành Tích RoboGuard OLED", Filter = "PNG Image|*.png", FileName = "RoboGuard_Card_" + DateTime.Now.ToString("yyyyMMdd") + ".png" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                if (AchievementCardExporter.ExportPng(_recovery, _config.GetCharacter(), sfd.FileName, _config.PreferredLanguage))
                {
                    SoundFx.PlayCoin();
                    UpdateTopSpeechBanner("🖼 Đã xuất thẻ thành tích PNG: " + Path.GetFileName(sfd.FileName), AccentGreen);
                }
            }
        }
    }
}
