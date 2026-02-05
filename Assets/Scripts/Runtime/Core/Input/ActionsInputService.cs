using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using Beebyte.Obfuscator; // added for obfuscation control

namespace SkyDuet.Core.Input
{
    [DoNotObfuscate] // prevent renaming to keep prefab/component bindings and Unity messages intact
    public class ActionsInputService : MonoBehaviour, IInputService
    {
        private InputSystem_Actions _actions;
        private InputAction _flyAction;
        private bool _lastHeld;
        private float _lastRawPressTime;
        private bool _hasFocus = true;

        public bool IsPressedThisFrame { get; private set; }
        public bool IsHeld { get; private set; }

        private void Awake()
        {
            _actions = new InputSystem_Actions();
            _actions.Player.Enable();
            _flyAction = _actions.Player.Fly ?? _actions.asset.FindAction("Player/Fly", throwIfNotFound: false);

            // Start focused by default
            _hasFocus = true;

            // Clear any stale device state on start
            SafeResetDevices();
        }

        private void OnEnable()
        {
            if (_actions != null && !_actions.Player.enabled)
                _actions.Player.Enable();
        }

        private void OnDisable()
        {
            // Disable maps to force Input System to send cancels on next enable
            if (_actions != null && _actions.Player.enabled)
                _actions.Player.Disable();
            // Clear cached states
            IsHeld = false;
            IsPressedThisFrame = false;
            _lastHeld = false;
        }

        private void OnDestroy()
        {
            if (_actions != null)
            {
                if (_actions.Player.enabled) _actions.Player.Disable();
                if (_actions.UI.enabled) _actions.UI.Disable();
                _actions.Dispose();
                _actions = null;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _hasFocus = hasFocus;
            if (!hasFocus)
            {
                ForceReleaseAll();
                SafeResetDevices();
            }
            else
            {
                // Re-enable map to allow fresh events
                if (_actions != null && !_actions.Player.enabled)
                    _actions.Player.Enable();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                ForceReleaseAll();
                SafeResetDevices();
            }
            else
            {
                if (_actions != null && !_actions.Player.enabled)
                    _actions.Player.Enable();
            }
        }

        private static void SafeResetDevices()
        {
            try
            {
                if (Touchscreen.current != null) InputSystem.ResetDevice(Touchscreen.current);
            }
            catch { }
            try
            {
                if (Mouse.current != null) InputSystem.ResetDevice(Mouse.current);
            }
            catch { }
            try
            {
                if (Keyboard.current != null) InputSystem.ResetDevice(Keyboard.current);
            }
            catch { }
        }

        private void ForceReleaseAll()
        {
            IsPressedThisFrame = false;
            IsHeld = false;
            _lastHeld = false;
        }

        // Renamed from Tick()
        private void Update()
        {
            IsPressedThisFrame = false;
            IsHeld = false;

            if (_flyAction != null)
            {
                IsPressedThisFrame |= _flyAction.triggered;
                IsHeld |= _flyAction.IsPressed();
            }
            else
            {
                var jump = _actions.Player.Jump;
                var attack = _actions.Player.Attack;
                if (jump != null)
                {
                    IsPressedThisFrame |= jump.triggered;
                    IsHeld |= jump.IsPressed();
                }
                if (attack != null)
                {
                    IsPressedThisFrame |= attack.triggered;
                    IsHeld |= attack.IsPressed();
                }
            }

            // Raw device fallback to avoid "stuck pressed" after lost focus/cancel
            bool rawHeld = AnyDeviceHeldRaw();
            if (rawHeld)
            {
                _lastRawPressTime = Time.unscaledTime;
            }

            // If UI is being interacted with, do not treat as gameplay hold
            if (IsPointerOverUI())
            {
                IsHeld = false;
                IsPressedThisFrame = false;
            }

            // Anti-stuck: if action reports held but no raw devices are down for a small grace window, clear
            if (IsHeld && !rawHeld)
            {
                const float grace = 0.12f; // seconds
                if (Time.unscaledTime - _lastRawPressTime > grace)
                {
                    IsHeld = false;
                }
            }

            if (IsHeld != _lastHeld)
            {
                // UnityEngine.Debug.Log($"[Input] Held={(IsHeld ? "YES" : "no")} PressThisFrame={(IsPressedThisFrame ? "YES" : "no")}");
                _lastHeld = IsHeld;
            }
        }

        // This method is no longer called automatically, but is kept for interface compliance.
        // The logic is now in Update().
        public void Tick()
        {
        }

        private static bool AnyDeviceHeldRaw()
        {
            try
            {
                if (Touchscreen.current != null)
                {
                    var ts = Touchscreen.current;
                    // Any active touch press
                    for (int i = 0; i < ts.touches.Count; i++)
                    {
                        if (ts.touches[i].press.isPressed) return true;
                    }
                }
            }
            catch { }
            try
            {
                if (Mouse.current != null && Mouse.current.leftButton.isPressed) return true;
            }
            catch { }
            try
            {
                if (Keyboard.current != null)
                {
                    var kb = Keyboard.current;
                    if (kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed) return true;
                }
            }
            catch { }
            return false;
        }

        private static bool IsPointerOverUI()
        {
            var es = EventSystem.current;
            if (es == null) return false;

            // Mouse/UI
            if (es.IsPointerOverGameObject()) return true;

            // Touch/UI
            try
            {
                if (Touchscreen.current != null)
                {
                    var ts = Touchscreen.current;
                    for (int i = 0; i < ts.touches.Count; i++)
                    {
                        var t = ts.touches[i];
                        if (t.press.isPressed)
                        {
                            // PointerId mapping: touchId is index i
                            if (es.IsPointerOverGameObject(i)) return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }
}