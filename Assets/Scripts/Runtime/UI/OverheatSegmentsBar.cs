using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyDuet.UI
{
    // Segmented overheat scale: controls a stack of pieces (Images) and fills them based on heat 0..1
    [ExecuteAlways]
    public class OverheatSegmentsBar : MonoBehaviour
    {
        [Header("Hierarchy")]
        [Tooltip("Parent that contains segment pieces as direct or nested children")] public Transform SegmentsParent;
        [Tooltip("Auto-find children named 'Piece' under SegmentsParent at startup and in editor")] public bool AutoDiscover = true;
        [Tooltip("If true, first segment in hierarchy is the BOTTOM; otherwise it's the TOP")] public bool BottomToTop = true;

        [Header("Segments (auto if empty and AutoDiscover=true)")]
        public List<Image> Pieces = new List<Image>();

        [Header("Visuals")]
        [Tooltip("Inactive color tint for segments; alpha=0 hides them")] public Color InactiveColor = new Color(1, 1, 1, 0.2f);
        [Tooltip("Active color tint for full segments (used when ColorByHeat=false)")] public Color ActiveColor = Color.white;
        [Tooltip("Partial segment uses image.fillAmount if type==Filled, otherwise lerps color alpha")] public bool UseFillAmountWhenPossible = true;
        [Space]
        [Tooltip("If enabled, active segment color will change with fill level (heat)")] public bool ColorByHeat = true;
        [Tooltip("Use Gradient if provided; otherwise Lerp between ColdColor and HotColor")] public bool UseGradient = false;
        public Gradient HeatGradient;
        [Tooltip("Color when heat is 0")] public Color ColdColor = new Color(0.2f, 1f, 0.2f, 1f);
        [Tooltip("Color when heat is 1")] public Color HotColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Tooltip("Apply non-linear mapping to heat when evaluating gradient/lerp (1 = linear)")] public float GradientEvalPower = 1f;
        [Tooltip("If true, also tint inactive pieces towards active color by a small factor")] public bool TintInactiveByHeat = false;

        [Header("Preview (Editor)")]
        [Range(0f, 1f)] public float HeatPreview = 0f;
        public bool PreviewInEditor = true;

        private SkyDuet.Core.Game.OverheatService _overheat;
        private bool _isSeized;

        private void Awake()
        {
            if (SegmentsParent == null) SegmentsParent = transform;
            if (AutoDiscover) DiscoverPieces();
            TryResolveService();
        }

        private void OnEnable()
        {
            TryResolveService();
            if (_overheat != null)
            {
                _overheat.OnHeatChanged += OnHeatChanged;
                _isSeized = _overheat.IsSeized;
                _overheat.OnSeized += HandleSeized;
            }
            // initial apply
            ApplyHeat(_overheat != null ? _overheat.Heat01 : HeatPreview);
        }

        private void OnDisable()
        {
            if (_overheat != null)
            {
                _overheat.OnHeatChanged -= OnHeatChanged;
                _overheat.OnSeized -= HandleSeized;
            }
        }

        private void OnValidate()
        {
            if (SegmentsParent == null) SegmentsParent = transform;
            if (AutoDiscover) DiscoverPieces();
            if (PreviewInEditor && !Application.isPlaying)
            {
                ApplyHeat(HeatPreview);
            }
        }

        private void TryResolveService()
        {
            if (_overheat != null) return;
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null) _overheat = sceneCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
            }
            catch { }
            if (_overheat == null)
            {
                try
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null) _overheat = projectCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
                catch { }
            }
        }

        private void DiscoverPieces()
        {
            Pieces.Clear();
            if (SegmentsParent == null) return;
            // Collect all Images named like 'Piece' (case-insensitive), keep hierarchy order
            var images = SegmentsParent.GetComponentsInChildren<Image>(includeInactive: true);
            foreach (var img in images)
            {
                if (img == null) continue;
                var n = img.gameObject.name.ToLowerInvariant();
                if (n.Contains("piece")) Pieces.Add(img);
            }
            // If BottomToTop is true, ensure the bottom piece is index 0 (usually first in hierarchy); allow user to flip manually via toggle
            if (!BottomToTop)
            {
                Pieces.Reverse();
            }
        }

        private void OnHeatChanged(float v) => ApplyHeat(v);
        private void HandleSeized()
        {
            _isSeized = true;
            ApplyHeat(1f);
        }

        private void ApplyHeat(float heat)
        {
            heat = Mathf.Clamp01(heat);
            int count = Pieces.Count;
            if (count == 0) return;

            float total = heat * count; // e.g., 0..6 if 6 pieces
            int full = Mathf.FloorToInt(total);
            float frac = total - full; // 0..1 remainder for partial

            // Determine active color for current heat
            Color activeCol = ActiveColor;
            if (_isSeized)
            {
                activeCol = Color.black;
            }
            if (ColorByHeat)
            {
                if (!_isSeized)
                {
                    float hEval = GradientEvalPower <= 0f ? heat : Mathf.Pow(heat, GradientEvalPower);
                    if (UseGradient && HeatGradient != null)
                    {
                        activeCol = HeatGradient.Evaluate(Mathf.Clamp01(hEval));
                    }
                    else
                    {
                        activeCol = Color.Lerp(ColdColor, HotColor, Mathf.Clamp01(hEval));
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                var img = Pieces[i];
                if (img == null) continue;
                if (i < full)
                {
                    // Full active
                    img.enabled = true;
                    img.color = activeCol;
                    if (UseFillAmountWhenPossible && img.type == Image.Type.Filled)
                        img.fillAmount = 1f;
                }
                else if (i == full)
                {
                    // Partial
                    img.enabled = true;
                    if (UseFillAmountWhenPossible && img.type == Image.Type.Filled)
                    {
                        img.color = activeCol;
                        img.fillAmount = Mathf.Clamp01(frac);
                    }
                    else
                    {
                        // Fall back to alpha lerp
                        var c = Color.Lerp(InactiveColor, activeCol, Mathf.Clamp01(frac));
                        img.color = c;
                    }
                }
                else
                {
                    // Inactive
                    img.enabled = true; // keep visible but tinted
                    if (TintInactiveByHeat)
                    {
                        // slight bias towards the current active color (10%) to make palette cohesive (unless seized => use inactive color)
                        img.color = _isSeized ? InactiveColor : Color.Lerp(InactiveColor, activeCol, 0.1f);
                    }
                    else
                    {
                        img.color = InactiveColor;
                    }
                    if (UseFillAmountWhenPossible && img.type == Image.Type.Filled)
                        img.fillAmount = 0f;
                }
            }
        }
    }
}
