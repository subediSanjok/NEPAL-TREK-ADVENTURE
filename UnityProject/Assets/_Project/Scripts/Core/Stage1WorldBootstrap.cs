using NepalTrek.CameraSystem;
using NepalTrek.Character;
using NepalTrek.Input;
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
    /// Bootstraps the first playable Stage 1 scene: Himalayan terrain, Nepal village & trail landmarks,
    /// third-person trekking character, orbit camera, lighting/fog, and in-game HUD.
    /// </summary>
    public class Stage1WorldBootstrap : MonoBehaviour
    {
        private TrekInputReader _input;
        private Stage1HudUI _hud;
        private ThirdPersonCameraController _cameraController;

        private void Start()
        {
            GameManager.EnsureInstance();
            EnsureEventSystem();

            // 1. World Terrain & Nepal Landmarks
            var worldRoot = new GameObject("NepalWorld");
            var terrain = worldRoot.AddComponent<HimalayanTerrainGenerator>();
            terrain.Generate();

            var populator = worldRoot.AddComponent<NepalEnvironmentPopulator>();
            populator.Populate(terrain);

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

            // 4. Third-Person Trekking Character
            var playerGo = new GameObject("PlayerTrekker");
            playerGo.transform.position = terrain.SpawnPosition;
            playerGo.transform.rotation = Quaternion.identity;

            var visuals = playerGo.AddComponent<TrekkerVisualBuilder>();
            visuals.BuildVisuals(new Color(0.85f, 0.30f, 0.18f));

            var animator = playerGo.AddComponent<TrekkerAnimator>();
            animator.Initialize(visuals);

            var controller = playerGo.AddComponent<TrekkerController>();
            controller.Initialize(_input, cam.transform, animator);

            // 5. Third-Person Camera Rig
            _cameraController = cam.gameObject.GetComponent<ThirdPersonCameraController>();
            if (_cameraController == null)
                _cameraController = cam.gameObject.AddComponent<ThirdPersonCameraController>();
            _cameraController.Initialize(playerGo.transform, _input, 0f);

            // 6. Stage 1 HUD
            var hudGo = new GameObject("Stage1HUD");
            _hud = hudGo.AddComponent<Stage1HudUI>();
            _hud.Initialize(controller, terrain, cam.transform);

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
                if (_cameraController != null) _cameraController.SetCameraLocked(_hud.IsPaused);
            }
            else if (_input.CursorTogglePressedThisFrame && !_hud.IsPaused)
            {
                bool shouldLock = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !shouldLock;
            }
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
