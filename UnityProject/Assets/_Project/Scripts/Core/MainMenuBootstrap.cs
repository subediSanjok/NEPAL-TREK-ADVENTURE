using NepalTrek.UI.MainMenu;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.Core
{
    /// <summary>
    /// Bootstraps the Stage 1 Main Menu scene with a live 3D Himalayan mountain vista behind the menu UI.
    /// </summary>
    public class MainMenuBootstrap : MonoBehaviour
    {
        private Camera _vistaCamera;
        private Vector3 _orbitCenter;
        private float _orbitAngle;

        private void Start()
        {
            GameManager.EnsureInstance();

            // Build scenic Himalayan backdrop
            var worldRoot = new GameObject("MenuVistaWorld");
            var terrain = worldRoot.AddComponent<HimalayanTerrainGenerator>();
            terrain.Generate();

            var populator = worldRoot.AddComponent<NepalEnvironmentPopulator>();
            populator.Populate(terrain);

            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("HimalayanSun");
                sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
            }

            _vistaCamera = Camera.main;
            if (_vistaCamera == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _vistaCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            _vistaCamera.farClipPlane = 1200f;

            var atmosphere = worldRoot.AddComponent<DayNightAtmosphere>();
            atmosphere.Initialize(sun, _vistaCamera);

            _orbitCenter = terrain.UpperVillagePosition + Vector3.up * 12f;

            if (FindFirstObjectByType<CinematicMainMenuController>() == null)
            {
                var uiGo = new GameObject("CinematicMainMenuController");
                uiGo.AddComponent<CinematicMainMenuController>();
            }
        }

        private void Update()
        {
            if (_vistaCamera == null) return;
            _orbitAngle += Time.deltaTime * 4.5f;
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(rad) * 85f, 34f, Mathf.Sin(rad) * 85f);
            _vistaCamera.transform.position = _orbitCenter + offset;
            _vistaCamera.transform.LookAt(_orbitCenter);
        }
    }
}
