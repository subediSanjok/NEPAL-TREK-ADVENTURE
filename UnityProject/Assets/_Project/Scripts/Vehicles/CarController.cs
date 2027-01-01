using System;
using NepalTrek.Character;
using NepalTrek.Input;
using NepalTrek.Trekking;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Physics-driven Himalayan cab (local jeep / taxi). Same driving rules as the bike:
    /// throttle/brake, steer, fuel, mount/dismount, and it only drives on the road
    /// from Kathmandu to Nayapul Trailhead.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour, IInteractable, IRideableVehicle
    {
        [Header("Engine & Handling")]
        [SerializeField] private float maxSpeedKmh = 62f;
        [SerializeField] private float accelerationForce = 14f;
        [SerializeField] private float brakeForce = 24f;
        [SerializeField] private float steerSpeed = 52f;
        [SerializeField] private float suspensionRestLength = 0.55f;
        [SerializeField] private float suspensionStiffness = 42f;
        [SerializeField] private float suspensionDamping = 8f;

        [Header("Fuel")]
        [SerializeField] private float maxFuelLiters = 30f;
        [SerializeField] private float fuelBurnPerKm = 0.07f;

        private Rigidbody _rb;
        private CarVisualBuilder _visuals;
        private MotorcycleAudio _audio;
        private TrekInputReader _input;
        private TrekkerController _rider;
        private HimalayanTerrainGenerator _terrain;
        private float _wheelSpin;
        private bool _isMounted;
        private bool _isGrounded;
        private bool _journeyLocked;
        private float _nextLimitMessageAt;

        public float FuelLiters { get; private set; }
        public float MaxFuelLiters => maxFuelLiters;
        public float SpeedKmh => _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f;
        public bool IsMounted => _isMounted;

        // IRideableVehicle
        public string VehicleId => "car";
        public string DisplayName => "HIMALAYAN CAB";
        public Transform Transform => transform;
        public bool JourneyLocked => _journeyLocked;

        public string InteractionPrompt => _isMounted ? "Dismount Car" : $"Drive Himalayan Cab (Fuel: {FuelLiters:0.0}L)";

        public event Action<bool, CarController> OnMountStateChanged;
        public event Action<string> OnCarMessage;

        public void Initialize(TrekInputReader input, Color bodyColor, HimalayanTerrainGenerator terrain = null)
        {
            _input = input;
            _terrain = terrain;
            FuelLiters = maxFuelLiters;

            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1400f;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 3f;
            _rb.centerOfMass = new Vector3(0f, 0.45f, 0f);
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            var collider = gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.size = new Vector3(1.9f, 1.3f, 4.0f);

            var interactTrigger = gameObject.AddComponent<SphereCollider>();
            interactTrigger.isTrigger = true;
            interactTrigger.radius = 3.2f;
            interactTrigger.center = new Vector3(0f, 1.0f, 0f);

            _visuals = gameObject.AddComponent<CarVisualBuilder>();
            _visuals.BuildVisuals(bodyColor);

            _audio = gameObject.AddComponent<MotorcycleAudio>();
            _audio.Initialize();
        }

        /// <summary>Locks the car during the trek phase. The car stays parked at the trailhead.</summary>
        public void SetJourneyLocked(bool locked)
        {
            _journeyLocked = locked;
        }

        /// <summary>Stops the car when it is moved to a new start position.</summary>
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
                OnCarMessage?.Invoke("The cab stays parked here. Continue on foot.");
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
            _rider.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            _rider.transform.localRotation = Quaternion.identity;

            if (_audio != null) _audio.SetEngineRunning(true);
            OnMountStateChanged?.Invoke(true, this);
            OnCarMessage?.Invoke("Mounted the Himalayan Cab! W/S Throttle & Brake · A/D Steer · E Dismount.");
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
            OnCarMessage?.Invoke("Cab parked at the roadside.");
        }

        private void Update()
        {
            if (_isMounted && _input != null && _input.InteractPressedThisFrame)
            {
                Dismount();
            }

            if (_visuals == null) return;

            float steerInput = (_isMounted && _input != null) ? _input.MoveInput.x : 0f;
            float forwardVel = _rb != null ? Vector3.Dot(_rb.linearVelocity, transform.forward) : 0f;
            _wheelSpin += (forwardVel / 0.42f) * Mathf.Rad2Deg * Time.deltaTime;

            Transform[] wheels = { _visuals.FrontLeftWheel, _visuals.FrontRightWheel, _visuals.RearLeftWheel, _visuals.RearRightWheel };
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                float steerYaw = i < 2 ? steerInput * 24f : 0f;
                wheels[i].localRotation = Quaternion.Euler(_wheelSpin, steerYaw, 0f);
            }

            if (_audio != null)
            {
                float throttle = (_isMounted && _input != null) ? Mathf.Max(0f, _input.MoveInput.y) : 0f;
                _audio.UpdateEngine(SpeedKmh / maxSpeedKmh, throttle);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            bool groundedAny = false;
            ApplySuspension(transform.TransformPoint(new Vector3(-0.85f, 0.55f, 1.28f)), ref groundedAny);
            ApplySuspension(transform.TransformPoint(new Vector3(0.85f, 0.55f, 1.28f)), ref groundedAny);
            ApplySuspension(transform.TransformPoint(new Vector3(-0.85f, 0.55f, -1.28f)), ref groundedAny);
            ApplySuspension(transform.TransformPoint(new Vector3(0.85f, 0.55f, -1.28f)), ref groundedAny);
            _isGrounded = groundedAny;

            if (!_isMounted || _input == null || !_isGrounded)
            {
                if (!_isMounted && _isGrounded)
                {
                    _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, Time.fixedDeltaTime * 4f);
                }
                return;
            }

            float throttle = _input.MoveInput.y;
            float steer = _input.MoveInput.x;
            float currentSpeedKmh = SpeedKmh;

            // Road limit: the cab can only drive on the road from Kathmandu to Nayapul Trailhead.
            if (_terrain != null)
            {
                bool posOnRoad = _terrain.IsOnRoad(transform.position.x, transform.position.z);
                bool aheadOnRoad = _terrain.IsOnRoad(transform.position.x + transform.forward.x * 2.6f, transform.position.z + transform.forward.z * 2.6f);
                bool behindOnRoad = _terrain.IsOnRoad(transform.position.x - transform.forward.x * 2.6f, transform.position.z - transform.forward.z * 2.6f);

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
                else if (currentSpeedKmh < 10f)
                {
                    _rb.AddForce(transform.forward * (throttle * 6f), ForceMode.Acceleration);
                }
            }

            // Lateral tire grip (prevent sideways sliding)
            Vector3 lateralVel = transform.right * Vector3.Dot(_rb.linearVelocity, transform.right);
            _rb.AddForce(-lateralVel * 7f, ForceMode.Acceleration);

            // Speed-modulated steering
            float steerAuthority = Mathf.Clamp01(currentSpeedKmh / 8f);
            float yawStep = steer * steerSpeed * steerAuthority * Time.fixedDeltaTime;
            _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, yawStep, 0f));
        }

        private void NotifyRoadLimit()
        {
            if (Time.unscaledTime < _nextLimitMessageAt) return;
            _nextLimitMessageAt = Time.unscaledTime + 5f;
            OnCarMessage?.Invoke("The road ends at Nayapul Trailhead. Park the cab and continue on foot.");
        }

        private void ApplySuspension(Vector3 origin, ref bool groundedAny)
        {
            if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, suspensionRestLength, ~0, QueryTriggerInteraction.Ignore))
            {
                groundedAny = true;
                float compression = suspensionRestLength - hit.distance;
                float velAlongSpring = Vector3.Dot(_rb.GetPointVelocity(origin), transform.up);
                float springForce = (compression * suspensionStiffness) - (velAlongSpring * suspensionDamping);
                _rb.AddForceAtPosition(transform.up * Mathf.Max(0f, springForce), origin, ForceMode.Acceleration);
            }
        }
    }
}
