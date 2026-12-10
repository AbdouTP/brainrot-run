using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>
    /// 3D preview used by the menus: camera, podium, animated character, backdrop canvas
    /// rendered behind the character (works with URP and the Built-in pipeline).
    /// </summary>
    public class CharacterStage : MonoBehaviour
    {
        public static CharacterStage Instance { get; private set; }

        public Camera Camera { get; private set; }
        public CharacterVisual Visual { get; private set; }

        private Transform _pivot, _podium, _characterRoot;
        private float _yaw = 160f, _yawVelocity, _idleTimer;
        private bool _dragging;
        private float _danceTimer;
        private Image _rays;

        public static CharacterStage Create(Vector3 cameraPosition, Vector3 lookAt, float fov = 40f)
        {
            var go = new GameObject("CharacterStage");
            var stage = go.AddComponent<CharacterStage>();
            stage.Build(cameraPosition, lookAt, fov);
            return stage;
        }

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Build(Vector3 cameraPosition, Vector3 lookAt, float fov)
        {
            Camera = Camera.main;
            if (Camera == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                Camera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = UITheme.Purple;
            Camera.fieldOfView = fov;
            Camera.nearClipPlane = 0.3f;
            Camera.farClipPlane = 60f;
            Camera.allowHDR = false;
            Camera.allowMSAA = GameServices.HighQuality;
            Camera.transform.position = cameraPosition;
            Camera.transform.LookAt(lookAt);

            var atmo = AtmosphereSettings.Default;
            atmo.curve = Vector2.zero;
            atmo.fogStart = 80f;
            atmo.fogEnd = 200f;
            atmo.lightDirection = new Vector3(-0.45f, 0.8f, -0.55f);
            atmo.ambientColor = new Color(0.48f, 0.45f, 0.6f);
            ShaderGlobals.Apply(atmo);

            BuildBackdrop();

            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);

            var db = GameDatabase.Instance;
            Material props = db != null && db.obstacles != null ? db.obstacles.propsMaterial : null;
            var podium = ResourceCache.InstantiateModel("Models/Props/podium", _pivot, props);
            if (podium != null)
            {
                _podium = podium.transform;
                _podium.localPosition = Vector3.zero;
            }
            _characterRoot = new GameObject("CharacterRoot").transform;
            _characterRoot.SetParent(_pivot, false);
            _characterRoot.localPosition = new Vector3(0f, podium != null ? 0.55f : 0f, 0f);
            var shadow = CharacterVisual.CreateBlobShadow(_characterRoot, 1.3f);
            if (shadow != null) shadow.localPosition = new Vector3(0f, 0.01f, 0f);
        }

        /// <summary>Background UI drawn by the camera far behind the character.</summary>
        private void BuildBackdrop()
        {
            var go = new GameObject("BackdropCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera;
            canvas.planeDistance = 45f;
            canvas.sortingOrder = -100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = UIFactory.Image(go.transform, "Background", UIFactory.Sprite(UIPaths.MenuBackground), Color.white);
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            var pattern = UIFactory.Image(go.transform, "Pattern", UIFactory.Sprite(UIPaths.Pattern), new Color(1f, 1f, 1f, 0.12f));
            pattern.type = Image.Type.Tiled;
            UIFactory.Stretch(pattern.rectTransform);
            _rays = UIFactory.Image(go.transform, "Rays", UIFactory.Sprite(UIPaths.Rays), new Color(1f, 1f, 1f, 0.35f));
            UIFactory.Place(_rays.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2000f, 2000f));
            _rays.gameObject.AddComponent<UISpin>().speed = 8f;
            var glow = UIFactory.Image(go.transform, "Glow", UIFactory.Sprite(UIPaths.Glow), new Color(1f, 0.95f, 0.7f, 0.55f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1100f));
        }

        /// <summary>Moves the backdrop glow/rays to follow the character's screen position.</summary>
        public void SetFocusAnchor(Vector2 normalizedScreenPos)
        {
            if (_rays == null) return;
            var parent = _rays.transform.parent;
            foreach (Transform child in parent)
            {
                if (child.name != "Rays" && child.name != "Glow") continue;
                var rt = (RectTransform)child;
                rt.anchorMin = rt.anchorMax = normalizedScreenPos;
            }
        }

        public void Show(CharacterData data, int skin, bool animate = true)
        {
            if (data == null) return;
            if (Visual != null && Visual.Data == data)
            {
                if (Visual.SkinIndex != skin) Visual.SetSkin(skin);
                if (animate) Tweener.Punch(_characterRoot, 0.12f, 0.35f);
                return;
            }
            if (Visual != null) Destroy(Visual.gameObject);
            Visual = CharacterVisual.Create(_characterRoot, data, skin, true);
            Visual.Play(AnimState.Idle, 0f);
            if (animate)
            {
                Tweener.Scale(_characterRoot, Vector3.one * 0.2f, Vector3.one, 0.45f, Ease.OutBack);
                _yawVelocity = 540f;
            }
            _idleTimer = 0f;
        }

        public void Dance()
        {
            if (Visual == null) return;
            Visual.Play(AnimState.Dance, 0.15f);
            _danceTimer = Visual.Animator != null ? Mathf.Max(1f, Visual.Animator.ClipLength(AnimState.Dance)) : 2f;
            AudioManager.PlayVoice(Visual.Data);
            Haptics.Light();
        }

        public void BeginDrag() { _dragging = true; }
        public void Drag(float deltaPixels) { _yaw -= deltaPixels * 0.35f; _yawVelocity = -deltaPixels * 0.35f / Mathf.Max(0.001f, Time.unscaledDeltaTime); }
        public void EndDrag() { _dragging = false; _idleTimer = 0f; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (!_dragging)
            {
                _yawVelocity = Mathf.Lerp(_yawVelocity, 0f, dt * 3f);
                _yaw += _yawVelocity * dt;
                _idleTimer += dt;
                if (_idleTimer > 2.5f) _yaw = Mathf.LerpAngle(_yaw, 160f + Mathf.Sin(Time.unscaledTime * 0.5f) * 18f, dt * 1.5f);
            }
            _pivot.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            if (_danceTimer > 0f)
            {
                _danceTimer -= dt;
                if (_danceTimer <= 0f && Visual != null) Visual.Play(AnimState.Idle, 0.25f);
            }
        }
    }
}
