using UnityEngine;

namespace NepalTrek.World.Architecture
{
    /// <summary>
    /// Centralized URP-friendly terrain and world rendering configuration shared across all streamed regions.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldTerrainSettings", menuName = "Nepal Trek/World/Terrain Settings", order = 3)]
    public class WorldTerrainSettings : ScriptableObject
    {
        [Header("Unity Terrain Performance & LOD")]
        [Tooltip("Higher values reduce vertex count on distant Himalayan slopes for better mobile/WebGL FPS.")]
        [Range(1f, 20f)] public float heightmapPixelError = 5f;
        [Tooltip("Distance at which terrain switches to low-res composite basemap.")]
        public float basemapDistance = 450f;
        [Tooltip("Enable GPU instanced terrain rendering (recommended for URP).")]
        public bool drawInstanced = true;
        [Tooltip("Distance for grass/flower detail meshes.")]
        public float detailObjectDistance = 90f;
        [Tooltip("Distance for terrain trees before billboards.")]
        public float treeDistance = 450f;
        public float treeBillboardStart = 120f;
        public int maxMeshTrees = 120;

        [Header("Recommended URP World Defaults")]
        public float shadowDistance = 140f;
        [Range(1, 4)] public int shadowCascades = 2;
        public int msaaSampleCount = 2;
        public bool useSrpBatcher = true;

        public void ApplyToTerrain(Terrain terrain)
        {
            if (terrain == null) return;

            terrain.heightmapPixelError = heightmapPixelError;
            terrain.basemapDistance = basemapDistance;
            terrain.drawInstanced = drawInstanced;
            terrain.detailObjectDistance = detailObjectDistance;
            terrain.treeDistance = treeDistance;
            terrain.treeBillboardDistance = treeBillboardStart;
            terrain.treeMaximumFullLODCount = maxMeshTrees;

            Shader urpTerrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (urpTerrainShader != null && (terrain.materialTemplate == null || terrain.materialTemplate.shader != urpTerrainShader))
            {
                terrain.materialTemplate = new Material(urpTerrainShader) { name = "URP_HimalayanTerrainMat" };
            }
        }

        public void ApplyToAllActiveTerrains()
        {
            Terrain[] terrains = Terrain.activeTerrains;
            for (int i = 0; i < terrains.Length; i++)
            {
                ApplyToTerrain(terrains[i]);
            }
        }
    }
}
