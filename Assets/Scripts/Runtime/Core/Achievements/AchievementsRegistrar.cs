using System.Collections.Generic;
using UnityEngine;
using Zenject;

namespace SkyDuet.Core.Achievements
{
    // Drop this on the Achievements menu UI GameObject and assign definitions in the inspector
    public class AchievementsRegistrar : MonoBehaviour
    {
        [SerializeField] private List<AchievementDefinition> _definitions = new();

        [Inject] private AchievementsService _service;

        private void Awake()
        {
            if (_service == null) return;
            if (_definitions != null && _definitions.Count > 0)
            {
                _service.RegisterDefinitions(_definitions);
            }
        }
    }
}
