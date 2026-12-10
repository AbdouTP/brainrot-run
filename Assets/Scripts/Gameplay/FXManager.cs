using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Pooled particle effects (one emitter per effect, bursts with Emit) — cheap on mobile.
    /// Materials live in Resources/Materials/FX.
    /// </summary>
    public class FXManager : MonoBehaviour
    {
        public static FXManager Instance { get; private set; }

        private ParticleSystem _sparkle, _stars, _dust, _ring, _burst, _speedLines, _flame, _aura;
        private Transform _speedLinesAnchor;
        private Transform _flameAnchor;
        private Transform _auraAnchor;
        private float _qualityScale = 1f;

        private void Awake()
        {
            Instance = this;
            _qualityScale = GameServices.HighQuality ? 1f : 0.55f;
            _sparkle = Create("CoinSparkle", "Materials/FX/M_FX_Sparkle", 0.35f, 0.45f, 0.25f, 2.5f, 0f, 60);
            _stars = Create("CrashStars", "Materials/FX/M_FX_Star", 0.9f, 0.55f, 0.45f, 6f, 1.2f, 40);
            _dust = Create("Dust", "Materials/FX/M_FX_Cloud", 0.6f, 0.9f, 0.6f, 1.6f, -0.1f, 40);
            _ring = Create("Ring", "Materials/FX/M_FX_Ring", 0.45f, 0.4f, 3.2f, 0f, 0f, 8);
            _burst = Create("Burst", "Materials/FX/M_FX_Soft", 0.6f, 0.5f, 0.35f, 7f, 0.6f, 80);

            var sizeRing = _ring.sizeOverLifetime;
            sizeRing.enabled = true;
            sizeRing.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1f));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private ParticleSystem Create(string name, string matPath, float lifetime, float lifeVar, float size, float speed, float gravity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true; // stays alive; emission is off, bursts use Emit()
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * (1f - lifeVar * 0.5f), lifetime * (1f + lifeVar * 0.5f));
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(4, Mathf.RoundToInt(max * _qualityScale));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = ResourceCache.Material(matPath);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            ps.Play();
            return ps;
        }

        private void Emit(ParticleSystem ps, Vector3 pos, Color color, int count, float sizeMul = 1f)
        {
            if (ps == null) return;
            count = Mathf.Max(1, Mathf.RoundToInt(count * _qualityScale));
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                applyShapeToPosition = true,
                startColor = color
            };
            if (sizeMul != 1f) ep.startSize = ps.main.startSize.constantMax * sizeMul;
            ps.Emit(ep, count);
        }

        public void CoinSparkle(Vector3 pos) => Emit(_sparkle, pos, new Color(1f, 0.9f, 0.35f), 4);
        public void CrashStars(Vector3 pos) => Emit(_stars, pos + Vector3.up * 1.4f, Color.white, 14);
        public void Dust(Vector3 pos) => Emit(_dust, pos + Vector3.up * 0.1f, new Color(1f, 1f, 1f, 0.8f), 6);

        public void Burst(Vector3 pos, Color color, int count = 24)
        {
            Emit(_burst, pos, color, count);
            Emit(_ring, pos, color, 1);
        }

        public void ShieldBreak(Vector3 pos)
        {
            Emit(_ring, pos + Vector3.up, new Color(0.4f, 0.9f, 1f), 2);
            Emit(_burst, pos + Vector3.up, new Color(0.5f, 0.9f, 1f), 30);
        }

        // ------------------------------------------------------------ continuous effects
        /// <summary>Speed lines in front of the camera during turbo.</summary>
        public void SetSpeedLines(Transform cameraTransform, bool on)
        {
            if (_speedLines == null && on)
            {
                _speedLines = CreateLoop("SpeedLines", "Materials/FX/M_FX_Speedline", 0.35f, 0.5f, 0f, 45f);
                var shape = _speedLines.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 3.2f;
                shape.radiusThickness = 0.2f;
                var main = _speedLines.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startSpeed = new ParticleSystem.MinMaxCurve(-18f, -26f);
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(0.07f, 0.1f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                main.startSizeZ = 1f;
                var r = _speedLines.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 2f;
            }
            if (_speedLines == null) return;
            if (cameraTransform != null && _speedLines.transform.parent != cameraTransform)
            {
                _speedLines.transform.SetParent(cameraTransform, false);
                _speedLines.transform.localPosition = new Vector3(0f, 0f, 9f);
                _speedLines.transform.localRotation = Quaternion.identity;
            }
            var em = _speedLines.emission;
            em.enabled = on;
        }

        /// <summary>Flame jets attached to the turbo backpack.</summary>
        public void SetFlame(Transform anchor, bool on)
        {
            if (_flame == null && on)
            {
                _flame = CreateLoop("TurboFlame", "Materials/FX/M_FX_Soft", 0.25f, 0.35f, 2.5f, 60f);
                var main = _flame.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.35f, 0.1f));
                var shape = _flame.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12f;
                shape.radius = 0.08f;
            }
            if (_flame == null) return;
            if (anchor != null && _flame.transform.parent != anchor)
            {
                _flame.transform.SetParent(anchor, false);
                _flame.transform.localPosition = Vector3.zero;
                _flame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var em = _flame.emission;
            em.enabled = on;
        }

        /// <summary>Golden sparkles around the runner while the coin multiplier is active.</summary>
        public void SetAura(Transform anchor, bool on)
        {
            if (_aura == null && on)
            {
                _aura = CreateLoop("Aura", "Materials/FX/M_FX_Sparkle", 0.6f, 0.3f, 0.4f, 16f);
                var main = _aura.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f));
                var shape = _aura.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.8f;
            }
            if (_aura == null) return;
            if (anchor != null && _aura.transform.parent != anchor)
            {
                _aura.transform.SetParent(anchor, false);
                _aura.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            }
            var em = _aura.emission;
            em.enabled = on;
        }

        private ParticleSystem CreateLoop(string name, string mat, float life, float size, float speed, float rate)
        {
            var ps = Create(name, mat, life, 0.3f, size, speed, 0f, Mathf.RoundToInt(rate * life * 2f) + 10);
            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = rate * _qualityScale;
            ps.Play();
            return ps;
        }

        /// <summary>Detaches continuous effects (before the player object is destroyed).</summary>
        public void DetachAll()
        {
            foreach (var ps in new[] { _speedLines, _flame, _aura })
                if (ps != null) { var em = ps.emission; em.enabled = false; ps.transform.SetParent(transform, false); }
        }
    }
}
