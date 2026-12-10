using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BrainrotRun
{
    public enum AnimState { Idle = 0, Run = 1, Jump = 2, Slide = 3, Hit = 4, Dance = 5 }

    /// <summary>
    /// Plays the FBX takes (Idle, Run, Jump, Slide, Hit, Dance) with the Playables API
    /// and cross-fades between them. Time is driven manually so looping does not
    /// depend on import settings.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        private const int StateCount = 6;
        private static readonly string[] StateNames = { "Idle", "Run", "Jump", "Slide", "Hit", "Dance" };
        private static readonly bool[] Loops = { true, true, false, false, false, true };

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private readonly AnimationClipPlayable[] _playables = new AnimationClipPlayable[StateCount];
        private readonly AnimationClip[] _clips = new AnimationClip[StateCount];
        private readonly float[] _times = new float[StateCount];
        private readonly float[] _weights = new float[StateCount];
        private readonly float[] _speeds = { 1f, 1f, 1f, 1f, 1f, 1f };
        private AnimState _current = AnimState.Idle;
        private float _fadeSpeed = 10f;
        private bool _valid;

        public AnimState Current => _current;
        public bool UseUnscaledTime { get; set; }

        public bool Setup(Animator animator, AnimationClip[] allClips)
        {
            if (animator == null || allClips == null || allClips.Length == 0) return false;
            for (int s = 0; s < StateCount; s++) _clips[s] = Find(allClips, StateNames[s]);
            if (_clips[(int)AnimState.Run] == null && _clips[(int)AnimState.Idle] == null) return false;
            for (int s = 0; s < StateCount; s++)
                if (_clips[s] == null) _clips[s] = _clips[(int)AnimState.Idle] ?? _clips[(int)AnimState.Run];

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _graph = PlayableGraph.Create("BrainrotCharacter");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, StateCount);
            for (int s = 0; s < StateCount; s++)
            {
                var p = AnimationClipPlayable.Create(_graph, _clips[s]);
                p.SetApplyFootIK(false);
                p.SetSpeed(0);
                _graph.Connect(p, 0, _mixer, s);
                _playables[s] = p;
                _mixer.SetInputWeight(s, 0f);
            }
            var output = AnimationPlayableOutput.Create(_graph, "Animation", animator);
            output.SetSourcePlayable(_mixer);
            _weights[(int)AnimState.Idle] = 1f;
            _mixer.SetInputWeight((int)AnimState.Idle, 1f);
            _graph.Play();
            _valid = true;
            _graph.Evaluate(0f);
            return true;
        }

        private static AnimationClip Find(AnimationClip[] clips, string state)
        {
            foreach (var c in clips)
            {
                if (c == null || c.name.StartsWith("__preview__")) continue;
                string n = c.name;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                if (string.Equals(n, state, System.StringComparison.OrdinalIgnoreCase)) return c;
            }
            foreach (var c in clips)
            {
                if (c == null || c.name.StartsWith("__preview__")) continue;
                if (c.name.IndexOf(state, System.StringComparison.OrdinalIgnoreCase) >= 0) return c;
            }
            return null;
        }

        public float ClipLength(AnimState s)
        {
            var c = _clips[(int)s];
            return c != null ? Mathf.Max(0.05f, c.length) : 1f;
        }

        /// <summary>Plays a state. duration &gt; 0 stretches a one-shot clip to that time.</summary>
        public void Play(AnimState state, float fade = 0.12f, float duration = -1f, bool restart = true)
        {
            if (!_valid) return;
            int s = (int)state;
            if (_current == state && !restart) return;
            _current = state;
            if (restart || _weights[s] < 0.01f) _times[s] = 0f;
            _fadeSpeed = fade <= 0.001f ? 1000f : 1f / fade;
            _speeds[s] = duration > 0f ? ClipLength(state) / duration : 1f;
        }

        /// <summary>Playback speed of looping states (run cadence follows game speed).</summary>
        public void SetLoopSpeed(AnimState state, float speed)
        {
            _speeds[(int)state] = speed;
        }

        private void Update()
        {
            if (!_valid) return;
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            for (int s = 0; s < StateCount; s++)
            {
                float target = s == (int)_current ? 1f : 0f;
                _weights[s] = Mathf.MoveTowards(_weights[s], target, _fadeSpeed * dt);
                if (_weights[s] <= 0f && s != (int)_current) continue;
                float len = ClipLength((AnimState)s);
                _times[s] += dt * _speeds[s];
                if (Loops[s]) _times[s] = Mathf.Repeat(_times[s], len);
                else _times[s] = Mathf.Min(_times[s], len - 0.001f);
                _playables[s].SetTime(_times[s]);
            }
            float sum = 0f;
            for (int s = 0; s < StateCount; s++) sum += _weights[s];
            if (sum < 0.0001f) { _weights[(int)_current] = 1f; sum = 1f; }
            for (int s = 0; s < StateCount; s++) _mixer.SetInputWeight(s, _weights[s] / sum);
            _graph.Evaluate(0f);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            _valid = false;
        }
    }
}
