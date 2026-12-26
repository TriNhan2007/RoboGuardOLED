using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace RoboGuardOLED
{
    public enum RobotCharacter
    {
        Aura = 0,
        Titan = 1,
        Mochi = 2,
        Zen = 3
    }

    public enum VoiceProfile
    {
        AutoByCharacter = 0,
        AuraWarm = 1,
        TitanFirm = 2,
        MochiPlayful = 3,
        ZenCalm = 4
    }

    public enum ImageSensitivityMode
    {
        Balanced = 0,
        Strict = 1
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public int ConfigSchemaVersion { get; set; }
        [DataMember] public bool MonitoringEnabled { get; set; }
        [DataMember] public int ScanIntervalMs { get; set; }
        [DataMember] public bool ScanAllMonitors { get; set; }
        [DataMember] public bool EnableOcrFullScreen { get; set; }
        [DataMember] public bool EnableBrowserUrlCheck { get; set; }
        [DataMember] public bool BlockSocialMediaDistractions { get; set; }
        [DataMember] public bool WaitForEnterBeforeClosing { get; set; }
        [DataMember] public bool EnableVisual18PlusCheck { get; set; }
        [DataMember] public int ImageSensitivity { get; set; }
        [DataMember] public double VisualCorroborationThreshold { get; set; }
        [DataMember] public double VisualStandaloneThreshold { get; set; }
        [DataMember] public bool AutoCloseTab { get; set; }
        [DataMember] public bool CloseNonBrowserWithAltF4 { get; set; }
        [DataMember] public bool ShowOledAlertPopup { get; set; }
        [DataMember] public bool EnableRobotVoice { get; set; }
        [DataMember] public bool EnableRandomMotivation { get; set; }
        [DataMember] public bool RobotMuted { get; set; }
        [DataMember] public int AudioVolumePercent { get; set; }
        [DataMember] public int MusicVolumePercent { get; set; }
        [DataMember] public string GeminiApiKey { get; set; }
        [DataMember] public string UserDisplayName { get; set; }
        [DataMember] public bool ShowFloatingOledWidget { get; set; }
        [DataMember] public int SelectedCharacter { get; set; }
        [DataMember] public int SelectedVoiceProfile { get; set; }
        [DataMember] public int CooldownAfterTriggerMs { get; set; }
        [DataMember] public int FloatingBuddyWidth { get; set; }
        [DataMember] public int FloatingBuddyHeight { get; set; }
        [DataMember] public string PinCode { get; set; }
        [DataMember] public bool EnableHighRiskHours { get; set; }
        [DataMember] public int HighRiskStartHour { get; set; }
        [DataMember] public int HighRiskStartMinute { get; set; }
        [DataMember] public int HighRiskEndHour { get; set; }
        [DataMember] public int HighRiskEndMinute { get; set; }
        [DataMember] public bool EnforceSafeSearchUrl { get; set; }
        [DataMember] public bool EnableEye202020 { get; set; }
        [DataMember] public bool EnableHydrationReminder { get; set; }
        [DataMember] public bool AutoHideDuringMeeting { get; set; }
        [DataMember] public bool EnableSfx { get; set; }
        [DataMember] public int SfxStyle { get; set; }
        [DataMember] public bool SocraticTutorMode { get; set; }
        [DataMember] public string ActiveProfileMode { get; set; }
        [DataMember] public string BackupAiProvider { get; set; }
        [DataMember] public string BackupAiApiKey { get; set; }
        [DataMember] public string UserBirthdayMmDd { get; set; }
        [DataMember] public string PreferredLanguage { get; set; }
        [DataMember] public string LastMusicDownloadDir { get; set; }
        [DataMember] public string SelectedAppVersion { get; set; }
        [DataMember] public string ActiveRolePersona { get; set; }
        [DataMember] public int LanguageLearnerAge { get; set; }
        [DataMember] public int MusicRepeatMode { get; set; }
        [DataMember] public bool MusicShuffleEnabled { get; set; }
        [DataMember] public string MusicLastTrackPath { get; set; }
        [DataMember] public double MusicLastPositionSec { get; set; }
        [DataMember] public List<string> CustomBlockedKeywords { get; set; }
        [DataMember] public List<string> WhitelistedDomainsOrTitles { get; set; }

        public AppConfig()
        {
            ConfigSchemaVersion = 11;
            MonitoringEnabled = true;
            ScanIntervalMs = 1000;
            ScanAllMonitors = true;
            EnableOcrFullScreen = true;
            EnableBrowserUrlCheck = true;
            BlockSocialMediaDistractions = true;
            WaitForEnterBeforeClosing = true;
            EnableVisual18PlusCheck = true;
            ImageSensitivity = (int)ImageSensitivityMode.Strict;
            VisualCorroborationThreshold = 0.18;
            VisualStandaloneThreshold = 0.30;
            AutoCloseTab = true;
            CloseNonBrowserWithAltF4 = true;
            ShowOledAlertPopup = true;
            EnableRobotVoice = true;
            EnableRandomMotivation = true;
            RobotMuted = false;
            AudioVolumePercent = 88;
            MusicVolumePercent = 75;
            GeminiApiKey = "";
            UserDisplayName = "";
            ShowFloatingOledWidget = true;
            SelectedCharacter = (int)RobotCharacter.Aura;
            SelectedVoiceProfile = (int)VoiceProfile.AutoByCharacter;
            CooldownAfterTriggerMs = 2800;
            FloatingBuddyWidth = 330;
            FloatingBuddyHeight = 290;
            PinCode = "";
            EnableHighRiskHours = true;
            HighRiskStartHour = 22;
            HighRiskStartMinute = 30;
            HighRiskEndHour = 6;
            HighRiskEndMinute = 0;
            EnforceSafeSearchUrl = true;
            EnableEye202020 = true;
            EnableHydrationReminder = true;
            AutoHideDuringMeeting = false;
            EnableSfx = true;
            SfxStyle = 0;
            SocraticTutorMode = false;
            ActiveProfileMode = "Balanced";
            BackupAiProvider = "None";
            BackupAiApiKey = "";
            UserBirthdayMmDd = "";
            PreferredLanguage = "vi";
            LastMusicDownloadDir = "";
            SelectedAppVersion = RpgCatalog.LatestVersion;
            ActiveRolePersona = "Bạn thân";
            LanguageLearnerAge = 18;
            MusicRepeatMode = 0;
            MusicShuffleEnabled = false;
            MusicLastTrackPath = "";
            MusicLastPositionSec = 0;
            CustomBlockedKeywords = new List<string>();
            WhitelistedDomainsOrTitles = new List<string>
            {
                "wikipedia.org",
                "mayoclinic.org",
                "who.int",
                "github.com",
                "stackoverflow.com",
                "vnexpress.net",
                "tuoitre.vn"
            };
        }

        public RobotCharacter GetCharacter()
        {
            if (SelectedCharacter < 0 || SelectedCharacter > 3) return RobotCharacter.Aura;
            return (RobotCharacter)SelectedCharacter;
        }

        public VoiceProfile GetVoiceProfile()
        {
            if (SelectedVoiceProfile < 0 || SelectedVoiceProfile > 4) return VoiceProfile.AutoByCharacter;
            return (VoiceProfile)SelectedVoiceProfile;
        }

        public ImageSensitivityMode GetImageSensitivity()
        {
            return ImageSensitivity == 0 ? ImageSensitivityMode.Balanced : ImageSensitivityMode.Strict;
        }

        public static string GetAppDataDir()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RoboGuardOLED");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetConfigPath()
        {
            return Path.Combine(GetAppDataDir(), "config.json");
        }

        public static string GetLogPath()
        {
            return Path.Combine(GetAppDataDir(), "incidents.log");
        }

        public static string GetRecoveryPath()
        {
            return Path.Combine(GetAppDataDir(), "recovery.json");
        }

        public static string GetActiveLockPath()
        {
            return Path.Combine(GetAppDataDir(), "active.lock");
        }

        public static string GetCleanExitFlagPath()
        {
            return Path.Combine(GetAppDataDir(), "clean_exit.flag");
        }

        public static string GetGuardianExePath()
        {
            return Path.Combine(GetAppDataDir(), "RoboGuardGuardian.exe");
        }

        public static string GetRecoveryBackupPath()
        {
            return Path.Combine(GetAppDataDir(), "recovery.json.bak");
        }

        public static string GetChatHistoryPath()
        {
            return Path.Combine(GetAppDataDir(), "chat_history.json");
        }

        public static string GetTasksPath()
        {
            return Path.Combine(GetAppDataDir(), "tasks.json");
        }

        public static string GetUsageStatsPath()
        {
            return Path.Combine(GetAppDataDir(), "usage_stats.json");
        }

        public bool IsCurrentlyHighRiskTime(DateTime now)
        {
            if (!EnableHighRiskHours) return false;
            int curMin = now.Hour * 60 + now.Minute;
            int startMin = HighRiskStartHour * 60 + HighRiskStartMinute;
            int endMin = HighRiskEndHour * 60 + HighRiskEndMinute;
            if (startMin == endMin) return false;
            if (startMin < endMin) return curMin >= startMin && curMin < endMin;
            return curMin >= startMin || curMin < endMin;
        }

        public static AppConfig Load()
        {
            string path = GetConfigPath();
            if (!File.Exists(path))
            {
                var def = new AppConfig();
                def.Save();
                return def;
            }

            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppConfig));
                    var loaded = (AppConfig)ser.ReadObject(fs);
                    if (loaded.CustomBlockedKeywords == null) loaded.CustomBlockedKeywords = new List<string>();
                    if (loaded.WhitelistedDomainsOrTitles == null) loaded.WhitelistedDomainsOrTitles = new List<string>();
                    if (loaded.ScanIntervalMs < 500) loaded.ScanIntervalMs = 500;
                    if (loaded.CooldownAfterTriggerMs < 1200) loaded.CooldownAfterTriggerMs = 1200;
                    if (loaded.FloatingBuddyWidth < 210 || loaded.FloatingBuddyWidth > 720) loaded.FloatingBuddyWidth = 330;
                    if (loaded.FloatingBuddyHeight < 190 || loaded.FloatingBuddyHeight > 660) loaded.FloatingBuddyHeight = 290;
                    if (loaded.GeminiApiKey == null) loaded.GeminiApiKey = "";
                    if (loaded.UserDisplayName == null) loaded.UserDisplayName = "";
                    if (loaded.ConfigSchemaVersion < 9)
                    {
                        loaded.MonitoringEnabled = true;
                        loaded.BlockSocialMediaDistractions = true;
                        loaded.WaitForEnterBeforeClosing = true;
                        loaded.EnableRandomMotivation = true;
                        loaded.ShowFloatingOledWidget = true;
                        loaded.CloseNonBrowserWithAltF4 = true;
                        loaded.EnableHighRiskHours = true;
                        if (loaded.HighRiskStartHour == 0 && loaded.HighRiskEndHour == 0)
                        {
                            loaded.HighRiskStartHour = 22;
                            loaded.HighRiskStartMinute = 30;
                            loaded.HighRiskEndHour = 6;
                            loaded.HighRiskEndMinute = 0;
                        }
                        loaded.EnforceSafeSearchUrl = true;
                        loaded.EnableEye202020 = true;
                        loaded.EnableHydrationReminder = true;
                        loaded.AutoHideDuringMeeting = false;
                        loaded.EnableSfx = true;
                        if (string.IsNullOrEmpty(loaded.ActiveProfileMode)) loaded.ActiveProfileMode = "Balanced";
                        if (string.IsNullOrEmpty(loaded.BackupAiProvider)) loaded.BackupAiProvider = "None";
                        if (string.IsNullOrEmpty(loaded.PreferredLanguage)) loaded.PreferredLanguage = "vi";
                        loaded.ConfigSchemaVersion = 9;
                        loaded.Save();
                    }
                    if (loaded.ConfigSchemaVersion < 10)
                    {
                        loaded.AudioVolumePercent = 88;
                        loaded.ConfigSchemaVersion = 10;
                        loaded.Save();
                    }
                    if (loaded.ConfigSchemaVersion < 11)
                    {
                        loaded.MusicVolumePercent = 75;
                        loaded.AutoHideDuringMeeting = false;
                        loaded.ConfigSchemaVersion = 11;
                        loaded.Save();
                    }
                    if (loaded.AudioVolumePercent < 0 || loaded.AudioVolumePercent > 100)
                        loaded.AudioVolumePercent = 88;
                    if (loaded.MusicVolumePercent < 0 || loaded.MusicVolumePercent > 100)
                        loaded.MusicVolumePercent = 75;
                    loaded.AutoHideDuringMeeting = false;
                    if (loaded.ActiveProfileMode == null) loaded.ActiveProfileMode = "Balanced";
                    if (loaded.BackupAiProvider == null) loaded.BackupAiProvider = "None";
                    if (loaded.BackupAiApiKey == null) loaded.BackupAiApiKey = "";
                    if (loaded.UserBirthdayMmDd == null) loaded.UserBirthdayMmDd = "";
                    loaded.PreferredLanguage = "vi";
                    if (loaded.VisualCorroborationThreshold < 0.10 || loaded.VisualCorroborationThreshold > 0.65)
                        loaded.VisualCorroborationThreshold = 0.18;
                    if (loaded.VisualStandaloneThreshold < 0.18 || loaded.VisualStandaloneThreshold > 0.80)
                        loaded.VisualStandaloneThreshold = 0.30;
                    return loaded;
                }
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save()
        {
            try
            {
                string path = GetConfigPath();
                using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, true, true, "  "))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppConfig));
                    ser.WriteObject(writer, this);
                }
            }
            catch { }
        }
    }

    public class IncidentRecord
    {
        public DateTime Timestamp { get; set; }
        public string AppName { get; set; }
        public string WindowTitle { get; set; }
        public string DetectionSource { get; set; }
        public string ReasonMasked { get; set; }
        public string ActionTaken { get; set; }
    }
}
