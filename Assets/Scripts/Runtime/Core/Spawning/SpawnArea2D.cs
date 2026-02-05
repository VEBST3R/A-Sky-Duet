using UnityEngine;

namespace SkyDuet.Core
{
    // Defines a vertical spawn band; draws gizmos; provides random Y sampling within bounds.
    [ExecuteAlways]
    public class SpawnArea2D : MonoBehaviour
    {
        [Header("Vertical Bounds (World Y)")]
        public float MinY = -3f;
        public float MaxY = 3f;

        [Header("Gizmo")]
        public Color FillColor = new Color(0f, 1f, 0.3f, 0.1f);
        public Color LineColor = new Color(0f, 1f, 0.3f, 0.9f);
        public bool UseCameraWidth = true;
        public float ExtraWidth = 20f; // used when no camera
        public float LeftPadding = 0f;
        public float RightPadding = 0f;
        public UnityEngine.Camera Cam;

        public float SampleY()
        {
            if (MaxY < MinY) (MinY, MaxY) = (MaxY, MinY);
            return Random.Range(MinY, MaxY);
        }

        private void OnDrawGizmos()
        {
            DrawGizmo(false);
        }

        private void OnDrawGizmosSelected()
        {
            DrawGizmo(true);
        }

        private void DrawGizmo(bool selected)
        {
            var prevColor = Gizmos.color;
            var cam = Cam != null ? Cam : UnityEngine.Camera.main;

            float leftX, rightX;
            if (UseCameraWidth && cam != null)
            {
                var z = Mathf.Abs(transform.position.z - cam.transform.position.z);
                leftX = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, z)).x + LeftPadding;
                rightX = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, z)).x - RightPadding;
            }
            else
            {
                leftX = transform.position.x - ExtraWidth * 0.5f;
                rightX = transform.position.x + ExtraWidth * 0.5f;
            }

            float minY = Mathf.Min(MinY, MaxY);
            float maxY = Mathf.Max(MinY, MaxY);
            var size = new Vector3(rightX - leftX, maxY - minY, 0f);
            var center = new Vector3((leftX + rightX) * 0.5f, (minY + maxY) * 0.5f, transform.position.z);

            // Fill
            Gizmos.color = FillColor;
            Gizmos.DrawCube(center, size);
            // Outline
            Gizmos.color = LineColor;
            Gizmos.DrawWireCube(center, size);

            Gizmos.color = prevColor;
        }
    }
}
