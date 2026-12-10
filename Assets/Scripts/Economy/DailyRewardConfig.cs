using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [CreateAssetMenu(fileName = "DailyRewardConfig", menuName = "BRAINROT RUN/Daily Reward Config")]
    public class DailyRewardConfig : ScriptableObject
    {
        [Tooltip("Coins for day 1..7 of the streak. Missing a day resets the streak.")]
        public int[] rewards = { 100, 150, 200, 300, 400, 500, 1000 };
        [Tooltip("Optional rewarded ad doubles the reward of the day (never required).")]
        public bool allowAdDouble = true;
    }
}
