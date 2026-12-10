using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// The runner: 3 lanes, jump, slide, fast-fall, input buffering and the
    /// collision rules (no physics engine: deterministic and cheap on mobile).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        private const float HalfDepth = 0.35f;
        private const float HalfWidth = 0.38f;

        public event Action<Obstacle> Crashed;
        public event Action Jumped;
        public event Action Slid;
        public event Action LaneChanged;
        public event Action Stumbled;
        public event Action ShieldUsed;

        public CharacterVisual Visual { get; private set; }
        public int Lane { get; private set; } = 1;
        public bool Dead { get; private set; }
        public bool Grounded => _grounded;
        public bool Sliding => _sliding;
        public float Z => _z;
        public float CurrentHeight => _sliding ? _cfg.slidingHeight : _cfg.standingHeight;
        public Vector3 Center => new Vector3(_x, _y + CurrentHeight * 0.5f, _z);
        public bool Invincible => _invincible > 0f || (_pu != null && _pu.IsActive(PowerUpType.Turbo));
        public Transform VisualRoot => _visualRoot;

        private GameConfig _cfg;
        private TrackManager _track;
        private PowerUpController _pu;
        private CameraRig _cam;
        private float _x, _targetX, _y, _vy, _z;
        private bool _grounded = true;
        private bool _sliding;
        private bool _slideQueued;
        private float _slideTimer;
        private int _prevLane = 1;
        private float _invincible;
        private SwipeCommand _buffered;
        private float _bufferTime;
        private Transform _visualRoot;
        private Transform _shadow;
        private Transform _attachRoot;
        private GameObject _shieldBubble, _magnetModel, _turboModel;
        private Transform _flameAnchor;
        private float _carSpeed = 9f;

        public void Init(CharacterData data, int skin, TrackManager track, PowerUpController pu, CameraRig cam)
        {
            _cfg = GameConfig.Instance;
            _track = track;
            _pu = pu;
            _cam = cam;
            _visualRoot = new GameObject("VisualRoot").transform;
            _visualRoot.SetParent(transform, false);
            Visual = CharacterVisual.Create(_visualRoot, data, skin);
            _shadow = CharacterVisual.CreateBlobShadow(transform, 1.4f);
            _attachRoot = new GameObject("Attachments").transform;
            _attachRoot.SetParent(_visualRoot, false);
            var db = GameDatabase.Instance;
            if (db != null && db.obstacles != null) _carSpeed = db.obstacles.movingCarSpeed;
            BuildAttachments(db);
            _pu.Activated += OnPowerUpActivated;
            _pu.Expired += OnPowerUpExpired;
            Lane = 1;
            _x = _targetX = track.LaneX(1);
            transform.position = new Vector3(_x, 0f, 0f);
            Visual.Play(AnimState.Idle, 0f);
        }

        private void OnDestroy()
        {
            if (_pu != null)
            {
                _pu.Activated -= OnPowerUpActivated;
                _pu.Expired -= OnPowerUpExpired;
            }
        }

        private void BuildAttachments(GameDatabase db)
        {
            Material props = db != null && db.obstacles != null ? db.obstacles.propsMaterial : null;
            string magnetPath = "Models/Pickups/pu_magnet", turboPath = "Models/Pickups/pu_turbo";
            if (db != null)
            {
                var m = db.GetPowerUp(PowerUpType.Magnet);
                if (m != null && !string.IsNullOrEmpty(m.modelPath)) magnetPath = m.modelPath;
                var t = db.GetPowerUp(PowerUpType.Turbo);
                if (t != null && !string.IsNullOrEmpty(t.modelPath)) turboPath = t.modelPath;
            }
            var magnetHolder = new GameObject("MagnetHat").transform;
            magnetHolder.SetParent(_attachRoot, false);
            magnetHolder.localPosition = new Vector3(0f, 2.15f, 0f);
            magnetHolder.localScale = Vector3.one * 0.8f;
            ResourceCache.InstantiateModel(magnetPath, magnetHolder, props);
            magnetHolder.gameObject.AddComponent<SpinY>().speed = 120f;
            _magnetModel = magnetHolder.gameObject;
            _magnetModel.SetActive(false);

            var turboHolder = new GameObject("TurboPack").transform;
            turboHolder.SetParent(_attachRoot, false);
            turboHolder.localPosition = new Vector3(0f, 1.0f, -0.45f);
            turboHolder.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            ResourceCache.InstantiateModel(turboPath, turboHolder, props);
            _flameAnchor = new GameObject("Flame").transform;
            _flameAnchor.SetParent(turboHolder, false);
            _flameAnchor.localPosition = new Vector3(0f, -0.65f, 0f);
            _turboModel = turboHolder.gameObject;
            _turboModel.SetActive(false);

            _shieldBubble = MeshUtil.CreateMeshObject("ShieldBubble", MeshUtil.Sphere, ResourceCache.Material("Materials/FX/M_Shield"), _attachRoot);
            _shieldBubble.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            _shieldBubble.transform.localScale = Vector3.one * 2.1f;
            _shieldBubble.AddComponent<SpinY>().speed = 40f;
            _shieldBubble.SetActive(false);
        }

        // ------------------------------------------------------------------ input
        public void Command(SwipeCommand c)
        {
            if (c == SwipeCommand.None || Dead) return;
            _buffered = c;
            _bufferTime = 0.2f;
        }

        private bool TryExecute(SwipeCommand c)
        {
            switch (c)
            {
                case SwipeCommand.Left: return ChangeLane(-1);
                case SwipeCommand.Right: return ChangeLane(1);
                case SwipeCommand.Up:
                    if (!_grounded) return false; // buffered: jumps on landing
                    Jump();
                    return true;
                case SwipeCommand.Down:
                    if (_grounded) StartSlide();
                    else { _vy = -_cfg.fastFallSpeed; _slideQueued = true; }
                    return true;
            }
            return true;
        }

        private bool ChangeLane(int dir)
        {
            int target = Lane + dir;
            if (target < 0 || target > 2)
            {
                if (_cam != null) _cam.Shake(0.15f);
                AudioManager.Play("stumble", 0.5f);
                return true;
            }
            _prevLane = Lane;
            Lane = target;
            _targetX = _track.LaneX(Lane);
            AudioManager.Play("whoosh", 0.55f);
            LaneChanged?.Invoke();
            return true;
        }

        private void Jump()
        {
            if (_sliding) EndSlide(false);
            _grounded = false;
            _vy = _cfg.JumpVelocity;
            Visual.Play(AnimState.Jump, 0.05f, _cfg.jumpDuration);
            AudioManager.Play("jump");
            Jumped?.Invoke();
        }

        private void Land()
        {
            _y = 0f;
            _vy = 0f;
            _grounded = true;
            if (FXManager.Instance != null) FXManager.Instance.Dust(transform.position);
            AudioManager.Play("land", 0.6f);
            if (_slideQueued) StartSlide();
            else Visual.Play(AnimState.Run, 0.1f);
        }

        private void StartSlide()
        {
            _sliding = true;
            _slideQueued = false;
            _slideTimer = _cfg.slideDuration;
            Visual.Play(AnimState.Slide, 0.06f, _cfg.slideDuration);
            AudioManager.Play("slide");
            Slid?.Invoke();
        }

        private void EndSlide(bool playRun = true)
        {
            _sliding = false;
            if (playRun && _grounded) Visual.Play(AnimState.Run, 0.15f);
        }

        // ------------------------------------------------------------------ update
        public void StartRunning()
        {
            Visual.Play(AnimState.Run, 0.2f);
        }

        public void Tick(float dt, float speed)
        {
            if (Dead)
            {
                if (!_grounded)
                {
                    _vy -= _cfg.Gravity * dt;
                    _y = Mathf.Max(0f, _y + _vy * dt);
                    if (_y <= 0f) { _grounded = true; _vy = 0f; }
                    _visualRoot.localPosition = new Vector3(0f, _y, 0f);
                }
                return;
            }

            if (_bufferTime > 0f)
            {
                _bufferTime -= dt;
                if (TryExecute(_buffered)) _bufferTime = 0f;
            }

            float prevX = _x;
            _x = Mathf.MoveTowards(_x, _targetX, _cfg.laneChangeSpeed * dt);

            if (!_grounded)
            {
                _vy -= _cfg.Gravity * dt;
                _y += _vy * dt;
                if (_y <= 0f) Land();
            }

            if (_sliding)
            {
                _slideTimer -= dt;
                if (_slideTimer <= 0f && !UnderSlideObstacle()) EndSlide();
            }

            _z += speed * dt;
            transform.position = new Vector3(_x, 0f, _z);
            _visualRoot.localPosition = new Vector3(0f, _y + (_pu.IsActive(PowerUpType.Turbo) ? 0.25f : 0f), 0f);

            float lateral = (_x - prevX) / Mathf.Max(dt, 0.0001f);
            var targetRot = Quaternion.Euler(0f, lateral * 1.1f, Mathf.Clamp(-lateral * 1.4f, -16f, 16f));
            _visualRoot.localRotation = Quaternion.Slerp(_visualRoot.localRotation, targetRot, 1f - Mathf.Exp(-14f * dt));

            if (_shadow != null)
            {
                float s = 1.4f * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(_y / 2.5f));
                _shadow.localScale = new Vector3(s, 1f, s);
            }

            if (_invincible > 0f)
            {
                _invincible -= dt;
                bool blinkOn = ((int)(Time.time * 14f) & 1) == 0;
                Visual.SetVisible(_invincible <= 0f || blinkOn);
            }

            if (Visual.Animator != null)
                Visual.Animator.SetLoopSpeed(AnimState.Run, Mathf.Clamp(speed / 11f, 0.9f, 1.7f));

            CheckCollisions(speed, dt);
        }

        public void ShiftOrigin(float amount)
        {
            _z -= amount;
            transform.position = new Vector3(_x, 0f, _z);
        }

        // ------------------------------------------------------------------ collisions
        private bool UnderSlideObstacle()
        {
            var list = _track.Obstacles;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o == null || o.destroyed || o.def == null || o.def.kind != ObstacleKind.Slide) continue;
                Vector3 op = o.transform.position;
                if (Mathf.Abs(_z - op.z) < o.def.halfLength + HalfDepth + 0.3f && Mathf.Abs(_x - op.x) < o.def.halfWidth + HalfWidth)
                    return true;
            }
            return false;
        }

        private void CheckCollisions(float speed, float dt)
        {
            float h = CurrentHeight;
            var list = _track.Obstacles;
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o == null || o.destroyed || o.def == null || !o.gameObject.activeInHierarchy) continue;
                var def = o.def;
                Vector3 op = o.transform.position;
                float reach = def.halfLength + HalfDepth;
                float rel = op.z - _z;
                if (Mathf.Abs(rel) > reach) continue;
                float dx = Mathf.Abs(_x - op.x);
                if (dx > def.halfWidth + HalfWidth) continue;

                bool hit;
                switch (def.kind)
                {
                    case ObstacleKind.Jump: hit = _y < def.top - 0.08f; break;
                    case ObstacleKind.Slide: hit = (_y + h) > def.bottom + 0.04f && _y < def.top; break;
                    case ObstacleKind.Solid: hit = _y < def.top; break;
                    default: hit = _grounded && Mathf.Abs(rel) < def.halfLength - 0.55f && dx < def.halfWidth - 0.45f; break;
                }
                if (!hit) continue;

                if (Invincible)
                {
                    if (_pu.IsActive(PowerUpType.Turbo)) Smash(o);
                    continue;
                }

                float relSpeed = speed + (o.moving && o.activated ? _carSpeed : 0f);
                float penetration = reach - rel;
                bool enteredFromFront = rel > 0f && penetration <= relSpeed * dt + 0.15f;
                bool movingSideways = Mathf.Abs(_x - _targetX) > 0.01f;
                bool side = def.kind != ObstacleKind.Hole && movingSideways && dx > 0.55f && !enteredFromFront;

                if (side)
                {
                    SideBump();
                    return;
                }
                if (_pu.IsActive(PowerUpType.Shield))
                {
                    _pu.Consume(PowerUpType.Shield);
                    Smash(o);
                    _invincible = 1.0f;
                    if (FXManager.Instance != null) FXManager.Instance.ShieldBreak(transform.position);
                    AudioManager.Play("shield_break");
                    if (_cam != null) _cam.Shake(0.5f);
                    Haptics.Medium();
                    ShieldUsed?.Invoke();
                    continue;
                }
                Crash(o);
                return;
            }
        }

        private void SideBump()
        {
            Lane = _prevLane;
            _targetX = _track.LaneX(Lane);
            AudioManager.Play("stumble");
            if (_cam != null) _cam.Shake(0.35f);
            Haptics.Medium();
            Stumbled?.Invoke();
        }

        private void Smash(Obstacle o)
        {
            o.destroyed = true;
            if (FXManager.Instance != null) FXManager.Instance.Burst(o.transform.position + Vector3.up, new Color(1f, 0.6f, 0.2f), 20);
            o.gameObject.SetActive(false);
            AudioManager.Play("crash", 0.5f, 1.3f);
        }

        private void Crash(Obstacle o)
        {
            Dead = true;
            _sliding = false;
            _bufferTime = 0f;
            Visual.SetVisible(true);
            Visual.Play(AnimState.Hit, 0.05f);
            if (FXManager.Instance != null) FXManager.Instance.CrashStars(transform.position);
            if (_cam != null) _cam.Shake(1f);
            Haptics.Heavy();
            AudioManager.Play("crash");
            Crashed?.Invoke(o);
        }

        public void Revive()
        {
            Dead = false;
            _invincible = _cfg.reviveInvincibility;
            _y = 0f;
            _vy = 0f;
            _grounded = true;
            _sliding = false;
            _slideQueued = false;
            _targetX = _track.LaneX(Lane);
            Visual.Play(AnimState.Idle, 0.2f); // runs again when the countdown ends
        }

        // ------------------------------------------------------------------ power-ups
        private void OnPowerUpActivated(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Magnet: _magnetModel.SetActive(true); break;
                case PowerUpType.Shield: _shieldBubble.SetActive(true); break;
                case PowerUpType.Turbo:
                    _turboModel.SetActive(true);
                    if (FXManager.Instance != null) FXManager.Instance.SetFlame(_flameAnchor, true);
                    if (_cam != null) _cam.SetTurbo(true);
                    break;
                case PowerUpType.Multiplier:
                    if (FXManager.Instance != null) FXManager.Instance.SetAura(_visualRoot, true);
                    break;
            }
        }

        private void OnPowerUpExpired(PowerUpType t)
        {
            switch (t)
            {
                case PowerUpType.Magnet: if (_magnetModel != null) _magnetModel.SetActive(false); break;
                case PowerUpType.Shield: if (_shieldBubble != null) _shieldBubble.SetActive(false); break;
                case PowerUpType.Turbo:
                    if (_turboModel != null) _turboModel.SetActive(false);
                    if (FXManager.Instance != null) FXManager.Instance.SetFlame(null, false);
                    if (_cam != null) _cam.SetTurbo(false);
                    _invincible = Mathf.Max(_invincible, 1.2f); // grace period after turbo
                    break;
                case PowerUpType.Multiplier:
                    if (FXManager.Instance != null) FXManager.Instance.SetAura(null, false);
                    break;
            }
        }
    }
}
