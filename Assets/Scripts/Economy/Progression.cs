using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Result of a finished run, used for records, XP and missions.</summary>
    public class RunResult
    {
        public int score;
        public int distance;
        public int coins;
        public int jumps;
        public int slides;
        public int laneChanges;
        public int powerUps;
        public float duration;
        public string characterId;
    }

    /// <summary>Player level, XP and personal records.</summary>
    public static class Progression
    {
        public static event Action<int> LevelUp;

        private static SaveData D => SaveManager.Data;
        private static GameConfig C => GameConfig.Instance;

        public static int Level => D.level;
        public static int Xp => D.xp;
        public static int XpToNext => C.XpForLevel(D.level);
        public static float LevelProgress => Mathf.Clamp01(D.xp / (float)Mathf.Max(1, XpToNext));

        /// <summary>Score multiplier grows with the player level (shown in HUD).</summary>
        public static float ScoreMultiplier =>
            Mathf.Min(C.maxScoreMultiplier, 1f + (D.level - 1) * C.scoreMultiplierPerLevel);

        public static int ComputeXp(RunResult r)
        {
            return Mathf.RoundToInt(r.distance * C.xpPerMeter + r.coins * C.xpPerCoin);
        }

        /// <summary>Adds XP, returns the number of levels gained (coins are granted per level).</summary>
        public static int AddXp(int amount)
        {
            if (amount <= 0) return 0;
            int gained = 0;
            D.xp += amount;
            while (D.xp >= XpToNext && D.level < 999)
            {
                D.xp -= XpToNext;
                D.level++;
                gained++;
                Economy.AddCoins(C.levelUpCoinReward);
                LevelUp?.Invoke(D.level);
            }
            SaveManager.Save();
            return gained;
        }

        /// <summary>Stores totals and records. Returns true when the best score was beaten.</summary>
        public static bool SubmitRun(RunResult r)
        {
            bool record = r.score > D.bestScore;
            D.totalRuns++;
            D.totalCoins += r.coins;
            D.totalDistance += r.distance;
            if (record) D.bestScore = r.score;
            if (r.distance > D.bestDistance) D.bestDistance = r.distance;
            if (r.coins > D.bestCoins) D.bestCoins = r.coins;
            SaveManager.Save();
            return record;
        }
    }
}
