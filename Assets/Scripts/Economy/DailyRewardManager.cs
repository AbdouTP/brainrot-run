using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>7-day login streak. Missing a day resets the streak to day 1.</summary>
    public static class DailyRewardManager
    {
        public static event Action Changed;

        private static SaveData D => SaveManager.Data;
        private static DailyRewardConfig Config => GameDatabase.Instance != null ? GameDatabase.Instance.dailyRewards : null;

        public static int DayCount => Config != null && Config.rewards.Length > 0 ? Config.rewards.Length : 7;

        public static bool CanClaim => D.lastDailyClaim != DateUtil.TodayKey;

        /// <summary>Streak length that the next (or today's) claim belongs to.</summary>
        private static int EffectiveStreak
        {
            get
            {
                if (D.lastDailyClaim == DateUtil.TodayKey) return Mathf.Max(0, D.dailyStreak - 1);
                if (D.lastDailyClaim == DateUtil.YesterdayKey) return D.dailyStreak;
                return 0; // streak broken (or first time)
            }
        }

        /// <summary>Index 0..6 of the day that is claimable now (or was claimed today).</summary>
        public static int CurrentDayIndex => EffectiveStreak % DayCount;

        public static int RewardForDay(int index)
        {
            var cfg = Config;
            if (cfg == null || cfg.rewards.Length == 0) return 100;
            return cfg.rewards[Mathf.Clamp(index, 0, cfg.rewards.Length - 1)];
        }

        public static int TodayReward => RewardForDay(CurrentDayIndex);

        public static int Claim()
        {
            if (!CanClaim) return 0;
            int streak = EffectiveStreak;
            int reward = RewardForDay(streak % DayCount);
            D.dailyStreak = streak + 1;
            D.lastDailyClaim = DateUtil.TodayKey;
            Economy.AddCoins(reward);
            SaveManager.Save();
            Changed?.Invoke();
            return reward;
        }

        /// <summary>Extra reward of the day, available once after claiming, via an optional rewarded ad.</summary>
        public static bool ExtraAvailable =>
            Config != null && Config.allowAdDouble && !CanClaim && D.dailyExtraClaim != DateUtil.TodayKey;

        public static int ClaimExtra()
        {
            if (!ExtraAvailable) return 0;
            int reward = TodayReward;
            D.dailyExtraClaim = DateUtil.TodayKey;
            Economy.AddCoins(reward);
            SaveManager.Save();
            Changed?.Invoke();
            return reward;
        }
    }
}
