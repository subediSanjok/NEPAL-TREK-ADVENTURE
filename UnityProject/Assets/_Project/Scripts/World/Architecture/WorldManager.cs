using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NepalTrek.World.Architecture
{
    public enum RegionLoadState
    {
        Unloaded,
        Loading,
        Loaded,
        Unloading
    }

    /// <summary>
    /// Central open-world streaming and region lifecycle manager.
    /// Tracks the player transform, resolves active regions via RegionRegistry,
    /// additively loads/unloads terrain sub-scenes with distance hysteresis, and applies URP terrain settings.
    /// </summary>
    public class WorldManager : MonoBehaviour
    {
        public static WorldManager Instance { get; private set; }

        [Header("World Configuration")]
        [SerializeField] private RegionRegistry regionRegistry;
        [SerializeField] private WorldTerrainSettings terrainSettings;
        [SerializeField] private Transform trackedTarget;
        [SerializeField] private float streamingCheckInterval = 0.5f;
        [SerializeField] private bool drawRegionGizmos = true;

        private readonly Dictionary<string, RegionLoadState> _regionStates = new Dictionary<string, RegionLoadState>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loadedSceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RegionData> _neighborBuffer = new List<RegionData>();

        private float _pollTimer;

        public RegionRegistry Registry => regionRegistry;
        public WorldTerrainSettings TerrainSettings => terrainSettings;
        public RegionData ActiveRegion { get; private set; }

        public event Action<RegionData, RegionData> OnActiveRegionChanged;
        public event Action<RegionData> OnRegionLoaded;
        public event Action<RegionData> OnRegionUnloaded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(RegionRegistry registry, WorldTerrainSettings settings, Transform target)
        {
            regionRegistry = registry;
            terrainSettings = settings;
            trackedTarget = target;

            if (regionRegistry != null)
            {
                regionRegistry.RebuildLookup();
                var warnings = regionRegistry.ValidateRegistry();
                for (int i = 0; i < warnings.Count; i++)
                {
                    Debug.LogWarning($"[WorldManager] Registry Warning: {warnings[i]}");
                }
            }

            if (terrainSettings != null)
            {
                terrainSettings.ApplyToAllActiveTerrains();
            }

            EvaluateWorldStreaming();
        }

        public void SetTrackedTarget(Transform target)
        {
            trackedTarget = target;
            EvaluateWorldStreaming();
        }

        public RegionLoadState GetRegionState(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return RegionLoadState.Unloaded;
            return _regionStates.TryGetValue(regionId, out RegionLoadState state) ? state : RegionLoadState.Unloaded;
        }

        public bool TryGetSpawnTransform(string regionId, string spawnId, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;

            if (regionRegistry == null) return false;
            RegionData region = regionRegistry.GetRegionById(regionId);
            if (region == null) return false;

            region.TryGetSpawnPoint(spawnId, out RegionSpawnPoint sp);
            position = sp.worldPosition;
            rotation = Quaternion.Euler(0f, sp.yawDegrees, 0f);
            return true;
        }

        public void ForceRefreshStreaming()
        {
            EvaluateWorldStreaming();
        }

        private void Update()
        {
            if (regionRegistry == null || trackedTarget == null) return;

            _pollTimer += Time.deltaTime;
            if (_pollTimer >= streamingCheckInterval)
            {
                _pollTimer = 0f;
                EvaluateWorldStreaming();
            }
        }

        private void EvaluateWorldStreaming()
        {
            if (regionRegistry == null || trackedTarget == null) return;

            Vector3 pos = trackedTarget.position;
            RegionData inside = regionRegistry.FindRegionContaining(pos);

            if (inside != ActiveRegion)
            {
                RegionData previous = ActiveRegion;
                ActiveRegion = inside;
                OnActiveRegionChanged?.Invoke(previous, ActiveRegion);
            }

            // Collect neighbor IDs of the active region for preloading
            _neighborBuffer.Clear();
            if (ActiveRegion != null)
            {
                regionRegistry.GetNeighborRegions(ActiveRegion, _neighborBuffer);
            }

            IReadOnlyList<RegionData> all = regionRegistry.AllRegions;
            for (int i = 0; i < all.Count; i++)
            {
                RegionData region = all[i];
                if (region == null || string.IsNullOrWhiteSpace(region.RegionId)) continue;

                RegionLoadState state = GetRegionState(region.RegionId);
                RegionStreamingSettings cfg = region.StreamingSettings;
                float dist = region.DistanceToBoundsXZ(pos);
                bool isNeighbor = _neighborBuffer.Contains(region);

                bool shouldLoad = cfg.keepAlwaysLoaded || region == ActiveRegion || isNeighbor || dist <= cfg.loadDistance;
                bool shouldUnload = !cfg.keepAlwaysLoaded && region != ActiveRegion && !isNeighbor && dist >= cfg.unloadDistance;

                if (shouldLoad && state == RegionLoadState.Unloaded)
                {
                    StartCoroutine(LoadRegionRoutine(region));
                }
                else if (shouldUnload && state == RegionLoadState.Loaded)
                {
                    StartCoroutine(UnloadRegionRoutine(region));
                }
            }
        }

        private IEnumerator LoadRegionRoutine(RegionData region)
        {
            _regionStates[region.RegionId] = RegionLoadState.Loading;

            for (int i = 0; i < region.TerrainSceneNames.Count; i++)
            {
                string sceneName = region.TerrainSceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneName) || _loadedSceneNames.Contains(sceneName)) continue;

                if (!Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    Debug.LogWarning($"[WorldManager] Scene '{sceneName}' for region '{region.RegionId}' is not in Build Settings. Skipping additive load.");
                    continue;
                }

                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (op != null)
                {
                    op.priority = region.StreamingSettings.loadPriority;
                    while (!op.isDone) yield return null;
                    _loadedSceneNames.Add(sceneName);
                }
            }

            if (terrainSettings != null)
            {
                terrainSettings.ApplyToAllActiveTerrains();
            }

            _regionStates[region.RegionId] = RegionLoadState.Loaded;
            OnRegionLoaded?.Invoke(region);
        }

        private IEnumerator UnloadRegionRoutine(RegionData region)
        {
            _regionStates[region.RegionId] = RegionLoadState.Unloading;

            for (int i = 0; i < region.TerrainSceneNames.Count; i++)
            {
                string sceneName = region.TerrainSceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneName) || !_loadedSceneNames.Contains(sceneName)) continue;

                Scene scene = SceneManager.GetSceneByName(sceneName);
                if (scene.IsValid() && scene.isLoaded)
                {
                    AsyncOperation op = SceneManager.UnloadSceneAsync(scene);
                    if (op != null)
                    {
                        while (!op.isDone) yield return null;
                    }
                }
                _loadedSceneNames.Remove(sceneName);
            }

            _regionStates[region.RegionId] = RegionLoadState.Unloaded;
            OnRegionUnloaded?.Invoke(region);
        }

        private void OnDrawGizmos()
        {
            if (!drawRegionGizmos || regionRegistry == null) return;

            IReadOnlyList<RegionData> all = regionRegistry.AllRegions;
            for (int i = 0; i < all.Count; i++)
            {
                RegionData r = all[i];
                if (r == null) continue;

                RegionLoadState state = Application.isPlaying ? GetRegionState(r.RegionId) : RegionLoadState.Unloaded;
                Gizmos.color = state == RegionLoadState.Loaded
                    ? new Color(0.2f, 0.9f, 0.35f, 0.85f)
                    : (state == RegionLoadState.Loading ? Color.yellow : new Color(0.7f, 0.7f, 0.7f, 0.45f));

                Gizmos.DrawWireCube(r.RegionBounds.center, r.RegionBounds.size);

                for (int s = 0; s < r.SpawnLocations.Count; s++)
                {
                    Gizmos.color = r.SpawnLocations[s].isDefaultSpawn ? Color.cyan : Color.white;
                    Gizmos.DrawSphere(r.SpawnLocations[s].worldPosition + Vector3.up * 2f, 2f);
                }
            }
        }
    }
}
