using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;

namespace SkyDuet.Enemies
{
    // Attach to bot prefab. When collides with the player, triggers game over.
    [RequireComponent(typeof(Collider2D))]
    public class BotCollisionGameOver : MonoBehaviour
    {
        [Tooltip("Tag of the player/plane object to detect collisions with.")]
        public string PlayerTag = "Player";

        private GameOverService _gameOver;
        private SkyDuet.Plane.PlaneController _plane;

        [Inject]
        public void Construct(GameOverService gameOver)
        {
            _gameOver = gameOver;
        }

        private void Awake()
        {
            // If the object was instantiated via non-DI path (pool/Instantiate), try to resolve manually
            if (_gameOver == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null)
                        _gameOver = sceneCtx.Container.Resolve<GameOverService>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null)
                            _gameOver = projectCtx.Container.Resolve<GameOverService>();
                    }
                }
                catch { /* no container available */ }
            }

            if (_plane == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null)
                        _plane = sceneCtx.Container.Resolve<SkyDuet.Plane.PlaneController>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null)
                            _plane = projectCtx.Container.Resolve<SkyDuet.Plane.PlaneController>();
                    }
                }
                catch { /* no container available */ }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider != null && collision.collider.CompareTag(PlayerTag))
            {
                // New rule: disable controls and let plane fall; bounds detector will trigger GameOver
                _plane?.DisableControlsAndLetFall();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && other.CompareTag(PlayerTag))
            {
                // New rule: disable controls and let plane fall; bounds detector will trigger GameOver
                _plane?.DisableControlsAndLetFall();
            }
        }
    }
}
