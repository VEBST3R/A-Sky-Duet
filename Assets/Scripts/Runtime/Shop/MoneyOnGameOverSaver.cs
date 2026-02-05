using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;

namespace SkyDuet.Shop
{
    // Put this in the Game scene. It transfers run-earned coins (ScoreService.Money)
    // into the persistent profile when Game Over happens.
    public class MoneyOnGameOverSaver : MonoBehaviour
    {
        private GameOverService _gameOver;
        private ScoreService _score;
        private ShopService _shop;            // optional
        private ProfileService _profileFallback; // used if ShopService not bound
        private bool _deposited;

        [Inject]
        public void Construct(GameOverService gameOver, ScoreService score, [InjectOptional] ShopService shop = null)
        {
            _gameOver = gameOver;
            _score = score;
            _shop = shop;
        }

        private void Awake()
        {
            // Attempt to resolve services if not injected
            if (_gameOver == null || _score == null)
            {
                var sceneCtx = FindFirstObjectByType<SceneContext>();
                if (sceneCtx != null)
                {
                    try
                    {
                        _gameOver ??= sceneCtx.Container.Resolve<GameOverService>();
                        _score ??= sceneCtx.Container.Resolve<ScoreService>();
                        if (_shop == null)
                            _shop = sceneCtx.Container.TryResolve<ShopService>();
                    }
                    catch { }
                }
                if ((_gameOver == null || _score == null) && ProjectContext.HasInstance)
                {
                    try
                    {
                        var c = ProjectContext.Instance.Container;
                        _gameOver ??= c.Resolve<GameOverService>();
                        _score ??= c.Resolve<ScoreService>();
                        if (_shop == null) _shop = c.TryResolve<ShopService>();
                    }
                    catch { }
                }
            }

            // Prepare fallback profile writer if shop not available
            if (_shop == null)
            {
                _profileFallback = new ProfileService();
            }
        }

        private void OnEnable()
        {
            if (_gameOver != null) _gameOver.OnGameOver += HandleGameOver;
        }

        private void OnDisable()
        {
            // If we leave the scene without an explicit GameOver, still try to deposit
            TryDeposit("Disable");
            if (_gameOver != null) _gameOver.OnGameOver -= HandleGameOver;
        }

        private void HandleGameOver()
        {
            TryDeposit("GameOver");
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                TryDeposit("Pause");
            }
        }

        private void OnApplicationQuit()
        {
            TryDeposit("Quit");
        }

        private void TryDeposit(string reason)
        {
            if (_deposited) return;
            _deposited = true;

            int earned = _score != null ? _score.Money : 0;
            if (earned <= 0) return;

            if (_shop != null)
            {
                _shop.AddMoney(earned); // ShopService saves internally
            }
            else if (_profileFallback != null)
            {
                _profileFallback.Profile.Money = Mathf.Max(0, _profileFallback.Profile.Money + earned);
                _profileFallback.Save();
            }

#if UNITY_EDITOR
            Debug.Log($"[MoneyOnGameOverSaver] Deposited {earned} coins to persistent profile. Reason: {reason}");
#endif
        }
    }
}
