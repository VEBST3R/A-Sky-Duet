using UnityEngine;

namespace SkyDuet.Obstacles
{
    // Застаріло: функціонал перенесено в CloudSpawner (EnableThunderBand).
    // Цей компонент автоматично вимикається, щоб уникнути дублю спавну.
    [DisallowMultipleComponent]
    public class ThunderCloudSpawner : MonoBehaviour
    {
        private void OnEnable()
        {
            Debug.LogWarning("[ThunderCloudSpawner] Застаріло. Використовуйте CloudSpawner з EnableThunderBand. Компонент буде вимкнено.", this);
            enabled = false;
        }
    }
}
