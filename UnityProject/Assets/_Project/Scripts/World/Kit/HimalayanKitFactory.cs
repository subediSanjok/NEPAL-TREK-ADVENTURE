using System.Collections.Generic;
using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.World.Kit
{
    public enum HimalayanKitAsset
    {
        TraditionalStoneHouse,
        TimberHouse,
        MountainLodge,
        TeaHouse,
        ShopRestaurant,
        TempleMonastery,
        SuspensionBridge,
        WoodenFence,
        RoadSign,
        StreetLamp,
        CampsiteHub,
        AlpineTent,
        MarketStall,
        HimalayanPineTree,
        RhododendronTree,
        AlpineGrassShrub,
        MountainBoulder,
        SnowIceOutcrop,
        RiverRock,
        WaterfallFeature
    }

    /// <summary>
    /// Explicitly tags procedural blockout meshes as replaceable placeholders so they are never
    /// mistaken for final Blender art assets.
    /// </summary>
    public class PlaceholderAssetTag : MonoBehaviour
    {
        public HimalayanKitAsset assetKind;
        public bool isFinalArt;
        public string expectedBlenderFbxPath;
    }

    /// <summary>
    /// Builds modular, GPU-instanced, LOD-enabled placeholder prefabs for the Himalayan environment kit.
    /// </summary>
    public static class HimalayanKitFactory
    {
        public static GameObject CreateAsset(HimalayanKitAsset kind, Transform parent = null)
        {
            var root = new GameObject($"[PLACEHOLDER]_{kind}");
            if (parent != null) root.transform.SetParent(parent, false);

            var tag = root.AddComponent<PlaceholderAssetTag>();
            tag.assetKind = kind;
            tag.isFinalArt = false;
            tag.expectedBlenderFbxPath = $"Assets/_Project/Art/Models/Environment/{kind}.fbx";

            var lod0 = new GameObject("LOD0_DetailedPlaceholder").transform;
            lod0.SetParent(root.transform, false);
            var lod1 = new GameObject("LOD1_SimplifiedPlaceholder").transform;
            lod1.SetParent(root.transform, false);

            Material stone = InstancedMat("Kit_Stone", new Color(0.52f, 0.50f, 0.47f), 0.12f);
            Material plaster = InstancedMat("Kit_Plaster", new Color(0.90f, 0.87f, 0.81f), 0.15f);
            Material timber = InstancedMat("Kit_Timber", new Color(0.40f, 0.25f, 0.15f), 0.18f);
            Material slateRoof = InstancedMat("Kit_Slate", new Color(0.28f, 0.32f, 0.38f), 0.25f);
            Material redRoof = InstancedMat("Kit_RedRoof", new Color(0.68f, 0.20f, 0.16f), 0.25f);
            Material gold = InstancedMat("Kit_Gold", new Color(0.92f, 0.72f, 0.20f), 0.7f, 0.6f);
            Material pine = InstancedMat("Kit_Pine", new Color(0.14f, 0.32f, 0.17f), 0.1f);
            Material rhodo = InstancedMat("Kit_Rhododendron", new Color(0.78f, 0.14f, 0.24f), 0.15f);
            Material snowIce = InstancedMat("Kit_SnowIce", new Color(0.86f, 0.94f, 1.0f), 0.75f);
            Material warmGlow = MaterialFactory.CreateEmissive("Kit_WarmLamp", new Color(1f, 0.88f, 0.55f), new Color(1f, 0.72f, 0.25f) * 1.8f);
            warmGlow.enableInstancing = true;

            switch (kind)
            {
                case HimalayanKitAsset.TraditionalStoneHouse:
                    BuildHouseSilhouette(lod0, lod1, 7.5f, 4.2f, 5.5f, stone, slateRoof, timber, warmGlow);
                    break;
                case HimalayanKitAsset.TimberHouse:
                    BuildHouseSilhouette(lod0, lod1, 6.8f, 4.0f, 5.0f, timber, slateRoof, stone, warmGlow);
                    break;
                case HimalayanKitAsset.MountainLodge:
                    BuildHouseSilhouette(lod0, lod1, 13.0f, 7.2f, 8.2f, plaster, redRoof, timber, warmGlow);
                    break;
                case HimalayanKitAsset.TeaHouse:
                    BuildHouseSilhouette(lod0, lod1, 8.5f, 4.6f, 6.2f, plaster, redRoof, timber, warmGlow);
                    break;
                case HimalayanKitAsset.ShopRestaurant:
                    BuildHouseSilhouette(lod0, lod1, 9.0f, 4.4f, 6.0f, plaster, slateRoof, timber, warmGlow);
                    Part(PrimitiveType.Cube, lod0, "Awning", new Vector3(0f, 2.7f, 3.6f), new Vector3(7.5f, 0.15f, 1.6f), redRoof);
                    break;
                case HimalayanKitAsset.TempleMonastery:
                    BuildHouseSilhouette(lod0, lod1, 11f, 6.5f, 9f, plaster, gold, redRoof, warmGlow);
                    Part(PrimitiveType.Cylinder, lod0, "GoldenSpire", new Vector3(0f, 8.8f, 0f), new Vector3(0.7f, 1.8f, 0.7f), gold);
                    break;
                case HimalayanKitAsset.SuspensionBridge:
                    Part(PrimitiveType.Cube, lod0, "Deck", new Vector3(0f, 0.2f, 0f), new Vector3(2.4f, 0.22f, 18f), timber);
                    Part(PrimitiveType.Cylinder, lod0, "TowerN", new Vector3(0f, 2.5f, 9f), new Vector3(0.35f, 2.5f, 0.35f), stone);
                    Part(PrimitiveType.Cylinder, lod0, "TowerS", new Vector3(0f, 2.5f, -9f), new Vector3(0.35f, 2.5f, 0.35f), stone);
                    Part(PrimitiveType.Cube, lod1, "DeckLOD1", new Vector3(0f, 0.2f, 0f), new Vector3(2.4f, 0.3f, 18f), timber);
                    break;
                case HimalayanKitAsset.WoodenFence:
                    Part(PrimitiveType.Cube, lod0, "Rail", new Vector3(0f, 0.8f, 0f), new Vector3(3.2f, 0.14f, 0.12f), timber);
                    Part(PrimitiveType.Cube, lod0, "PostL", new Vector3(-1.4f, 0.55f, 0f), new Vector3(0.16f, 1.1f, 0.16f), timber);
                    Part(PrimitiveType.Cube, lod0, "PostR", new Vector3(1.4f, 0.55f, 0f), new Vector3(0.16f, 1.1f, 0.16f), timber);
                    Part(PrimitiveType.Cube, lod1, "FenceLOD1", new Vector3(0f, 0.6f, 0f), new Vector3(3.2f, 0.9f, 0.14f), timber);
                    break;
                case HimalayanKitAsset.RoadSign:
                    Part(PrimitiveType.Cylinder, lod0, "Pole", new Vector3(0f, 1.2f, 0f), new Vector3(0.1f, 1.2f, 0.1f), timber);
                    Part(PrimitiveType.Cube, lod0, "Board", new Vector3(0f, 2.1f, 0f), new Vector3(1.4f, 0.45f, 0.08f), gold);
                    Part(PrimitiveType.Cube, lod1, "SignLOD1", new Vector3(0f, 1.5f, 0f), new Vector3(1.2f, 1.8f, 0.12f), timber);
                    break;
                case HimalayanKitAsset.StreetLamp:
                    Part(PrimitiveType.Cylinder, lod0, "LampPost", new Vector3(0f, 2.0f, 0f), new Vector3(0.12f, 2.0f, 0.12f), timber);
                    Part(PrimitiveType.Sphere, lod0, "Lantern", new Vector3(0f, 4.1f, 0f), new Vector3(0.38f, 0.42f, 0.38f), warmGlow);
                    Part(PrimitiveType.Cylinder, lod1, "LampLOD1", new Vector3(0f, 2.0f, 0f), new Vector3(0.16f, 2.0f, 0.16f), timber);
                    break;
                case HimalayanKitAsset.CampsiteHub:
                    Part(PrimitiveType.Cylinder, lod0, "FireRing", new Vector3(0f, 0.18f, 0f), new Vector3(1.6f, 0.18f, 1.6f), stone);
                    Part(PrimitiveType.Sphere, lod0, "CampfireGlow", new Vector3(0f, 0.45f, 0f), new Vector3(0.65f, 0.75f, 0.65f), warmGlow);
                    Part(PrimitiveType.Cylinder, lod1, "CampLOD1", new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.25f, 1.6f), stone);
                    break;
                case HimalayanKitAsset.AlpineTent:
                    Part(PrimitiveType.Cube, lod0, "TentBody", new Vector3(0f, 0.65f, 0f), new Vector3(2.1f, 1.3f, 2.6f), redRoof);
                    Part(PrimitiveType.Cube, lod1, "TentLOD1", new Vector3(0f, 0.65f, 0f), new Vector3(2.1f, 1.2f, 2.5f), redRoof);
                    break;
                case HimalayanKitAsset.MarketStall:
                    Part(PrimitiveType.Cube, lod0, "Counter", new Vector3(0f, 0.5f, 0f), new Vector3(2.8f, 1.0f, 1.2f), timber);
                    Part(PrimitiveType.Cube, lod0, "Canopy", new Vector3(0f, 2.2f, 0f), new Vector3(3.1f, 0.16f, 1.8f), gold);
                    Part(PrimitiveType.Cube, lod1, "StallLOD1", new Vector3(0f, 1.1f, 0f), new Vector3(2.8f, 2.2f, 1.5f), timber);
                    break;
                case HimalayanKitAsset.HimalayanPineTree:
                    Part(PrimitiveType.Cylinder, lod0, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.4f, 1.5f, 0.4f), timber, false);
                    Part(PrimitiveType.Sphere, lod0, "CanopyLow", new Vector3(0f, 3.8f, 0f), new Vector3(3.0f, 2.6f, 3.0f), pine, false);
                    Part(PrimitiveType.Sphere, lod0, "CanopyTop", new Vector3(0f, 5.8f, 0f), new Vector3(2.0f, 2.2f, 2.0f), pine, false);
                    Part(PrimitiveType.Sphere, lod1, "TreeLOD1", new Vector3(0f, 4.0f, 0f), new Vector3(2.8f, 4.6f, 2.8f), pine, false);
                    break;
                case HimalayanKitAsset.RhododendronTree:
                    Part(PrimitiveType.Cylinder, lod0, "Stem", new Vector3(0f, 0.9f, 0f), new Vector3(0.28f, 0.9f, 0.28f), timber, false);
                    Part(PrimitiveType.Sphere, lod0, "Blossoms", new Vector3(0f, 2.1f, 0f), new Vector3(2.2f, 1.8f, 2.2f), rhodo, false);
                    Part(PrimitiveType.Sphere, lod1, "RhodoLOD1", new Vector3(0f, 1.9f, 0f), new Vector3(2.0f, 1.7f, 2.0f), rhodo, false);
                    break;
                case HimalayanKitAsset.AlpineGrassShrub:
                    Part(PrimitiveType.Sphere, lod0, "Shrub", new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.65f, 1.1f), pine, false);
                    Part(PrimitiveType.Sphere, lod1, "ShrubLOD1", new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.55f, 0.9f), pine, false);
                    break;
                case HimalayanKitAsset.MountainBoulder:
                case HimalayanKitAsset.RiverRock:
                    Part(PrimitiveType.Sphere, lod0, "Rock", new Vector3(0f, 0.6f, 0f), new Vector3(2.0f, 1.3f, 1.8f), stone);
                    Part(PrimitiveType.Sphere, lod1, "RockLOD1", new Vector3(0f, 0.6f, 0f), new Vector3(1.9f, 1.2f, 1.7f), stone);
                    break;
                case HimalayanKitAsset.SnowIceOutcrop:
                    Part(PrimitiveType.Cube, lod0, "IceBlock", new Vector3(0f, 0.9f, 0f), new Vector3(2.4f, 1.8f, 2.1f), snowIce);
                    Part(PrimitiveType.Cube, lod1, "IceLOD1", new Vector3(0f, 0.9f, 0f), new Vector3(2.3f, 1.7f, 2.0f), snowIce);
                    break;
                case HimalayanKitAsset.WaterfallFeature:
                    Part(PrimitiveType.Cube, lod0, "CascadeSheet", new Vector3(0f, 6.0f, 0f), new Vector3(4.2f, 12f, 0.35f), snowIce, false);
                    Part(PrimitiveType.Cube, lod1, "CascadeLOD1", new Vector3(0f, 6.0f, 0f), new Vector3(4.0f, 12f, 0.35f), snowIce, false);
                    break;
            }

            SetupLodGroup(root, lod0, lod1);
            return root;
        }

        private static void BuildHouseSilhouette(Transform lod0, Transform lod1, float w, float h, float d, Material wall, Material roof, Material trim, Material glow)
        {
            Part(PrimitiveType.Cube, lod0, "Walls", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wall);
            Part(PrimitiveType.Cube, lod0, "Roof", new Vector3(0f, h + 0.55f, 0f), new Vector3(w + 0.9f, 0.9f, d + 0.9f), roof);
            Part(PrimitiveType.Cube, lod0, "Door", new Vector3(0f, 1.15f, d * 0.5f + 0.05f), new Vector3(1.2f, 2.2f, 0.1f), trim);
            Part(PrimitiveType.Cube, lod0, "WindowGlow", new Vector3(w * 0.25f, h * 0.55f, d * 0.5f + 0.06f), new Vector3(1.2f, 1.0f, 0.08f), glow);
            Part(PrimitiveType.Cube, lod1, "SimpleMassLOD1", new Vector3(0f, h * 0.55f, 0f), new Vector3(w, h + 0.8f, d), wall);
        }

        private static void SetupLodGroup(GameObject root, Transform lod0, Transform lod1)
        {
            var lodGroup = root.AddComponent<LODGroup>();
            var r0 = lod0.GetComponentsInChildren<Renderer>();
            var r1 = lod1.GetComponentsInChildren<Renderer>();
            lodGroup.SetLODs(new[]
            {
                new LOD(0.18f, r0),
                new LOD(0.03f, r1)
            });
            lodGroup.RecalculateBounds();
        }

        private static Material InstancedMat(string key, Color color, float smooth, float metallic = 0f)
        {
            Material m = MaterialFactory.CreateLit(key, color, smooth, metallic);
            m.enableInstancing = true;
            return m;
        }

        private static void Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null)
                {
                    if (Application.isPlaying) Object.Destroy(col);
                    else Object.DestroyImmediate(col);
                }
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
