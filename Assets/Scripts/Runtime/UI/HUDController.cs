using SkyDuet.Core.Game;
using TMPro;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.UI
{
    // Generic HUD controller; shows score and (optionally) money.
    [DoNotObfuscate]
    public class HUDController : MonoBehaviour
    {
        // Backward-compatible fields (were in HudScoreText)
        [SerializeField] private TMP_Text _text; // Score text
        [Header("Score Format")]
        [SerializeField] private bool _showLabel = true;
        [SerializeField] private string _label = "Score: ";
        [SerializeField] private bool _thousandsSeparator = true;

        // Optional money display
        [Header("Money (optional)")]
        [SerializeField] private TMP_Text _moneyText;
        [SerializeField] private bool _showMoneyLabel = true;
        [SerializeField] private string _moneyLabel = "Money: ";
        [SerializeField] private bool _moneyThousandsSeparator = true;

        private ScoreService _scoreService;
        private CanvasGroup _cg;
        private bool _started;

        [Inject]
        public void Construct(ScoreService score)
        {
            _scoreService = score;
        }

        private void Awake()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();
            _cg = GetComponent<CanvasGroup>();
            if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            _started = false; // force hidden; GameStartService will raise start
            _cg.alpha = 0f;
        }

        private void OnEnable()
        {
            // Set initial visibility based on current game start state
            if (_cg != null) _cg.alpha = SkyDuet.Core.Game.GameStartService.Started ? 1f : 0f;
            if (_scoreService != null)
            {
                _scoreService.OnScoreChanged += UpdateScore;
                _scoreService.OnMoneyChanged += UpdateMoney;
                UpdateScore(_scoreService.Score);
                UpdateMoney(_scoreService.Money);
            }
            GameStartService.OnStarted += HandleStarted;
            GameOverService.OnGlobalGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            if (_scoreService != null)
            {
                _scoreService.OnScoreChanged -= UpdateScore;
                _scoreService.OnMoneyChanged -= UpdateMoney;
            }
            GameStartService.OnStarted -= HandleStarted;
            GameOverService.OnGlobalGameOver -= HandleGameOver;
        }

        private void UpdateScore(int value)
        {
            if (_text == null) return;
            string num = _thousandsSeparator ? value.ToString("N0") : value.ToString();
            _text.text = _showLabel ? _label + num : num;
        }

        private void UpdateMoney(int value)
        {
            if (_moneyText == null) return;
            string num = _moneyThousandsSeparator ? value.ToString("N0") : value.ToString();
            _moneyText.text = _showMoneyLabel ? _moneyLabel + num : num;
        }

        private void HandleStarted()
        {
            _started = true;
            if (_cg != null) _cg.alpha = 1f;
        }

        private void HandleGameOver()
        {
            // Hide HUD on game over
            if (_cg != null) _cg.alpha = 0f;
        }

        // Reflection-free; use GameStartService.OnStarted event and Started flag directly
    }
}
