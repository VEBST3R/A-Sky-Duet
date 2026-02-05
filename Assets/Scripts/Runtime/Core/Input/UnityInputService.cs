using UnityEngine;

namespace SkyDuet.Core.Input
{
    // Very small wrapper, replace with the new Input System later if desired.
    public class UnityInputService : IInputService
    {
        private bool _pressed;
        private bool _held;
        public bool IsPressedThisFrame => _pressed;
        public bool IsHeld => _held;

        public void Tick()
        {
            _pressed = false;
            _held = false;

            // Mouse / Keyboard
            if (UnityEngine.Input.GetMouseButtonDown(0) || UnityEngine.Input.GetKeyDown(KeyCode.Space))
                _pressed = true;
            if (UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.GetKey(KeyCode.Space))
                _held = true;

            // Touch (any touch began => press, any touch not ended/canceled => held)
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var t = UnityEngine.Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) _pressed = true;
                if (t.phase == TouchPhase.Began || t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    _held = true;
            }
        }
    }
}
