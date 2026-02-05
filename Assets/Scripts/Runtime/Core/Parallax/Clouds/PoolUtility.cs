using UnityEngine;

namespace SkyDuet.Core.Parallax
{
    // Wrapper to use Lean Pool when available, with safe fallback to Instantiate/Destroy.
    public static class PoolUtility
    {
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
        {
#if LEAN_POOL
            return Lean.Pool.LeanPool.Spawn(prefab, position, rotation, parent);
#else
            var go = Object.Instantiate(prefab, position, rotation, parent);
            return go;
#endif
        }

        public static void Despawn(GameObject instance)
        {
#if LEAN_POOL
            Lean.Pool.LeanPool.Despawn(instance);
#else
            Object.Destroy(instance);
#endif
        }
    }
}
