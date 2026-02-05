using SkyDuet.Config;
using SkyDuet.Core.Game;
using SkyDuet.Core.Input;
using UnityEngine;
using Zenject;

namespace SkyDuet.Plane
{
    // Drives the OverheatService based on player input; supports grace window at max heat and permanent seize
    public class PlaneEngineHeat : ITickable, System.IDisposable
    {
        private readonly IInputService _input;
        private readonly PlaneController _plane;
        private readonly PlaneConfig _config;
        private readonly OverheatService _overheat;
        private float _heldAtMaxTimer;
        private bool _permanentlySeized;

        public PlaneEngineHeat(IInputService input, PlaneController plane, PlaneConfig config, OverheatService overheat)
        {
            _input = input;
            _plane = plane;
            _config = config;
            _overheat = overheat;
            _overheat.OnLockStarted += OnLockStarted;
            _overheat.OnLockEnded += OnLockEnded;
            _overheat.OnSeized += OnSeized;
        }

        public void Dispose()
        {
            if (_overheat != null)
            {
                _overheat.OnLockStarted -= OnLockStarted;
                _overheat.OnLockEnded -= OnLockEnded;
            }
        }

        public void Tick()
        {
            float dt = Time.deltaTime;
            // Update lock countdown (legacy path, kept for hazards if used elsewhere)
            _overheat.UpdateLock(dt);

            // If seized, ensure plane is falling and skip further heat changes
            if (_overheat.IsSeized || _permanentlySeized)
            {
                if (!_plane.PermanentlyDisabled)
                    _plane.DisableControlsAndLetFall();
                return;
            }

            // Cooling happens when not holding
            bool wantThrust = _input.IsHeld && !_plane.ControlsDisabled && !_overheat.IsLocked && !_permanentlySeized;
            if (wantThrust)
            {
                _overheat.AddHeat(_config.HeatGainPerSecond * dt);
            }
            else
            {
                _overheat.Cool(_config.CoolPerSecond * dt);
            }

            // Seize grace: when heat reaches max, start grace; keep holding to count down; release cancels
            bool atMax = _overheat.Heat01 >= 1f - 1e-4f;
            if (atMax && !_overheat.SeizeGraceActive)
            {
                _overheat.StartSeizeGrace(_config.OverheatSeizeHoldSeconds);
            }
            if (_overheat.SeizeGraceActive)
            {
                _overheat.UpdateSeizeGrace(dt, _input.IsHeld);
            }
        }

        private void OnLockStarted()
        {
            // Keep legacy lock visual if used elsewhere but do not block cooling logic here
            _plane.StartOverheatLock();
            _overheat.SetFallingByOverheat(true);
        }

        private void OnLockEnded()
        {
            if (!_permanentlySeized && !_plane.PermanentlyDisabled)
            {
                _plane.EndOverheatLock();
            }
            _overheat.SetFallingByOverheat(false);
        }

        private void OnSeized()
        {
            _permanentlySeized = true;
            _plane.DisableControlsAndLetFall();
        }
    }
}
