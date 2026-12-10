using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Three daily missions, chosen from MissionConfig with a date seed.</summary>
    public static class MissionManager
    {
        public static event Action Changed;

        private static SaveData D => SaveManager.Data;
        private static MissionConfig Config => GameDatabase.Instance != null ? GameDatabase.Instance.missions : null;

        public static List<MissionState> Current
        {
            get
            {
                RefreshIfNeeded();
                return D.missions;
            }
        }

        public static void RefreshIfNeeded()
        {
            var cfg = Config;
            if (cfg == null || cfg.templates.Count == 0) return;
            if (D.missionsDate == DateUtil.TodayKey && D.missions.Count > 0) return;

            D.missionsDate = DateUtil.TodayKey;
            D.missions.Clear();
            var rng = new System.Random(DateUtil.TodaySeed);
            var pool = new List<int>();
            for (int i = 0; i < cfg.templates.Count; i++) pool.Add(i);
            int count = Mathf.Min(cfg.missionsPerDay, pool.Count);
            // difficulty tier grows slowly with the player level
            int tier = Mathf.Clamp((Progression.Level - 1) / 5, 0, 2);
            for (int k = 0; k < count; k++)
            {
                int pick = rng.Next(pool.Count);
                int t = pool[pick];
                pool.RemoveAt(pick);
                var tpl = cfg.templates[t];
                int ti = Mathf.Min(tier + rng.Next(0, 2), tpl.targets.Length - 1);
                D.missions.Add(new MissionState
                {
                    templateIndex = t,
                    target = tpl.targets[Mathf.Max(0, ti)],
                    reward = tpl.rewards[Mathf.Clamp(ti, 0, tpl.rewards.Length - 1)],
                    progress = 0,
                    claimed = false
                });
            }
            SaveManager.Save();
            Changed?.Invoke();
        }

        public static MissionTemplate GetTemplate(MissionState m)
        {
            var cfg = Config;
            if (cfg == null || m.templateIndex < 0 || m.templateIndex >= cfg.templates.Count) return null;
            return cfg.templates[m.templateIndex];
        }

        public static string GetDescription(MissionState m)
        {
            var t = GetTemplate(m);
            return t == null ? "" : string.Format(t.description, m.target);
        }

        public static bool IsSingleRun(MissionType type)
        {
            return type == MissionType.RunDistance || type == MissionType.ReachScore || type == MissionType.CollectCoinsSingle;
        }

        private static int StatFor(MissionType type, RunResult r)
        {
            switch (type)
            {
                case MissionType.CollectCoins:
                case MissionType.CollectCoinsSingle: return r.coins;
                case MissionType.RunDistance: return r.distance;
                case MissionType.Jump: return r.jumps;
                case MissionType.Slide: return r.slides;
                case MissionType.CollectPowerUps: return r.powerUps;
                case MissionType.PlayRuns: return 1;
                case MissionType.ReachScore: return r.score;
                case MissionType.ChangeLanes: return r.laneChanges;
            }
            return 0;
        }

        /// <summary>Applies a finished run. Returns how many missions were newly completed.</summary>
        public static int ApplyRun(RunResult r)
        {
            RefreshIfNeeded();
            int completed = 0;
            foreach (var m in D.missions)
            {
                var t = GetTemplate(m);
                if (t == null || m.claimed) continue;
                bool wasDone = m.Completed;
                int stat = StatFor(t.type, r);
                m.progress = IsSingleRun(t.type) ? Mathf.Max(m.progress, stat) : m.progress + stat;
                m.progress = Mathf.Min(m.progress, m.target);
                if (!wasDone && m.Completed) completed++;
            }
            SaveManager.Save();
            Changed?.Invoke();
            return completed;
        }

        public static bool HasClaimable
        {
            get
            {
                foreach (var m in Current)
                    if (m.Completed && !m.claimed) return true;
                return false;
            }
        }

        public static bool AllClaimed
        {
            get
            {
                if (Current.Count == 0) return false;
                foreach (var m in Current)
                    if (!m.claimed) return false;
                return true;
            }
        }

        /// <summary>Claims a mission reward. Returns the coins granted (0 if not possible).</summary>
        public static int Claim(int index)
        {
            var list = Current;
            if (index < 0 || index >= list.Count) return 0;
            var m = list[index];
            if (!m.Completed || m.claimed) return 0;
            m.claimed = true;
            int reward = m.reward;
            if (AllClaimed && Config != null) reward += Config.allCompletedBonus;
            Economy.AddCoins(reward);
            SaveManager.Save();
            Changed?.Invoke();
            return reward;
        }
    }
}
