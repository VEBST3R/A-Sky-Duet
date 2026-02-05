using System;
using System.Collections.Generic;

namespace SkyDuet.Core.Game
{
    public class GameSpeedService : IGameSpeedProvider
    {
        private float _baseSpeed;
        private readonly Dictionary<string, float> _multipliers = new Dictionary<string, float>();
        private bool _paused;
        private float _current;

        public float CurrentSpeed => _current;

        public event Action<float> OnSpeedChanged;

        public void SetBaseSpeed(float baseSpeed)
        {
            if (baseSpeed < 0) baseSpeed = 0;
            _baseSpeed = baseSpeed;
            Recalculate();
        }

        public void AddOrUpdateMultiplier(string key, float multiplier)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (multiplier < 0f) multiplier = 0f;
            _multipliers[key] = multiplier;
            Recalculate();
        }

        public void RemoveMultiplier(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_multipliers.Remove(key))
                Recalculate();
        }

        public void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            Recalculate();
        }

        private void Recalculate()
        {
            float speed = _paused ? 0f : _baseSpeed;
            if (!_paused && speed > 0f && _multipliers.Count > 0)
            {
                float product = 1f;
                foreach (var kvp in _multipliers)
                {
                    product *= kvp.Value;
                }
                speed *= product;
            }

            if (speed < 0f) speed = 0f;
            if (Math.Abs(_current - speed) > 0.0001f)
            {
                _current = speed;
                OnSpeedChanged?.Invoke(_current);
            }
        }
    }
}
