#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NepalTrek.World.Architecture;
using NepalTrek.World.Routes;
using NepalTrek.World.Streaming;
using NepalTrek.World.TerrainGen;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Creates a two-region connected streaming test (Region_PokharaLakeside <-> Region_AnnapurnaFoothills)
    /// with seamless neighboring terrain tiles and a cross-border road/trail ready for walk/ride verification in Unity 6.
    /// </summary>
    public static class TwoRegionStreamingTestTool
    {
        private const string WorldRoot = "Assets/_Project/World";
        private const string DataDir = WorldRoot + "/Data";
        private const string ScenesDir = WorldRoot + "/Scenes";
        private const string RegionADir = WorldRoot + "/Regions/PokharaLakeside";
        private const string RegionBDir = WorldRoot + "/Regions/AnnapurnaFoothills";

        private const string MasterTestScene = ScenesDir + "/TwoRegionStreamingTest.unity";
        private const string RegionAScene = RegionADir + "/PokharaLakeside_Tile00.unity";
        private const string RegionBScene = RegionBDir + "/AnnapurnaFoothills_Tile01.unity";

        [MenuItem("Nepal Trek Adventure/World Foundation/Create Two-Region Connected Streaming Test")]
        public static void CreateTwoRegionTest()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(ScenesDir);
            Directory.CreateDirectory(RegionADir);
            Directory.CreateDirectory(RegionBDir);
            AssetDatabase.Refresh();

            var profile = AssetDatabase.LoadAssetAtPath<HimalayanTerrainProfile>(DataDir + "/HimalayanTerrainProfile_TwoRegion.asset");
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<HimalayanTerrainProfile>();
                profile.tileSizeMeters = 512f;
                AssetDatabase.CreateAsset(profile, DataDir + "/HimalayanTerrainProfile_TwoRegion.asset");
            }

            TerrainLayer[] layers = HimalayanHeightfieldSampler.CreateFiveBiomeLayers();

            // 1. Sub-Scene A: PokharaLakeside (Tile 0,0 -> X: 0..512, Z: 0..512)
            var sceneA = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootA = new GameObject("RegionA_PokharaLakeside");
            HimalayanHeightfieldSampler.GenerateTile(profile, 0, 0, rootA.transform, layers);
            EditorSceneManager.SaveScene(sceneA, RegionAScene);

            // 2. Sub-Scene B: AnnapurnaFoothills (Tile 0,1 -> X: 0..512, Z: 512..1024)
            var sceneB = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootB = new GameObject("RegionB_AnnapurnaFoothills");
            HimalayanHeightfieldSampler.GenerateTile(profile, 0, 1, rootB.transform, layers);
            EditorSceneManager.SaveScene(sceneB, RegionBScene);

            // 3. RegionData Assets + Registry
            var regA = CreateRegionAsset(DataDir + "/Region_PokharaLakeside.asset", "pokhara_lakeside", "Pokhara Lakeside (Test Region A)",
                new Bounds(new Vector3(256f, 140f, 256f), new Vector3(512f, 320f, 512f)),
                new List<string> { "PokharaLakeside_Tile00" }, new List<string> { "annapurna_foothills" },
                new Vector3(256f, 40f, 440f));

            var regB = CreateRegionAsset(DataDir + "/Region_AnnapurnaFoothills.asset", "annapurna_foothills", "Annapurna Foothills (Test Region B)",
                new Bounds(new Vector3(256f, 140f, 768f), new Vector3(512f, 320f, 512f)),
                new List<string> { "AnnapurnaFoothills_Tile01" }, new List<string> { "pokhara_lakeside" },
                new Vector3(256f, 55f, 580f));

            var registry = ScriptableObject.CreateInstance<RegionRegistry>();
            registry.RegisterRegion(regA);
            registry.RegisterRegion(regB);
            AssetDatabase.CreateAsset(registry, DataDir + "/RegionRegistry_TwoRegionTest.asset");

            // 4. Master Test Scene with WorldStreamingController & Cross-Border Road
            var master = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var ctrlGo = new GameObject("WorldStreamingController");
            ctrlGo.AddComponent<WorldStreamingController>();

            var roadGo = new GameObject("CrossBorder_MountainRoad");
            var spline = roadGo.AddComponent<TerrainRouteSpline>();
            spline.category = RouteCategory.PavedMountainRoad;
            spline.ApplyCategoryDefaults();
            spline.controlPoints = new List<Vector3>
            {
                new Vector3(256f, 35f, 400f),
                new Vector3(256f, 42f, 512f), // Exact region boundary
                new Vector3(256f, 52f, 640f)
            };

            EditorSceneManager.SaveScene(master, MasterTestScene);

            // Register all 3 scenes in Build Settings
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            AddUniqueScene(scenes, MasterTestScene);
            AddUniqueScene(scenes, RegionAScene);
            AddUniqueScene(scenes, RegionBScene);
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TwoRegionStreamingTestTool] Created TwoRegionStreamingTest.unity with connected PokharaLakeside & AnnapurnaFoothills tiles.");
        }

        private static RegionData CreateRegionAsset(string path, string id, string name, Bounds bounds, List<string> scenes, List<string> neighbors, Vector3 spawn)
        {
            var r = ScriptableObject.CreateInstance<RegionData>();
            r.Configure(id, name, bounds, scenes, neighbors,
                new List<RegionSpawnPoint> { new RegionSpawnPoint { spawnId = "default", displayName = name, worldPosition = spawn, yawDegrees = 0f, isDefaultSpawn = true } },
                RegionStreamingSettings.Default);
            AssetDatabase.CreateAsset(r, path);
            return r;
        }

        private static void AddUniqueScene(List<EditorBuildSettingsScene> list, string path)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
        }
    }
}
#endif
