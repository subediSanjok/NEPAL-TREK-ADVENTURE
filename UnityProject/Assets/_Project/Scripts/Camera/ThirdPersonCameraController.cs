using NepalTrek.Core;
using NepalTrek.Input;
using UnityEngine;

namespace NepalTrek.CameraSystem
{
    /// <summary>
    /// Smooth third-person orbit camera with mouse/controller look, scroll zoom,
    /// pitch limits, and sphere-cast collision avoidance against terrain and village walls.
    /// </summary>
    public class ThirdPersonCameraController : MonoBehaviour
    {
        [Header("Orbit Settings")]
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.65f, 0f);
        [SerializeField] private float defaultDistance = 5.5f;
        [SerializeField] private float minDistance = 2.4f;
        [SerializeField] private float maxDistance = 12.0f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float zoomSpeed = 2.5f;
        [SerializeField] private float positionSmoothTime = 0.06f;
        [SerializeField] private float collisionRadius = 0.28f;

        private Transform _target;
        private TrekInputReader _input;
        private float _yaw;
        private float _pitch = 18f;
        private float _targetDistance;
        private Vector3 _smoothVelocity;
        private bool _cameraLocked;

        public void Initialize(Transform target, TrekInputReader inputReader, float initialYaw = 0f)
        {
            _target = target;
            _input = inputReader;
            _yaw = initialYaw;
            _targetDistance = defaultDistance;
            SnapToTarget();
        }

        public void SetCameraLocked(bool locked)
        {
            _cameraLocked = locked;
        }

        public void SnapToTarget()
        {
            if (_target == null) return;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = _target.position + pivotOffset;
            transform.position = pivot - (rot * Vector3.forward * _targetDistance);
            transform.LookAt(pivot);
        }

        private void LateUpdate()
        {
            if (_target == null || _input == null) return;

            if (!_cameraLocked)
            {
                float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 0.18f;
                Vector2 look = _input.LookInput;
                _yaw += look.x * sens;
                _pitch = Mathf.Clamp(_pitch - look.y * sens, minPitch, maxPitch);

                if (Mathf.Abs(_input.ZoomInput) > 0.001f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - _input.ZoomInput * zoomSpeed, minDistance, maxDistance);
                }
            }

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = _target.position + pivotOffset;
            Vector3 direction = -(rotation * Vector3.forward);

            float actualDistance = _targetDistance;
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit, _targetDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(_target))
                {
                    actualDistance = Mathf.Clamp(hit.distance - 0.15f, 1.2f, _targetDistance);
                }
            }

            Vector3 desiredPosition = pivot + direction * actualDistance;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _smoothVelocity, positionSmoothTime);
            transform.LookAt(pivot);
        }
    }
}
