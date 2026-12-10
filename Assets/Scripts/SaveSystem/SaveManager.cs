using System;
using System.IO;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Local JSON save with atomic write (temp file + backup), so a crash during
    /// a write never corrupts the progress. Works fully offline.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "brainrot_run_save.json";
        private static SaveData _data;

        public static event Action DataReset;

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => SavePath + ".tmp";
        private static string BackupPath => SavePath + ".bak";

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _data = null;
            DataReset = null;
        }

        public static void Load()
        {
            _data = TryRead(SavePath) ?? TryRead(BackupPath) ?? new SaveData();
            Sanitize(_data);
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BrainrotRun] Could not read save " + path + ": " + e.Message);
                return null;
            }
        }

        private static void Sanitize(SaveData d)
        {
            if (d.unlockedCharacters == null) d.unlockedCharacters = new System.Collections.Generic.List<string>();
            if (d.unlockedSkins == null) d.unlockedSkins = new System.Collections.Generic.List<string>();
            if (d.selectedSkins == null) d.selectedSkins = new System.Collections.Generic.List<SkinSelection>();
            if (d.powerUpLevels == null) d.powerUpLevels = new System.Collections.Generic.List<PowerUpLevel>();
            if (d.missions == null) d.missions = new System.Collections.Generic.List<MissionState>();
            if (d.purchases == null) d.purchases = new System.Collections.Generic.List<string>();
            var db = GameDatabase.Instance;
            string starter = (db != null && db.characters.Count > 0 && db.characters[0] != null) ? db.characters[0].id : "pomodoro";
            if (!d.unlockedCharacters.Contains(starter)) d.unlockedCharacters.Add(starter);
            if (string.IsNullOrEmpty(d.selectedCharacter) || !d.unlockedCharacters.Contains(d.selectedCharacter))
                d.selectedCharacter = starter;
            d.coins = Mathf.Max(0, d.coins);
            d.level = Mathf.Max(1, d.level);
            d.musicVolume = Mathf.Clamp01(d.musicVolume);
            d.sfxVolume = Mathf.Clamp01(d.sfxVolume);
            if (d.targetFps != 30) d.targetFps = 60;
        }

        public static void Save()
        {
            if (_data == null) return;
            try
            {
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath))
                {
                    File.Copy(SavePath, BackupPath, true);
                    File.Delete(SavePath);
                }
                File.Move(TempPath, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BrainrotRun] Save failed: " + e.Message);
            }
        }

        /// <summary>Erases all progress (Settings > Reset).</summary>
        public static void ResetAll()
        {
            var keepSettings = _data;
            _data = new SaveData();
            if (keepSettings != null)
            {
                _data.musicVolume = keepSettings.musicVolume;
                _data.sfxVolume = keepSettings.sfxVolume;
                _data.muted = keepSettings.muted;
                _data.targetFps = keepSettings.targetFps;
                _data.vibration = keepSettings.vibration;
                _data.quality = keepSettings.quality;
                _data.purchases = keepSettings.purchases;   // purchases are never lost
                _data.removeAds = keepSettings.removeAds;
            }
            Sanitize(_data);
            Save();
            DataReset?.Invoke();
        }
    }

    public static class DateUtil
    {
        public static string TodayKey => DateTime.Now.ToString("yyyy-MM-dd");
        public static string YesterdayKey => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
        public static int TodaySeed
        {
            get
            {
                var d = DateTime.Now.Date;
                return d.Year * 10000 + d.Month * 100 + d.Day;
            }
        }

        public static TimeSpan TimeUntilTomorrow => DateTime.Now.Date.AddDays(1) - DateTime.Now;

        public static string FormatCountdown(TimeSpan t)
        {
            return string.Format("{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
        }
    }
}
