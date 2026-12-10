using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [CreateAssetMenu(fileName = "PowerUpData", menuName = "BRAINROT RUN/Power-Up")]
    public class PowerUpData : ScriptableObject
    {
        public PowerUpType type;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public Color color = Color.white;
        [Tooltip("Resources path of the pickup model.")]
        public string modelPath;
        public float baseDuration = 10f;
        public float durationPerLevel = 2f;
        [Tooltip("Cost of each upgrade level. Length = max level.")]
        public int[] upgradeCosts = { 500, 1200, 2500, 5000, 9000 };
        public AudioClip pickupSound;
        [Range(0f, 5f)] public float spawnWeight = 1f;

        public int MaxLevel => upgradeCosts != null ? upgradeCosts.Length : 0;

        public float DurationAtLevel(int level)
        {
            return baseDuration + durationPerLevel * Mathf.Clamp(level, 0, MaxLevel);
        }
    }
}
