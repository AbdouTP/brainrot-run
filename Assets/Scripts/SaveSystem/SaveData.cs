using System;
using System.Collections.Generic;

namespace BrainrotRun
{
    [Serializable]
    public class SkinSelection
    {
        public string characterId;
        public int skinIndex;
    }

    [Serializable]
    public class PowerUpLevel
    {
        public int type;
        public int level;
    }

    [Serializable]
    public class MissionState
    {
        public int templateIndex;
        public int target;
        public int reward;
        public int progress;
        public bool claimed;
        public bool Completed => progress >= target;
    }

    /// <summary>Everything persisted on the device (JSON, see SaveManager).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;

        // Economy
        public int coins;
        public string selectedCharacter = "pomodoro";
        public List<string> unlockedCharacters = new List<string> { "pomodoro" };
        public List<string> unlockedSkins = new List<string>();          // "characterId:skinIndex"
        public List<SkinSelection> selectedSkins = new List<SkinSelection>();
        public List<PowerUpLevel> powerUpLevels = new List<PowerUpLevel>();
        public List<string> purchases = new List<string>();
        public bool removeAds;

        // Progression & records
        public int level = 1;
        public int xp;
        public int bestScore;
        public int bestDistance;
        public int bestCoins;
        public int totalRuns;
        public long totalCoins;
        public float totalDistance;

        // Settings
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public bool muted;
        public int targetFps = 60;
        public bool vibration = true;
        public int quality = 1;
        public bool tutorialDone;

        // Daily rewards
        public string lastDailyClaim = "";
        public int dailyStreak;
        public string dailyExtraClaim = "";

        // Missions
        public string missionsDate = "";
        public List<MissionState> missions = new List<MissionState>();

        // Ads bookkeeping (never blocks progression)
        public int runsSinceInterstitial;
        public string freeCoinsDate = "";
        public int freeCoinsCount;
    }
}
