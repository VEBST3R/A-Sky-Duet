using System;
using SkyDuet.Config;
using SkyDuet.Core.Input;
using UnityEngine;
using Zenject;

namespace SkyDuet.Plane
{
    public class PlaneController : ITickable, IFixedTickable
    {
        private readonly IInputService _input;
        private readonly PlaneView _view;
        private readonly PlaneConfig _config;
        public bool ControlsDisabled { get; private set; }
        private bool _overheatLockActive;
        private bool _permanentlyDisabled;
        public bool PermanentlyDisabled => _permanentlyDisabled;

        public event Action OnPermanentlyDisabled;

        public PlaneController(IInputService input, PlaneView view, PlaneConfig config)
        {
            _input = input;
            _view = view;
            _config = config;
        }

        public void Tick()
        {
            // Still tick input so UI/debug can read it, but we'll ignore it if disabled
            _input.Tick();
            _view.UpdateTiltByVelocity();
        }

        public void FixedTick()
        {
            // Before game start: keep plane hovering (neutralize gravity drift)
            if (!SkyDuet.Core.Game.GameStartService.Started)
            {
                var body = _view.Body;
                if (body != null)
                {
                    // Hard lock Y: zero velocity AND freeze Y position (remove gravity influence entirely)
                    var v = body.linearVelocity; if (v.y != 0f) { v.y = 0f; body.linearVelocity = v; }
                    if ((body.constraints & RigidbodyConstraints2D.FreezePositionY) == 0)
                    {
                        body.constraints |= RigidbodyConstraints2D.FreezePositionY;
                    }
                }
                _view.ApplyTiltFixedStep();
                return;
            }

            // Ensure Y freeze removed after start
            var rb = _view.Body;
            if (rb != null && (rb.constraints & RigidbodyConstraints2D.FreezePositionY) != 0)
            {
                rb.constraints &= ~RigidbodyConstraints2D.FreezePositionY;
            }

            if (!ControlsDisabled && _input.IsHeld)
            {
                _view.ApplyHoldThrust(_config.HoldThrust);
            }
            _view.ClampVerticalSpeed();
            _view.ApplyTiltFixedStep();
        }

        // Reflection-free: use GameStartService.Started directly

        // External trigger: disable player controls and let physics/gravity take over
        public void DisableControlsAndLetFall()
        {
            // Idempotent: avoid re-invoking event and reapplying state repeatedly
            if (_permanentlyDisabled)
                return;
            ControlsDisabled = true;
            _overheatLockActive = false; // permanent disable overrides any temp lock
            _permanentlyDisabled = true;
            OnPermanentlyDisabled?.Invoke();
        }

        // Overheat lock API: temporary disable/enable controls
        public void StartOverheatLock()
        {
            ControlsDisabled = true;
            _overheatLockActive = true;
        }

        public void EndOverheatLock()
        {
            if (_overheatLockActive && !_permanentlyDisabled)
            {
                _overheatLockActive = false;
                ControlsDisabled = false; // re-enable only if this was the cause
            }
        }
    }
}
