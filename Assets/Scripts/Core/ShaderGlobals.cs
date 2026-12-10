using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Lighting / fog / curved-world values shared by every BRAINROT shader.</summary>
    [System.Serializable]
    public struct AtmosphereSettings
    {
        public Color skyTop;
        public Color skyHorizon;
        public Color fogColor;
        public Color lightColor;
        public Color ambientColor;
        public Vector3 lightDirection;
        public float fogStart;
        public float fogEnd;
        public Vector2 curve;

        public static AtmosphereSettings Default => new AtmosphereSettings
        {
            skyTop = new Color(0.36f, 0.72f, 1f),
            skyHorizon = new Color(0.85f, 0.94f, 1f),
            fogColor = new Color(0.75f, 0.89f, 1f),
            lightColor = new Color(0.92f, 0.89f, 0.83f),
            ambientColor = new Color(0.42f, 0.48f, 0.58f),
            lightDirection = new Vector3(-0.35f, 0.85f, -0.4f),
            fogStart = 70f,
            fogEnd = 190f,
            curve = new Vector2(0.0010f, 0.0016f)
        };

        public static AtmosphereSettings Lerp(AtmosphereSettings a, AtmosphereSettings b, float t)
        {
            return new AtmosphereSettings
            {
                skyTop = Color.Lerp(a.skyTop, b.skyTop, t),
                skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t),
                fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
                lightColor = Color.Lerp(a.lightColor, b.lightColor, t),
                ambientColor = Color.Lerp(a.ambientColor, b.ambientColor, t),
                lightDirection = Vector3.Slerp(a.lightDirection, b.lightDirection, t),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
                fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
                curve = Vector2.Lerp(a.curve, b.curve, t)
            };
        }
    }

    public static class ShaderGlobals
    {
        private static readonly int LightDir = Shader.PropertyToID("_BR_LightDir");
        private static readonly int LightColor = Shader.PropertyToID("_BR_LightColor");
        private static readonly int Ambient = Shader.PropertyToID("_BR_AmbientColor");
        private static readonly int FogColor = Shader.PropertyToID("_BR_FogColor");
        private static readonly int FogParams = Shader.PropertyToID("_BR_FogParams");
        private static readonly int Curve = Shader.PropertyToID("_BR_Curve");
        private static readonly int SkyTop = Shader.PropertyToID("_BR_SkyTop");
        private static readonly int SkyHorizon = Shader.PropertyToID("_BR_SkyHorizon");

        public static AtmosphereSettings Current { get; private set; } = AtmosphereSettings.Default;

        public static void Apply(AtmosphereSettings s) => Apply(s, true);

        /// <param name="touchRenderSettings">false in edit mode (avoids dirtying the open scene).</param>
        public static void Apply(AtmosphereSettings s, bool touchRenderSettings)
        {
            Current = s;
            Vector3 dir = s.lightDirection.sqrMagnitude > 0.0001f ? s.lightDirection.normalized : Vector3.up;
            Shader.SetGlobalVector(LightDir, new Vector4(dir.x, dir.y, dir.z, 0f));
            // Values are authored for the Linear color space (project default). In Gamma
            // the same numbers would look over-exposed, so they are scaled down.
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            Shader.SetGlobalColor(LightColor, gamma ? s.lightColor * 0.72f : s.lightColor);
            Shader.SetGlobalColor(Ambient, gamma ? s.ambientColor * 0.75f : s.ambientColor);
            Shader.SetGlobalColor(FogColor, s.fogColor);
            float range = Mathf.Max(1f, s.fogEnd - s.fogStart);
            Shader.SetGlobalVector(FogParams, new Vector4(s.fogStart, 1f / range, 0f, 0f));
            Shader.SetGlobalVector(Curve, new Vector4(s.curve.x, s.curve.y, 0f, 0f));
            Shader.SetGlobalColor(SkyTop, s.skyTop);
            Shader.SetGlobalColor(SkyHorizon, s.skyHorizon);
            if (!touchRenderSettings) return;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = s.ambientColor;
        }

        /// <summary>Flat world (used by menus): no curvature.</summary>
        public static void SetCurve(Vector2 curve)
        {
            var s = Current;
            s.curve = curve;
            Apply(s);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyDefaults() => Apply(AtmosphereSettings.Default);
    }
}
