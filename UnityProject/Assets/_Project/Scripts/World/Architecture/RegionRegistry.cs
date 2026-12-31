using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.World.Architecture
{
    /// <summary>
    /// Central registry of all RegionData assets in the game world.
    /// Provides O(1) ID lookup, spatial boundary queries, neighbor resolution, and integrity validation.
    /// </summary>
    [CreateAssetMenu(fileName = "RegionRegistry", menuName = "Nepal Trek/World/Region Registry", order = 2)]
    public class RegionRegistry : ScriptableObject
    {
        [SerializeField] private List<RegionData> regions = new List<RegionData>();

        private readonly Dictionary<string, RegionData> _lookupById = new Dictionary<string, RegionData>(StringComparer.OrdinalIgnoreCase);
        private bool _cacheBuilt;

        public IReadOnlyList<RegionData> AllRegions => regions;

        public void RebuildLookup()
        {
            _lookupById.Clear();
            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r == null || string.IsNullOrWhiteSpace(r.RegionId)) continue;

                if (_lookupById.ContainsKey(r.RegionId))
                {
                    Debug.LogWarning($"[RegionRegistry] Duplicate RegionId detected: '{r.RegionId}' on asset '{r.name}'.");
                    continue;
                }
                _lookupById[r.RegionId] = r;
            }
            _cacheBuilt = true;
        }

        public bool RegisterRegion(RegionData region)
        {
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId)) return false;
            EnsureCache();

            if (_lookupById.ContainsKey(region.RegionId)) return false;
            regions.Add(region);
            _lookupById[region.RegionId] = region;
            return true;
        }

        public bool UnregisterRegion(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return false;
            EnsureCache();

            if (!_lookupById.TryGetValue(regionId, out RegionData found)) return false;
            _lookupById.Remove(regionId);
            regions.Remove(found);
            return true;
        }

        public RegionData GetRegionById(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return null;
            EnsureCache();
            return _lookupById.TryGetValue(regionId, out RegionData region) ? region : null;
        }

        public RegionData FindRegionContaining(Vector3 worldPos)
        {
            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r != null && r.ContainsXZ(worldPos))
                    return r;
            }
            return null;
        }

        public RegionData FindNearestRegion(Vector3 worldPos)
        {
            RegionData best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r == null) continue;
                float d = r.DistanceToBoundsXZ(worldPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = r;
                }
            }
            return best;
        }

        public void GetNeighborRegions(RegionData region, List<RegionData> results)
        {
            results.Clear();
            if (region == null || region.NeighborRegionIds == null) return;
            EnsureCache();

            for (int i = 0; i < region.NeighborRegionIds.Count; i++)
            {
                RegionData neighbor = GetRegionById(region.NeighborRegionIds[i]);
                if (neighbor != null) results.Add(neighbor);
            }
        }

        /// <summary>
        /// Validates all registered regions for missing IDs, duplicates, and dangling neighbor references.
        /// </summary>
        public List<string> ValidateRegistry()
        {
            RebuildLookup();
            var warnings = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r == null)
                {
                    warnings.Add($"Region slot {i} is null.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(r.RegionId))
                {
                    warnings.Add($"Region asset '{r.name}' has an empty RegionId.");
                    continue;
                }

                if (!seen.Add(r.RegionId))
                    warnings.Add($"Duplicate RegionId '{r.RegionId}'.");

                for (int n = 0; n < r.NeighborRegionIds.Count; n++)
                {
                    string nId = r.NeighborRegionIds[n];
                    if (!_lookupById.ContainsKey(nId))
                        warnings.Add($"Region '{r.RegionId}' references unknown neighbor '{nId}'.");
                }
            }

            return warnings;
        }

        private void EnsureCache()
        {
            if (!_cacheBuilt) RebuildLookup();
        }

        private void OnEnable()
        {
            _cacheBuilt = false;
        }
    }
}
