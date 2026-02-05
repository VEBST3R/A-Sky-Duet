using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;
using TMPro;

namespace SkyDuet.UI
{
    [DoNotObfuscate]
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _scoreText; // TMP_Text для рахунку
        [SerializeField] private TMP_Text _moneyText;

        private GameOverService _gameOver;
        private ScoreService _score;

        [Inject]
        public void Construct(GameOverService gameOver, ScoreService score)
        {
            _gameOver = gameOver;
            _score = score;
        }

        private void Awake()
        {
            HideImmediate();
            // Subscribe early so event fires even if panel is inactive (will re-check on enable too)
            if (_gameOver != null) _gameOver.OnGameOver += Show;
        }

        private void OnEnable()
        {
            if (_score != null) _score.OnScoreChanged += UpdateScore;
            if (_score != null) _score.OnMoneyChanged += UpdateMoney;
            // Safety: ensure still subscribed to game over (scene restart reinstantiates DI but just in case)
            if (_gameOver != null)
            {
                _gameOver.OnGameOver -= Show; // avoid double
                _gameOver.OnGameOver += Show;
            }
            UpdateScore(_score != null ? _score.Score : 0);
            UpdateMoney(_score != null ? _score.Money : 0);
        }

        private void OnDisable()
        {
            if (_score != null) _score.OnScoreChanged -= UpdateScore;
            if (_score != null) _score.OnMoneyChanged -= UpdateMoney;
        }

        private void OnDestroy()
        {
            if (_gameOver != null) _gameOver.OnGameOver -= Show;
        }

        private void Show()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            // Pull latest values directly
            if (_score != null)
            {
                int s = _score.Score;
                int m = _score.Money;
                UpdateScore(s);
                UpdateMoney(m);
#if UNITY_EDITOR
                Debug.Log($"[GameOverPanel] Show score={s} money={m}");
#endif
            }
        }

        private void HideImmediate()
        {
            if (gameObject.activeSelf)
            {
                // Вимикаємо сам обʼєкт, щоб у майбутньому можна було анімувати його вмикання
                gameObject.SetActive(false);
            }
        }

        private void UpdateScore(int value)
        {
            if (_scoreText != null)
            {
                _scoreText.text = "Score: " + value;
            }
        }

        private void UpdateMoney(int value)
        {
            if (_moneyText != null)
            {
                _moneyText.text = "Money: " + value;
            }
        }
    }
}
