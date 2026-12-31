using System.Collections.Generic;
using NepalTrek.Core;
using NepalTrek.Trekking;
using UnityEngine;

namespace NepalTrek.World
{
    /// <summary>
    /// Populates the Stage 1 Himalayan valley with Nepal-inspired landmarks:
    /// pine & rhododendron forests, stone mountain teahouses, stupas, cairns, and swaying prayer flags.
    /// </summary>
    public class NepalEnvironmentPopulator : MonoBehaviour
    {
        private readonly List<Transform> _prayerFlags = new List<Transform>();
        private readonly List<float> _flagPhases = new List<float>();

        public void Populate(HimalayanTerrainGenerator terrain)
        {
            if (terrain == null || terrain.GeneratedTerrain == null) return;

            var rng = new System.Random(108);
            BuildVillage(terrain, 75f, "Lower Trailhead Village (Pokhara Foothills)", 3, rng);
            BuildVillage(terrain, 430f, "Upper Mountain Village (Ghandruk Overlook)", 4, rng);
            BuildPrayerFlagLines(terrain);
            BuildForestAndRocks(terrain, rng);
            BuildTrailCairns(terrain);
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < _prayerFlags.Count; i++)
            {
                Transform f = _prayerFlags[i];
                if (f == null) continue;
                float sway = Mathf.Sin(t * 3.2f + _flagPhases[i]) * 16f
                           + Mathf.Sin(t * 5.8f + _flagPhases[i] * 1.7f) * 6f;
                f.localRotation = Quaternion.Euler(0f, 0f, sway);
            }
        }

        private void BuildVillage(HimalayanTerrainGenerator terrain, float centerZ, string villageName, int houseCount, System.Random rng)
        {
            var root = new GameObject(villageName).transform;
            root.SetParent(transform, false);

            float cx = terrain.GetTrailCenterX(centerZ);
            Material stoneMat = MaterialFactory.CreateLit("VillageStone", new Color(0.52f, 0.50f, 0.46f), 0.1f);
            Material plasterMat = MaterialFactory.CreateLit("VillagePlaster", new Color(0.90f, 0.87f, 0.80f), 0.15f);
            Material timberMat = MaterialFactory.CreateLit("VillageTimber", new Color(0.36f, 0.22f, 0.13f), 0.2f);
            Material windowMat = MaterialFactory.CreateEmissive("TeahouseWindow", new Color(1f, 0.85f, 0.55f), new Color(0.85f, 0.55f, 0.15f));
            Color[] roofColors =
            {
                new Color(0.20f, 0.40f, 0.65f),
                new Color(0.68f, 0.22f, 0.18f),
                new Color(0.22f, 0.48f, 0.30f),
                new Color(0.34f, 0.36f, 0.40f)
            };

            for (int i = 0; i < houseCount; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float x = cx + side * (14f + (i / 2) * 11f);
                float z = centerZ + (i - houseCount * 0.5f) * 12f;
                float y = terrain.SampleGroundHeight(x, z);

                var house = new GameObject($"MountainTeahouse_{i + 1}").transform;
                house.SetParent(root, false);
                house.position = new Vector3(x, y, z);
                house.rotation = Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f);

                float w = 7.5f + (float)rng.NextDouble() * 2.5f;
                float d = 5.5f + (float)rng.NextDouble() * 1.5f;
                float h = 4.2f;

                CreateBox("StoneFoundation", house, new Vector3(0f, -0.5f, 0f), new Vector3(w + 0.8f, 2.5f, d + 0.8f), stoneMat);
                CreateBox("MainWalls", house, new Vector3(0f, h * 0.5f + 0.5f, 0f), new Vector3(w, h, d), plasterMat);

                Material roofMat = MaterialFactory.CreateLit($"Roof_{i % roofColors.Length}", roofColors[i % roofColors.Length], 0.25f);
                Transform roofL = CreateBox("RoofLeft", house, new Vector3(0f, h + 1.15f, -d * 0.28f), new Vector3(w + 1.2f, 0.22f, d * 0.68f), roofMat);
                roofL.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                Transform roofR = CreateBox("RoofRight", house, new Vector3(0f, h + 1.15f, d * 0.28f), new Vector3(w + 1.2f, 0.22f, d * 0.68f), roofMat);
                roofR.localRotation = Quaternion.Euler(22f, 0f, 0f);

                // Door & glowing windows facing the trail (+Z in local space)
                CreateBox("Door", house, new Vector3(0f, 1.85f, d * 0.5f + 0.05f), new Vector3(1.3f, 2.3f, 0.12f), timberMat);
                CreateBox("WindowLeft", house, new Vector3(-w * 0.28f, 2.8f, d * 0.5f + 0.06f), new Vector3(1.2f, 1.0f, 0.1f), windowMat);
                CreateBox("WindowRight", house, new Vector3(w * 0.28f, 2.8f, d * 0.5f + 0.06f), new Vector3(1.2f, 1.0f, 0.1f), windowMat);
            }

            // Build a white-and-gold Nepali Stupa (Chorten) overlooking the village
            BuildStupa(root, cx - 10f, centerZ + 18f, terrain);

            // Interactive Teahouse Rest Point (Stage 2)
            BuildInteractableLandmark(root, cx + 6f, centerZ, terrain, InteractableKind.TeahouseRest,
                villageName, "Rest by the teahouse hearth to recover and acclimatize.", new Color(0.95f, 0.65f, 0.20f));

            // Mountain Water Spring (Stage 2)
            BuildInteractableLandmark(root, cx - 7f, centerZ - 8f, terrain, InteractableKind.WaterSpring,
                "Himalayan Stone Water Tap", "Fresh glacial spring water.", new Color(0.22f, 0.64f, 0.92f));

            // Trail Signpost (Stage 2)
            BuildInteractableLandmark(root, cx + 4.5f, centerZ + 10f, terrain, InteractableKind.TrailSignpost,
                "Trail Signpost", "North: Ghandruk Overlook & Poon Hill · South: Pokhara Foothills", new Color(0.55f, 0.36f, 0.18f));
        }

        private void BuildInteractableLandmark(Transform parent, float x, float z, HimalayanTerrainGenerator terrain, InteractableKind kind, string title, string message, Color accentColor)
        {
            float y = terrain.SampleGroundHeight(x, z);
            var go = new GameObject($"Interactable_{kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, z);

            Material accentMat = MaterialFactory.CreateLit($"Accent_{kind}", accentColor, 0.35f);
            if (kind == InteractableKind.WaterSpring)
            {
                Material stoneMat = MaterialFactory.CreateLit("SpringStone", new Color(0.48f, 0.48f, 0.46f), 0.15f);
                CreateBox("Basin", go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 1.6f), stoneMat);
                CreateBox("WaterSurface", go.transform, new Vector3(0f, 0.68f, 0f), new Vector3(1.25f, 0.12f, 1.25f), accentMat);
            }
            else if (kind == InteractableKind.TrailSignpost)
            {
                CreateBox("Post", go.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.18f, 2.2f, 0.18f), accentMat);
                CreateBox("Board", go.transform, new Vector3(0f, 1.9f, 0f), new Vector3(1.5f, 0.45f, 0.12f), accentMat);
            }
            else
            {
                // Teahouse hearth / rest lantern marker
                Material hearthMat = MaterialFactory.CreateEmissive("TeahouseHearth", accentColor, accentColor * 1.4f);
                CreateBox("RestBench", go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.0f, 0.45f, 0.8f), accentMat);
                CreateBox("WarmLantern", go.transform, new Vector3(1.2f, 0.9f, 0f), new Vector3(0.32f, 0.42f, 0.32f), hearthMat);
            }

            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 3.2f;
            trigger.center = new Vector3(0f, 1.0f, 0f);

            var point = go.AddComponent<TrekInteractablePoint>();
            point.Configure(kind, title, message);
        }

        private void BuildStupa(Transform parent, float x, float z, HimalayanTerrainGenerator terrain)
        {
            float y = terrain.SampleGroundHeight(x, z);
            var stupa = new GameObject("HimalayanStupa").transform;
            stupa.SetParent(parent, false);
            stupa.position = new Vector3(x, y, z);

            Material whiteMat = MaterialFactory.CreateLit("StupaWhite", new Color(0.95f, 0.95f, 0.92f), 0.2f);
            Material goldMat = MaterialFactory.CreateLit("StupaGold", new Color(0.90f, 0.72f, 0.22f), 0.65f, 0.55f);

            CreateBox("PlinthBase", stupa, new Vector3(0f, 0.6f, 0f), new Vector3(4.6f, 1.2f, 4.6f), whiteMat);
            CreateBox("PlinthStep", stupa, new Vector3(0f, 1.5f, 0f), new Vector3(3.6f, 0.7f, 3.6f), whiteMat);

            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Dome";
            dome.transform.SetParent(stupa, false);
            dome.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            dome.transform.localScale = new Vector3(3.2f, 2.5f, 3.2f);
            dome.GetComponent<Renderer>().sharedMaterial = whiteMat;

            CreateBox("Harmika", stupa, new Vector3(0f, 3.9f, 0f), new Vector3(1.3f, 0.9f, 1.3f), goldMat);

            GameObject spire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spire.name = "Spire";
            spire.transform.SetParent(stupa, false);
            spire.transform.localPosition = new Vector3(0f, 5.4f, 0f);
            spire.transform.localScale = new Vector3(0.45f, 1.3f, 0.45f);
            spire.GetComponent<Renderer>().sharedMaterial = goldMat;
        }

        private void BuildPrayerFlagLines(HimalayanTerrainGenerator terrain)
        {
            var root = new GameObject("PrayerFlags").transform;
            root.SetParent(transform, false);

            Material poleMat = MaterialFactory.CreateLit("BambooPole", new Color(0.44f, 0.32f, 0.18f), 0.15f);
            Color[] colors =
            {
                new Color(0.16f, 0.42f, 0.78f), // Blue - Sky
                new Color(0.95f, 0.95f, 0.95f), // White - Air
                new Color(0.80f, 0.20f, 0.18f), // Red - Fire
                new Color(0.18f, 0.56f, 0.30f), // Green - Water
                new Color(0.94f, 0.76f, 0.16f)  // Yellow - Earth
            };

            Material[] flagMats = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                flagMats[i] = MaterialFactory.CreateLit($"PrayerFlag_{i}", colors[i], 0.1f, 0f, doubleSided: true);

            for (float z = 90f; z <= 460f; z += 55f)
            {
                float cx = terrain.GetTrailCenterX(z);
                float ax = cx - 7.5f;
                float bx = cx + 7.5f;
                float ay = terrain.SampleGroundHeight(ax, z);
                float by = terrain.SampleGroundHeight(bx, z);

                CreatePole(root, new Vector3(ax, ay, z), 5.5f, poleMat);
                CreatePole(root, new Vector3(bx, by, z), 5.5f, poleMat);

                const int flagCount = 12;
                for (int i = 0; i < flagCount; i++)
                {
                    float t = (i + 0.5f) / flagCount;
                    float fx = Mathf.Lerp(ax, bx, t);
                    float sag = Mathf.Sin(t * Mathf.PI) * 0.85f;
                    float fy = Mathf.Lerp(ay, by, t) + 5.1f - sag;

                    GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    flag.name = $"Flag_{i}";
                    Destroy(flag.GetComponent<Collider>());
                    flag.transform.SetParent(root, false);
                    flag.transform.position = new Vector3(fx, fy, z);
                    flag.transform.localScale = new Vector3(0.75f, 0.55f, 1f);
                    flag.GetComponent<Renderer>().sharedMaterial = flagMats[i % flagMats.Length];

                    _prayerFlags.Add(flag.transform);
                    _flagPhases.Add(i * 0.65f + z * 0.03f);
                }
            }
        }

        private void BuildForestAndRocks(HimalayanTerrainGenerator terrain, System.Random rng)
        {
            var root = new GameObject("HimalayanFloraAndRocks").transform;
            root.SetParent(transform, false);

            Material trunkMat = MaterialFactory.CreateLit("PineTrunk", new Color(0.35f, 0.24f, 0.15f), 0.1f);
            Material pineMat = MaterialFactory.CreateLit("HimalayanPine", new Color(0.14f, 0.32f, 0.17f), 0.12f);
            Material rhodoMat = MaterialFactory.CreateLit("LaliGuransRhododendron", new Color(0.76f, 0.14f, 0.22f), 0.2f);
            Material rockMat = MaterialFactory.CreateLit("MountainBoulder", new Color(0.45f, 0.44f, 0.42f), 0.1f);

            int treesPlaced = 0;
            for (int attempt = 0; attempt < 900 && treesPlaced < 260; attempt++)
            {
                float x = 35f + (float)rng.NextDouble() * (terrain.TerrainWidth - 70f);
                float z = 35f + (float)rng.NextDouble() * (terrain.TerrainLength - 70f);

                if (terrain.DistanceToTrail(x, z) < 11f) continue;

                float y = terrain.SampleGroundHeight(x, z);
                float alt = terrain.GetAltitudeMeters(y);
                if (alt > 2050f) continue; // Above local treeline

                var tree = new GameObject("HimalayanPine").transform;
                tree.SetParent(root, false);
                tree.position = new Vector3(x, y - 0.15f, z);
                float scale = 0.8f + (float)rng.NextDouble() * 0.85f;
                tree.localScale = Vector3.one * scale;

                GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(tree, false);
                trunk.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                trunk.transform.localScale = new Vector3(0.4f, 1.4f, 0.4f);
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                // Two-tiered foliage canopy
                CreateCanopy(tree, new Vector3(0f, 3.6f, 0f), new Vector3(2.8f, 2.5f, 2.8f), pineMat);
                CreateCanopy(tree, new Vector3(0f, 5.5f, 0f), new Vector3(1.9f, 2.1f, 1.9f), pineMat);

                // Occasional Nepal national flower (Rhododendron / Lali Gurans) shrub nearby
                if (rng.NextDouble() < 0.22)
                {
                    GameObject bloom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(bloom.GetComponent<Collider>());
                    bloom.transform.SetParent(tree, false);
                    bloom.transform.localPosition = new Vector3(1.4f, 0.8f, 0.9f);
                    bloom.transform.localScale = new Vector3(1.3f, 0.95f, 1.3f);
                    bloom.GetComponent<Renderer>().sharedMaterial = rhodoMat;
                }

                treesPlaced++;
            }

            // Scatter mountain rocks along ridges
            for (int i = 0; i < 80; i++)
            {
                float x = 40f + (float)rng.NextDouble() * (terrain.TerrainWidth - 80f);
                float z = 40f + (float)rng.NextDouble() * (terrain.TerrainLength - 80f);
                if (terrain.DistanceToTrail(x, z) < 7f) continue;

                float y = terrain.SampleGroundHeight(x, z);
                GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulder.name = "MountainBoulder";
                boulder.transform.SetParent(root, false);
                float sx = 1.2f + (float)rng.NextDouble() * 2.4f;
                float sy = 0.8f + (float)rng.NextDouble() * 1.4f;
                float sz = 1.2f + (float)rng.NextDouble() * 2.2f;
                boulder.transform.position = new Vector3(x, y + sy * 0.25f, z);
                boulder.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                boulder.transform.localScale = new Vector3(sx, sy, sz);
                boulder.GetComponent<Renderer>().sharedMaterial = rockMat;
            }
        }

        private void BuildTrailCairns(HimalayanTerrainGenerator terrain)
        {
            var root = new GameObject("TrailCairns").transform;
            root.SetParent(transform, false);
            Material cairnMat = MaterialFactory.CreateLit("CairnStone", new Color(0.56f, 0.54f, 0.50f), 0.1f);

            for (float z = 110f; z <= 410f; z += 40f)
            {
                float x = terrain.GetTrailCenterX(z) + 4.8f;
                float y = terrain.SampleGroundHeight(x, z);
                var cairn = new GameObject("TrailCairn").transform;
                cairn.SetParent(root, false);
                cairn.position = new Vector3(x, y, z);

                CreateBox("Stone1", cairn, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.9f), cairnMat);
                CreateBox("Stone2", cairn, new Vector3(0f, 0.65f, 0f), new Vector3(0.65f, 0.35f, 0.65f), cairnMat);
                CreateBox("Stone3", cairn, new Vector3(0f, 0.95f, 0f), new Vector3(0.4f, 0.25f, 0.4f), cairnMat);
            }
        }

        private static Transform CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static void CreatePole(Transform parent, Vector3 basePos, float height, Material mat)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "PrayerFlagPole";
            pole.transform.SetParent(parent, false);
            pole.transform.position = basePos + Vector3.up * (height * 0.5f);
            pole.transform.localScale = new Vector3(0.14f, height * 0.5f, 0.14f);
            pole.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateCanopy(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(canopy.GetComponent<Collider>());
            canopy.name = "PineCanopy";
            canopy.transform.SetParent(parent, false);
            canopy.transform.localPosition = localPos;
            canopy.transform.localScale = scale;
            canopy.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
