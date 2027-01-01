using UnityEngine;

namespace NepalTrek.World
{
    /// <summary>
    /// Generates the Stage 1 Nepal-inspired Himalayan valley terrain (foothills rising toward
    /// a Ghandruk-inspired mountain ridge) with a carved walkable trekking trail and URP TerrainLayers.
    /// </summary>
    public class HimalayanTerrainGenerator : MonoBehaviour
    {
        [Header("Terrain Dimensions")]
        [SerializeField] private int heightmapResolution = 513;
        [SerializeField] private float terrainWidth = 600f;
        [SerializeField] private float terrainLength = 600f;
        [SerializeField] private float terrainHeight = 160f;
        [SerializeField] private float baseAltitudeMeters = 1520f;
        [SerializeField] private float altitudeScalePerMeter = 4.2f;
        [SerializeField] private int worldSeed = 2026;

        public Terrain GeneratedTerrain { get; private set; }
        public Vector3 SpawnPosition { get; private set; }
        public Vector3 UpperVillagePosition { get; private set; }
        /// <summary>Road end (Nayapul Trailhead). Vehicles stop here; the foot trail goes on north.</summary>
        public Vector3 TrailheadPosition { get; private set; }
        public float TerrainWidth => terrainWidth;
        public float TerrainLength => terrainLength;

        // Vehicle road zone: Kathmandu (SpawnPosition, z~75) to the trailhead (z~205).
        public const float RoadStartZ = 62f;
        public const float RoadEndZ = 205f;
        public const float RoadHalfWidth = 8f;

        public void Generate()
        {
            if (GeneratedTerrain != null) return;

            var terrainData = new TerrainData
            {
                heightmapResolution = heightmapResolution,
                alphamapResolution = 256,
                size = new Vector3(terrainWidth, terrainHeight, terrainLength)
            };

            BuildHeightmap(terrainData);
            BuildTerrainLayers(terrainData);
            PaintSplatmap(terrainData);

            GameObject terrainGo = Terrain.CreateTerrainGameObject(terrainData);
            terrainGo.name = "HimalayanValleyTerrain";
            terrainGo.transform.SetParent(transform, false);
            terrainGo.transform.position = Vector3.zero;
            terrainGo.isStatic = true;

            GeneratedTerrain = terrainGo.GetComponent<Terrain>();
            GeneratedTerrain.drawInstanced = true;
            GeneratedTerrain.heightmapPixelError = 5f;

            // Ensure URP-compatible terrain material
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                GeneratedTerrain.materialTemplate = new Material(terrainShader);
            }

            float startZ = 75f;
            float startX = GetTrailCenterX(startZ);
            SpawnPosition = new Vector3(startX, SampleGroundHeight(startX, startZ) + 0.15f, startZ);

            float upperZ = 430f;
            float upperX = GetTrailCenterX(upperZ);
            UpperVillagePosition = new Vector3(upperX, SampleGroundHeight(upperX, upperZ), upperZ);

            float roadEndX = GetTrailCenterX(RoadEndZ);
            TrailheadPosition = new Vector3(roadEndX, SampleGroundHeight(roadEndX, RoadEndZ), RoadEndZ);
        }

        /// <summary>
        /// True when the point is on the vehicle road (Kathmandu to Nayapul Trailhead).
        /// Vehicles cannot drive outside this zone.
        /// </summary>
        public bool IsOnRoad(float worldX, float worldZ)
        {
            if (worldZ < RoadStartZ - 6f || worldZ > RoadEndZ + 3f) return false;
            return Mathf.Abs(worldX - GetTrailCenterX(worldZ)) <= RoadHalfWidth;
        }

        /// <summary>
        /// Winding valley trail centerline X coordinate for a given world Z coordinate.
        /// </summary>
        public float GetTrailCenterX(float worldZ)
        {
            float halfW = terrainWidth * 0.5f;
            return halfW
                + Mathf.Sin(worldZ * 0.014f) * 58f
                + Mathf.Sin(worldZ * 0.031f + 1.2f) * 22f;
        }

        public float DistanceToTrail(float worldX, float worldZ)
        {
            return Mathf.Abs(worldX - GetTrailCenterX(worldZ));
        }

        public float SampleGroundHeight(float worldX, float worldZ)
        {
            if (GeneratedTerrain == null) return 0f;
            return GeneratedTerrain.SampleHeight(new Vector3(worldX, 0f, worldZ))
                + GeneratedTerrain.transform.position.y;
        }

        public float GetAltitudeMeters(float worldY)
        {
            return baseAltitudeMeters + worldY * altitudeScalePerMeter;
        }

        private void BuildHeightmap(TerrainData data)
        {
            int res = data.heightmapResolution;
            float[,] heights = new float[res, res];
            float seedOffsetX = (worldSeed % 997) * 1.37f;
            float seedOffsetZ = (worldSeed % 547) * 2.19f;

            for (int zIdx = 0; zIdx < res; zIdx++)
            {
                float nz = (float)zIdx / (res - 1);
                float worldZ = nz * terrainLength;
                float trailX = GetTrailCenterX(worldZ);

                // Steady valley ascent from south (trailhead) to north (Annapurna ridge)
                float trailBaseH = 0.07f + nz * 0.34f + Mathf.Sin(worldZ * 0.025f) * 0.012f;

                for (int xIdx = 0; xIdx < res; xIdx++)
                {
                    float nx = (float)xIdx / (res - 1);
                    float worldX = nx * terrainWidth;
                    float dist = Mathf.Abs(worldX - trailX);

                    // Layered Himalayan ridges via multi-octave Perlin noise
                    float n1 = Mathf.PerlinNoise((nx * 3.2f) + seedOffsetX, (nz * 3.2f) + seedOffsetZ);
                    float n2 = Mathf.PerlinNoise((nx * 7.5f) + seedOffsetX, (nz * 7.5f) + seedOffsetZ);
                    float n3 = Mathf.PerlinNoise((nx * 16f) + seedOffsetX, (nz * 16f) + seedOffsetZ);
                    float ridge = 1f - Mathf.Abs(n1 * 2f - 1f);
                    ridge = ridge * ridge;

                    float valleyWall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18f, 195f, dist));
                    float mountainRelief = valleyWall * (0.14f + ridge * 0.42f + n2 * 0.14f + n3 * 0.04f);

                    // Distant tall Himalayan peak backdrop at north edge
                    float northBackdrop = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.76f, 0.98f, nz)) * (0.28f + ridge * 0.25f);

                    // Gentle rolling hills near the valley floor
                    float rolling = (n2 - 0.5f) * 0.04f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 36f, dist));

                    float h = trailBaseH + mountainRelief + northBackdrop + rolling;

                    // Flatten the walkable trekking trail corridor
                    float trailBlend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.5f, 11f, dist));
                    h = Mathf.Lerp(h, trailBaseH + (n3 - 0.5f) * 0.002f, trailBlend);

                    // Flatten village terraces around spawn (z~75) and upper village (z~430)
                    float dSpawn = Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(GetTrailCenterX(75f), 75f));
                    float dUpper = Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(GetTrailCenterX(430f), 430f));
                    float villageFlat = Mathf.Max(
                        1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 26f, dSpawn)),
                        1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 30f, dUpper))
                    );
                    h = Mathf.Lerp(h, trailBaseH, villageFlat * 0.85f);

                    // Flatten the wider vehicle road corridor from Kathmandu to the trailhead.
                    if (worldZ >= RoadStartZ - 12f && worldZ <= RoadEndZ + 8f)
                    {
                        float startFade = Mathf.Clamp01((worldZ - (RoadStartZ - 12f)) / 10f);
                        float endFade = Mathf.Clamp01(((RoadEndZ + 8f) - worldZ) / 8f);
                        float roadBlend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoadHalfWidth + 1f, RoadHalfWidth + 14f, dist));
                        h = Mathf.Lerp(h, trailBaseH, roadBlend * Mathf.Clamp01(startFade * endFade));
                    }

                    heights[zIdx, xIdx] = Mathf.Clamp01(h);
                }
            }

            data.SetHeights(0, 0, heights);
        }

        private void BuildTerrainLayers(TerrainData data)
        {
            TerrainLayer grassLayer = CreateProceduralLayer("HimalayanGrass", new Color(0.24f, 0.42f, 0.19f), new Color(0.32f, 0.48f, 0.22f), 12f);
            TerrainLayer trailLayer = CreateProceduralLayer("StoneTrail", new Color(0.49f, 0.42f, 0.32f), new Color(0.38f, 0.33f, 0.26f), 6f);
            TerrainLayer rockLayer = CreateProceduralLayer("HimalayanRock", new Color(0.42f, 0.40f, 0.39f), new Color(0.28f, 0.27f, 0.27f), 16f);
            TerrainLayer snowLayer = CreateProceduralLayer("AlpineSnow", new Color(0.93f, 0.96f, 1.0f), new Color(0.84f, 0.89f, 0.96f), 14f);

            data.terrainLayers = new[] { grassLayer, trailLayer, rockLayer, snowLayer };
        }

        private TerrainLayer CreateProceduralLayer(string layerName, Color colorA, Color colorB, float tileSize)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = layerName + "_Albedo",
                wrapMode = TextureWrapMode.Repeat
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.7f
                            + Mathf.PerlinNoise(x * 0.35f + 7f, y * 0.35f + 3f) * 0.3f;
                    tex.SetPixel(x, y, Color.Lerp(colorA, colorB, n));
                }
            }
            tex.Apply();

            return new TerrainLayer
            {
                name = layerName,
                diffuseTexture = tex,
                tileSize = new Vector2(tileSize, tileSize),
                smoothness = 0.08f,
                metallic = 0f
            };
        }

        private void PaintSplatmap(TerrainData data)
        {
            int aw = data.alphamapWidth;
            int ah = data.alphamapHeight;
            float[,,] alpha = new float[ah, aw, 4];

            for (int y = 0; y < ah; y++)
            {
                float nz = (float)y / (ah - 1);
                float worldZ = nz * terrainLength;

                for (int x = 0; x < aw; x++)
                {
                    float nx = (float)x / (aw - 1);
                    float worldX = nx * terrainWidth;

                    float hNorm = data.GetInterpolatedHeight(nx, nz) / terrainHeight;
                    float steepness = data.GetSteepness(nx, nz); // degrees 0..90
                    float dist = DistanceToTrail(worldX, worldZ);

                    float trailW;
                    if (worldZ >= RoadStartZ - 12f && worldZ <= RoadEndZ + 6f)
                    {
                        // Stone vehicle road: wider than the foot trail.
                        trailW = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoadHalfWidth - 0.5f, RoadHalfWidth + 2.5f, dist));
                    }
                    else
                    {
                        trailW = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.8f, 6.2f, dist));
                    }
                    float rockW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 44f, steepness));
                    float snowW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 0.74f, hNorm)) * (1f - rockW * 0.55f);
                    float grassW = Mathf.Max(0.05f, 1f - Mathf.Clamp01(rockW + snowW));

                    // Trail overrides grass/rock on the footpath
                    grassW *= (1f - trailW);
                    rockW *= (1f - trailW * 0.8f);

                    float sum = grassW + trailW + rockW + snowW;
                    if (sum <= 0.0001f) sum = 1f;

                    alpha[y, x, 0] = grassW / sum;
                    alpha[y, x, 1] = trailW / sum;
                    alpha[y, x, 2] = rockW / sum;
                    alpha[y, x, 3] = snowW / sum;
                }
            }

            data.SetAlphamaps(0, 0, alpha);
        }
    }
}
