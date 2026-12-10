using UnityEngine;
using UnityEngine.EventSystems;

namespace BrainrotRun
{
    public enum SwipeCommand { None, Left, Right, Up, Down }

    /// <summary>
    /// Swipes on touch screens (fires as soon as the finger travels far enough,
    /// for maximum responsiveness), mouse drag in the editor and arrow keys / WASD.
    /// </summary>
    public class SwipeInput
    {
        private Vector2 _start;
        private bool _tracking;
        private bool _fired;
        private readonly float _threshold;

        public SwipeInput()
        {
            float dpi = Screen.dpi > 10f ? Screen.dpi : 320f;
            _threshold = Mathf.Clamp(dpi * 0.18f, 30f, Screen.width * 0.08f + 1f);
        }

        public bool BackPressed
        {
            get
            {
#if BRAINROT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                var kb = UnityEngine.InputSystem.Keyboard.current;
                return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public SwipeCommand Poll()
        {
            var key = PollKeyboard();
            if (key != SwipeCommand.None) return key;
#if BRAINROT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                var t = ts.primaryTouch;
                if (t.press.wasPressedThisFrame) return Begin(t.position.ReadValue(), t.touchId.ReadValue());
                if (t.press.isPressed) return Move(t.position.ReadValue());
                if (t.press.wasReleasedThisFrame) _tracking = false;
                return SwipeCommand.None;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) return Begin(mouse.position.ReadValue(), -1);
                if (mouse.leftButton.isPressed) return Move(mouse.position.ReadValue());
                if (mouse.leftButton.wasReleasedThisFrame) _tracking = false;
            }
            return SwipeCommand.None;
#else
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                switch (t.phase)
                {
                    case TouchPhase.Began: return Begin(t.position, t.fingerId);
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary: return Move(t.position);
                    default: _tracking = false; return SwipeCommand.None;
                }
            }
            if (Input.GetMouseButtonDown(0)) return Begin(Input.mousePosition, -1);
            if (Input.GetMouseButton(0)) return Move(Input.mousePosition);
            if (Input.GetMouseButtonUp(0)) _tracking = false;
            return SwipeCommand.None;
#endif
        }

        private SwipeCommand PollKeyboard()
        {
#if BRAINROT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return SwipeCommand.None;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) return SwipeCommand.Left;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) return SwipeCommand.Right;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) return SwipeCommand.Up;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) return SwipeCommand.Down;
#else
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return SwipeCommand.Left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return SwipeCommand.Right;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) return SwipeCommand.Up;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return SwipeCommand.Down;
#endif
            return SwipeCommand.None;
        }

        private SwipeCommand Begin(Vector2 pos, int pointerId)
        {
            // touches that start on a UI button (pause...) are not swipes
            var es = EventSystem.current;
            if (es != null && es.IsPointerOverGameObject(pointerId)) { _tracking = false; return SwipeCommand.None; }
            _start = pos;
            _tracking = true;
            _fired = false;
            return SwipeCommand.None;
        }

        private SwipeCommand Move(Vector2 pos)
        {
            if (!_tracking || _fired) return SwipeCommand.None;
            Vector2 d = pos - _start;
            if (d.magnitude < _threshold) return SwipeCommand.None;
            _fired = true;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0f ? SwipeCommand.Right : SwipeCommand.Left;
            return d.y > 0f ? SwipeCommand.Up : SwipeCommand.Down;
        }
    }
}
