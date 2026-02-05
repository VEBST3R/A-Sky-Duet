using UnityEngine;

namespace SkyDuet.Effects
{
    // Attach to the plane to trigger a tiny camera shake on any contact (collision or trigger)
    public class CameraShakeOnCollision : MonoBehaviour
    {
        [Header("Shake Settings")]
        [Tooltip("Shake duration in seconds")] public float Duration = 0.12f;
        [Tooltip("Shake amplitude (screen-space offset)")] public float Amplitude = 0.18f;
        [Tooltip("Minimal interval between shakes")] public float Cooldown = 0.10f;
        [Tooltip("React to 2D collisions")] public bool ReactOnCollision2D = true;
        [Tooltip("React to 2D triggers")] public bool ReactOnTrigger2D = true;

        private float _cooldown;
        private static UnityEngine.Camera _mainCam;

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.unscaledDeltaTime;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (ReactOnCollision2D) TryShake();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (ReactOnTrigger2D) TryShake();
        }

        private void TryShake()
        {
            if (_cooldown > 0f) return;
            _cooldown = Mathf.Max(0f, Cooldown);
            TinyCameraShake(Duration, Amplitude);
        }

        private void TinyCameraShake(float duration, float amplitude)
        {
            if (_mainCam == null) _mainCam = UnityEngine.Camera.main;
            if (_mainCam == null) return;
            var shaker = _mainCam.GetComponent<MiniCamShaker>();
            if (shaker == null) shaker = _mainCam.gameObject.AddComponent<MiniCamShaker>();
            shaker.Shake(duration, amplitude);
        }

        private class MiniCamShaker : MonoBehaviour
        {
            private float _t;
            private float _dur;
            private float _amp;
            private Vector3 _origin;
            private void OnEnable()
            {
                _origin = transform.localPosition;
            }
            public void Shake(float duration, float amplitude)
            {
                if (_t <= 0f) _origin = transform.localPosition;
                _dur = Mathf.Max(0.01f, duration);
                _amp = Mathf.Max(0f, amplitude);
                _t = _dur;
                enabled = true;
            }
            private void LateUpdate()
            {
                if (_t <= 0f)
                {
                    transform.localPosition = _origin;
                    enabled = false;
                    return;
                }
                _t -= Time.unscaledDeltaTime;
                float k = _t / _dur;
                float ax = (Mathf.PerlinNoise(Time.time * 30f, 0.37f) - 0.5f) * 2f;
                float ay = (Mathf.PerlinNoise(0.13f, Time.time * 30f) - 0.5f) * 2f;
                Vector3 off = new Vector3(ax, ay, 0f) * _amp * k;
                transform.localPosition = _origin + off;
            }
            private void OnDisable()
            {
                transform.localPosition = _origin;
            }
        }
    }
}
