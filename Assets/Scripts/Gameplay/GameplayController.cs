using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Run state machine: countdown, running, pause, crash, revive offer, game over.
    /// Builds the whole gameplay scene at runtime (camera, track, player, UI).
    /// </summary>
    public class GameplayController : MonoBehaviour
    {
        private enum State { Countdown, Running, Paused, Dying, ReviveOffer, GameOver }

        public static GameplayController Instance { get; private set; }

        private State _state;
        private State _stateBeforePause;
        private GameConfig _cfg;
        private GameDatabase _db;
        private TrackManager _track;
        private PlayerController _player;
        private CameraRig _camRig;
        private Camera _cam;
        private readonly PowerUpController _pu = new PowerUpController();
        private SwipeInput _input;
        private GameplayHUD _hud;
        private PauseScreen _pause;
        private ReviveScreen _revive;
        private GameOverScreen _gameOver;
        private RectTransform _safe;

        private float _runTime, _speed, _stateTimer, _countdownTotal;
        private bool _introCountdown;
        private int _coins, _jumps, _slides, _lanes, _powerUps, _revivesUsed;
        private int _biomeIndex;
        private AtmosphereSettings _atmoFrom, _atmoTo;
        private float _atmoT = 1f;
        private int _coinStreak;
        private float _lastCoinTime;
        private int _lastCountdownNumber = -1;
        private RunResult _result;
        private bool _tutorial;
        private float _tutorialTimer;
        private int _tutorialStep;

        public float Distance => _player != null && _track != null ? _player.Z + _track.TotalShift : 0f;

        public int Score =>
            Mathf.RoundToInt(Distance * _cfg.pointsPerMeter * Progression.ScoreMultiplier) + _coins * _cfg.scorePerCoin;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            AppLifecycle.ApplicationPaused -= OnAppPaused;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            GameServices.EnsureInitialized();
            _db = GameDatabase.Instance;
            if (_db == null)
            {
                Debug.LogError("[BrainrotRun] GameDatabase missing — cannot start the run.");
                return;
            }
            _cfg = GameConfig.Instance;
            Time.timeScale = 1f;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // started from this scene in the editor: Boot normally does this
            if (AdManager.Instance != null && !AdManager.Instance.Initialized) AdManager.Instance.Initialize(null);

            SetupCamera();
            new GameObject("FX").AddComponent<FXManager>();

            _track = new GameObject("Track").AddComponent<TrackManager>();
            _track.Init(_db, System.Environment.TickCount);
            _track.MovingObstacleActivated += o => AudioManager.Play("whoosh", 0.9f, 0.8f);

            var first = _track.Biome(0);
            ShaderGlobals.Apply(first != null ? first.ToAtmosphere() : AtmosphereSettings.Default);
            _atmoTo = ShaderGlobals.Current;
            SkyDome.Create(_cam);

            var character = Economy.SelectedCharacter;
            _player = new GameObject("Player").AddComponent<PlayerController>();
            _player.Init(character, character != null ? Economy.GetSelectedSkin(character.id) : 0, _track, _pu, _camRig);
            _player.Crashed += OnCrash;
            _player.Jumped += () => _jumps++;
            _player.Slid += () => _slides++;
            _player.LaneChanged += () => _lanes++;
            _player.ShieldUsed += () => UIToast.Show("Bouclier utilisé !", UITheme.Blue, 1.2f);

            _pu.Activated += OnPowerUpActivated;
            _pu.Expired += OnPowerUpExpired;

            _camRig.target = _player.transform;
            _camRig.SetIntroBlend(1f);
            _camRig.Snap();

            _input = new SwipeInput();
            BuildUI();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetDuck(false);
                AudioManager.Instance.PlayGameMusic();
            }
            AdManager.SetRunActive(true);
            AppLifecycle.ApplicationPaused += OnAppPaused;
            _tutorial = !SaveManager.Data.tutorialDone;
            StartCountdown(true);
            AudioManager.PlayVoice(character);
        }

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = 260f;
            _cam.fieldOfView = 64f;
            _cam.allowHDR = false;
            _cam.allowMSAA = GameServices.HighQuality;
            _cam.useOcclusionCulling = false;
            _camRig = _cam.GetComponent<CameraRig>();
            if (_camRig == null) _camRig = _cam.gameObject.AddComponent<CameraRig>();
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("GameplayUI", 10);
            _safe = UIFactory.SafeRoot(canvas.transform);
            _hud = GameplayHUD.Create(_safe, Pause);
            _pause = UIScreen.Create<PauseScreen>(_safe, "Pause");
            _pause.onResume = Resume;
            _pause.onRestart = () => QuitRun(SceneNames.Gameplay);
            _pause.onMenu = () => QuitRun(SceneNames.MainMenu);
            _revive = UIScreen.Create<ReviveScreen>(_safe, "Revive");
            _revive.onAd = ReviveWithAd;
            _revive.onCoins = ReviveWithCoins;
            _revive.onDecline = EndRun;
            _gameOver = UIScreen.Create<GameOverScreen>(_safe, "GameOver");
            _gameOver.onDouble = DoubleCoins;
            _gameOver.onReplay = () => LeaveAfterRun(SceneNames.Gameplay);
            _gameOver.onMenu = () => LeaveAfterRun(SceneNames.MainMenu);
        }

        // ------------------------------------------------------------------ countdown
        private void StartCountdown(bool intro)
        {
            _state = State.Countdown;
            _introCountdown = intro;
            _countdownTotal = intro ? 3.2f : 2.4f;
            _stateTimer = _countdownTotal;
            _lastCountdownNumber = -1;
            if (!intro) _camRig.SetIntroBlend(0f);
        }

        private void UpdateCountdown(float dt)
        {
            _stateTimer -= dt;
            if (_introCountdown) _camRig.SetIntroBlend(Mathf.Clamp01((_stateTimer - 0.6f) / (_countdownTotal - 0.8f)));
            int n = Mathf.CeilToInt(_stateTimer / (_countdownTotal / 3f));
            if (n != _lastCountdownNumber && n >= 1 && n <= 3)
            {
                _lastCountdownNumber = n;
                _hud.ShowCountdown(n.ToString());
                AudioManager.Play("countdown");
            }
            _track.Tick(_player.Z, 0f, dt);
            if (_stateTimer <= 0f)
            {
                _hud.ShowCountdown("GO !");
                AudioManager.Play("go");
                _camRig.SetIntroBlend(0f);
                _state = State.Running;
                _player.StartRunning();
                if (_tutorial) { _tutorialStep = 0; _tutorialTimer = 0.3f; }
            }
        }

        // ------------------------------------------------------------------ update
        private void Update()
        {
            if (_db == null) return;
            if (_input != null && _input.BackPressed) HandleBack();
            float dt = Time.deltaTime;
            switch (_state)
            {
                case State.Countdown: UpdateCountdown(dt); break;
                case State.Running: UpdateRunning(dt); break;
                case State.Dying:
                    _player.Tick(dt, 0f);
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f) AfterCrash();
                    break;
            }
        }

        private void UpdateRunning(float dt)
        {
            _player.Command(_input.Poll());
            _runTime += dt;
            float baseSpeed = Mathf.Min(_cfg.maxSpeed, _cfg.startSpeed + _cfg.acceleration * _runTime);
            _speed = baseSpeed * (_pu.IsActive(PowerUpType.Turbo) ? _cfg.turboSpeedMultiplier : 1f);
            _player.Tick(dt, _speed);
            if (_state != State.Running) return; // crashed this frame
            _pu.Tick(dt);
            _track.Tick(_player.Z, _speed, dt);
            _track.UpdatePickups(_player.Center, _pu.IsActive(PowerUpType.Magnet), _cfg.magnetRadius, dt, OnPickup);
            UpdateBiome();
            UpdateAtmosphere(dt);
            if (_player.Z > _cfg.floatingOriginThreshold)
            {
                float shift = _player.Z;
                _track.ShiftOrigin(shift);
                _player.ShiftOrigin(shift);
            }
            _hud.UpdateRun(Score, _coins, Mathf.FloorToInt(Distance), _pu, Progression.ScoreMultiplier);
            if (_tutorial) UpdateTutorial(dt);
        }

        private void UpdateTutorial(float dt)
        {
            _tutorialTimer -= dt;
            if (_tutorialTimer > 0f) return;
            switch (_tutorialStep)
            {
                case 0: _hud.ShowHint("Glisse ← ou → pour changer de voie", 2.6f); break;
                case 1: _hud.ShowHint("Glisse ↑ pour sauter", 2.4f); break;
                case 2: _hud.ShowHint("Glisse ↓ pour te baisser", 2.4f); break;
                case 3: _hud.ShowHint("Ramasse les pièces et les bonus !", 2.4f); break;
                default: _tutorial = false; return;
            }
            _tutorialStep++;
            _tutorialTimer = 3.2f;
        }

        private void UpdateBiome()
        {
            int idx = _track.BiomeIndexAt(Distance);
            if (idx == _biomeIndex) return;
            _biomeIndex = idx;
            var b = _track.Biome(idx);
            if (b == null) return;
            _atmoFrom = ShaderGlobals.Current;
            _atmoTo = b.ToAtmosphere();
            _atmoT = 0f;
            UIToast.Show("Bienvenue à " + b.displayName + " !", UITheme.Purple, 2f);
            AudioManager.Play("biome");
        }

        private void UpdateAtmosphere(float dt)
        {
            if (_atmoT >= 1f) return;
            _atmoT = Mathf.Min(1f, _atmoT + dt / 2.5f);
            ShaderGlobals.Apply(AtmosphereSettings.Lerp(_atmoFrom, _atmoTo, Tweener.Evaluate(Ease.InOutQuad, _atmoT)));
        }

        // ------------------------------------------------------------------ pickups & power-ups
        private void OnPickup(Pickup p)
        {
            if (p.kind == PickupKind.Coin)
            {
                int value = _cfg.coinValue * (_pu.IsActive(PowerUpType.Multiplier) ? 2 : 1);
                _coins += value;
                float now = Time.time;
                _coinStreak = now - _lastCoinTime < 0.5f ? _coinStreak + 1 : 0;
                _lastCoinTime = now;
                AudioManager.Play("coin", 0.7f, 1f + Mathf.Min(_coinStreak, 14) * 0.035f);
                if (FXManager.Instance != null) FXManager.Instance.CoinSparkle(p.transform.position);
                _hud.PunchCoins();
            }
            else
            {
                _powerUps++;
                _pu.Activate(p.powerUp);
                var data = _db.GetPowerUp(p.powerUp);
                if (FXManager.Instance != null) FXManager.Instance.Burst(_player.Center, data != null ? data.color : Color.white, 26);
                AudioManager.Play(p.powerUp == PowerUpType.Turbo ? "turbo" : "powerup");
                Haptics.Light();
                if (data != null) _hud.ShowPowerUpName(data.displayName.ToUpperInvariant() + " !", data.color);
            }
        }

        private void OnPowerUpActivated(PowerUpType t)
        {
            if (t == PowerUpType.Turbo && FXManager.Instance != null) FXManager.Instance.SetSpeedLines(_cam.transform, true);
            if (t == PowerUpType.Magnet) AudioManager.Play("magnet");
        }

        private void OnPowerUpExpired(PowerUpType t)
        {
            if (t == PowerUpType.Turbo && FXManager.Instance != null) FXManager.Instance.SetSpeedLines(_cam.transform, false);
            if (_state == State.Running) AudioManager.Play("powerup_end", 0.7f);
        }

        // ------------------------------------------------------------------ crash / revive
        private void OnCrash(Obstacle o)
        {
            _state = State.Dying;
            _stateTimer = 1.1f;
            _pu.ClearAll();
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(true);
            _hud.ShowHint("", 0f);
        }

        private bool CanRevive()
        {
            if (_revivesUsed >= _cfg.maxRevivesPerRun) return false;
            bool ad = AdManager.Instance != null && AdManager.Instance.IsRewardedAvailable(AdPlacements.Revive);
            bool coins = _cfg.reviveCoinCost > 0 && Economy.CanAfford(_cfg.reviveCoinCost);
            return ad || coins;
        }

        private void AfterCrash()
        {
            AdManager.SetRunActive(false);
            if (CanRevive())
            {
                _state = State.ReviveOffer;
                _revive.Show(_cfg.reviveDecisionTime, _cfg.reviveCoinCost, Economy.SelectedCharacter);
            }
            else
            {
                EndRun();
            }
        }

        private void ReviveWithAd()
        {
            if (AdManager.Instance == null) return;
            _revive.SetWaiting(true);
            AdManager.Instance.ShowRewarded(AdPlacements.Revive, DoRevive, () =>
            {
                _revive.SetWaiting(false);
                UIToast.Show("Publicité non terminée", UITheme.Red, 1.5f);
            });
        }

        private void ReviveWithCoins()
        {
            if (Economy.TrySpend(_cfg.reviveCoinCost)) DoRevive();
            else UIToast.Show("Pas assez de pièces", UITheme.Red, 1.5f);
        }

        private void DoRevive()
        {
            if (_state != State.ReviveOffer) return;
            _revivesUsed++;
            _revive.Close();
            _track.ClearObstacles(_player.Z - 6f, _player.Z + 45f);
            _player.Revive();
            _runTime *= 0.85f;
            AudioManager.Play("revive");
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(false);
            AdManager.SetRunActive(true);
            StartCountdown(false);
        }

        private void EndRun()
        {
            if (_state == State.GameOver) return;
            _state = State.GameOver;
            if (_revive.IsOpen) _revive.Close();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            _result = BuildResult();
            Economy.AddCoins(_result.coins);
            int levelBefore = Progression.Level;
            float progressBefore = Progression.LevelProgress;
            bool record = Progression.SubmitRun(_result);
            int xp = Progression.ComputeXp(_result);
            int levels = Progression.AddXp(xp);
            int missions = MissionManager.ApplyRun(_result);
            SaveManager.Data.tutorialDone = true;
            SaveManager.Save();
            if (AdManager.Instance != null) AdManager.Instance.NotifyRunFinished();
            bool canDouble = _result.coins > 0 && AdManager.Instance != null && AdManager.Instance.IsRewardedAvailable(AdPlacements.DoubleCoins);
            _hud.SetVisible(false);
            _gameOver.Show(_result, record, xp, levelBefore, progressBefore, levels, missions, canDouble);
            if (record) AudioManager.Play("record"); else AudioManager.Play("gameover");
            if (_player.Visual != null) _player.Visual.Play(AnimState.Idle, 0.4f);
        }

        private RunResult BuildResult()
        {
            return new RunResult
            {
                score = Score,
                distance = Mathf.FloorToInt(Distance),
                coins = _coins,
                jumps = _jumps,
                slides = _slides,
                laneChanges = _lanes,
                powerUps = _powerUps,
                duration = _runTime,
                characterId = Economy.SelectedCharacterId
            };
        }

        private void DoubleCoins()
        {
            if (_result == null || AdManager.Instance == null) return;
            AdManager.Instance.ShowRewarded(AdPlacements.DoubleCoins, () =>
            {
                Economy.AddCoins(_result.coins);
                _gameOver.OnCoinsDoubled(_result.coins * 2);
            }, () => UIToast.Show("Publicité non terminée", UITheme.Red, 1.5f));
        }

        private void LeaveAfterRun(string scene)
        {
            if (AdManager.Instance != null) AdManager.Instance.ShowInterstitialIfDue(() => SceneLoader.Load(scene));
            else SceneLoader.Load(scene);
        }

        /// <summary>Leaving from the pause menu: collected coins are kept.</summary>
        private void QuitRun(string scene)
        {
            Time.timeScale = 1f;
            if (_coins > 0) Economy.AddCoins(_coins);
            _coins = 0;
            AdManager.SetRunActive(false);
            if (AdManager.Instance != null) AdManager.Instance.NotifyRunFinished();
            SceneLoader.Load(scene);
        }

        // ------------------------------------------------------------------ pause
        public void Pause()
        {
            if (_state != State.Running && _state != State.Countdown) return;
            _stateBeforePause = _state;
            _state = State.Paused;
            Time.timeScale = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(true);
            _pause.Open();
        }

        private void Resume()
        {
            if (_state != State.Paused) return;
            _pause.Close();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(false);
            StartCountdown(false);
            if (_player != null && _player.Visual != null && _player.Grounded) _player.Visual.Play(AnimState.Idle, 0.2f);
        }

        private void OnAppPaused(bool paused)
        {
            if (paused && (_state == State.Running || _state == State.Countdown)) Pause();
        }

        private void HandleBack()
        {
            // an open confirmation popup gets the back button first
            var popups = _safe != null ? _safe.GetComponentsInChildren<UIPopup>() : null;
            if (popups != null && popups.Length > 0)
            {
                popups[popups.Length - 1].HandleBack();
                return;
            }
            switch (_state)
            {
                case State.Running:
                case State.Countdown: Pause(); break;
                case State.Paused: Resume(); break;
                case State.ReviveOffer: EndRun(); break;
                case State.GameOver: LeaveAfterRun(SceneNames.MainMenu); break;
            }
        }
    }
}
