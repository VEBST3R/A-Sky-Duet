using System;
using UnityEngine;

namespace SkyDuet.Core.Game
{
    // Tracks engine heat (0..1) and temporary thrust lockouts on overheat
    public interface IOverheatProvider
    {
        float Heat01 { get; }
        bool IsLocked { get; }
        event System.Action<float> OnHeatChanged;
        event System.Action OnLockStarted;
        event System.Action OnLockEnded;
    }

    public class OverheatService : IOverheatProvider
    {
        public float Heat01 { get; private set; }
        public bool IsLocked => _lockRemaining > 0f;
        public bool FallingByOverheat { get; private set; }
        public bool IsSeized { get; private set; }
        public bool SeizeGraceActive { get; private set; }
        public float SeizeGraceRemaining { get; private set; }

        private float _lockRemaining;

        public event Action<float> OnHeatChanged; // value 0..1
        public event Action OnLockStarted;
        public event Action OnLockEnded;
        public event Action<bool> OnFallingByOverheatChanged;
        public event Action<bool> OnSeizeGraceChanged; // true when grace starts, false when ends
        public event Action OnSeized; // fired once when engine permanently seizes

        public void SetHeat01(float value)
        {
            if (IsSeized)
            {
                // Freeze at max when seized
                if (!Mathf.Approximately(Heat01, 1f))
                {
                    Heat01 = 1f;
                    OnHeatChanged?.Invoke(Heat01);
                }
                return;
            }
            value = Mathf.Clamp01(value);
            if (!Mathf.Approximately(value, Heat01))
            {
                Heat01 = value;
                OnHeatChanged?.Invoke(Heat01);
            }
        }

        public void AddHeat(float delta)
        {
            if (IsSeized) return;
            if (Mathf.Approximately(delta, 0f)) return;
            SetHeat01(Heat01 + delta);
        }

        public void Cool(float delta)
        {
            if (IsSeized) return;
            if (delta <= 0f) return;
            SetHeat01(Heat01 - delta);
        }

        public void LockFor(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            if (seconds <= 0f) return;
            bool wasLocked = IsLocked;
            _lockRemaining = Mathf.Max(_lockRemaining, seconds);
            if (!wasLocked && IsLocked)
            {
                OnLockStarted?.Invoke();
            }
        }

        // Call each frame to update lock timer
        public void UpdateLock(float deltaTime)
        {
            if (!IsLocked) return;
            float before = _lockRemaining;
            _lockRemaining -= Mathf.Max(0f, deltaTime);
            if (before > 0f && _lockRemaining <= 0f)
            {
                _lockRemaining = 0f;
                OnLockEnded?.Invoke();
            }
        }

        // Seize grace window management
        public void StartSeizeGrace(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            if (IsSeized) return;
            if (SeizeGraceActive)
            {
                // extend if longer
                SeizeGraceRemaining = Mathf.Max(SeizeGraceRemaining, seconds);
                return;
            }
            SeizeGraceActive = true;
            SeizeGraceRemaining = seconds;
            OnSeizeGraceChanged?.Invoke(true);
        }

        public void UpdateSeizeGrace(float deltaTime, bool holding)
        {
            if (!SeizeGraceActive || IsSeized) return;
            if (!holding)
            {
                CancelSeizeGrace();
                return;
            }
            SeizeGraceRemaining -= Mathf.Max(0f, deltaTime);
            if (SeizeGraceRemaining <= 0f)
            {
                SeizeGraceRemaining = 0f;
                SetSeized();
            }
        }

        public void CancelSeizeGrace()
        {
            if (!SeizeGraceActive) return;
            SeizeGraceActive = false;
            SeizeGraceRemaining = 0f;
            OnSeizeGraceChanged?.Invoke(false);
        }

        public void SetSeized()
        {
            if (IsSeized) return;
            IsSeized = true;
            // Freeze bar at max
            Heat01 = 1f;
            OnHeatChanged?.Invoke(Heat01);
            // End any grace and lock
            if (SeizeGraceActive)
            {
                SeizeGraceActive = false;
                SeizeGraceRemaining = 0f;
                OnSeizeGraceChanged?.Invoke(false);
            }
            if (IsLocked)
            {
                _lockRemaining = 0f;
                OnLockEnded?.Invoke();
            }
            OnSeized?.Invoke();
        }

        public void Reset()
        {
            Heat01 = 0f;
            bool wasLocked = IsLocked;
            _lockRemaining = 0f;
            // reset seize/grace
            bool wasGrace = SeizeGraceActive;
            SeizeGraceActive = false;
            SeizeGraceRemaining = 0f;
            bool wasSeized = IsSeized;
            IsSeized = false;
            if (wasLocked) OnLockEnded?.Invoke();
            if (wasGrace) OnSeizeGraceChanged?.Invoke(false);
            if (wasSeized) OnSeized?.Invoke(); // optional: consumers may reset visuals
            OnHeatChanged?.Invoke(Heat01);
        }

        public void SetFallingByOverheat(bool value)
        {
            if (FallingByOverheat == value) return;
            FallingByOverheat = value;
            OnFallingByOverheatChanged?.Invoke(FallingByOverheat);
        }
    }
}
