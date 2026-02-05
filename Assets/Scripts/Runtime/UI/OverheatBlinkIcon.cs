using UnityEngine;
using UnityEngine.UI;

namespace SkyDuet.UI
{
    // Shows a blinking icon while heat is at maximum (optionally only when input is held) 
    [RequireComponent(typeof(CanvasGroup))]
    public class OverheatBlinkIcon : MonoBehaviour
    {
        public Image Icon; // optional, for color tint
        [Tooltip("Blink only during seize grace window (when heat hit max and player is holding)")] public bool OnlyDuringSeizeGrace = true;
        [Tooltip("Fallback: show when heat is near max even if grace state not available")] public bool AlsoShowNearMax = true;
        [Range(0.9f, 1f)] public float MaxHeatThreshold = 0.995f;
        [Tooltip("Hysteresis to avoid flicker around threshold")][Range(0f, 0.1f)] public float ThresholdHysteresis = 0.01f;
        [Tooltip("Blink speed in Hz (cycles per second)")] public float BlinkFrequency = 4f;
        [Tooltip("Alpha range for blinking (min..max)")] public Vector2 AlphaRange = new Vector2(0.2f, 1f);
        [Tooltip("Optional hot color when active")] public Color HotColor = new Color(1f, 0.3f, 0.3f, 1f);
        [Tooltip("Return to this color when inactive")] public Color InactiveColor = Color.white;

        private SkyDuet.Core.Game.OverheatService _overheat;
        private CanvasGroup _cg;
        private bool _wasShowing;

        private void Awake()
        {
            _cg = GetComponent<CanvasGroup>();
            try
            {
                var sceneCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.SceneContext>();
                if (sceneCtx != null)
                {
                    _overheat = sceneCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                }
            }
            catch { }
            if (_overheat == null)
            {
                try
                {
                    var projectCtx = UnityEngine.Object.FindFirstObjectByType<Zenject.ProjectContext>();
                    if (projectCtx != null)
                    {
                        _overheat = projectCtx.Container.Resolve<SkyDuet.Core.Game.OverheatService>();
                    }
                }
                catch { }
            }
        }

        private void Update()
        {
            float heat = _overheat != null ? _overheat.Heat01 : 0f;
            float high = MaxHeatThreshold;
            float low = Mathf.Clamp01(MaxHeatThreshold - ThresholdHysteresis);
            bool atOrAbove = _wasShowing ? heat >= low : heat >= high;
            bool grace = _overheat != null && _overheat.SeizeGraceActive && !_overheat.IsSeized;
            bool seized = _overheat != null && _overheat.IsSeized;

            bool show = false;
            if (OnlyDuringSeizeGrace && _overheat != null)
            {
                show = grace;
            }
            else
            {
                show = atOrAbove;
            }
            if (!show && AlsoShowNearMax)
            {
                show = atOrAbove;
            }
            if (seized) show = false; // never blink when seized

            if (!show)
            {
                _cg.alpha = 0f;
                if (Icon != null) Icon.color = InactiveColor;
                _wasShowing = false;
                return;
            }

            // Blink
            float t = Time.unscaledTime * Mathf.Max(0.01f, BlinkFrequency) * Mathf.PI * 2f;
            float s = (Mathf.Sin(t) + 1f) * 0.5f; // 0..1
            float a = Mathf.Lerp(Mathf.Min(AlphaRange.x, AlphaRange.y), Mathf.Max(AlphaRange.x, AlphaRange.y), s);
            _cg.alpha = a;
            if (Icon != null) Icon.color = HotColor;
            _wasShowing = true;
        }
    }
}
