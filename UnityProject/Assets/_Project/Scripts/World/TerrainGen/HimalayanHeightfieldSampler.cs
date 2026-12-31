using UnityEngine;

namespace NepalTrek.World.TerrainGen
{
    /// <summary>
    /// Deterministic world-space Himalayan heightfield sampler and multi-tile Unity Terrain generator.
    /// Guarantees seamless edge continuity across neighboring terrain tiles with zero cracks.
    /// </summary>
    public static class HimalayanHeightfieldSampler
    {
        public static float GetValleyCenterX(float worldZ, HimalayanTerrainProfile p)
        {
            float s = (p.seed % 997) * 0.01f;
            return 260f + Mathf.Sin(worldZ * 0.0045f + s) * 145f + Mathf.Sin(worldZ * 0.011f + s * 2f) * 52f;
        }

        /// <summary>
        /// Evaluates normalized height [0..1] for any continuous world coordinate (worldX, worldZ).
        /// </summary>
        public static float SampleNormalizedHeight(float worldX, float worldZ, HimalayanTerrainProfile p)
        {
            float ox = (p.seed * 13.37f) % 4096f;
            float oz = (p.seed * 29.71f) % 4096f;

            // Domain warp for organic Himalayan folded ridges
            float warpX = (Mathf.PerlinNoise(worldX * 0.0012f + ox, worldZ * 0.0012f + oz) - 0.5f) * 140f;
            float warpZ = (Mathf.PerlinNoise(worldX * 0.0012f + ox + 17f, worldZ * 0.0012f + oz + 31f) - 0.5f) * 140f;
            float wx = worldX + warpX;
            float wz = worldZ + warpZ;

            // Ridged multifractal mountain ranges (4 octaves)
            float ridgeSum = 0f;
            float amp = 0.55f;
            float freq = 0.0015f;
            float weight = 1f;
            for (int o = 0; o < 4; o++)
            {
                float n = Mathf.PerlinNoise(wx * freq + ox + o * 53f, wz * freq + oz + o * 97f);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                r = Mathf.Pow(Mathf.Clamp01(r), p.ridgeSharpness) * weight;
                weight = Mathf.Clamp01(r * 1.6f);
                ridgeSum += r * amp;
                freq *= 2.15f;
                amp *= 0.48f * Mathf.Lerp(0.75f, 1.15f, p.roughness);
            }

            // Rolling foothills & plains blend
            float hills = Mathf.PerlinNoise(worldX * 0.0038f + ox, worldZ * 0.0038f + oz) * 0.18f;
            float plainMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f,
                Mathf.PerlinNoise(worldX * 0.0009f + ox + 111f, worldZ * 0.0009f + oz + 222f)));

            // Valley corridor rising gently toward higher north-east ranges
            float valleyX = GetValleyCenterX(worldZ, p);
            float distToValley = Mathf.Abs(worldX - valleyX);
            float valleyWall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.valleyWidth * 0.4f, p.valleyWidth * 3.4f, distToValley));

            float baseElevation = 0.09f + Mathf.Clamp01(worldZ / 2400f) * 0.24f;
            float mountainContrib = ridgeSum * p.mountainHeightScale * Mathf.Lerp(1f, 1f - p.plainFactor, plainMask);
            float h = baseElevation + valleyWall * (0.08f + mountainContrib * 0.72f) + hills * (0.25f + 0.75f * valleyWall);

            // Carve valley river channel
            if (p.carveValleyRiver)
            {
                float riverBlend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.riverWidth * 0.35f, p.riverWidth * 1.4f, distToValley));
                h -= riverBlend * (p.riverDepthMeters / p.maxHeightMeters);
            }

            // Carve natural lake basin
            if (p.carveLakeBasin)
            {
                float dLake = Vector2.Distance(new Vector2(worldX, worldZ), p.lakeCenterXZ);
                float lakeMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.lakeRadius * 0.55f, p.lakeRadius * 1.35f, dLake));
                float targetLakeBottom = Mathf.Max(0.02f, (p.lakeWaterLevelMeters - p.lakeDepthMeters) / p.maxHeightMeters);
                h = Mathf.Lerp(h, targetLakeBottom, lakeMask * 0.92f);
            }

            // Flatten village & campsite plateaus
            if (p.villageFlatZones != null)
            {
                for (int i = 0; i < p.villageFlatZones.Count; i++)
                {
                    VillageFlatZone z = p.villageFlatZones[i];
                    float d = Vector2.Distance(new Vector2(worldX, worldZ), z.worldCenterXZ);
                    if (d < z.flatRadius + z.blendWidth)
                    {
                        float flatMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(z.flatRadius, z.flatRadius + Mathf.Max(1f, z.blendWidth), d));
                        float centerH = baseElevation + 0.04f;
                        h = Mathf.Lerp(h, centerH, flatMask * 0.9f);
                    }
                }
            }

            return Mathf.Clamp01(h);
        }

        /// <summary>
        /// Applies a fast thermal-erosion slope relaxation pass that softens jagged noise into believable talus slopes
        /// while preserving outer tile border vertices so neighboring tiles remain 100% seamless.
        /// </summary>
        public static void ApplyErosionPass(float[,] heights, float erosionStrength)
        {
            if (erosionStrength <= 0.01f) return;
            int res = heights.GetLength(0);
            int iterations = Mathf.Clamp(Mathf.RoundToInt(erosionStrength * 6f), 1, 6);
            float talus = Mathf.Lerp(0.012f, 0.004f, erosionStrength);

            for (int iter = 0; iter < iterations; iter++)
            {
                for (int z = 1; z < res - 1; z++)
                {
                    for (int x = 1; x < res - 1; x++)
                    {
                        float h = heights[z, x];
                        float avg = (heights[z - 1, x] + heights[z + 1, x] + heights[z, x - 1] + heights[z, x + 1]) * 0.25f;
                        float diff = h - avg;
                        if (Mathf.Abs(diff) > talus)
                        {
                            heights[z, x] = h - diff * (0.28f * erosionStrength);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Builds a complete Unity Terrain tile at grid coordinate (tileX, tileZ) with 5 biome layers.
        /// </summary>
        public static Terrain GenerateTile(HimalayanTerrainProfile profile, int tileX, int tileZ, Transform parent, TerrainLayer[] sharedLayers)
        {
            int res = (int)profile.heightmapResolution;
            float size = profile.tileSizeMeters;
            float originX = tileX * size;
            float originZ = tileZ * size;

            var data = new TerrainData
            {
                heightmapResolution = res,
                alphamapResolution = profile.alphamapResolution,
                size = new Vector3(size, profile.maxHeightMeters, size)
            };

            float[,] heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                float worldZ = originZ + ((float)z / (res - 1)) * size;
                for (int x = 0; x < res; x++)
                {
                    float worldX = originX + ((float)x / (res - 1)) * size;
                    heights[z, x] = SampleNormalizedHeight(worldX, worldZ, profile);
                }
            }

            ApplyErosionPass(heights, profile.erosionStrength);
            data.SetHeights(0, 0, heights);

            data.terrainLayers = sharedLayers ?? CreateFiveBiomeLayers();
            PaintFiveBiomeSplatmap(data, profile, originX, originZ);

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = $"HimalayanTile_{tileX}_{tileZ}";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(originX, 0f, originZ);
            go.isStatic = true;

            Terrain terrain = go.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 5f;
            Shader urpTerrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (urpTerrain != null) terrain.materialTemplate = new Material(urpTerrain);

            return terrain;
        }

        public static TerrainLayer[] CreateFiveBiomeLayers()
        {
            return new[]
            {
                MakeLayer("Layer0_Grass", new Color(0.24f, 0.42f, 0.19f), new Color(0.32f, 0.48f, 0.22f), 14f),
                MakeLayer("Layer1_Soil", new Color(0.42f, 0.33f, 0.22f), new Color(0.33f, 0.26f, 0.18f), 10f),
                MakeLayer("Layer2_Rock", new Color(0.42f, 0.41f, 0.40f), new Color(0.28f, 0.27f, 0.27f), 18f),
                MakeLayer("Layer3_Gravel", new Color(0.55f, 0.52f, 0.46f), new Color(0.45f, 0.42f, 0.38f), 8f),
                MakeLayer("Layer4_Snow", new Color(0.94f, 0.96f, 1.0f), new Color(0.84f, 0.89f, 0.96f), 16f)
            };
        }

        private static TerrainLayer MakeLayer(string name, Color a, Color b, float tileSize)
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.65f + Mathf.PerlinNoise(x * 0.38f + 5f, y * 0.38f + 9f) * 0.35f;
                    tex.SetPixel(x, y, Color.Lerp(a, b, n));
                }
            }
            tex.Apply();
            return new TerrainLayer { name = name, diffuseTexture = tex, tileSize = new Vector2(tileSize, tileSize), smoothness = 0.08f };
        }

        private static void PaintFiveBiomeSplatmap(TerrainData data, HimalayanTerrainProfile p, float originX, float originZ)
        {
            int aw = data.alphamapWidth;
            int ah = data.alphamapHeight;
            float[,,] alpha = new float[ah, aw, 5];

            for (int y = 0; y < ah; y++)
            {
                float nz = (float)y / (ah - 1);
                float worldZ = originZ + nz * p.tileSizeMeters;

                for (int x = 0; x < aw; x++)
                {
                    float nx = (float)x / (aw - 1);
                    float worldX = originX + nx * p.tileSizeMeters;

                    float hNorm = data.GetInterpolatedHeight(nx, nz) / p.maxHeightMeters;
                    float slope = data.GetSteepness(nx, nz);
                    float distRiver = Mathf.Abs(worldX - GetValleyCenterX(worldZ, p));

                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.rockSlopeDegrees - 8f, p.rockSlopeDegrees + 12f, slope));
                    float snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.snowAltitudeNormalized - 0.08f, p.snowAltitudeNormalized + 0.10f, hNorm)) * (1f - rock * 0.6f);
                    float gravel = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.riverWidth * 0.6f, p.riverWidth + p.gravelRiverBankWidth, distRiver));
                    float soil = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.54f, hNorm)) * (1f - rock) * (1f - snow) * 0.65f;
                    float grass = Mathf.Max(0.05f, 1f - Mathf.Clamp01(rock + snow + gravel + soil));

                    float sum = grass + soil + rock + gravel + snow;
                    alpha[y, x, 0] = grass / sum;
                    alpha[y, x, 1] = soil / sum;
                    alpha[y, x, 2] = rock / sum;
                    alpha[y, x, 3] = gravel / sum;
                    alpha[y, x, 4] = snow / sum;
                }
            }

            data.SetAlphamaps(0, 0, alpha);
        }

        public static void StitchNeighbors(Terrain[,] grid)
        {
            int cols = grid.GetLength(0);
            int rows = grid.GetLength(1);
            for (int x = 0; x < cols; x++)
            {
                for (int z = 0; z < rows; z++)
                {
                    Terrain t = grid[x, z];
                    if (t == null) continue;
                    Terrain left = x > 0 ? grid[x - 1, z] : null;
                    Terrain right = x < cols - 1 ? grid[x + 1, z] : null;
                    Terrain bottom = z > 0 ? grid[x, z - 1] : null;
                    Terrain top = z < rows - 1 ? grid[x, z + 1] : null;
                    t.SetNeighbors(left, top, right, bottom);
                }
            }
        }
    }
}
