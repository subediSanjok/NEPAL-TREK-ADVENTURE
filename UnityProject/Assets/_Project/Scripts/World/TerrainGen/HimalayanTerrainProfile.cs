using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.World.TerrainGen
{
    public enum MobileTerrainResolution
    {
        MobileLow_129 = 129,
        MobileBalanced_257 = 257,
        DesktopHigh_513 = 513
    }

    [Serializable]
    public struct VillageFlatZone
    {
        public string label;
        public Vector2 worldCenterXZ;
        public float flatRadius;
        public float blendWidth;
    }

    /// <summary>
    /// Editable ScriptableObject controlling procedural Himalayan terrain generation,
    /// multi-tile continuity, erosion, rivers, lakes, village plateaus, and 5-layer biome painting.
    /// </summary>
    [CreateAssetMenu(fileName = "HimalayanTerrainProfile", menuName = "Nepal Trek/World/Terrain Profile", order = 4)]
    public class HimalayanTerrainProfile : ScriptableObject
    {
        [Header("Seed & Tile Dimensions")]
        public int seed = 202604;
        public float tileSizeMeters = 512f;
        public float maxHeightMeters = 280f;
        public MobileTerrainResolution heightmapResolution = MobileTerrainResolution.MobileBalanced_257;
        public int alphamapResolution = 256;

        [Header("Himalayan Relief & Ridges")]
        [Range(0.2f, 2.0f)] public float mountainHeightScale = 1.0f;
        [Range(1.0f, 3.5f)] public float ridgeSharpness = 2.1f;
        [Range(0.2f, 1.5f)] public float roughness = 0.65f;
        [Range(0f, 1f)] public float erosionStrength = 0.45f;
        [Range(15f, 140f)] public float valleyWidth = 58f;
        [Range(0f, 0.5f)] public float plainFactor = 0.16f;

        [Header("River & Lake Basin")]
        public bool carveValleyRiver = true;
        public float riverWidth = 14f;
        public float riverDepthMeters = 8f;
        public bool carveLakeBasin = true;
        public Vector2 lakeCenterXZ = new Vector2(210f, 180f);
        public float lakeRadius = 68f;
        public float lakeDepthMeters = 14f;
        public float lakeWaterLevelMeters = 26f;

        [Header("Village & Campsite Flat Plateaus")]
        public List<VillageFlatZone> villageFlatZones = new List<VillageFlatZone>
        {
            new VillageFlatZone { label = "Lakeside Settlement", worldCenterXZ = new Vector2(285f, 175f), flatRadius = 28f, blendWidth = 22f },
            new VillageFlatZone { label = "Mountain Village", worldCenterXZ = new Vector2(520f, 460f), flatRadius = 32f, blendWidth = 26f },
            new VillageFlatZone { label = "Alpine Campsite", worldCenterXZ = new Vector2(690f, 740f), flatRadius = 18f, blendWidth = 18f }
        };

        [Header("5-Layer Biome Painting (Grass, Soil, Rock, Gravel, Snow)")]
        [Range(0f, 1f)] public float snowAltitudeNormalized = 0.58f;
        [Range(15f, 55f)] public float rockSlopeDegrees = 32f;
        public float gravelRiverBankWidth = 10f;
    }
}
