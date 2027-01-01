using System;
using NepalTrek.Character;
using NepalTrek.Input;
using NepalTrek.Trekking;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Physics-driven Himalayan adventure motorcycle with raycast suspension, lean steering,
    /// throttle/braking, fuel consumption, parking kickstand, and enter/exit mounting.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MotorcycleController : MonoBehaviour, IInteractable, IRideableVehicle
    {
        [Header("Engine & Handling")]
        [SerializeField] private float maxSpeedKmh = 78f;
        [SerializeField] private float accelerationForce = 24f;
        [SerializeField] private float brakeForce = 32f;
        [SerializeField] private float steerSpeed = 72f;
        [SerializeField] private float maxLeanAngle = 28f;
        [SerializeField] private float suspensionRestLength = 0.65f;
        [SerializeField] private float suspensionStiffness = 38f;
        [SerializeField] private float suspensionDamping = 7.5f;

        [Header("Fuel")]
        [SerializeField] private float maxFuelLiters = 15f;
        [SerializeField] private float fuelBurnPerKm = 0.08f;

        private Rigidbody _rb;
        private MotorcycleVisualBuilder _visuals;
        private MotorcycleAudio _audio;
        private TrekInputReader _input;
        private TrekkerController _rider;
        private float _currentLean;
        private float _wheelSpin;
        private bool _isMounted;
        private bool _isGrounded;
        private HimalayanTerrainGenerator _terrain;
        private bool _journeyLocked;
        private float _nextLimitMessageAt;

        public float FuelLiters { get; private set; }
        public float MaxFuelLiters => maxFuelLiters;
        public float SpeedKmh => _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f;
        public bool IsMounted => _isMounted;

        // IRideableVehicle
        public string VehicleId => "bike";
        public string DisplayName => "HIMALAYAN 450";
        public Transform Transform => transform;
        public bool JourneyLocked => _journeyLocked;

        public string InteractionPrompt => _isMounted ? "Dismount Motorcycle" : $"Ride Himalayan Motorcycle (Fuel: {FuelLiters:0.0}L)";

        public event Action<bool, MotorcycleController> OnMountStateChanged;
        public event Action<string> OnBikeMessage;

        public void Initialize(TrekInputReader input, Color tankColor, HimalayanTerrainGenerator terrain = null)
        {
            _input = input;
            _terrain = terrain;
            FuelLiters = maxFuelLiters;

            _rb = GetComponent<Rigidbody>();
            _rb.mass = 195f;
            _rb.linearDamping = 0.35f;
            _rb.angularDamping = 3.5f;
            _rb.centerOfMass = new Vector3(0f, 0.35f, 0f);
            _rb.constraints = RigidbodyConstraints.FreezeRotationZ;

            var collider = gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.68f, 0.05f);
            collider.size = new Vector3(0.75f, 0.95f, 2.0f);

            var interactTrigger = gameObject.AddComponent<SphereCollider>();
            interactTrigger.isTrigger = true;
            interactTrigger.radius = 2.6f;
            interactTrigger.center = new Vector3(0f, 0.8f, 0f);

            _visuals = gameObject.AddComponent<MotorcycleVisualBuilder>();
            _visuals.BuildVisuals(tankColor);

            _audio = gameObject.AddComponent<MotorcycleAudio>();
            _audio.Initialize();
        }

        /// <summary>Locks the bike during the trek phase. The bike stays parked at the trailhead.</summary>
        public void SetJourneyLocked(bool locked)
        {
            _journeyLocked = locked;
        }

        /// <summary>Stops the bike when it is moved to a new start position.</summary>
        public void ResetPhysics()
        {
            if (_rb == null) return;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        public void Interact(TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            if (_journeyLocked)
            {
                OnBikeMessage?.Invoke("The motorcycle stays parked here. Continue on foot.");
                return;
            }
            if (_isMounted)
            {
                Dismount();
            }
            else
            {
                var trekker = FindFirstObjectByType<TrekkerController>();
                if (trekker != null) Mount(trekker);
            }
        }

        public void Mount(TrekkerController trekker)
        {
            if (_journeyLocked || _isMounted || trekker == null) return;
            _rider = trekker;
            _isMounted = true;

            _rider.SetMovementLocked(true);
            var cc = _rider.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            _rider.transform.SetParent(_visuals.RiderSeatAnchor, false);
            _rider.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            _rider.transform.localRotation = Quaternion.identity;

            if (_audio != null) _audio.SetEngineRunning(true);
            OnMountStateChanged?.Invoke(true, this);
            OnBikeMessage?.Invoke("Mounted Himalayan 450! W/S Throttle & Brake · A/D Steer · E Dismount.");
        }

        public void Dismount()
        {
            if (!_isMounted || _rider == null) return;

            _rider.transform.SetParent(null, true);
            _rider.transform.position = _visuals.DismountPoint.position;
            _rider.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            var cc = _rider.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            _rider.SetMovementLocked(false);

            _rider = null;
            _isMounted = false;

            if (_audio != null) _audio.SetEngineRunning(false);
            OnMountStateChanged?.Invoke(false, this);
            OnBikeMessage?.Invoke("Motorcycle parked on kickstand.");
        }

        public void RefuelFull()
        {
            FuelLiters = maxFuelLiters;
            OnBikeMessage?.Invoke($"Motorcycle refuelled ({FuelLiters:0.0}/{maxFuelLiters:0.0} L).");
        }

        private void Update()
        {
            if (_isMounted && _input != null && _input.InteractPressedThisFrame)
            {
                Dismount();
            }

            if (_visuals == null) return;

            float steerInput = (_isMounted && _input != null) ? _input.MoveInput.x : 0f;
            float speedFactor = Mathf.Clamp01(SpeedKmh / 45f);
            float targetLean = _isMounted ? -steerInput * maxLeanAngle * (0.25f + 0.75f * speedFactor) : -10f; // Kickstand lean when parked
            _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.deltaTime * 6f);

            _visuals.ChassisVisual.localRotation = Quaternion.Euler(0f, 0f, _currentLean);
            if (_visuals.HandlebarPivot != null)
            {
                _visuals.HandlebarPivot.localRotation = Quaternion.Euler(0f, steerInput * 24f, 0f);
            }

            float forwardVel = _rb != null ? Vector3.Dot(_rb.linearVelocity, transform.forward) : 0f;
            _wheelSpin += (forwardVel / 0.38f) * Mathf.Rad2Deg * Time.deltaTime;
            if (_visuals.FrontWheel != null) _visuals.FrontWheel.localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);
            if (_visuals.RearWheel != null) _visuals.RearWheel.localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);

            if (_audio != null)
            {
                float throttle = (_isMounted && _input != null) ? Mathf.Max(0f, _input.MoveInput.y) : 0f;
                _audio.UpdateEngine(SpeedKmh / maxSpeedKmh, throttle);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            ApplySuspension(transform.TransformPoint(new Vector3(0f, 0.55f, 0.85f)), out bool frontHit);
            ApplySuspension(transform.TransformPoint(new Vector3(0f, 0.55f, -0.75f)), out bool rearHit);
            _isGrounded = frontHit || rearHit;

            if (!_isMounted || _input == null || !_isGrounded)
            {
                // Keep parked bike from rolling away
                if (!_isMounted && _isGrounded)
                {
                    _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, Time.fixedDeltaTime * 4f);
                }
                return;
            }

            float throttle = _input.MoveInput.y;
            float steer = _input.MoveInput.x;
            float currentSpeedKmh = SpeedKmh;

            // Road limit: the bike can only ride on the road from Kathmandu to Nayapul Trailhead.
            if (_terrain != null)
            {
                bool posOnRoad = _terrain.IsOnRoad(transform.position.x, transform.position.z);
                bool aheadOnRoad = _terrain.IsOnRoad(transform.position.x + transform.forward.x * 2.2f, transform.position.z + transform.forward.z * 2.2f);
                bool behindOnRoad = _terrain.IsOnRoad(transform.position.x - transform.forward.x * 2.2f, transform.position.z - transform.forward.z * 2.2f);

                if (throttle > 0.05f && !(posOnRoad && aheadOnRoad))
                {
                    throttle = 0f;
                    _rb.linearVelocity = new Vector3(_rb.linearVelocity.x * 0.85f, _rb.linearVelocity.y, _rb.linearVelocity.z * 0.85f);
                    NotifyRoadLimit();
                }
                else if (throttle < -0.05f && !(posOnRoad && behindOnRoad))
                {
                    throttle = 0f;
                    NotifyRoadLimit();
                }
            }

            if (throttle > 0.05f && FuelLiters > 0f && currentSpeedKmh < maxSpeedKmh)
            {
                _rb.AddForce(transform.forward * (throttle * accelerationForce), ForceMode.Acceleration);
                float distKm = (_rb.linearVelocity.magnitude * Time.fixedDeltaTime) / 1000f;
                FuelLiters = Mathf.Max(0f, FuelLiters - distKm * fuelBurnPerKm * 12f);
            }
            else if (throttle < -0.05f)
            {
                float forwardDot = Vector3.Dot(_rb.linearVelocity, transform.forward);
                if (forwardDot > 0.5f)
                {
                    _rb.AddForce(-transform.forward * (Mathf.Abs(throttle) * brakeForce), ForceMode.Acceleration);
                }
                else if (currentSpeedKmh < 12f)
                {
                    _rb.AddForce(transform.forward * (throttle * 8f), ForceMode.Acceleration);
                }
            }

            // Lateral tire grip (prevent sideways sliding)
            Vector3 lateralVel = transform.right * Vector3.Dot(_rb.linearVelocity, transform.right);
            _rb.AddForce(-lateralVel * 6.5f, ForceMode.Acceleration);

            // Speed-modulated steering
            float steerAuthority = Mathf.Clamp01(currentSpeedKmh / 10f);
            float yawStep = steer * steerSpeed * steerAuthority * Time.fixedDeltaTime;
            _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawStep, 0f));
        }

        private void NotifyRoadLimit()
        {
            if (Time.unscaledTime < _nextLimitMessageAt) return;
            _nextLimitMessageAt = Time.unscaledTime + 5f;
            OnBikeMessage?.Invoke("The road ends at Nayapul Trailhead. Park the motorcycle and continue on foot.");
        }

        private void ApplySuspension(Vector3 origin, out bool grounded)
        {
            if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, suspensionRestLength, ~0, QueryTriggerInteraction.Ignore))
            {
                grounded = true;
                float compression = suspensionRestLength - hit.distance;
                float velAlongSpring = Vector3.Dot(_rb.GetPointVelocity(origin), transform.up);
                float springForce = (compression * suspensionStiffness) - (velAlongSpring * suspensionDamping);
                _rb.AddForceAtPosition(transform.up * Mathf.Max(0f, springForce), origin, ForceMode.Acceleration);
            }
            else
            {
                grounded = false;
            }
        }
    }
}
