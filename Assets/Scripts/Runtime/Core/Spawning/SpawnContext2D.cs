using UnityEngine;

namespace SkyDuet.Core
{
    public class SpawnContext2D : MonoBehaviour, ISpawnContext2D
    {
        public SpawnArea2D Area;
        public UnityEngine.Camera Cam;

        private void Awake()
        {
            if (Area == null) Area = GetComponent<SpawnArea2D>();
            if (Cam == null) Cam = UnityEngine.Camera.main;
        }

        public float SampleY()
        {
            return Area != null ? Area.SampleY() : transform.position.y;
        }

        public float LeftEdgeX()
        {
            var cam = Cam != null ? Cam : UnityEngine.Camera.main;
            if (cam == null) return transform.position.x - 10f;
            var z = Mathf.Abs(transform.position.z - cam.transform.position.z);
            return cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, z)).x;
        }

        public float RightEdgeX()
        {
            var cam = Cam != null ? Cam : UnityEngine.Camera.main;
            if (cam == null) return transform.position.x + 10f;
            var z = Mathf.Abs(transform.position.z - cam.transform.position.z);
            return cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, z)).x;
        }

        public UnityEngine.Camera Camera => Cam != null ? Cam : UnityEngine.Camera.main;
    }
}
