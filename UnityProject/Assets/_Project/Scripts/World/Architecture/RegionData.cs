using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NepalTrek.World.Architecture
{
    [Serializable]
    public struct RegionSpawnPoint
    {
        public string spawnId;
        public string displayName;
        public Vector3 worldPosition;
        public float yawDegrees;
        public bool isDefaultSpawn;
    }

    [Serializable]
    public struct RegionStreamingSettings
    {
        [Tooltip("Distance from region bounds at which terrain scenes start loading additively.")]
        public float loadDistance;
        [Tooltip("Distance from region bounds at which terrain scenes unload (must exceed loadDistance for hysteresis).")]
        public float unloadDistance;
        [Tooltip("Higher priority regions load first when multiple regions enter range.")]
        public int loadPriority;
        [Tooltip("Keep this region loaded permanently (e.g., central hub or persistent landmark).")]
        public bool keepAlwaysLoaded;

        public static RegionStreamingSettings Default => new RegionStreamingSettings
        {
            loadDistance = 120f,
            unloadDistance = 200f,
            loadPriority = 0,
            keepAlwaysLoaded = false
        };
    }

    /// <summary>
    /// Data asset defining a single open-world Nepal-inspired region:
    /// identity, spatial boundaries, additive terrain scene references, neighbors, spawn points, and streaming rules.
    /// </summary>
    [CreateAssetMenu(fileName = "Region_NewRegion", menuName = "Nepal Trek/World/Region Data", order = 1)]
    public class RegionData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string regionId = "region_unnamed";
        [SerializeField] private string displayName = "Unnamed Himalayan Region";
        [SerializeField, TextArea(2, 4)] private string description = "";

        [Header("Spatial Boundaries (World Space)")]
        [SerializeField] private Bounds regionBounds = new Bounds(new Vector3(300f, 80f, 300f), new Vector3(600f, 300f, 600f));

        [Header("Terrain & Sub-Scene References")]
        [Tooltip("Exact scene names registered in Build Settings to load additively for this region.")]
        [SerializeField] private List<string> terrainSceneNames = new List<string>();
#if UNITY_EDITOR
        [Tooltip("Optional Editor drag-and-drop scene references; automatically syncs terrainSceneNames.")]
        [SerializeField] private List<SceneAsset> editorTerrainScenes = new List<SceneAsset>();
#endif

        [Header("World Connectivity")]
        [Tooltip("Region IDs adjacent to this region for preloading and world-map routing.")]
        [SerializeField] private List<string> neighborRegionIds = new List<string>();

        [Header("Player Spawn Locations")]
        [SerializeField] private List<RegionSpawnPoint> spawnLocations = new List<RegionSpawnPoint>();

        [Header("Loading & Unloading Settings")]
        [SerializeField] private RegionStreamingSettings streamingSettings = new RegionStreamingSettings
        {
            loadDistance = 120f,
            unloadDistance = 200f,
            loadPriority = 0,
            keepAlwaysLoaded = false
        };

        public string RegionId => regionId;
        public string DisplayName => displayName;
        public string Description => description;
        public Bounds RegionBounds => regionBounds;
        public IReadOnlyList<string> TerrainSceneNames => terrainSceneNames;
        public IReadOnlyList<string> NeighborRegionIds => neighborRegionIds;
        public IReadOnlyList<RegionSpawnPoint> SpawnLocations => spawnLocations;
        public RegionStreamingSettings StreamingSettings => streamingSettings;

        /// <summary>
        /// Programmatic initializer for runtime test scenes or Editor generator tools.
        /// </summary>
        public void Configure(
            string id,
            string title,
            Bounds bounds,
            List<string> sceneNames,
            List<string> neighbors,
            List<RegionSpawnPoint> spawns,
            RegionStreamingSettings streaming,
            string summary = "")
        {
            regionId = id;
            displayName = title;
            regionBounds = bounds;
            terrainSceneNames = sceneNames ?? new List<string>();
            neighborRegionIds = neighbors ?? new List<string>();
            spawnLocations = spawns ?? new List<RegionSpawnPoint>();
            streamingSettings = streaming;
            description = summary;
            ValidateStreamingHysteresis();
        }

        /// <summary>
        /// Checks if a world position lies inside this region's horizontal (XZ) footprint.
        /// </summary>
        public bool ContainsXZ(Vector3 worldPos)
        {
            Vector3 min = regionBounds.min;
            Vector3 max = regionBounds.max;
            return worldPos.x >= min.x && worldPos.x <= max.x &&
                   worldPos.z >= min.z && worldPos.z <= max.z;
        }

        /// <summary>
        /// Horizontal (XZ) distance from a world position to this region's bounding box (0 if inside).
        /// </summary>
        public float DistanceToBoundsXZ(Vector3 worldPos)
        {
            Vector3 min = regionBounds.min;
            Vector3 max = regionBounds.max;
            float dx = worldPos.x < min.x ? (min.x - worldPos.x) : (worldPos.x > max.x ? (worldPos.x - max.x) : 0f);
            float dz = worldPos.z < min.z ? (min.z - worldPos.z) : (worldPos.z > max.z ? (worldPos.z - max.z) : 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public bool TryGetSpawnPoint(string spawnId, out RegionSpawnPoint result)
        {
            if (spawnLocations != null && spawnLocations.Count > 0)
            {
                if (!string.IsNullOrEmpty(spawnId))
                {
                    for (int i = 0; i < spawnLocations.Count; i++)
                    {
                        if (string.Equals(spawnLocations[i].spawnId, spawnId, StringComparison.OrdinalIgnoreCase))
                        {
                            result = spawnLocations[i];
                            return true;
                        }
                    }
                }

                for (int i = 0; i < spawnLocations.Count; i++)
                {
                    if (spawnLocations[i].isDefaultSpawn)
                    {
                        result = spawnLocations[i];
                        return true;
                    }
                }

                result = spawnLocations[0];
                return true;
            }

            result = new RegionSpawnPoint
            {
                spawnId = "center_fallback",
                displayName = displayName,
                worldPosition = regionBounds.center,
                yawDegrees = 0f,
                isDefaultSpawn = true
            };
            return false;
        }

        private void ValidateStreamingHysteresis()
        {
            if (streamingSettings.loadDistance < 0f) streamingSettings.loadDistance = 0f;
            if (streamingSettings.unloadDistance < streamingSettings.loadDistance + 25f)
            {
                streamingSettings.unloadDistance = streamingSettings.loadDistance + 25f;
            }
        }

        private void OnValidate()
        {
            if (!string.IsNullOrWhiteSpace(regionId))
                regionId = regionId.Trim().ToLowerInvariant().Replace(" ", "_");

            ValidateStreamingHysteresis();

#if UNITY_EDITOR
            if (editorTerrainScenes != null && editorTerrainScenes.Count > 0)
            {
                terrainSceneNames.Clear();
                for (int i = 0; i < editorTerrainScenes.Count; i++)
                {
                    if (editorTerrainScenes[i] != null)
                        terrainSceneNames.Add(editorTerrainScenes[i].name);
                }
            }
#endif
        }
    }
}
