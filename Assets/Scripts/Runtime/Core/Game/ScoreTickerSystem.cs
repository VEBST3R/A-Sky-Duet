using UnityEngine;
using Zenject;

namespace SkyDuet.Core.Game
{
    // Adds score over time while the game runs; resets on initialize.
    public class ScoreTickerSystem : ITickable, IInitializable
    {
        private readonly ScoreService _score;
        private readonly GameOverService _gameOver;
        private readonly float _pointsPerSecond;
        private readonly bool _useUnscaledTime;
        private float _acc;

        public ScoreTickerSystem(ScoreService score, GameOverService gameOver)
            : this(score, gameOver, 5f, false) { }

        public ScoreTickerSystem(ScoreService score, GameOverService gameOver, float pointsPerSecond, bool useUnscaledTime)
        {
            _score = score;
            _gameOver = gameOver;
            _pointsPerSecond = Mathf.Max(0f, pointsPerSecond);
            _useUnscaledTime = useUnscaledTime;
        }

        public void Initialize()
        {
            _acc = 0f;
            _score?.Reset();
        }

        public void Tick()
        {
            if (_score == null) return;
            float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f || _pointsPerSecond <= 0f) return;

            _acc += _pointsPerSecond * dt;
            if (_acc >= 1f)
            {
                int whole = Mathf.FloorToInt(_acc);
                if (whole > 0)
                {
                    _score.Add(whole);
                    _acc -= whole;
                }
            }
        }
    }
}
