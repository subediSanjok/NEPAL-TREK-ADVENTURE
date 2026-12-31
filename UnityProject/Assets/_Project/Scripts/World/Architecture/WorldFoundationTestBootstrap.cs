using System.Collections.Generic;
using NepalTrek.CameraSystem;
using NepalTrek.Character;
using NepalTrek.Core;
using NepalTrek.Input;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.World.Architecture
{
    /// <summary>
    /// Simple playable test world scene controller that verifies WorldManager, RegionRegistry,
    /// RegionData boundaries, URP terrain settings, and spawn teleportation.
    /// </summary>
    public class WorldFoundationTestBootstrap : MonoBehaviour
    {
        [Header("Optional Pre-Assigned Assets (Auto-Generated in Memory if Empty)")]
        [SerializeField] private RegionRegistry regionRegistry;
        [SerializeField] private WorldTerrainSettings terrainSettings;

        private WorldManager _worldManager;
        private HimalayanTerrainGenerator _terrain;
        private TrekkerController _trekker;
        private TrekInputReader _input;
        private Text _debugHudText;

        private void Start()
        {
            GameManager.EnsureInstance();

            // 1. Terrain Settings & Test Terrain
            if (terrainSettings == null)
            {
                terrainSettings = ScriptableObject.CreateInstance<WorldTerrainSettings>();
            }

            var worldRoot = new GameObject("TestWorldEnvironment");
            _terrain = worldRoot.AddComponent<HimalayanTerrainGenerator>();
            _terrain.Generate();
            terrainSettings.ApplyToTerrain(_terrain.GeneratedTerrain);

            // 2. Build a 2-Region Test Registry if none was assigned in the Inspector
            if (regionRegistry == null)
            {
                regionRegistry = BuildRuntimeTestRegistry();
            }

            // 3. Player, Input & Camera
            var inputGo = new GameObject("TestInput");
            _input = inputGo.AddComponent<TrekInputReader>();

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.farClipPlane = 1200f;

            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("SunLight");
                sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
            }
            var atmo = worldRoot.AddComponent<DayNightAtmosphere>();
            atmo.Initialize(sun, cam);

            var playerGo = new GameObject("WorldTestPlayer");
            playerGo.transform.position = _terrain.SpawnPosition;
            var visuals = playerGo.AddComponent<TrekkerVisualBuilder>();
            visuals.BuildVisuals(new Color(0.20f, 0.56f, 0.85f));
            var anim = playerGo.AddComponent<TrekkerAnimator>();
            anim.Initialize(visuals);
            _trekker = playerGo.AddComponent<TrekkerController>();
            _trekker.Initialize(_input, cam.transform, anim);

            var camRig = cam.gameObject.GetComponent<ThirdPersonCameraController>() ?? cam.gameObject.AddComponent<ThirdPersonCameraController>();
            camRig.Initialize(playerGo.transform, _input, 0f);

            // 4. WorldManager
            var wmGo = new GameObject("WorldManager");
            _worldManager = wmGo.AddComponent<WorldManager>();
            _worldManager.OnActiveRegionChanged += (prev, next) =>
            {
                string fromName = prev != null ? prev.DisplayName : "Wilderness";
                string toName = next != null ? next.DisplayName : "Wilderness";
                Debug.Log($"[WorldFoundationTest] Region transition: {fromName} -> {toName}");
            };
            _worldManager.Initialize(regionRegistry, terrainSettings, playerGo.transform);

            BuildDebugHud();

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (_input != null && _worldManager != null && _trekker != null)
            {
                if (_input.QuickSlotPressed == 1) TeleportToRegionSpawn("test_valley_south", "south_trailhead");
                else if (_input.QuickSlotPressed == 2) TeleportToRegionSpawn("test_ridge_north", "north_overlook");

                if (_input.CursorTogglePressedThisFrame)
                {
                    bool lockCursor = Cursor.lockState != CursorLockMode.Locked;
                    Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
                    Cursor.visible = !lockCursor;
                }
            }

            UpdateDebugHud();
        }

        private void TeleportToRegionSpawn(string regionId, string spawnId)
        {
            if (!_worldManager.TryGetSpawnTransform(regionId, spawnId, out Vector3 pos, out Quaternion rot)) return;
            if (_terrain != null) pos.y = _terrain.SampleGroundHeight(pos.x, pos.z) + 0.25f;

            var cc = _trekker.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _trekker.transform.SetPositionAndRotation(pos, rot);
            if (cc != null) cc.enabled = true;

            _worldManager.ForceRefreshStreaming();
        }

        private RegionRegistry BuildRuntimeTestRegistry()
        {
            var reg = ScriptableObject.CreateInstance<RegionRegistry>();

            var south = ScriptableObject.CreateInstance<RegionData>();
            south.Configure(
                "test_valley_south",
                "Test Valley South (Foothills)",
                new Bounds(new Vector3(300f, 80f, 150f), new Vector3(600f, 260f, 300f)),
                new List<string>(),
                new List<string> { "test_ridge_north" },
                new List<RegionSpawnPoint>
                {
                    new RegionSpawnPoint { spawnId = "south_trailhead", displayName = "South Trailhead", worldPosition = _terrain.SpawnPosition, yawDegrees = 0f, isDefaultSpawn = true }
                },
                RegionStreamingSettings.Default,
                "Lower test region for verifying RegionRegistry and WorldManager transitions."
            );

            var north = ScriptableObject.CreateInstance<RegionData>();
            north.Configure(
                "test_ridge_north",
                "Test Ridge North (Highland)",
                new Bounds(new Vector3(300f, 80f, 450f), new Vector3(600f, 260f, 300f)),
                new List<string>(),
                new List<string> { "test_valley_south" },
                new List<RegionSpawnPoint>
                {
                    new RegionSpawnPoint { spawnId = "north_overlook", displayName = "North Overlook", worldPosition = _terrain.UpperVillagePosition, yawDegrees = 180f, isDefaultSpawn = true }
                },
                RegionStreamingSettings.Default,
                "Upper test region connected to Test Valley South."
            );

            reg.RegisterRegion(south);
            reg.RegisterRegion(north);
            return reg;
        }

        private void BuildDebugHud()
        {
            var canvasGo = new GameObject("WorldDebugHudCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var panelGo = new GameObject("DebugPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var img = panelGo.AddComponent<Image>();
            img.color = new Color(0.05f, 0.08f, 0.13f, 0.80f);
            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, -20f);
            rt.sizeDelta = new Vector2(540f, 210f);

            var txtGo = new GameObject("DebugText");
            txtGo.transform.SetParent(panelGo.transform, false);
            _debugHudText = txtGo.AddComponent<Text>();
            _debugHudText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _debugHudText.fontSize = 18;
            _debugHudText.color = Color.white;
            _debugHudText.alignment = TextAnchor.UpperLeft;
            RectTransform trt = _debugHudText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 14f);
            trt.offsetMax = new Vector2(-16f, -14f);
        }

        private void UpdateDebugHud()
        {
            if (_debugHudText == null || _worldManager == null || _trekker == null) return;

            RegionData active = _worldManager.ActiveRegion;
            string activeLabel = active != null ? $"{active.DisplayName} ({active.RegionId})" : "Outside Registered Bounds";
            Vector3 p = _trekker.transform.position;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("WORLD FOUNDATION TEST SCENE");
            sb.AppendLine($"Active Region: {activeLabel}");
            sb.AppendLine($"Position: ({p.x:0.0}, {p.y:0.0}, {p.z:0.0})");
            sb.AppendLine("Registered Regions:");
            for (int i = 0; i < _worldManager.Registry.AllRegions.Count; i++)
            {
                RegionData r = _worldManager.Registry.AllRegions[i];
                sb.AppendLine($"  • {r.RegionId}: {_worldManager.GetRegionState(r.RegionId)} (dist {r.DistanceToBoundsXZ(p):0}m)");
            }
            sb.AppendLine("[1] South Spawn · [2] North Spawn · [Tab] Cursor");
            _debugHudText.text = sb.ToString();
        }
    }
}
