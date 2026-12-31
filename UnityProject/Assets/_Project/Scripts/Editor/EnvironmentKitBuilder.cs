#if UNITY_EDITOR
using System;
using System.IO;
using NepalTrek.World.Kit;
using NepalTrek.World.Routes;
using UnityEditor;
using UnityEngine;

namespace NepalTrek.EditorTools
{
    /// <summary>
    /// Saves reusable LOD + GPU-instanced Himalayan placeholder prefabs and assembles
    /// a small mountain village, a lakeside settlement, and an alpine campsite in the first region.
    /// </summary>
    public static class EnvironmentKitBuilder
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/EnvironmentKit";

        [MenuItem("Nepal Trek Adventure/World Tools/Generate Reusable Environment Kit Prefabs")]
        public static void GenerateKitPrefabs()
        {
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();

            int count = 0;
            foreach (HimalayanKitAsset kind in Enum.GetValues(typeof(HimalayanKitAsset)))
            {
                GameObject instance = HimalayanKitFactory.CreateAsset(kind);
                string prefabPath = $"{PrefabFolder}/PF_PLACEHOLDER_{kind}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                UnityEngine.Object.DestroyImmediate(instance);
                count++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[EnvironmentKitBuilder] Saved {count} modular placeholder prefabs (with LODGroup + GPU instancing) to {PrefabFolder}.");
        }

        [MenuItem("Nepal Trek Adventure/World Tools/Build First-Region Settlements (Village + Lakeside + Campsite)")]
        public static void BuildFirstRegionSettlements()
        {
            var root = GameObject.Find("FirstRegion_Settlements") ?? new GameObject("FirstRegion_Settlements");
            Undo.RegisterCreatedObjectUndo(root, "Build First Region Settlements");

            // 1. Lakeside Settlement (Phewa-inspired)
            var lakeside = new GameObject("Settlement_Lakeside").transform;
            lakeside.SetParent(root.transform, false);
            Place(HimalayanKitAsset.MountainLodge, lakeside, new Vector3(282f, 0f, 175f), 25f);
            Place(HimalayanKitAsset.ShopRestaurant, lakeside, new Vector3(296f, 0f, 184f), -15f);
            Place(HimalayanKitAsset.MarketStall, lakeside, new Vector3(275f, 0f, 188f), 60f);
            Place(HimalayanKitAsset.StreetLamp, lakeside, new Vector3(288f, 0f, 182f), 0f);
            Place(HimalayanKitAsset.RoadSign, lakeside, new Vector3(292f, 0f, 168f), 0f);

            // 2. Small Mountain Village (Ghandruk-inspired)
            var village = new GameObject("Settlement_MountainVillage").transform;
            village.SetParent(root.transform, false);
            Place(HimalayanKitAsset.TeaHouse, village, new Vector3(514f, 0f, 456f), 40f);
            Place(HimalayanKitAsset.TraditionalStoneHouse, village, new Vector3(528f, 0f, 468f), -35f);
            Place(HimalayanKitAsset.TimberHouse, village, new Vector3(506f, 0f, 470f), 80f);
            Place(HimalayanKitAsset.TempleMonastery, village, new Vector3(522f, 0f, 484f), 180f);
            Place(HimalayanKitAsset.WoodenFence, village, new Vector3(518f, 0f, 450f), 12f);
            Place(HimalayanKitAsset.RhododendronTree, village, new Vector3(508f, 0f, 448f), 0f);

            // 3. Alpine Campsite
            var camp = new GameObject("Settlement_AlpineCampsite").transform;
            camp.SetParent(root.transform, false);
            Place(HimalayanKitAsset.CampsiteHub, camp, new Vector3(690f, 0f, 740f), 0f);
            Place(HimalayanKitAsset.AlpineTent, camp, new Vector3(685f, 0f, 744f), 125f);
            Place(HimalayanKitAsset.AlpineTent, camp, new Vector3(695f, 0f, 743f), -110f);
            Place(HimalayanKitAsset.HimalayanPineTree, camp, new Vector3(682f, 0f, 734f), 0f);
            Place(HimalayanKitAsset.MountainBoulder, camp, new Vector3(698f, 0f, 736f), 30f);

            Debug.Log("[EnvironmentKitBuilder] Placed Lakeside Settlement, Mountain Village, and Alpine Campsite aligned to terrain.");
        }

        private static void Place(HimalayanKitAsset kind, Transform parent, Vector3 xzPos, float yaw)
        {
            GameObject obj = HimalayanKitFactory.CreateAsset(kind, parent);
            xzPos.y = TerrainRouteSpline.SampleAnyTerrainHeight(xzPos);
            obj.transform.position = xzPos;
            obj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
#endif
