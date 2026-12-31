#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NepalTrek.World.Architecture;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Unity Editor setup tool for the Open-World Technical Foundation:
    /// creates WorldTerrainSettings, RegionRegistry, two sample RegionData assets,
    /// configures URP terrain/shadow defaults, and generates WorldFoundationTest.unity.
    /// </summary>
    public static class WorldFoundationSetupTool
    {
        private const string WorldRoot = "Assets/_Project/World";
        private const string DataFolder = WorldRoot + "/Data";
        private const string ScenesFolder = WorldRoot + "/Scenes";
        private const string RegionsFolder = WorldRoot + "/Regions";
        private const string UrpFolder = "Assets/_Project/Settings/URP";

        private const string TestScenePath = ScenesFolder + "/WorldFoundationTest.unity";
        private const string SubScenePath = RegionsFolder + "/TestValleySouth/TestValleySouth_Terrain.unity";

        [MenuItem("Nepal Trek Adventure/World Foundation/Setup URP, Terrain Settings & Test World Scene")]
        public static void SetupWorldFoundation()
        {
            EnsureFolders();
            WorldTerrainSettings terrainSettings = CreateOrLoadTerrainSettings();
            ConfigureUrpFromSettings(terrainSettings);
            CreateSampleSubScene();
            RegionRegistry registry = CreateOrLoadTestRegistry();
            CreateTestWorldScene(registry, terrainSettings);
            AddScenesToBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(TestScenePath);
            Debug.Log("[WorldFoundationSetupTool] World foundation assets and WorldFoundationTest.unity are ready! Press Play to test region detection and streaming.");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(DataFolder);
            Directory.CreateDirectory(ScenesFolder);
            Directory.CreateDirectory(RegionsFolder + "/TestValleySouth");
            Directory.CreateDirectory(UrpFolder);
            AssetDatabase.Refresh();
        }

        private static WorldTerrainSettings CreateOrLoadTerrainSettings()
        {
            string path = DataFolder + "/WorldTerrainSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<WorldTerrainSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<WorldTerrainSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            return settings;
        }

        private static void ConfigureUrpFromSettings(WorldTerrainSettings settings)
        {
            string assetPath = UrpFolder + "/NepalURP_Asset.asset";
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urpAsset == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "NepalURP_Renderer";
                AssetDatabase.CreateAsset(rendererData, UrpFolder + "/NepalURP_Renderer.asset");

                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.name = "NepalURP_Asset";
                AssetDatabase.CreateAsset(urpAsset, assetPath);
            }

            urpAsset.shadowDistance = settings.shadowDistance;
            urpAsset.shadowCascadeCount = settings.shadowCascades;
            urpAsset.msaaSampleCount = settings.msaaSampleCount;
            urpAsset.useSRPBatcher = settings.useSrpBatcher;
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
        }

        private static void CreateSampleSubScene()
        {
            var subScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "TestValleySouth_StreamedMarker";
            marker.transform.position = new Vector3(300f, 35f, 150f);
            marker.transform.localScale = new Vector3(2f, 8f, 2f);
            EditorSceneManager.SaveScene(subScene, SubScenePath);
        }

        private static RegionRegistry CreateOrLoadTestRegistry()
        {
            string southPath = DataFolder + "/Region_TestValleySouth.asset";
            var south = AssetDatabase.LoadAssetAtPath<RegionData>(southPath);
            if (south == null)
            {
                south = ScriptableObject.CreateInstance<RegionData>();
                south.Configure(
                    "test_valley_south",
                    "Test Valley South (Foothills)",
                    new Bounds(new Vector3(300f, 80f, 150f), new Vector3(600f, 260f, 300f)),
                    new List<string> { "TestValleySouth_Terrain" },
                    new List<string> { "test_ridge_north" },
                    new List<RegionSpawnPoint>
                    {
                        new RegionSpawnPoint { spawnId = "south_trailhead", displayName = "South Trailhead", worldPosition = new Vector3(300f, 20f, 75f), yawDegrees = 0f, isDefaultSpawn = true }
                    },
                    RegionStreamingSettings.Default,
                    "Sample lower valley region for validating RegionRegistry and additive scene streaming."
                );
                AssetDatabase.CreateAsset(south, southPath);
            }

            string northPath = DataFolder + "/Region_TestRidgeNorth.asset";
            var north = AssetDatabase.LoadAssetAtPath<RegionData>(northPath);
            if (north == null)
            {
                north = ScriptableObject.CreateInstance<RegionData>();
                north.Configure(
                    "test_ridge_north",
                    "Test Ridge North (Highland)",
                    new Bounds(new Vector3(300f, 80f, 450f), new Vector3(600f, 260f, 300f)),
                    new List<string>(),
                    new List<string> { "test_valley_south" },
                    new List<RegionSpawnPoint>
                    {
                        new RegionSpawnPoint { spawnId = "north_overlook", displayName = "North Overlook", worldPosition = new Vector3(300f, 55f, 430f), yawDegrees = 180f, isDefaultSpawn = true }
                    },
                    RegionStreamingSettings.Default,
                    "Sample highland ridge region neighboring Test Valley South."
                );
                AssetDatabase.CreateAsset(north, northPath);
            }

            string regPath = DataFolder + "/RegionRegistry.asset";
            var registry = AssetDatabase.LoadAssetAtPath<RegionRegistry>(regPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<RegionRegistry>();
                AssetDatabase.CreateAsset(registry, regPath);
            }
            registry.RegisterRegion(south);
            registry.RegisterRegion(north);
            EditorUtility.SetDirty(registry);
            return registry;
        }

        private static void CreateTestWorldScene(RegionRegistry registry, WorldTerrainSettings terrainSettings)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var bootGo = new GameObject("WorldFoundationTestBootstrap");
            var boot = bootGo.AddComponent<WorldFoundationTestBootstrap>();

            var so = new SerializedObject(boot);
            so.FindProperty("regionRegistry").objectReferenceValue = registry;
            so.FindProperty("terrainSettings").objectReferenceValue = terrainSettings;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, TestScenePath);
        }

        private static void AddScenesToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            EnsureSceneInList(list, TestScenePath);
            EnsureSceneInList(list, SubScenePath);
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureSceneInList(List<EditorBuildSettingsScene> list, string path)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == path) return;
            }
            list.Add(new EditorBuildSettingsScene(path, true));
        }
    }
}
#endif
