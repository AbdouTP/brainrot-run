using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Global gameplay tuning. Every value can be edited in the Inspector
    /// (Assets/Resources/Data/GameConfig.asset).
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "BRAINROT RUN/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Lanes")]
        public float laneWidth = 2.5f;
        [Tooltip("Lateral speed when changing lane (m/s).")]
        public float laneChangeSpeed = 16f;

        [Header("Speed")]
        public float startSpeed = 11f;
        public float maxSpeed = 26f;
        [Tooltip("Speed gained per second of run (m/s²).")]
        public float acceleration = 0.11f;
        public float turboSpeedMultiplier = 1.7f;

        [Header("Jump / Slide")]
        public float jumpHeight = 2.0f;
        [Tooltip("Total air time of a jump in seconds.")]
        public float jumpDuration = 0.68f;
        public float slideDuration = 0.72f;
        public float fastFallSpeed = 30f;
        public float standingHeight = 1.6f;
        public float slidingHeight = 0.75f;

        [Header("Track generation")]
        public float segmentLength = 30f;
        public int segmentsAhead = 7;
        public float safeStartDistance = 45f;
        [Tooltip("Minimum time (s) between two obstacle rows at current speed.")]
        public float minRowGapTime = 0.95f;
        public float maxRowGapTime = 1.7f;
        [Tooltip("Rows become denser until this distance (m).")]
        public float difficultyRampDistance = 2500f;
        [Tooltip("Distance (m) before switching to the next environment.")]
        public float biomeLength = 700f;
        public float floatingOriginThreshold = 600f;

        [Header("Coins")]
        public float coinSpacing = 2.2f;
        public int coinValue = 1;
        [Range(0f, 1f)] public float coinTrailChance = 0.75f;

        [Header("Power-ups")]
        [Range(0f, 1f)] public float powerUpChancePerRow = 0.06f;
        public float minPowerUpSpacing = 160f;
        public float magnetRadius = 9f;

        [Header("Score / progression")]
        public float pointsPerMeter = 1f;
        public int scorePerCoin = 5;
        public float xpPerMeter = 0.12f;
        public float xpPerCoin = 1f;
        public int levelXpBase = 400;
        public float levelXpGrowth = 1.22f;
        public int levelUpCoinReward = 250;
        public float scoreMultiplierPerLevel = 0.1f;
        public float maxScoreMultiplier = 5f;

        [Header("Revive")]
        public int maxRevivesPerRun = 1;
        public float reviveDecisionTime = 6f;
        [Tooltip("Coins alternative to the rewarded ad (0 = disabled).")]
        public int reviveCoinCost = 400;
        public float reviveInvincibility = 2.5f;

        [Header("Performance")]
        public int defaultTargetFps = 60;

        private static GameConfig _fallback;

        /// <summary>Config referenced by the GameDatabase (or defaults if missing).</summary>
        public static GameConfig Instance
        {
            get
            {
                var db = GameDatabase.Instance;
                if (db != null && db.config != null) return db.config;
                if (_fallback == null) _fallback = CreateInstance<GameConfig>();
                return _fallback;
            }
        }

        // Derived physics values
        public float JumpVelocity => 4f * jumpHeight / jumpDuration;
        public float Gravity => 8f * jumpHeight / (jumpDuration * jumpDuration);

        public int XpForLevel(int level)
        {
            return Mathf.RoundToInt(levelXpBase * Mathf.Pow(levelXpGrowth, Mathf.Max(0, level - 1)));
        }
    }
}
