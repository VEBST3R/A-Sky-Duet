using UnityEngine;
using UnityEngine.UI;

namespace SkyDuet.UI
{
    // Simple HUD binder that updates a fill based on OverheatService. Assign Image (filled) or Slider.
    public class OverheatBar : MonoBehaviour
    {
        public Image FillImage; // expected type Filled
        public Slider Slider;

        private SkyDuet.Core.Game.OverheatService _overheat;

        private void Awake()
        {
            // resolve service lazily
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

        private void OnEnable()
        {
            if (_overheat != null) _overheat.OnHeatChanged += OnHeatChanged;
            if (_overheat != null) OnHeatChanged(_overheat.Heat01);
        }

        private void OnDisable()
        {
            if (_overheat != null) _overheat.OnHeatChanged -= OnHeatChanged;
        }

        private void OnHeatChanged(float v)
        {
            if (FillImage != null)
            {
                FillImage.fillAmount = Mathf.Clamp01(v);
            }
            if (Slider != null)
            {
                Slider.value = Mathf.Clamp01(v);
            }
        }
    }
}
