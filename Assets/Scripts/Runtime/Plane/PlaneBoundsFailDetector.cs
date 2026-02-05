using SkyDuet.Core.Game;
using UnityEngine;
using Zenject;
using Beebyte.Obfuscator;

namespace SkyDuet.Plane
{
    // Attach to the plane or a game object in the scene; provide camera reference.
    [DoNotObfuscate]
    public class PlaneBoundsFailDetector : MonoBehaviour, ITickable
    {
        [SerializeField] private UnityEngine.Camera _cam;
        [SerializeField] private Transform _target; // plane transform; if null, use own transform
        [SerializeField] private float _verticalPadding = 0.0f; // allow small overshoot

        private GameOverService _gameOver;
        private PlaneController _plane;

        [Inject]
        public void Construct(GameOverService gameOver)
        {
            _gameOver = gameOver;
        }

        private void Awake()
        {
            if (_cam == null) _cam = UnityEngine.Camera.main;
            if (_target == null) _target = transform;
            if (_plane == null)
            {
                try
                {
                    var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                    if (sceneCtx != null) _plane = sceneCtx.Container.Resolve<PlaneController>();
                    else
                    {
                        var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                        if (projectCtx != null) _plane = projectCtx.Container.Resolve<PlaneController>();
                    }
                }
                catch { /* ignore */ }
            }
        }

        public void Tick()
        {
            if (_gameOver == null) return;
            if (_gameOver.IsGameOver) return;
            if (_cam == null || _target == null) return;

            var top = _cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, Mathf.Abs(_target.position.z - _cam.transform.position.z))).y + _verticalPadding;
            var bottom = _cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, Mathf.Abs(_target.position.z - _cam.transform.position.z))).y - _verticalPadding;
            var y = _target.position.y;
            if (y > top)
            {
                // New rule for top exit: do not end the game; just disable controls and let the plane fall.
                // Only trigger once to avoid spamming hit sounds or re-disabling each frame.
                if (_plane != null && !_plane.PermanentlyDisabled)
                {
                    _plane.DisableControlsAndLetFall();
                }
                return;
            }
            if (y < bottom)
            {
                // Bottom exit still ends the game
                _gameOver.TriggerGameOver();
                return;
            }
        }
    }
}
