using System;
using System.Collections;
using System.Collections.Generic;
using NepalTrek.World.Architecture;
using UnityEngine;

namespace NepalTrek.World.Streaming
{
    [Serializable]
    public struct RegionBorderConnector
    {
        public string connectorId;
        public string fromRegionId;
        public string toRegionId;
        public Vector3 borderWorldPosition;
        public bool supportsMotorcycles;
    }

    /// <summary>
    /// Production-ready multi-region & tile streaming controller with duplicate-load protection,
    /// mobile memory budgets, player position preservation, loading indicators, error handling,
    /// and multiplayer regional instance handoff events.
    /// </summary>
    public class WorldStreamingController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RegionRegistry regionRegistry;
        [SerializeField] private WorldTerrainSettings terrainSettings;
        [SerializeField] private Transform playerTransform;

        [Header("Streaming & Mobile Memory Limits")]
        [SerializeField] private float pollIntervalSeconds = 0.4f;
        [SerializeField] private int maxSimultaneousLoadedRegionsDesktop = 5;
        [SerializeField] private int maxSimultaneousLoadedRegionsMobile = 3;
        [SerializeField] private float unusedAssetCleanupCooldown = 20f;

        [Header("Cross-Region Road & Trail Connectors")]
        [SerializeField] private List<RegionBorderConnector> borderConnectors = new List<RegionBorderConnector>();

        private readonly Dictionary<string, RegionLoadState> _states = new Dictionary<string, RegionLoadState>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _loadedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RegionData> _neighborCache = new List<RegionData>();

        private ISceneStreamProvider _provider;
        private float _pollTimer;
        private float _lastCleanupTime = -999f;
        private int _activeLoadsCount;

        public RegionData CurrentRegion { get; private set; }
        public bool IsStreamingBusy => _activeLoadsCount > 0;
        public string LastError { get; private set; } = string.Empty;
        public IReadOnlyList<RegionBorderConnector> BorderConnectors => borderConnectors;

        public event Action<string> OnStreamingStatusChanged;
        public event Action<string> OnStreamingError;
        public event Action<RegionData, RegionData> OnRegionTransition;
        public event Action<string> OnMultiplayerRegionInstanceChanged;

        public void Initialize(RegionRegistry registry, WorldTerrainSettings settings, Transform player, ISceneStreamProvider customProvider = null)
        {
            regionRegistry = registry;
            terrainSettings = settings;
            playerTransform = player;
            _provider = customProvider ?? new BuildSettingsSceneStreamProvider();

            if (regionRegistry != null) regionRegistry.RebuildLookup();
            EvaluateStreaming();
        }

        public RegionLoadState GetState(string regionId)
        {
            return _states.TryGetValue(regionId, out RegionLoadState st) ? st : RegionLoadState.Unloaded;
        }

        private void Update()
        {
            if (regionRegistry == null || playerTransform == null) return;
            _pollTimer += Time.deltaTime;
            if (_pollTimer >= pollIntervalSeconds)
            {
                _pollTimer = 0f;
                EvaluateStreaming();
            }
        }

        public void EvaluateStreaming()
        {
            if (regionRegistry == null || playerTransform == null || _provider == null) return;

            Vector3 pos = playerTransform.position; // Player position is NEVER reset during region transitions
            RegionData inside = regionRegistry.FindRegionContaining(pos);

            if (inside != CurrentRegion)
            {
                RegionData prev = CurrentRegion;
                CurrentRegion = inside;
                OnRegionTransition?.Invoke(prev, CurrentRegion);
                if (CurrentRegion != null)
                {
                    OnMultiplayerRegionInstanceChanged?.Invoke(CurrentRegion.RegionId);
                }
            }

            _neighborCache.Clear();
            if (CurrentRegion != null) regionRegistry.GetNeighborRegions(CurrentRegion, _neighborCache);

            int maxLoaded = Application.isMobilePlatform ? maxSimultaneousLoadedRegionsMobile : maxSimultaneousLoadedRegionsDesktop;
            int loadedCount = CountLoadedOrLoading();

            IReadOnlyList<RegionData> all = regionRegistry.AllRegions;
            for (int i = 0; i < all.Count; i++)
            {
                RegionData r = all[i];
                if (r == null || string.IsNullOrWhiteSpace(r.RegionId)) continue;

                RegionLoadState st = GetState(r.RegionId);
                float dist = r.DistanceToBoundsXZ(pos);
                bool isNeighbor = _neighborCache.Contains(r);
                RegionStreamingSettings cfg = r.StreamingSettings;

                bool wantsLoad = cfg.keepAlwaysLoaded || r == CurrentRegion || isNeighbor || dist <= cfg.loadDistance;
                bool wantsUnload = !cfg.keepAlwaysLoaded && r != CurrentRegion && !isNeighbor && dist >= cfg.unloadDistance;

                if (wantsLoad && st == RegionLoadState.Unloaded && loadedCount < maxLoaded)
                {
                    loadedCount++;
                    StartCoroutine(LoadRegionCoroutine(r));
                }
                else if (wantsUnload && st == RegionLoadState.Loaded)
                {
                    StartCoroutine(UnloadRegionCoroutine(r));
                }
            }
        }

        private int CountLoadedOrLoading()
        {
            int count = 0;
            foreach (var kv in _states)
            {
                if (kv.Value == RegionLoadState.Loaded || kv.Value == RegionLoadState.Loading) count++;
            }
            return count;
        }

        private IEnumerator LoadRegionCoroutine(RegionData region)
        {
            _states[region.RegionId] = RegionLoadState.Loading;
            _activeLoadsCount++;
            OnStreamingStatusChanged?.Invoke($"Loading region: {region.DisplayName}...");

            for (int i = 0; i < region.TerrainSceneNames.Count; i++)
            {
                string sceneKey = region.TerrainSceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneKey) || _loadedScenes.Contains(sceneKey)) continue;

                bool ok = false;
                string err = null;
                yield return _provider.LoadAdditiveAsync(sceneKey, region.StreamingSettings.loadPriority, (success, error) =>
                {
                    ok = success;
                    err = error;
                });

                if (ok)
                {
                    _loadedScenes.Add(sceneKey);
                }
                else
                {
                    LastError = err ?? $"Unknown error loading '{sceneKey}'.";
                    Debug.LogError($"[WorldStreamingController] {LastError}");
                    OnStreamingError?.Invoke(LastError);
                }
            }

            if (terrainSettings != null) terrainSettings.ApplyToAllActiveTerrains();

            _states[region.RegionId] = RegionLoadState.Loaded;
            _activeLoadsCount = Mathf.Max(0, _activeLoadsCount - 1);
            OnStreamingStatusChanged?.Invoke(_activeLoadsCount > 0 ? "Streaming nearby terrain..." : $"Ready ({region.DisplayName})");
        }

        private IEnumerator UnloadRegionCoroutine(RegionData region)
        {
            _states[region.RegionId] = RegionLoadState.Unloading;
            OnStreamingStatusChanged?.Invoke($"Unloading distant region: {region.DisplayName}...");

            for (int i = 0; i < region.TerrainSceneNames.Count; i++)
            {
                string sceneKey = region.TerrainSceneNames[i];
                if (string.IsNullOrWhiteSpace(sceneKey) || !_loadedScenes.Contains(sceneKey)) continue;

                yield return _provider.UnloadAsync(sceneKey, _ => { });
                _loadedScenes.Remove(sceneKey);
            }

            _states[region.RegionId] = RegionLoadState.Unloaded;

            // Throttled mobile memory cleanup
            if (Time.unscaledTime - _lastCleanupTime >= unusedAssetCleanupCooldown)
            {
                _lastCleanupTime = Time.unscaledTime;
                Resources.UnloadUnusedAssets();
            }
        }
    }
}
