#if UNITY_EDITOR
using System.IO;
using NepalTrek.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// One-click Unity 6 Editor setup tool that configures the Universal Render Pipeline (URP),
    /// creates MainMenu.unity and Stage1_HimalayanValley.unity, and registers them in Build Settings.
    /// </summary>
    public static class NepalStage1SetupTool
    {
        private const string UrpFolder = "Assets/_Project/Settings/URP";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
        private const string Stage1ValleyPath = ScenesFolder + "/Stage1_HimalayanValley.unity";

        [MenuItem("Nepal Trek Adventure/Setup Stage 1 (URP + Build Scenes)")]
        public static void SetupStage1()
        {
            EnsureFolders();
            ConfigureUrpPipeline();
            BuildScenes();
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(MainMenuPath);
            Debug.Log("[Nepal Trek Adventure] Stage 1 setup complete! Press Play to test MainMenu -> Stage1_HimalayanValley.");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(UrpFolder);
            Directory.CreateDirectory(ScenesFolder);
            AssetDatabase.Refresh();
        }

        private static void ConfigureUrpPipeline()
        {
            string assetPath = UrpFolder + "/NepalURP_Asset.asset";
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (existing == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "NepalURP_Renderer";
                AssetDatabase.CreateAsset(rendererData, UrpFolder + "/NepalURP_Renderer.asset");

                existing = UniversalRenderPipelineAsset.Create(rendererData);
                existing.name = "NepalURP_Asset";
                existing.shadowDistance = 120f;
                existing.shadowCascadeCount = 2;
                existing.msaaSampleCount = 2;
                existing.supportsHDR = true;
                existing.useSRPBatcher = true;

                AssetDatabase.CreateAsset(existing, assetPath);
            }

            GraphicsSettings.defaultRenderPipeline = existing;
            QualitySettings.renderPipeline = existing;
        }

        private static void BuildScenes()
        {
            // 1. MainMenu.unity
            var menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var menuBoot = new GameObject("MainMenuBootstrap");
            menuBoot.AddComponent<MainMenuBootstrap>();
            EditorSceneManager.SaveScene(menuScene, MainMenuPath);

            // 2. Stage1_HimalayanValley.unity
            var valleyScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var valleyBoot = new GameObject("Stage1WorldBootstrap");
            valleyBoot.AddComponent<Stage1WorldBootstrap>();
            EditorSceneManager.SaveScene(valleyScene, Stage1ValleyPath);
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(Stage1ValleyPath, true)
            };
        }
    }
}
#endif
