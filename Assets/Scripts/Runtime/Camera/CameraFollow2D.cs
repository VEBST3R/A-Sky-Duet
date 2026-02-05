using UnityEngine;
using Beebyte.Obfuscator;

namespace SkyDuet.Camera
{
    [DisallowMultipleComponent]
    [DoNotObfuscate]
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f);
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;
        [SerializeField] private bool _lockX = true;
        [SerializeField] private bool _lockY = false;

        private Vector3 _velocity;

        public void SetTarget(Transform t) => _target = t;

        private void LateUpdate()
        {
            if (_target == null) return;

            var desired = _target.position + _offset;

            if (_lockX) desired.x = transform.position.x;
            if (_lockY) desired.y = transform.position.y;

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);
        }
    }
}
