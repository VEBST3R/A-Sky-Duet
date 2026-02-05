using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyDuet.Core.Parallax
{
    // Moves background segments from right to left and loops them seamlessly.
    // Works best when segments are placed side-by-side and have Renderers.
    public class HorizontalLoopScroller : MonoBehaviour
    {
        [Header("Movement")]
        [Tooltip("Speed in world units/sec to the left")] public float Speed = 2f;
        [Tooltip("Use unscaled time (ignore Time.timeScale)")] public bool UseUnscaledTime = false;

        [Header("Sizing")]
        [Tooltip("Fit each segment's height to TargetHeight by scaling")] public bool FitToHeight = false;
        [Min(0.01f)] public float TargetHeight = 5f;
        [Tooltip("Scale uniformly to preserve aspect ratio (recommended)")] public bool UniformScale = true;
        [Tooltip("Measure height using Transform scale instead of Renderer bounds")] public bool UseTransformHeight = false;
        [Tooltip("Child name used as height reference when UseTransformHeight=true; if not found, uses segment root")] public string HeightRefName = "HeightRef";

        [Header("Segments")]
        [Tooltip("Segments to scroll; if empty, will auto-collect direct children with Renderer")]
        public List<Transform> Segments = new List<Transform>();
        [Tooltip("Extra gap when recycling a segment (world units)")] public float ExtraGap = 0f;

        [Header("Wrapping")]
        [Tooltip("Camera used to detect when a segment fully left the screen; if null, uses Camera.main")] public UnityEngine.Camera Cam;
        [Tooltip("Additional padding beyond the left edge before recycling")] public float LeftPadding = 0.0f;

        // runtime
        private struct SegInfo { public Transform T; public Renderer R; public float Width; }
        private readonly List<SegInfo> _segInfos = new();
        private float _zCamPlane;

        private void Reset()
        {
            // Try to auto-collect children
            AutoCollectChildren();
        }

        private void Awake()
        {
            if (Cam == null) Cam = UnityEngine.Camera.main;
            if (Segments == null || Segments.Count == 0)
            {
                AutoCollectChildren();
            }
            if (FitToHeight) FitAllSegmentHeights();
            BuildSegInfos();

            // cache camera plane depth for ViewportToWorldPoint
            float z = transform.position.z;
            if (Cam != null && Cam.orthographic)
            {
                _zCamPlane = z - Cam.transform.position.z;
            }
            else
            {
                _zCamPlane = Mathf.Abs(z - (Cam != null ? Cam.transform.position.z : 0f));
            }

            TrySubscribeGameOver();
        }

        private bool _frozen;
        private float _preFreezeSpeed;
        private void TrySubscribeGameOver()
        {
            SkyDuet.Core.Game.GameOverService.OnGlobalGameOver += HandleGlobalGameOver;
        }
        private void HandleGlobalGameOver()
        {
            if (_frozen) return;
            _preFreezeSpeed = Speed;
            _frozen = true; // begin deceleration phase
        }
        private void OnDestroy()
        {
            SkyDuet.Core.Game.GameOverService.OnGlobalGameOver -= HandleGlobalGameOver;
        }

        private void AutoCollectChildren()
        {
            if (Segments == null) Segments = new List<Transform>();
            Segments.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.GetComponentInChildren<Renderer>() != null)
                    Segments.Add(c);
            }
        }

        private void BuildSegInfos()
        {
            _segInfos.Clear();
            foreach (var t in Segments)
            {
                if (t == null) continue;
                var r = t.GetComponentInChildren<Renderer>();
                float width = 1f;
                if (r != null)
                {
                    var b = r.bounds;
                    width = Mathf.Max(0.01f, b.size.x);
                }
                _segInfos.Add(new SegInfo { T = t, R = r, Width = width });
            }
            // sort by current world X (left -> right)
            _segInfos.Sort((a, b) => a.T.position.x.CompareTo(b.T.position.x));
        }

        private void FitAllSegmentHeights()
        {
            if (Segments == null) return;
            for (int i = 0; i < Segments.Count; i++)
            {
                var t = Segments[i];
                if (t == null) continue;
                float factor;
                if (UseTransformHeight)
                {
                    var refT = FindHeightRef(t);
                    float current = Mathf.Abs(refT.lossyScale.y);
                    if (current <= 0.0001f) continue;
                    factor = TargetHeight / current;
                }
                else
                {
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    float h = r.bounds.size.y;
                    if (h <= 0.0001f) continue;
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
                s = new Vector3(Mathf.Abs(s.x) * sx, Mathf.Abs(s.y) * sy, Mathf.Abs(s.z) * sz);
                t.localScale = s;
            }
        }

        private Transform FindHeightRef(Transform root)
        {
            if (!UseTransformHeight || string.IsNullOrEmpty(HeightRefName)) return root;
            var refT = root.Find(HeightRefName);
            return refT != null ? refT : root;
        }

        private void Update()
        {
            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f || _segInfos.Count == 0) return;

            if (_frozen)
            {
                // Smoothly decelerate to zero over 0.4s (avoid abrupt stop)
                if (Speed > 0f)
                {
                    float decel = _preFreezeSpeed / 0.4f; // units per sec^2 analog
                    Speed = Mathf.Max(0f, Speed - decel * dt);
                }
            }

            Vector3 leftVec = Vector3.left * (Speed * dt);
            for (int i = 0; i < _segInfos.Count; i++)
            {
                var si = _segInfos[i];
                si.T.position += leftVec;
            }

            // Wrap
            float leftEdge = GetLeftEdgeWorldX();

            // find current rightmost edge among segments
            float rightmostEdge = float.NegativeInfinity;
            for (int i = 0; i < _segInfos.Count; i++)
            {
                var si = _segInfos[i];
                float maxX = GetMaxX(si);
                if (maxX > rightmostEdge) rightmostEdge = maxX;
            }

            // recycle any that fully left the screen
            for (int i = 0; i < _segInfos.Count; i++)
            {
                var si = _segInfos[i];
                float segRight = GetMaxX(si);
                if (segRight < leftEdge - LeftPadding)
                {
                    float segWidth = si.Width + ExtraGap;
                    float shift = (rightmostEdge - GetMinX(si)) + segWidth;
                    var p = si.T.position; p.x += shift; si.T.position = p;
                    // update rightmostEdge to new tail
                    rightmostEdge = GetMaxX(si);
                }
            }
        }

        private float GetLeftEdgeWorldX()
        {
            if (Cam == null)
            {
                // Fallback: use the minimum X among segments as edge reference
                float min = float.PositiveInfinity;
                for (int i = 0; i < _segInfos.Count; i++)
                    min = Mathf.Min(min, GetMinX(_segInfos[i]));
                return min;
            }
            var left = Cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, _zCamPlane));
            return left.x;
        }

        private static float GetMinX(in SegInfo si)
        {
            if (si.R != null) return si.R.bounds.min.x;
            return si.T.position.x;
        }

        private static float GetMaxX(in SegInfo si)
        {
            if (si.R != null) return si.R.bounds.max.x;
            return si.T.position.x;
        }
    }
}
