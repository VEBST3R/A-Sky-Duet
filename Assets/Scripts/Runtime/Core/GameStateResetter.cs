using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;

namespace SkyDuet.Core
{
    // This component resets game-specific services when a scene with it is loaded.
    public class GameStateResetter : MonoBehaviour
    {
        private ScoreService _scoreService;
        private OverheatService _overheatService;
        private GameOverService _gameOverService;

        [Inject]
        public void Construct(ScoreService scoreService, OverheatService overheatService, GameOverService gameOverService)
        {
            _scoreService = scoreService;
            _overheatService = overheatService;
            _gameOverService = gameOverService;
        }

        private void Start()
        {
            _scoreService?.Reset();
            _overheatService?.Reset();
            _gameOverService?.Reset();
        }
    }
}
