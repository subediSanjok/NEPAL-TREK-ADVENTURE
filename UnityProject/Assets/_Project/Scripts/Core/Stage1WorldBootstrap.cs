using System;
using NepalTrek.CameraSystem;
using NepalTrek.Character;
using NepalTrek.Gameplay;
using NepalTrek.Input;
using NepalTrek.Networking;
using NepalTrek.NPC;
using NepalTrek.Social;
using NepalTrek.Trekking;
using NepalTrek.UI;
using NepalTrek.UI.Screens;
using NepalTrek.Vehicles;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NepalTrek.Core
{
    /// <summary>
    /// Master scene bootstrapper wiring Stages 1–8 cleanly:
    /// Himalayan Terrain & Villages, Trekker & Survival, Motorcycle & Refuelling,
    /// Dynamic Weather, Nepali NPCs, Missions/XP, Networking/Voice Managers, and Mobile/PC HUD.
    ///
    /// One journey has four phases (JourneyPhaseSystem):
    ///   1 Start   : at Kathmandu (Thamel) the player picks a bike, a car, or trek only.
    ///   2 Vehicle : ride the vehicle on the road to Nayapul Trailhead. The road ends there.
    ///   3 Trek    : walk on foot from the trailhead to Ghandruk Village.
    ///   4 Arrival : trip reward from the server, then the next journey (reverse way) starts.
    /// The vehicle never drives past the trailhead: the road limit is enforced here and on the server.
    /// </summary>
    public class Stage1WorldBootstrap : MonoBehaviour
    {
        // Trip places must exist in the server `places` table (see backend/sql/002 and 004).
        private const string TripFromPlace = "Kathmandu (Thamel)";
        private const string TripTrailheadPlace = "Nayapul Trailhead";
        private const string TripToPlace = "Ghandruk Village";

        private const float TrailheadRadius = 18f;
        private const float VillageRadius = 26f;

        private TrekInputReader _input;
        private PubgStyleHud _hud;
        private NepalBackendClient _backend;
        private ThirdPersonCameraController _cameraController;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private CampingSystem _camping;
        private PhotographySystem _photography;
        private TrekkerVisualBuilder _visuals;
        private HimalayanTerrainGenerator _terrain;
        private DynamicWeatherSystem _weather;
        private MissionAndProgressionSystem _missions;
        private JourneyPhaseSystem _journey;
        private VoiceChatManager _voice;
        private Transform _playerTransform;
        private MotorcycleController _bike;
        private CarController _car;

        // Journey state
        private bool _north = true;          // true: Kathmandu -> Ghandruk, false: Ghandruk -> Kathmandu
        private bool _journeySelectShown;
        private float _nextJourneyAt;
        private bool _mounted;

        // Server trip leg state
        private string _legFrom;
        private string _legTo;
        private string _legVehicle;
        private string _legTripId;
        private bool _legEnded;
        private Action _legOnEnd;
        private float _legRetryAt;
        private float _legStartRetryAt;
        private bool _retryComplete;

        private void Start()
        {
            GameManager.EnsureInstance();
            EnsureEventSystem();

            // 1. World Terrain & Nepal Landmarks
            var worldRoot = new GameObject("NepalWorld");
            _terrain = worldRoot.AddComponent<HimalayanTerrainGenerator>();
            _terrain.Generate();

            var populator = worldRoot.AddComponent<NepalEnvironmentPopulator>();
            populator.Populate(_terrain);
            JourneyRoadBuilder.Build(_terrain, worldRoot.transform);

            // 2. Input Reader & Mobile Touch HUD
            var inputGo = new GameObject("TrekInput");
            _input = inputGo.AddComponent<TrekInputReader>();
            var touchHud = inputGo.AddComponent<MobileTouchControlsUI>();
            touchHud.Initialize(_input);

            // 3. Camera & Lighting
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 60f;

            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("HimalayanSun");
                sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
            }

            var atmosphere = worldRoot.AddComponent<DayNightAtmosphere>();
            atmosphere.Initialize(sun, cam);

            // 4. Third-Person Trekking Character + Stage 2 Trekking Systems
            var playerGo = new GameObject("PlayerTrekker");
            playerGo.transform.position = _terrain.SpawnPosition;
            playerGo.transform.rotation = Quaternion.identity;
            _playerTransform = playerGo.transform;

            _visuals = playerGo.AddComponent<TrekkerVisualBuilder>();
            _visuals.BuildVisuals(new Color(0.85f, 0.30f, 0.18f));

            var animator = playerGo.AddComponent<TrekkerAnimator>();
            animator.Initialize(_visuals);

            _vitals = playerGo.AddComponent<TrekVitalsSystem>();
            _inventory = playerGo.AddComponent<BackpackInventory>();
            _inventory.Initialize(_vitals);

            var detector = playerGo.AddComponent<TrekInteractionDetector>();
            detector.Initialize(_input, _vitals, _inventory);

            _camping = playerGo.AddComponent<CampingSystem>();
            _camping.Initialize(_terrain, _inventory);

            _photography = playerGo.AddComponent<PhotographySystem>();

            var controller = playerGo.AddComponent<TrekkerController>();
            controller.Initialize(_input, cam.transform, animator, _vitals, _terrain);

            // 5. Third-Person Camera Rig
            _cameraController = cam.gameObject.GetComponent<ThirdPersonCameraController>();
            if (_cameraController == null)
                _cameraController = cam.gameObject.AddComponent<ThirdPersonCameraController>();
            _cameraController.Initialize(playerGo.transform, _input, 0f);

            // 6. Stage 3 — Journey vehicles (bike + car) and trailhead fuel pump.
            // Both start parked and hidden. The player picks one in the Start phase.
            _bike = SpawnTrailheadMotorcycle(worldRoot.transform);
            _car = SpawnTrailheadCar(worldRoot.transform);
            _bike.gameObject.SetActive(false);
            _car.gameObject.SetActive(false);

            // 7. Stage 4 & 5 — Regional Multiplayer, PlayFab Backend, Voice & Social Managers
            var servicesGo = new GameObject("OnlineServices");
            var networkMgr = servicesGo.AddComponent<RegionalInstanceManager>();
            servicesGo.AddComponent<PlayFabBackendService>();
            _voice = servicesGo.AddComponent<VoiceChatManager>();
            servicesGo.AddComponent<SocialChatManager>();
            // Backend server (backend/ folder): sign in, mission claims, trip rewards, game-config.
            _backend = servicesGo.AddComponent<NepalBackendClient>();
            _journey = servicesGo.AddComponent<JourneyPhaseSystem>();

            // 8. Stage 6 & 8 — Dynamic Weather, Nepali NPCs, Missions & Progression
            _weather = worldRoot.AddComponent<DynamicWeatherSystem>();
            _weather.Initialize(playerGo.transform, sun);

            _missions = servicesGo.AddComponent<MissionAndProgressionSystem>();
            _missions.Initialize();
            _missions.BindBackend(_backend, () => _playerTransform != null ? _playerTransform.position : Vector3.zero, () => _mounted);
            _missions.SetJourneyPhase(JourneyPhaseSystem.PhaseTag(JourneyPhase.Start));

            SpawnNepalNpcs(worldRoot.transform);

            // 9. HUD & Event Wiring (PUBG-style HUD, skinned by the server game-config)
            var hudGo = new GameObject("PubgStyleHud");
            _hud = hudGo.AddComponent<PubgStyleHud>();
            _hud.Initialize(controller, _terrain, cam.transform, _vitals, _inventory, detector, _missions, _weather, _voice, networkMgr, _backend);
            _hud.SetJourney(_journey, NextTargetPosition, NextTargetLabel);
            _hud.OnAccountOverlayClosed += HandleAccountOverlayClosed;
            _journey.OnPhaseChanged += HandleJourneyPhaseChanged;

            // Server-driven UI colours and labels, mission rewards, and account sign-in.
            _backend.OnSignedIn += HandleBackendSignedIn;
            _backend.OnSignedOut += HandleBackendSignedOut;
            _backend.FetchGameCatalog((ok, message, catalog) =>
            {
                if (!ok || catalog == null) return;
                if (_hud != null && catalog.ui != null) _hud.ApplyUiConfig(catalog.ui);
                if (_missions != null) _missions.ApplyServerMissions(catalog.missions);
            });

            _vitals.OnStatusMessage += msg => _hud.ShowToast(msg);
            _inventory.OnItemMessage += msg => _hud.ShowToast(msg);
            _camping.OnCampMessage += msg =>
            {
                _hud.ShowToast(msg);
                if (_camping.HasPitchedTent) _missions.CompleteMission("pitch_camp");
            };
            _photography.OnPhotoCaptured += msg =>
            {
                _hud.ShowToast(msg);
                _missions.CompleteMission("first_photo");
            };
            _weather.OnWeatherChanged += state => _hud.ShowToast($"Himalayan Weather: {state}", 2.5f);
            _missions.OnProgressionMessage += msg => _hud.ShowToast(msg, 4.5f);
            _bike.OnBikeMessage += msg => _hud.ShowToast(msg, 4f);
            _bike.OnMountStateChanged += (mounted, b) => HandleVehicleMountChanged(mounted, b);
            _car.OnCarMessage += msg => _hud.ShowToast(msg, 4f);
            _car.OnMountStateChanged += (mounted, c) => HandleVehicleMountChanged(mounted, c);

            TrekInteractablePoint.OnWorldInfoMessage += HandleWorldInfoMessage;
            NepalNpcController.OnNpcDialogue += HandleWorldInfoMessage;

            _hud.ShowToast("Welcome to Nepal! Choose your journey at Kathmandu (Thamel).", 5f);

            // Sign in when needed. A saved token is restored and the profile comes from the server.
            if (_backend.IsSignedIn)
            {
                _hud.ShowToast("Restoring your trekker profile...", 2.5f);
                _backend.RestoreSession((ok, message) =>
                {
                    if (!ok && _hud != null) _hud.ShowSignIn();
                    else if (ok && _hud != null) _hud.ShowToast(message, 3f);
                });
            }
            else
            {
                _hud.ShowSignIn();
            }

            // The account overlay locks the cursor and movement. Do not lock them here.
            if (!_hud.IsAnyMenuOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private MotorcycleController SpawnTrailheadMotorcycle(Transform parent)
        {
            float bx = _terrain.SpawnPosition.x + 4.5f;
            float bz = _terrain.SpawnPosition.z + 5.0f;
            float by = _terrain.SampleGroundHeight(bx, bz) + 0.35f;

            var bikeGo = new GameObject("Himalayan450_Motorcycle");
            bikeGo.transform.SetParent(parent, false);
            bikeGo.transform.position = new Vector3(bx, by, bz);

            var bike = bikeGo.AddComponent<MotorcycleController>();
            bike.Initialize(_input, new Color(0.84f, 0.56f, 0.14f), _terrain);

            // Trailhead Fuel Pump next to bike
            float fx = bx + 3.2f;
            float fz = bz - 1.5f;
            var pumpGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pumpGo.name = "TrailheadFuelPump";
            pumpGo.transform.SetParent(parent, false);
            pumpGo.transform.position = new Vector3(fx, _terrain.SampleGroundHeight(fx, fz) + 0.85f, fz);
            pumpGo.transform.localScale = new Vector3(0.75f, 1.7f, 0.55f);
            pumpGo.GetComponent<Renderer>().sharedMaterial = MaterialFactory.CreateLit("FuelPumpRed", new Color(0.78f, 0.18f, 0.16f), 0.35f);
            var trigger = pumpGo.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.5f;
            var station = pumpGo.AddComponent<FuelStationInteractable>();
            station.Initialize(bike);

            return bike;
        }

        private CarController SpawnTrailheadCar(Transform parent)
        {
            var carGo = new GameObject("HimalayanCab_Car");
            carGo.transform.SetParent(parent, false);
            carGo.transform.position = _terrain.SpawnPosition + new Vector3(-5.0f, 0.4f, 3.0f);

            var car = carGo.AddComponent<CarController>();
            car.Initialize(_input, new Color(0.20f, 0.42f, 0.62f), _terrain);
            return car;
        }

        private void SpawnNepalNpcs(Transform parent)
        {
            var root = new GameObject("NepalNPCs").transform;
            root.SetParent(parent, false);

            SpawnNpc(root, "Tenzing", NpcRole.SherpaGuide, new Color(0.18f, 0.44f, 0.72f), _terrain.SpawnPosition.x - 4.5f, _terrain.SpawnPosition.z + 7f);
            SpawnNpc(root, "Bikash", NpcRole.MotorcycleMechanic, new Color(0.28f, 0.32f, 0.38f), _terrain.SpawnPosition.x + 8.5f, _terrain.SpawnPosition.z + 3f);
            SpawnNpc(root, "Sita", NpcRole.GearShopkeeper, new Color(0.68f, 0.24f, 0.48f), _terrain.SpawnPosition.x - 7.5f, _terrain.SpawnPosition.z - 2f);
            SpawnNpc(root, "Pemba", NpcRole.TeahouseOwner, new Color(0.72f, 0.48f, 0.18f), _terrain.UpperVillagePosition.x + 4f, _terrain.UpperVillagePosition.z - 4f);
            SpawnNpc(root, "Dawa", NpcRole.MountainRescuer, new Color(0.86f, 0.22f, 0.18f), _terrain.UpperVillagePosition.x - 5f, _terrain.UpperVillagePosition.z + 4f);
        }

        private void SpawnNpc(Transform parent, string name, NpcRole role, Color outfit, float x, float z)
        {
            var go = new GameObject($"NPC_{name}_{role}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, _terrain.SampleGroundHeight(x, z), z);
            var npc = go.AddComponent<NepalNpcController>();
            npc.Initialize(name, role, outfit, _terrain);
        }

        private void Update()
        {
            if (_input == null || _hud == null) return;

            if (_input.PausePressedThisFrame)
            {
                _hud.TogglePause();
                if (_cameraController != null) _cameraController.SetCameraLocked(_hud.IsAnyMenuOpen);
                return;
            }

            if (_input.InventoryPressedThisFrame && !_hud.IsPaused)
            {
                _hud.ToggleInventory();
                if (_cameraController != null) _cameraController.SetCameraLocked(_hud.IsAnyMenuOpen);
                return;
            }

            if (_hud.IsAnyMenuOpen) return;

            if (_input.CursorTogglePressedThisFrame)
            {
                bool shouldLock = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !shouldLock;
            }

            if (_input.PolesTogglePressedThisFrame && _vitals != null && _visuals != null)
            {
                bool next = !_vitals.TrekkingPolesEquipped;
                _vitals.SetTrekkingPolesEquipped(next);
                _visuals.SetTrekkingPolesVisible(next);
            }

            if (_input.CampPressedThisFrame && _camping != null && _playerTransform != null)
            {
                _camping.ToggleCamp(_playerTransform);
            }

            if (_input.PhotoPressedThisFrame && _photography != null && _terrain != null && _playerTransform != null)
            {
                _photography.CapturePhoto(_terrain.GetAltitudeMeters(_playerTransform.position.y));
            }

            if (_input.WeatherCyclePressedThisFrame && _weather != null)
            {
                _weather.CycleWeather();
            }

            if (_voice != null)
            {
                _voice.SetPushToTalkActive(_input.PushToTalkHeld);
            }

            if (_input.QuickSlotPressed > 0 && _inventory != null)
            {
                switch (_input.QuickSlotPressed)
                {
                    case 1: _inventory.UseItem(TrekItemType.WaterBottle); break;
                    case 2: _inventory.UseItem(TrekItemType.DalBhatMeal); break;
                    case 3: _inventory.UseItem(TrekItemType.MasalaTea); break;
                    case 4: _inventory.UseItem(TrekItemType.EnergyBar); break;
                }
            }

            // Journey phases, trailhead / village arrival, server trip legs.
            UpdateJourney();
            UpdateLegRequests();
        }

        // ---------- journey phases ----------

        /// <summary>Opens the journey start overlay when the player is in the Start phase.</summary>
        private void HandleAccountOverlayClosed()
        {
            OpenJourneySelect();
        }

        private void OpenJourneySelect()
        {
            if (_hud == null || _journey == null || _journeySelectShown) return;
            if (_journey.Phase != JourneyPhase.Start) return;
            if (_playerTransform == null || _terrain == null) return;

            _journeySelectShown = true;
            string from = _north ? TripFromPlace : TripToPlace;
            string to = _north ? TripToPlace : TripFromPlace;
            if (_cameraController != null) _cameraController.SetCameraLocked(true);
            _hud.ShowJourneySelect(HandleVehicleChoice, "TRAVEL FROM " + from.ToUpperInvariant() + " TO " + to.ToUpperInvariant());
        }

        /// <summary>The player picked 'bike', 'car' or 'trek' in the journey start overlay.</summary>
        private void HandleVehicleChoice(string vehicleId)
        {
            _journeySelectShown = false;
            if (_journey == null || _terrain == null || _playerTransform == null) return;
            if (string.IsNullOrEmpty(vehicleId)) vehicleId = JourneyPhaseSystem.VehicleBike;
            if (_cameraController != null) _cameraController.SetCameraLocked(false);

            bool byVehicle = vehicleId == JourneyPhaseSystem.VehicleBike || vehicleId == JourneyPhaseSystem.VehicleCar;

            if (_north)
            {
                if (byVehicle)
                {
                    ActivateVehicle(vehicleId, _playerTransform.position);
                    StartLeg(TripFromPlace, TripTrailheadPlace, vehicleId);
                    _journey.BeginVehiclePhase(vehicleId);
                }
                else
                {
                    StartLeg(TripFromPlace, TripToPlace, JourneyPhaseSystem.VehicleNone);
                    _journey.BeginTrekPhase(JourneyPhaseSystem.VehicleNone);
                }
            }
            else
            {
                if (byVehicle)
                {
                    // Going south: walk down to the trailhead first, then drive to Kathmandu.
                    StartLeg(TripToPlace, TripTrailheadPlace, JourneyPhaseSystem.VehicleNone);
                    _journey.BeginTrekPhase(vehicleId);
                }
                else
                {
                    StartLeg(TripToPlace, TripFromPlace, JourneyPhaseSystem.VehicleNone);
                    _journey.BeginTrekPhase(JourneyPhaseSystem.VehicleNone);
                }
            }
        }

        private void HandleJourneyPhaseChanged(JourneyPhase phase)
        {
            if (_missions != null) _missions.SetJourneyPhase(JourneyPhaseSystem.PhaseTag(phase));

            // The vehicle stays parked once the vehicle phase is over.
            bool lockVehicles = phase != JourneyPhase.Vehicle;
            if (_bike != null) _bike.SetJourneyLocked(lockVehicles);
            if (_car != null) _car.SetJourneyLocked(lockVehicles);

            if (_hud == null) return;

            if (phase == JourneyPhase.Vehicle)
            {
                string name = _journey != null && _journey.SelectedVehicleId == JourneyPhaseSystem.VehicleCar ? "HIMALAYAN CAB" : "HIMALAYAN 450";
                _hud.ShowPhaseCard("PHASE 2 OF 4 · VEHICLE", "Ride the " + name + " to Nayapul Trailhead. Press E to mount. The road ends there.", 4.5f);
            }
            else if (phase == JourneyPhase.Trek)
            {
                string where = _north
                    ? "Ghandruk Village"
                    : (_journey != null && _journey.HasVehicle ? "Nayapul Trailhead" : "Kathmandu (Thamel)");
                _hud.ShowPhaseCard("PHASE 3 OF 4 · TREKKING", "Walk on foot to " + where + ". Watch your water, energy and altitude.", 4.5f);
            }
            else if (phase == JourneyPhase.Arrival)
            {
                _nextJourneyAt = Time.unscaledTime + 6f;
                string where = _north ? "Ghandruk Village" : "Kathmandu (Thamel)";
                _hud.ShowPhaseCard("PHASE 4 OF 4 · ARRIVED", "You reached " + where + ". Your trip reward is saved on the server.", 5f);
            }
        }

        private void UpdateJourney()
        {
            if (_journey == null || _playerTransform == null || _terrain == null) return;

            JourneyPhase phase = _journey.Phase;

            if (phase == JourneyPhase.Arrival)
            {
                if (_nextJourneyAt > 0f && Time.unscaledTime >= _nextJourneyAt)
                {
                    _nextJourneyAt = 0f;
                    _north = !_north;
                    _journey.ResetToStart();
                    OpenJourneySelect();
                }
                return;
            }

            // A leg is still being saved on the server. Wait for its answer.
            if (_legEnded) return;

            Vector3 position = _playerTransform.position;

            if (phase == JourneyPhase.Vehicle)
            {
                Vector3 target = _north ? _terrain.TrailheadPosition : _terrain.SpawnPosition;
                if (_mounted || Vector3.Distance(position, target) >= TrailheadRadius) return;

                if (_north)
                {
                    string vehicleId = _journey.SelectedVehicleId;
                    FinishLeg(() =>
                    {
                        if (_journey == null) return;
                        StartLeg(TripTrailheadPlace, TripToPlace, JourneyPhaseSystem.VehicleNone);
                        _journey.BeginTrekPhase(vehicleId);
                    });
                }
                else
                {
                    FinishLeg(() =>
                    {
                        if (_journey == null) return;
                        _journey.CompleteJourney();
                    });
                }
            }
            else if (phase == JourneyPhase.Trek)
            {
                bool hasVehicle = _journey.HasVehicle;
                Vector3 target = _north
                    ? _terrain.UpperVillagePosition
                    : (hasVehicle ? _terrain.TrailheadPosition : _terrain.SpawnPosition);
                float radius = _north ? VillageRadius : (hasVehicle ? TrailheadRadius : 30f);
                if (Vector3.Distance(position, target) >= radius) return;

                if (_north)
                {
                    if (_missions != null) _missions.CompleteMission("reach_ghandruk");
                    FinishLeg(() =>
                    {
                        if (_journey == null) return;
                        _journey.CompleteJourney();
                    });
                }
                else if (hasVehicle)
                {
                    string vehicleId = _journey.SelectedVehicleId;
                    FinishLeg(() =>
                    {
                        if (_journey == null || _terrain == null) return;
                        ActivateVehicle(vehicleId, _terrain.TrailheadPosition);
                        StartLeg(TripTrailheadPlace, TripFromPlace, vehicleId);
                        _journey.BeginVehiclePhase(vehicleId);
                    });
                }
                else
                {
                    FinishLeg(() =>
                    {
                        if (_journey == null) return;
                        _journey.CompleteJourney();
                    });
                }
            }
        }

        /// <summary>Puts the chosen vehicle on the road near the player. The other vehicle stays hidden.</summary>
        private void ActivateVehicle(string vehicleId, Vector3 near)
        {
            if (_terrain == null || _bike == null || _car == null) return;

            _bike.gameObject.SetActive(false);
            _car.gameObject.SetActive(false);

            float zOffset = _north ? 1.5f : -3f;
            float z = Mathf.Clamp(near.z + zOffset, HimalayanTerrainGenerator.RoadStartZ - 2f, HimalayanTerrainGenerator.RoadEndZ - 1f);
            float x = _terrain.GetTrailCenterX(z) + 3.4f;
            float y = _terrain.SampleGroundHeight(x, z) + 0.35f;
            Vector3 pos = new Vector3(x, y, z);

            if (vehicleId == JourneyPhaseSystem.VehicleCar)
            {
                _car.gameObject.SetActive(true);
                _car.transform.position = pos;
                _car.transform.rotation = Quaternion.identity;
                _car.ResetPhysics();
            }
            else
            {
                _bike.gameObject.SetActive(true);
                _bike.transform.position = pos;
                _bike.transform.rotation = Quaternion.identity;
                _bike.ResetPhysics();
            }
        }

        private void HandleVehicleMountChanged(bool mounted, IRideableVehicle vehicle)
        {
            _mounted = mounted;
            _hud.SetActiveVehicle(mounted ? vehicle : null);
            if (mounted && _missions != null) _missions.CompleteMission("ride_moto");
            if (_cameraController != null)
            {
                Transform follow = mounted && vehicle != null ? vehicle.Transform : _playerTransform;
                _cameraController.Initialize(follow, _input, _cameraController.transform.eulerAngles.y);
            }
        }

        /// <summary>Next place the HUD arrow points to.</summary>
        private Vector3 NextTargetPosition()
        {
            if (_journey == null || _terrain == null) return _playerTransform != null ? _playerTransform.position : Vector3.zero;
            switch (_journey.Phase)
            {
                case JourneyPhase.Vehicle:
                    return _north ? _terrain.TrailheadPosition : _terrain.SpawnPosition;
                case JourneyPhase.Trek:
                    if (_north) return _terrain.UpperVillagePosition;
                    return _journey.HasVehicle ? _terrain.TrailheadPosition : _terrain.SpawnPosition;
                default:
                    return _playerTransform != null ? _playerTransform.position : Vector3.zero;
            }
        }

        private string NextTargetLabel()
        {
            if (_journey == null) return string.Empty;
            switch (_journey.Phase)
            {
                case JourneyPhase.Vehicle:
                    return _north ? "NAYAPUL TRAILHEAD" : "KATHMANDU";
                case JourneyPhase.Trek:
                    if (_north) return "GHANDRUK VILLAGE";
                    return _journey.HasVehicle ? "NAYAPUL TRAILHEAD" : "KATHMANDU";
                default:
                    return "GET READY";
            }
        }

        // ---------- backend account and server trip legs ----------

        private void HandleBackendSignedIn(BackendUser user, BackendProfile profile)
        {
            if (user != null && !string.IsNullOrWhiteSpace(user.username) && GameManager.Instance != null)
                GameManager.Instance.PlayerDisplayName = user.username;
            if (_missions != null) _missions.ApplyServerProfile(profile);

            ClearLeg();
            if (_hud != null) _hud.ShowToast("Signed in as " + (user != null ? user.username : "Trekker") + ".", 3.5f);
            OpenJourneySelect();
        }

        private void HandleBackendSignedOut()
        {
            ClearLeg();
            if (_missions != null) _missions.ResetServerSession();
            if (_hud != null) _hud.ShowToast("Signed out. Mission and trip rewards need sign-in.", 4f);
        }

        /// <summary>Starts a server trip for the current leg (from -> to). Safe when signed out.</summary>
        private void StartLeg(string from, string to, string vehicle)
        {
            ClearLeg();
            _legFrom = from;
            _legTo = to;
            _legVehicle = vehicle;

            if (_backend == null || !_backend.IsSignedIn) return;
            RequestTripStart();
        }

        private void RequestTripStart()
        {
            if (_backend == null || !_backend.IsSignedIn || string.IsNullOrEmpty(_legFrom)) return;
            string from = _legFrom;
            _legStartRetryAt = Time.unscaledTime + 10f;
            _backend.StartTrip(from, (ok, message, tripId) =>
            {
                if (this == null) return;
                if (_legFrom != from) return; // the leg changed while the request was running
                if (ok && !string.IsNullOrEmpty(tripId))
                {
                    _legTripId = tripId;
                    _legStartRetryAt = 0f;
                    if (_legEnded) FinishLeg(_legOnEnd);
                }
                else
                {
                    _legStartRetryAt = Time.unscaledTime + 10f;
                    if (_hud != null) _hud.ShowToast("Trip not started: " + message, 3f);
                }
            });
        }

        /// <summary>Ends the current leg: asks the server for the reward, then runs onDone.</summary>
        private void FinishLeg(Action onDone)
        {
            _legOnEnd = onDone;
            _legEnded = true;

            // Offline or no leg: continue without a reward.
            if (_backend == null || !_backend.IsSignedIn || string.IsNullOrEmpty(_legFrom))
            {
                ClearLeg();
                onDone?.Invoke();
                return;
            }

            // The trip start request is still running or will be retried. Its callback calls FinishLeg again.
            if (string.IsNullOrEmpty(_legTripId)) return;

            SendCompleteLeg(_legTripId, _legTo, _legVehicle);
        }

        private void SendCompleteLeg(string tripId, string toPlace, string vehicle)
        {
            _legRetryAt = Time.unscaledTime + 3f; // wait while the request is running
            _backend.CompleteTrip(tripId, toPlace, vehicle, (ok, message, reward) =>
            {
                if (this == null || _legTripId != tripId) return;

                if (ok && reward != null)
                {
                    if (_missions != null) _missions.ApplyServerProfile(reward.profile);
                    if (_hud != null) _hud.ShowToast("Trip reward: +" + reward.rewardXp + " XP, +NPR " + reward.rewardNpr, 4.5f);
                    Action done = _legOnEnd;
                    ClearLeg();
                    done?.Invoke();
                    return;
                }

                // Arrived faster than the server allows. Save the trip after a short wait.
                if (message != null && message.IndexOf("too short", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _retryComplete = true;
                    _legRetryAt = Time.unscaledTime + 4f;
                    return;
                }

                if (_hud != null) _hud.ShowToast("Trip not saved: " + message, 4f);
                Action after = _legOnEnd;
                ClearLeg();
                after?.Invoke();
            });
        }

        private void UpdateLegRequests()
        {
            if (_backend == null || !_backend.IsSignedIn) return;
            float now = Time.unscaledTime;

            // Retry a trip start that failed (for example when the server was still starting).
            if (string.IsNullOrEmpty(_legTripId) && !string.IsNullOrEmpty(_legFrom) && _legStartRetryAt > 0f && now >= _legStartRetryAt)
            {
                RequestTripStart();
            }

            // Retry a completion that was "too short".
            if (_retryComplete && now >= _legRetryAt && !string.IsNullOrEmpty(_legTripId))
            {
                _retryComplete = false;
                SendCompleteLeg(_legTripId, _legTo, _legVehicle);
            }
        }

        private void ClearLeg()
        {
            _legFrom = null;
            _legTo = null;
            _legVehicle = null;
            _legTripId = null;
            _legEnded = false;
            _legOnEnd = null;
            _legRetryAt = 0f;
            _legStartRetryAt = 0f;
            _retryComplete = false;
        }

        private void OnDestroy()
        {
            TrekInteractablePoint.OnWorldInfoMessage -= HandleWorldInfoMessage;
            NepalNpcController.OnNpcDialogue -= HandleWorldInfoMessage;
            if (_legOnEnd != null)
            {
                Action pending = _legOnEnd;
                _legOnEnd = null;
                pending();
            }
            if (_hud != null) _hud.OnAccountOverlayClosed -= HandleAccountOverlayClosed;
            if (_journey != null) _journey.OnPhaseChanged -= HandleJourneyPhaseChanged;
            if (_backend != null)
            {
                _backend.OnSignedIn -= HandleBackendSignedIn;
                _backend.OnSignedOut -= HandleBackendSignedOut;
            }
        }

        private void HandleWorldInfoMessage(string msg)
        {
            if (_hud != null) _hud.ShowToast(msg, 5f);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
