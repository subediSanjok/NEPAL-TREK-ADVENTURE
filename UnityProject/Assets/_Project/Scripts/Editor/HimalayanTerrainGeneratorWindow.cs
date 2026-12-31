#if UNITY_EDITOR
using System.IO;
using NepalTrek.World.TerrainGen;
using UnityEditor;
using UnityEngine;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Unity Editor window for previewing, generating, and regenerating multi-tile procedural Himalayan terrain
    /// with seamless neighbor stitching and non-destructive manual sculpting support.
    /// </summary>
    public class HimalayanTerrainGeneratorWindow : EditorWindow
    {
        private HimalayanTerrainProfile _profile;
        private int _tilesX = 2;
        private int _tilesZ = 2;
        private Texture2D _previewTex;

        [MenuItem("Nepal Trek Adventure/World Tools/Procedural Himalayan Terrain Generator")]
        public static void OpenWindow()
        {
            GetWindow<HimalayanTerrainGeneratorWindow>("Himalayan Terrain Gen");
        }

        private void OnGUI()
        {
            GUILayout.Label("Procedural Himalayan Terrain Generator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Configure seed, ridges, erosion, valley rivers, lakes, and village plateaus. Manual Unity Terrain sculpting is preserved until you explicitly click Generate/Regenerate.", MessageType.Info);

            _profile = (HimalayanTerrainProfile)EditorGUILayout.ObjectField("Terrain Profile", _profile, typeof(HimalayanTerrainProfile), false);

            if (_profile == null)
            {
                if (GUILayout.Button("Create Default HimalayanTerrainProfile Asset"))
                {
                    CreateDefaultProfile();
                }
                return;
            }

            _tilesX = EditorGUILayout.IntSlider("Grid Tiles X", _tilesX, 1, 4);
            _tilesZ = EditorGUILayout.IntSlider("Grid Tiles Z", _tilesZ, 1, 4);

            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh 2D Preview", GUILayout.Height(30)))
            {
                BuildPreviewTexture();
            }
            if (GUILayout.Button("Generate / Regenerate Tiles", GUILayout.Height(30)))
            {
                GenerateTerrainGrid();
            }
            EditorGUILayout.EndHorizontal();

            if (_previewTex != null)
            {
                GUILayout.Label($"Preview ({_tilesX}x{_tilesZ} tiles · Seed {_profile.seed})", EditorStyles.miniBoldLabel);
                Rect r = GUILayoutUtility.GetRect(256, 256, GUILayout.ExpandWidth(false));
                EditorGUI.DrawPreviewTexture(r, _previewTex);
            }
        }

        private void CreateDefaultProfile()
        {
            const string dir = "Assets/_Project/World/Data";
            Directory.CreateDirectory(dir);
            string path = dir + "/HimalayanTerrainProfile_Region01.asset";
            _profile = ScriptableObject.CreateInstance<HimalayanTerrainProfile>();
            AssetDatabase.CreateAsset(_profile, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildPreviewTexture();
        }

        private void BuildPreviewTexture()
        {
            const int sz = 192;
            if (_previewTex == null) _previewTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float totalW = _tilesX * _profile.tileSizeMeters;
            float totalL = _tilesZ * _profile.tileSizeMeters;

            for (int y = 0; y < sz; y++)
            {
                float wz = ((float)y / (sz - 1)) * totalL;
                for (int x = 0; x < sz; x++)
                {
                    float wx = ((float)x / (sz - 1)) * totalW;
                    float h = HimalayanHeightfieldSampler.SampleNormalizedHeight(wx, wz, _profile);
                    Color c = h > _profile.snowAltitudeNormalized
                        ? Color.Lerp(new Color(0.55f, 0.55f, 0.58f), Color.white, (h - _profile.snowAltitudeNormalized) * 4f)
                        : Color.Lerp(new Color(0.18f, 0.36f, 0.16f), new Color(0.45f, 0.42f, 0.38f), h / Mathf.Max(0.01f, _profile.snowAltitudeNormalized));
                    _previewTex.SetPixel(x, y, c);
                }
            }
            _previewTex.Apply();
        }

        private void GenerateTerrainGrid()
        {
            GameObject existing = GameObject.Find("ProceduralHimalayanRegion");
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            var root = new GameObject("ProceduralHimalayanRegion");
            Undo.RegisterCreatedObjectUndo(root, "Generate Procedural Himalayan Terrain");

            TerrainLayer[] sharedLayers = HimalayanHeightfieldSampler.CreateFiveBiomeLayers();
            Terrain[,] grid = new Terrain[_tilesX, _tilesZ];

            for (int x = 0; x < _tilesX; x++)
            {
                for (int z = 0; z < _tilesZ; z++)
                {
                    grid[x, z] = HimalayanHeightfieldSampler.GenerateTile(_profile, x, z, root.transform, sharedLayers);
                }
            }

            HimalayanHeightfieldSampler.StitchNeighbors(grid);
            Debug.Log($"[HimalayanTerrainGeneratorWindow] Generated {_tilesX}x{_tilesZ} seamless Himalayan tiles (Resolution: {(int)_profile.heightmapResolution}, Seed: {_profile.seed}).");
        }
    }
}
#endif
