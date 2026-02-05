using System.Collections.Generic;
using UnityEngine;
using SkyDuet.Core.Game;

namespace SkyDuet.Core.Parallax
{
    // Scrolls a background to the left and spawns new tiles to the right.
    // Each next tile can be mirrored by X to break repetition.
    // Works with any prefab that has a Renderer (for width measurement).
    public class HorizontalMirroredTiler : MonoBehaviour
    {
        [Header("Prefab & Movement")]
        public GameObject SegmentPrefab;
        [Tooltip("Speed in world units/sec to the left")] public float Speed = 2f;
        [Tooltip("Use global game speed provider instead of local Speed/GameStartSpeed")] public bool UseGameSpeed = true;
        [Tooltip("Layer multiplier applied to global speed (parallax strength)")] public float ParallaxMultiplier = 1f;
        public bool UseUnscaledTime = false;
        [Header("Game Start & Game Over")]
        [Tooltip("Speed applied once the game actually starts (first input).")] public float GameStartSpeed = 2f;
        [Tooltip("If true, Speed is forced to 0 before start and set to GameStartSpeed on start.")] public bool GateUntilGameStart = true;
        [Tooltip("Smoothly decelerate to 0 on global game over")] public bool DecelerateOnGameOver = true;
        [Tooltip("Seconds to fully decelerate")] public float GameOverDecelDuration = 0.4f;

        [Header("Sizing")]
        [Tooltip("Fit spawned tile height to TargetHeight by scaling")] public bool FitToHeight = false;
        [Min(0.01f)] public float TargetHeight = 5f;
        [Tooltip("Scale uniformly to preserve aspect ratio (recommended)")] public bool UniformScale = true;
        [Tooltip("Measure height using Transform scale instead of Renderer bounds")] public bool UseTransformHeight = false;
        [Tooltip("Child name used as height reference when UseTransformHeight=true; if not found, uses tile root")] public string HeightRefName = "HeightRef";

        [Header("Spawning & Wrapping")]
        public UnityEngine.Camera Cam;
        [Tooltip("Padding beyond the right edge to ensure pre-spawn")] public float RightPadding = 1.0f;
        [Tooltip("Padding beyond the left edge before despawn")] public float LeftPadding = 0.5f;
        [Tooltip("Gap inserted between tiles")] public float ExtraGap = 0f;
        [Tooltip("Spawn initial coverage to fill the camera width")] public bool AutoFillOnStart = true;

        [Header("Mirroring")]
        [Tooltip("Alternate mirroring on X for each subsequent tile")] public bool MirrorAlternate = true;
        [Tooltip("Mirror by flipping localScale.x")] public bool FlipByScale = true;

        private readonly List<Transform> _tiles = new();
        private Vector3 _baseScale = Vector3.one;
        // runtime state
        private bool _appliedStart;
        private bool _gameOver;
        private bool _decelActive;
        private float _decelT;
        private float _decelFromSpeed;
        private float _initialSpeedSerialized; // store inspector value to restore on restart
        private IGameSpeedProvider _speedProvider;
        private float _decelFactor = 1f; // 1 -> no decel, 0 -> fully stopped

        private void Awake()
        {
            if (Cam == null) Cam = UnityEngine.Camera.main;
            if (SegmentPrefab == null)
            {
                Debug.LogError("HorizontalMirroredTiler: SegmentPrefab is not set.");
                enabled = false; return;
            }
            _baseScale = SegmentPrefab.transform.localScale;
            _initialSpeedSerialized = Speed; // capture original
            TryResolveSpeedProvider();
            if (AutoFillOnStart) FillInitial();
        }

        private void OnEnable()
        {
            // Reset runtime flags (handles scene reload & object pool reuse)
            _appliedStart = !GateUntilGameStart; // if gate disabled, treat as started
            _gameOver = false;
            _decelActive = false;
            _decelT = 0f;
            _decelFactor = 1f;
            // Restore starting speed for a fresh run
            Speed = GateUntilGameStart ? 0f : _initialSpeedSerialized;
        }

        private void Update()
        {
            TryResolveSpeedProvider();

            // Handle start gating
            if (GateUntilGameStart && !_appliedStart)
            {
                if (SkyDuet.Core.Game.GameStartService.Started)
                {
                    _appliedStart = true;
                }
            }

            // Detect game over (polling)
            if (!_gameOver && SkyDuet.Core.Game.GameOverService.GlobalGameOver)
            {
                _gameOver = true;
                if (DecelerateOnGameOver)
                {
                    _decelActive = true;
                    _decelT = 0f;
                    // decel factor will ramp 1 -> 0 regardless of base speed source
                    _decelFromSpeed = 1f;
                }
                else
                {
                    _decelFactor = 0f;
                }
            }

            // Progress deceleration
            if (_decelActive)
            {
                _decelT += (UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
                float dur = Mathf.Max(0.0001f, GameOverDecelDuration);
                float t = Mathf.Clamp01(_decelT / dur);
                _decelFactor = Mathf.Lerp(_decelFromSpeed, 0f, t);
                if (t >= 1f) _decelActive = false;
            }

            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f) return;

            // Compute effective speed
            float effectiveSpeed;
            if (UseGameSpeed)
            {
                float baseSpeed = (_speedProvider != null ? _speedProvider.CurrentSpeed : 0f) * ParallaxMultiplier;
                if (GateUntilGameStart && !_appliedStart)
                {
                    effectiveSpeed = 0f;
                }
                else
                {
                    effectiveSpeed = baseSpeed * _decelFactor;
                }
            }
            else
            {
                // Legacy local speed path (preserve old behavior)
                // Apply gating with GameStartSpeed
                if (GateUntilGameStart && !_appliedStart)
                {
                    Speed = 0f;
                }
                else if (GateUntilGameStart && _appliedStart && Speed == 0f && GameStartSpeed > 0f)
                {
                    Speed = GameStartSpeed;
                }
                effectiveSpeed = _decelActive ? Speed * _decelFactor : (_gameOver ? 0f : Speed);
            }

            // Move left
            Vector3 delta = Vector3.left * (effectiveSpeed * dt);
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i] != null) _tiles[i].position += delta;
            }

            // Despawn tiles fully outside left edge
            float leftEdge = GetLeftEdgeX();
            for (int i = _tiles.Count - 1; i >= 0; i--)
            {
                var t = _tiles[i];
                if (t == null) { _tiles.RemoveAt(i); continue; }
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                if (r.bounds.max.x < leftEdge - LeftPadding)
                {
                    Destroy(t.gameObject);
                    _tiles.RemoveAt(i);
                }
            }

            // Ensure right side is filled
            float rightEdge = GetRightEdgeX();
            float currentRight = GetCurrentRightmostEdge();
            // Spawn until we cover to rightEdge + padding
            bool nextMirror = ShouldNextMirror();
            int safety = 0;
            while (currentRight < rightEdge + RightPadding && safety++ < 20)
            {
                var tile = SpawnTileRightOf(currentRight, nextMirror);
                if (tile == null) break;
                currentRight = GetRightEdge(tile);
                nextMirror = !nextMirror;
            }
        }

        private void FillInitial()
        {
            float left = GetLeftEdgeX();
            float right = GetRightEdgeX();

            float cur = left - ExtraGap; // start slightly before
            bool nextMirror = ShouldNextMirror();
            int safety = 0;
            while (cur < right + RightPadding && safety++ < 50)
            {
                var tile = SpawnTileAtLeft(cur, nextMirror);
                if (tile == null) break;
                float width = GetWidth(tile);
                cur += width + ExtraGap;
                nextMirror = !nextMirror;
            }
        }

        private Transform SpawnTileRightOf(float rightmostEdge, bool mirror)
        {
            var t = Instantiate(SegmentPrefab, transform).transform;
            ApplyMirror(t, mirror);
            if (FitToHeight) FitHeight(t);

            // place temporarily, then align by left edge
            var p = t.position;
            t.position = new Vector3(rightmostEdge + ExtraGap + 10f, p.y, p.z);

            // compute bounds and align left edge to rightmostEdge + ExtraGap
            float width = GetWidth(t);
            var r = t.GetComponentInChildren<Renderer>();
            float curMin = r != null ? r.bounds.min.x : t.position.x;
            float desiredMin = rightmostEdge + ExtraGap;
            float dx = desiredMin - curMin;
            t.position += new Vector3(dx, 0f, 0f);

            _tiles.Add(t);
            return t;
        }

        private Transform SpawnTileAtLeft(float leftX, bool mirror)
        {
            var t = Instantiate(SegmentPrefab, transform).transform;
            ApplyMirror(t, mirror);
            if (FitToHeight) FitHeight(t);

            // place temporarily, then align by left edge
            var p = t.position; t.position = new Vector3(leftX + 10f, p.y, p.z);
            var r = t.GetComponentInChildren<Renderer>();
            float curMin = r != null ? r.bounds.min.x : t.position.x;
            float dx = leftX - curMin;
            t.position += new Vector3(dx, 0f, 0f);

            _tiles.Add(t);
            return t;
        }

        private void ApplyMirror(Transform t, bool mirror)
        {
            if (!FlipByScale) return;
            var s = _baseScale;
            if (mirror) s.x = -Mathf.Abs(s.x); else s.x = Mathf.Abs(s.x);
            t.localScale = s;
        }

        private void FitHeight(Transform t)
        {
            float factor = 1f;
            if (UseTransformHeight)
            {
                var refT = FindHeightRef(t);
                float current = Mathf.Abs(refT.lossyScale.y);
                if (current <= 0.0001f) return;
                factor = TargetHeight / current;
            }
            else
            {
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) return;
                float h = r.bounds.size.y;
                if (h <= 0.0001f) return;
                factor = TargetHeight / h;
            }

            var s = t.localScale;
            float sx = Mathf.Sign(s.x), sy = Mathf.Sign(s.y), sz = Mathf.Sign(s.z);
            if (UniformScale)
            {
                s = new Vector3(Mathf.Abs(s.x) * factor, Mathf.Abs(s.y) * factor, Mathf.Abs(s.z) * factor);
            }
            else
            {
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y) * factor, Mathf.Abs(s.z));
            }
            t.localScale = new Vector3(Mathf.Abs(s.x) * sx, Mathf.Abs(s.y) * sy, Mathf.Abs(s.z) * sz);
        }

        private Transform FindHeightRef(Transform tileRoot)
        {
            if (!UseTransformHeight || string.IsNullOrEmpty(HeightRefName)) return tileRoot;
            var refT = tileRoot.Find(HeightRefName);
            return refT != null ? refT : tileRoot;
        }

        private float GetWidth(Transform t)
        {
            var r = t.GetComponentInChildren<Renderer>();
            if (r == null) return 1f;
            return Mathf.Max(0.01f, r.bounds.size.x);
        }

        private float GetCurrentRightmostEdge()
        {
            float right = float.NegativeInfinity;
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i]; if (t == null) continue;
                float re = GetRightEdge(t);
                if (re > right) right = re;
            }
            if (float.IsNegativeInfinity(right)) right = GetLeftEdgeX();
            return right;
        }

        private float GetRightEdge(Transform t)
        {
            var r = t.GetComponentInChildren<Renderer>();
            if (r == null) return t.position.x;
            return r.bounds.max.x;
        }

        private float GetLeftEdgeX()
        {
            if (Cam == null) return transform.position.x - 10f;
            var p = Cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, Mathf.Abs(transform.position.z - Cam.transform.position.z)));
            return p.x;
        }

        private float GetRightEdgeX()
        {
            if (Cam == null) return transform.position.x + 10f;
            var p = Cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, Mathf.Abs(transform.position.z - Cam.transform.position.z)));
            return p.x;
        }

        private bool ShouldNextMirror()
        {
            if (!MirrorAlternate) return false;
            // if there are tiles, mirror next opposite to last
            if (_tiles.Count == 0) return false;
            var last = _tiles[_tiles.Count - 1];
            if (last == null) return false;
            return Mathf.Sign(last.localScale.x) > 0f; // if last is +, next should be -
        }

        private void TryResolveSpeedProvider()
        {
            if (!UseGameSpeed || _speedProvider != null) return;
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null) _speedProvider = sceneCtx.Container.Resolve<IGameSpeedProvider>();
                else
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _speedProvider = projectCtx.Container.Resolve<IGameSpeedProvider>();
                }
            }
            catch { /* ignore */ }
        }

        // Reflection-free; rely on GameStartService.Started and GameOverService.GlobalGameOver
    }
}
