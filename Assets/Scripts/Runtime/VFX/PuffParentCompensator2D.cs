using UnityEngine;

namespace SkyDuet.VFX
{
    // Keeps a physics puff moving with a desired world velocity, compensating parent's motion/rotation.
    // Intended for child puffs (parented under a moving/rotating bot).
    public class PuffParentCompensator2D : MonoBehaviour
    {
        [Header("Setup")]
        public Rigidbody2D Body;
        public Transform Parent;
        public Vector2 DesiredWorldVelocity;
        [Tooltip("Fix the X sign of velocity each frame (-1..+1)")] public float LockXSign = 0f; // 0 = disabled

        [Header("Compensation")]
        public bool CompensateLinear = true;
        public bool CompensateAngular = true;
        [Range(0f, 2f)] public float CompensationScale = 1f;
        [Range(0f, 1f)][Tooltip("Blend to target velocity for smoothness")] public float LerpFactor = 0.25f;

        private Vector3 _lastParentPos;
        private float _lastParentAngZ;
        private bool _initialized;

        public void Setup(Transform parent, Vector2 desiredWorldVelocity, float lockXSign = 0f,
                          bool compensateLinear = true, bool compensateAngular = true, float compensationScale = 1f)
        {
            Parent = parent;
            DesiredWorldVelocity = desiredWorldVelocity;
            LockXSign = Mathf.Approximately(lockXSign, 0f) ? 0f : Mathf.Sign(lockXSign);
            CompensateLinear = compensateLinear;
            CompensateAngular = compensateAngular;
            CompensationScale = Mathf.Max(0f, compensationScale);
            if (Body == null) Body = GetComponent<Rigidbody2D>();
            if (Parent != null)
            {
                _lastParentPos = Parent.position;
                _lastParentAngZ = Parent.eulerAngles.z;
                _initialized = true;
            }
        }

        private void Awake()
        {
            if (Body == null) Body = GetComponent<Rigidbody2D>();
            if (Parent != null && !_initialized)
            {
                _lastParentPos = Parent.position;
                _lastParentAngZ = Parent.eulerAngles.z;
                _initialized = true;
            }
        }

        private void FixedUpdate()
        {
            if (Body == null || Parent == null) return;
            float dt = Time.fixedDeltaTime;
            if (dt <= 0f) return;

            // Parent linear velocity
            Vector3 pNow = Parent.position;
            Vector2 vParentLin = (Vector2)((pNow - _lastParentPos) / dt);
            _lastParentPos = pNow;
            // Parent angular velocity (deg/s)
            float angNow = Parent.eulerAngles.z;
            float dAng = Mathf.DeltaAngle(_lastParentAngZ, angNow);
            float wDeg = dAng / dt; _lastParentAngZ = angNow;
            float wRad = wDeg * Mathf.Deg2Rad;
            // Angular velocity at puff position relative to parent
            Vector2 r = (Vector2)(transform.position - Parent.position);
            Vector2 vParentAng = new Vector2(-wRad * r.y, wRad * r.x);

            Vector2 comp = Vector2.zero;
            if (CompensateLinear) comp += vParentLin;
            if (CompensateAngular) comp += vParentAng;
            comp *= CompensationScale;

            Vector2 target = DesiredWorldVelocity - comp;
            if (!Mathf.Approximately(LockXSign, 0f))
            {
                target.x = Mathf.Abs(target.x) * Mathf.Sign(LockXSign);
            }
            // Smooth assignment for stability
            var v = Body.linearVelocity;
            Body.linearVelocity = Vector2.Lerp(v, target, Mathf.Clamp01(LerpFactor));
        }
    }
}
