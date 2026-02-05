using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using Beebyte.Obfuscator;
using UnityEngine.Scripting;

namespace SkyDuet.Core.Achievements
{
    // Attach to a UI element with an Image (trophy) and a Text/ TMP_Text for label
    [DoNotObfuscate]
    [Preserve]
    public class AchievementItemView : MonoBehaviour
    {
        [Header("UI Refs")]
        [SerializeField] private Image _trophyIcon;
        [SerializeField] private TMP_Text _label;

        [Header("Visuals")]
        [SerializeField] private Color _lockedColor = new Color(0.6f, 0.6f, 0.6f, 1f); // gray
        [SerializeField] private Color _unlockedColor = new Color(0.2f, 0.85f, 0.3f, 1f); // green

        [Header("Data")]
        [SerializeField] private AchievementDefinition _definition;

        [Inject(Optional = true)] private AchievementsService _service;

        private void Awake()
        {
            // Auto-wire common refs if not assigned in prefab
            if (_label == null) _label = GetComponentInChildren<TMPro.TMP_Text>(true);
            if (_trophyIcon == null) _trophyIcon = GetComponentInChildren<UnityEngine.UI.Image>(true);
            Refresh();
        }

        private void OnEnable()
        {
            if (_service != null) _service.OnUnlocked += HandleUnlocked;
            Refresh();
        }

        private void OnDisable()
        {
            if (_service != null) _service.OnUnlocked -= HandleUnlocked;
        }

        private void HandleUnlocked(RuntimeAchievement ra)
        {
            if (ra?.Def == null || _definition == null) return;
            if (ra.Def.Id != _definition.Id) return;
            Refresh(ra);
        }

        // Prefer using this method to assign a definition from code
        public void SetDefinition(AchievementDefinition def)
        {
            _definition = def;
            Refresh();
        }

        public void Refresh()
        {
            if (_definition == null)
            {
                ApplyVisual(false);
                SetLabel("Achievement");
                return;
            }

            // Always update label from definition, even if service is missing
            SetLabel(BuildLabel(_definition));

            // Determine unlocked state (default to locked if service is unavailable)
            bool unlocked = false;
            if (_service != null)
            {
                foreach (var a in _service.All)
                {
                    if (a.Def != null && a.Def.Id == _definition.Id)
                    {
                        unlocked = a.Unlocked;
                        break;
                    }
                }
            }
            ApplyVisual(unlocked);
        }

        private void Refresh(RuntimeAchievement ra)
        {
            if (_definition == null) return;
            string label = BuildLabel(_definition);
            SetLabel(label);
            ApplyVisual(ra != null && ra.Unlocked);
        }

        private string BuildLabel(AchievementDefinition def)
        {
            switch (def.Metric)
            {
                case AchievementMetric.TotalScore:
                    return $"Reach {def.Threshold} score";
                case AchievementMetric.TotalDeaths:
                    return $"Die {def.Threshold} times";
                case AchievementMetric.PlanesOwned:
                    return $"Buy {def.Threshold} planes";
                default:
                    return def.Title ?? "Achievement";
            }
        }

        private void ApplyVisual(bool unlocked)
        {
            if (_trophyIcon != null)
            {
                _trophyIcon.color = unlocked ? _unlockedColor : _lockedColor;
            }
        }

        private void SetLabel(string text)
        {
            if (_label == null) return;
            _label.text = text;
            _label.ForceMeshUpdate();

        }
    }
}
