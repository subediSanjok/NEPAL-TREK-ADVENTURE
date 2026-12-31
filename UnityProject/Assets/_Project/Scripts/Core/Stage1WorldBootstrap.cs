using NepalTrek.CameraSystem;
using NepalTrek.Character;
using NepalTrek.Input;
using NepalTrek.Trekking;
using NepalTrek.UI;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NepalTrek.Core
{
    /// <summary>
    /// Bootstraps the playable Himalayan Valley scene with Stage 1 (world, character, camera)
    /// and Stage 2 (vitals, backpack inventory, interactions, trekking poles, camping, photography).
    /// </summary>
    public class Stage1WorldBootstrap : MonoBehaviour
    {
        private TrekInputReader _input;
        private Stage1HudUI _hud;
        private ThirdPersonCameraController _cameraController;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private CampingSystem _camping;
        private PhotographySystem _photography;
        private TrekkerVisualBuilder _visuals;
        private HimalayanTerrainGenerator _terrain;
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

            // 2. Input Reader
            var inputGo = new GameObject("TrekInput");
            _input = inputGo.AddComponent<TrekInputReader>();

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

            // 6. HUD + Event Notifications
            var hudGo = new GameObject("Stage1HUD");
            _hud = hudGo.AddComponent<Stage1HudUI>();
            _hud.Initialize(controller, _terrain, cam.transform, _vitals, _inventory, detector);

            _vitals.OnStatusMessage += msg => _hud.ShowToast(msg);
            _inventory.OnItemMessage += msg => _hud.ShowToast(msg);
            _camping.OnCampMessage += msg => _hud.ShowToast(msg);
            _photography.OnPhotoCaptured += msg => _hud.ShowToast(msg);
            TrekInteractablePoint.OnWorldInfoMessage += HandleWorldInfoMessage;

            _hud.ShowToast("Welcome to Nepal! Follow the stone trail north toward Ghandruk.", 4.5f);

            // Lock cursor for smooth third-person look on PC/Web
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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
        }

        private void OnDestroy()
        {
            TrekInteractablePoint.OnWorldInfoMessage -= HandleWorldInfoMessage;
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
