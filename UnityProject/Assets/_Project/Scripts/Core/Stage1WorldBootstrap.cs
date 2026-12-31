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
    /// </summary>
    public class Stage1WorldBootstrap : MonoBehaviour
    {
        // Trip places must exist in the server `places` table (see backend/sql/002_postgres_backend.sql).
        private const string TripFromPlace = "Kathmandu (Thamel)";
        private const string TripToPlace = "Ghandruk Village";

        private TrekInputReader _input;
        private PubgStyleHud _hud;
        private NepalBackendClient _backend;
        private bool _mounted;
        private string _tripId;
        private string _tripFrom;
        private float _tripRetryAt;
        private ThirdPersonCameraController _cameraController;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private CampingSystem _camping;
        private PhotographySystem _photography;
        private TrekkerVisualBuilder _visuals;
        private HimalayanTerrainGenerator _terrain;
        private DynamicWeatherSystem _weather;
        private MissionAndProgressionSystem _missions;
        private VoiceChatManager _voice;
        private Transform _playerTransform;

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

            // 6. Stage 3 — Himalayan Adventure Motorcycle & Trailhead Refuel Bay
            MotorcycleController bike = SpawnTrailheadMotorcycle(worldRoot.transform);

            // 7. Stage 4 & 5 — Regional Multiplayer, PlayFab Backend, Voice & Social Managers
            var servicesGo = new GameObject("OnlineServices");
            var networkMgr = servicesGo.AddComponent<RegionalInstanceManager>();
            servicesGo.AddComponent<PlayFabBackendService>();
            _voice = servicesGo.AddComponent<VoiceChatManager>();
            servicesGo.AddComponent<SocialChatManager>();
            // Backend server (backend/ folder): sign in, mission claims, trip rewards, game-config.
            _backend = servicesGo.AddComponent<NepalBackendClient>();

            // 8. Stage 6 & 8 — Dynamic Weather, Nepali NPCs, Missions & Progression
            _weather = worldRoot.AddComponent<DynamicWeatherSystem>();
            _weather.Initialize(playerGo.transform, sun);

            _missions = servicesGo.AddComponent<MissionAndProgressionSystem>();
            _missions.Initialize();
            _missions.BindBackend(_backend, () => _playerTransform != null ? _playerTransform.position : Vector3.zero, () => _mounted);

            SpawnNepalNpcs(worldRoot.transform);

            // 9. HUD & Event Wiring (PUBG-style HUD, skinned by the server game-config)
            var hudGo = new GameObject("PubgStyleHud");
            _hud = hudGo.AddComponent<PubgStyleHud>();
            _hud.Initialize(controller, _terrain, cam.transform, _vitals, _inventory, detector, _missions, _weather, _voice, networkMgr, _backend);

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
            bike.OnBikeMessage += msg => _hud.ShowToast(msg, 4f);
            bike.OnMountStateChanged += (mounted, b) =>
            {
                _mounted = mounted;
                _hud.SetActiveMotorcycle(mounted ? b : null);
                if (_cameraController != null) _cameraController.Initialize(mounted ? b.transform : _playerTransform, _input, _cameraController.transform.eulerAngles.y);
                if (mounted) _missions.CompleteMission("ride_moto");
            };

            TrekInteractablePoint.OnWorldInfoMessage += HandleWorldInfoMessage;
            NepalNpcController.OnNpcDialogue += HandleWorldInfoMessage;

            _hud.ShowToast("Welcome to Nepal! Trek north to Ghandruk or ride the Himalayan 450 motorcycle.", 5f);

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
            bike.Initialize(_input, new Color(0.84f, 0.56f, 0.14f));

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

            // Check Ghandruk Overlook mission arrival
            if (_missions != null && _terrain != null && _playerTransform != null)
            {
                if (Vector3.Distance(_playerTransform.position, _terrain.UpperVillagePosition) < 22f)
                {
                    _missions.CompleteMission("reach_ghandruk");
                }
            }

            // Server trips: trailhead (Kathmandu) <-> Ghandruk. Rewards come from the server.
            UpdateBackendTrip();
        }

        // ---------- backend account and trips ----------

        private void HandleBackendSignedIn(BackendUser user, BackendProfile profile)
        {
            if (user != null && !string.IsNullOrWhiteSpace(user.username) && GameManager.Instance != null)
                GameManager.Instance.PlayerDisplayName = user.username;
            if (_missions != null) _missions.ApplyServerProfile(profile);

            _tripId = null;
            _tripFrom = null;
            _tripRetryAt = 0f;
            if (_hud != null) _hud.ShowToast("Signed in as " + (user != null ? user.username : "Trekker") + ".", 3.5f);
            BeginNextTrip();
        }

        private void HandleBackendSignedOut()
        {
            _tripId = null;
            _tripFrom = null;
            if (_missions != null) _missions.ResetServerSession();
            if (_hud != null) _hud.ShowToast("Signed out. Mission and trip rewards need sign-in.", 4f);
        }

        private void BeginNextTrip()
        {
            if (_backend == null || !_backend.IsSignedIn || _playerTransform == null || _terrain == null) return;

            // Start from the side the player is closer to. Then a round trip is possible.
            float toGhandruk = Vector3.Distance(_playerTransform.position, _terrain.UpperVillagePosition);
            float toTrailhead = Vector3.Distance(_playerTransform.position, _terrain.SpawnPosition);
            string from = toGhandruk < toTrailhead ? TripToPlace : TripFromPlace;

            _tripFrom = from;
            _tripId = null;
            _backend.StartTrip(from, (ok, message, tripId) =>
            {
                if (ok && !string.IsNullOrEmpty(tripId))
                {
                    _tripId = tripId;
                }
                else
                {
                    _tripRetryAt = Time.unscaledTime + 10f;
                    if (_hud != null) _hud.ShowToast("Trip not started: " + message, 3f);
                }
            });
        }

        private void UpdateBackendTrip()
        {
            if (_backend == null || !_backend.IsSignedIn || _terrain == null || _playerTransform == null) return;
            if (Time.unscaledTime < _tripRetryAt) return;
            if (string.IsNullOrEmpty(_tripId))
            {
                BeginNextTrip();
                return;
            }

            string toPlace = null;
            if (_tripFrom == TripFromPlace && Vector3.Distance(_playerTransform.position, _terrain.UpperVillagePosition) < 26f)
                toPlace = TripToPlace;
            else if (_tripFrom == TripToPlace && Vector3.Distance(_playerTransform.position, _terrain.SpawnPosition) < 30f)
                toPlace = TripFromPlace;
            if (toPlace == null) return;

            string tripId = _tripId;
            string vehicle = _mounted ? "bike" : "trek";
            _tripRetryAt = Time.unscaledTime + 4f;
            _backend.CompleteTrip(tripId, toPlace, vehicle, (ok, message, reward) =>
            {
                if (ok && reward != null)
                {
                    if (_missions != null) _missions.ApplyServerProfile(reward.profile);
                    if (_hud != null) _hud.ShowToast("Trip reward: +" + reward.rewardXp + " XP, +NPR " + reward.rewardNpr, 4.5f);
                    if (_tripId == tripId)
                    {
                        _tripId = null;
                        _tripFrom = null;
                    }
                    BeginNextTrip();
                    return;
                }

                // "Trip is too short" is normal right after arriving: try again after a short wait.
                _tripRetryAt = Time.unscaledTime + 8f;
                if (_hud != null && (message == null || message.IndexOf("too short", StringComparison.OrdinalIgnoreCase) < 0))
                    _hud.ShowToast("Trip not saved: " + message, 4f);
            });
        }

        private void OnDestroy()
        {
            TrekInteractablePoint.OnWorldInfoMessage -= HandleWorldInfoMessage;
            NepalNpcController.OnNpcDialogue -= HandleWorldInfoMessage;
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
