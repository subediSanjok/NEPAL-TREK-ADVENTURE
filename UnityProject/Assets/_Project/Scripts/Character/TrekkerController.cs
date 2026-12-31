using NepalTrek.Input;
using NepalTrek.Trekking;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.Character
{
    public enum TrekGait
    {
        Idle,
        Walk,
        Run,
        Sprint,
        Airborne
    }

    /// <summary>
    /// Third-person trekking character controller using Unity's CharacterController.
    /// Supports walking, running, sprinting, jumping, smooth camera-relative turning, and mountain slope handling.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class TrekkerController : MonoBehaviour
    {
        [Header("Locomotion Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float runSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 7.8f;
        [SerializeField] private float rotationSmoothTime = 0.12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundedStickForce = -3f;

        private CharacterController _cc;
        private TrekInputReader _input;
        private Transform _cameraTransform;
        private TrekkerAnimator _animator;
        private TrekVitalsSystem _vitals;
        private HimalayanTerrainGenerator _terrain;

        private float _verticalVelocity;
        private float _turnVelocity;
        private bool _walkModeToggled;
        private bool _movementLocked;

        public TrekGait CurrentGait { get; private set; } = TrekGait.Idle;
        public float CurrentHorizontalSpeed { get; private set; }
        public bool IsGrounded => _cc != null && _cc.isGrounded;

        public void Initialize(TrekInputReader inputReader, Transform cameraTransform, TrekkerAnimator animator, TrekVitalsSystem vitals = null, HimalayanTerrainGenerator terrain = null)
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.34f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.slopeLimit = 46f;
            _cc.stepOffset = 0.45f;

            _input = inputReader;
            _cameraTransform = cameraTransform;
            _animator = animator;
            _vitals = vitals;
            _terrain = terrain;
        }

        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
        }

        private void Update()
        {
            if (_cc == null || _input == null) return;

            float dt = Time.deltaTime;

            if (_input.IsWalkTogglePressed && !_movementLocked)
            {
                _walkModeToggled = !_walkModeToggled;
            }

            Vector2 moveInput = _movementLocked ? Vector2.zero : _input.MoveInput;
            bool hasInput = moveInput.sqrMagnitude > 0.01f;

            bool canSprint = _vitals == null || _vitals.CanSprint;
            bool wantsSprint = hasInput && _input.IsSprintHeld && !_walkModeToggled && canSprint;
            float speedMul = _vitals != null ? _vitals.GetMovementSpeedMultiplier() : 1f;
            float targetSpeed = 0f;
            if (hasInput)
            {
                targetSpeed = (wantsSprint ? sprintSpeed : (_walkModeToggled ? walkSpeed : runSpeed)) * speedMul;
            }

            Vector3 horizontalMove = Vector3.zero;
            if (hasInput && _cameraTransform != null)
            {
                float targetAngle = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + _cameraTransform.eulerAngles.y;
                float smoothAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref _turnVelocity, rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                horizontalMove = moveDir.normalized * targetSpeed;
            }

            if (_cc.isGrounded)
            {
                if (_verticalVelocity < 0f) _verticalVelocity = groundedStickForce;

                if (!_movementLocked && _input.JumpPressedThisFrame)
                {
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    if (_vitals != null) _vitals.OnJumpUsed();
                }
            }
            else
            {
                _verticalVelocity += gravity * dt;
            }

            Vector3 velocity = horizontalMove + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * dt);

            CurrentHorizontalSpeed = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude;

            if (!_cc.isGrounded)
                CurrentGait = TrekGait.Airborne;
            else if (CurrentHorizontalSpeed < 0.2f)
                CurrentGait = TrekGait.Idle;
            else if (wantsSprint)
                CurrentGait = TrekGait.Sprint;
            else if (_walkModeToggled)
                CurrentGait = TrekGait.Walk;
            else
                CurrentGait = TrekGait.Run;

            if (_vitals != null)
            {
                float alt = _terrain != null ? _terrain.GetAltitudeMeters(transform.position.y) : 1520f;
                float slopeDeg = 0f;
                if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 1.5f))
                {
                    slopeDeg = Vector3.Angle(hit.normal, Vector3.up);
                }
                bool isMoving = CurrentHorizontalSpeed > 0.25f;
                bool isRunning = CurrentGait == TrekGait.Run;
                _vitals.UpdateVitals(dt, alt, isMoving, wantsSprint, isRunning, slopeDeg);
            }

            if (_animator != null)
            {
                _animator.UpdateLocomotion(CurrentHorizontalSpeed, _cc.isGrounded, wantsSprint, dt);
            }
        }
    }
}
