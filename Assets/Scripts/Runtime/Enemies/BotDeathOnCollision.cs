using UnityEngine;

namespace SkyDuet.Enemies
{
    // Despawns the bot when it collides with configured targets (e.g., mountains)
    [RequireComponent(typeof(Collider2D))]
    public class BotDeathOnCollision : MonoBehaviour
    {
        [Header("Filters")]
        [Tooltip("If true, despawn on ANY collision/trigger enter (except ignored tags)")]
        public bool KillOnAnyCollision = false;
        [Tooltip("If true, despawn when touching mountains (by tag 'Mountain' or MountainMover component)")]
        public bool KillOnMountain = true;
        [Tooltip("Additional tags that will kill this bot on contact")]
        public string[] KillOnTags = new string[0];
        [Tooltip("If set (non-zero), any collider on these layers will kill the bot")]
        public LayerMask KillOnLayers = 0;

        [Header("Player Ignore")]
        [Tooltip("Ignore collisions with Player tag so GameOver handler can process it")]
        public bool IgnorePlayerTag = true;
        public string PlayerTag = "Player";

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ShouldKill(other.gameObject))
            {
                SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var other = collision.collider != null ? collision.collider.gameObject : null;
            if (other != null && ShouldKill(other))
            {
                SkyDuet.Core.Parallax.PoolUtility.Despawn(gameObject);
            }
        }

        private bool ShouldKill(GameObject other)
        {
            if (other == null) return false;
            if (IgnorePlayerTag && other.CompareTag(PlayerTag)) return false;

            if (KillOnAnyCollision) return true;

            // Layers
            if (KillOnLayers.value != 0)
            {
                int mask = 1 << other.layer;
                if ((KillOnLayers.value & mask) != 0) return true;
            }

            // Mountains by component or tag
            if (KillOnMountain)
            {
                if (other.GetComponentInParent<SkyDuet.Obstacles.MountainMover>() != null) return true;
                if (other.CompareTag("Mountain")) return true;
            }

            // Tags list
            if (KillOnTags != null)
            {
                for (int i = 0; i < KillOnTags.Length; i++)
                {
                    var tag = KillOnTags[i];
                    if (!string.IsNullOrEmpty(tag) && other.CompareTag(tag)) return true;
                }
            }

            return false;
        }
    }
}
