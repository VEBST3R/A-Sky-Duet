using UnityEngine;

namespace SkyDuet.Core
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class BoundedCameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector2 _offset = Vector2.zero;

        [Header("Smoothing")]
        [SerializeField] private float _smoothTime = 0.123f;
        private Vector3 _velocity;

        [Header("Vertical Bounds (world Y)")]
        public float MinY = -10f;
        public float MaxY = 10f;

        [Header("Axes")]
        public bool FollowX = false; // by default only vertical follow
        public float FixedX;         // used when FollowX is false
        public bool LockZToInitial = true;
        private float _initialZ;

        private void Awake()
        {
            if (!FollowX)
                FixedX = transform.position.x;
            _initialZ = transform.position.z;
            if (MinY > MaxY)
            {
                float t = MinY; MinY = MaxY; MaxY = t;
            }
        }

        private void LateUpdate()
        {
            Vector3 current = transform.position;
            float smooth = Mathf.Max(0f, _smoothTime);

            if (_target == null)
            {
                // Hold position within bounds even without a target
                float yClamped = Mathf.Clamp(current.y, MinY, MaxY);
                Vector3 desiredFallback = new Vector3(FollowX ? current.x : FixedX, yClamped, LockZToInitial ? _initialZ : current.z);
                transform.position = Vector3.SmoothDamp(current, desiredFallback, ref _velocity, smooth);
                return;
            }

            float desiredY = Mathf.Clamp(_target.position.y + _offset.y, MinY, MaxY);
            float desiredX = FollowX ? _target.position.x + _offset.x : FixedX;
            float desiredZ = LockZToInitial ? _initialZ : current.z;

            Vector3 desired = new Vector3(desiredX, desiredY, desiredZ);
            transform.position = Vector3.SmoothDamp(current, desired, ref _velocity, smooth);
        }

        public void SetTarget(Transform t) => _target = t;

        private void OnValidate()
        {
            if (MaxY < MinY) MaxY = MinY;
        }
    }
}
