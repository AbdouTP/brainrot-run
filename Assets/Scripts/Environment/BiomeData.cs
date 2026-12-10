using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>One environment: ambience, road materials and decor sets.</summary>
    [CreateAssetMenu(fileName = "BiomeData", menuName = "BRAINROT RUN/Biome")]
    public class BiomeData : ScriptableObject
    {
        public string id;
        public string displayName;
        [Tooltip("Bit used by ObstacleDefinition.biomeMask.")]
        public int maskBit = 1;

        [Header("Ambience")]
        public Color skyTop = new Color(0.36f, 0.72f, 1f);
        public Color skyHorizon = new Color(0.85f, 0.94f, 1f);
        public Color fogColor = new Color(0.75f, 0.89f, 1f);
        public Color lightColor = new Color(0.92f, 0.89f, 0.83f);
        public Color ambientColor = new Color(0.42f, 0.48f, 0.58f);
        public Vector3 lightDirection = new Vector3(-0.35f, 0.85f, -0.4f);
        public float fogStart = 70f;
        public float fogEnd = 190f;
        [Tooltip("Curved-world bend (x = sideways, y = downward).")]
        public Vector2 curve = new Vector2(0.001f, 0.0016f);

        [Header("Road")]
        public Material roadMaterial;
        public Material groundMaterial;

        [Header("Decor")]
        public List<DecorEntry> farDecor = new List<DecorEntry>();
        public List<DecorEntry> nearDecor = new List<DecorEntry>();
        public float nearSpacing = 12f;
        public float nearX = 5.8f;

        public AtmosphereSettings ToAtmosphere()
        {
            return new AtmosphereSettings
            {
                skyTop = skyTop,
                skyHorizon = skyHorizon,
                fogColor = fogColor,
                lightColor = lightColor,
                ambientColor = ambientColor,
                lightDirection = lightDirection,
                fogStart = fogStart,
                fogEnd = fogEnd,
                curve = curve
            };
        }
    }
}
