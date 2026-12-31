using System.Collections.Generic;
using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.World.Routes
{
    public enum RouteCategory
    {
        PavedMountainRoad,
        DirtMountainRoad,
        NarrowFootpath,
        ForestTrail,
        SteepMountainTrail,
        RiverContour,
        Waterfall
    }

    /// <summary>
    /// Reusable terrain-conforming Catmull-Rom spline for Himalayan roads, trekking trails,
    /// rivers, and waterfalls. Supports manual Scene View editing, switchbacks, barriers, signs, and bridges.
    /// </summary>
    [ExecuteAlways]
    public class TerrainRouteSpline : MonoBehaviour
    {
        [Header("Route Configuration")]
        public RouteCategory category = RouteCategory.DirtMountainRoad;
        public string routeName = "Himalayan Mountain Route";
        public float widthMeters = 5.4f;
        public float surfaceOffsetY = 0.08f;
        [Range(4, 32)] public int samplesPerSegment = 14;
        public bool addRoadsideBarriers = true;
        public bool addSigns = true;
        public float barrierSpacingMeters = 16f;

        [Header("Control Points (World Space)")]
        public List<Vector3> controlPoints = new List<Vector3>();

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;

        public void ApplyCategoryDefaults()
        {
            switch (category)
            {
                case RouteCategory.PavedMountainRoad: widthMeters = 6.5f; addRoadsideBarriers = true; addSigns = true; break;
                case RouteCategory.DirtMountainRoad: widthMeters = 5.2f; addRoadsideBarriers = true; addSigns = true; break;
                case RouteCategory.NarrowFootpath: widthMeters = 1.6f; addRoadsideBarriers = false; addSigns = true; break;
                case RouteCategory.ForestTrail: widthMeters = 2.2f; addRoadsideBarriers = false; addSigns = true; break;
                case RouteCategory.SteepMountainTrail: widthMeters = 1.8f; addRoadsideBarriers = false; addSigns = true; break;
                case RouteCategory.RiverContour: widthMeters = 12.0f; addRoadsideBarriers = false; addSigns = false; break;
                case RouteCategory.Waterfall: widthMeters = 6.0f; addRoadsideBarriers = false; addSigns = false; break;
            }
        }

        public static float SampleAnyTerrainHeight(Vector3 worldPos)
        {
            Terrain[] terrains = Terrain.activeTerrains;
            for (int i = 0; i < terrains.Length; i++)
            {
                Terrain t = terrains[i];
                if (t == null || t.terrainData == null) continue;
                Vector3 tp = t.transform.position;
                Vector3 size = t.terrainData.size;
                if (worldPos.x >= tp.x && worldPos.x <= tp.x + size.x &&
                    worldPos.z >= tp.z && worldPos.z <= tp.z + size.z)
                {
                    return t.SampleHeight(worldPos) + tp.y;
                }
            }
            return worldPos.y;
        }

        public void SnapControlPointsToTerrain()
        {
            for (int i = 0; i < controlPoints.Count; i++)
            {
                Vector3 p = controlPoints[i];
                p.y = SampleAnyTerrainHeight(p);
                controlPoints[i] = p;
            }
        }

        /// <summary>
        /// Generates realistic mountain hairpin switchbacks between two points to keep road gradients motorcycle-safe.
        /// </summary>
        public void GenerateSwitchbacks(Vector3 startWorld, Vector3 endWorld, int hairpins, float lateralAmplitude)
        {
            controlPoints.Clear();
            Vector3 dir = (endWorld - startWorld);
            dir.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);
            int totalPoints = Mathf.Max(2, hairpins + 2);

            for (int i = 0; i < totalPoints; i++)
            {
                float t = (float)i / (totalPoints - 1);
                Vector3 p = Vector3.Lerp(startWorld, endWorld, t);
                if (i > 0 && i < totalPoints - 1)
                {
                    float side = (i % 2 == 0) ? 1f : -1f;
                    p += right * (side * lateralAmplitude);
                }
                p.y = SampleAnyTerrainHeight(p);
                controlPoints.Add(p);
            }
        }

        public List<Vector3> SampleWorldPoints()
        {
            var result = new List<Vector3>();
            if (controlPoints.Count < 2) return result;

            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Vector3 p0 = controlPoints[Mathf.Max(0, i - 1)];
                Vector3 p1 = controlPoints[i];
                Vector3 p2 = controlPoints[i + 1];
                Vector3 p3 = controlPoints[Mathf.Min(controlPoints.Count - 1, i + 2)];

                int steps = Mathf.Max(2, samplesPerSegment);
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    Vector3 pt = CatmullRom(p0, p1, p2, p3, t);
                    pt.y = SampleAnyTerrainHeight(pt) + surfaceOffsetY;
                    result.Add(pt);
                }
            }

            Vector3 last = controlPoints[controlPoints.Count - 1];
            last.y = SampleAnyTerrainHeight(last) + surfaceOffsetY;
            result.Add(last);
            return result;
        }

        public void RebuildMeshAndProps()
        {
            List<Vector3> pts = SampleWorldPoints();
            if (pts.Count < 2) return;

            _meshFilter = GetComponent<MeshFilter>() ?? gameObject.AddComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>() ?? gameObject.AddComponent<MeshRenderer>();

            BuildRibbonMesh(pts);
            AssignCategoryMaterial();
            RebuildRouteProps(pts);
        }

        private void BuildRibbonMesh(List<Vector3> pts)
        {
            int n = pts.Count;
            Vector3[] verts = new Vector3[n * 2];
            Vector2[] uvs = new Vector2[n * 2];
            int[] tris = new int[(n - 1) * 6];
            float halfW = widthMeters * 0.5f;
            float distAcc = 0f;

            for (int i = 0; i < n; i++)
            {
                if (i > 0) distAcc += Vector3.Distance(pts[i - 1], pts[i]);
                Vector3 fwd = i < n - 1 ? (pts[i + 1] - pts[i]).normalized : (pts[i] - pts[i - 1]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;

                Vector3 leftPos = pts[i] - right * halfW;
                Vector3 rightPos = pts[i] + right * halfW;

                // Conform outer edges to terrain height so roads don't float over slopes
                leftPos.y = SampleAnyTerrainHeight(leftPos) + surfaceOffsetY;
                rightPos.y = SampleAnyTerrainHeight(rightPos) + surfaceOffsetY;

                verts[i * 2] = transform.InverseTransformPoint(leftPos);
                verts[i * 2 + 1] = transform.InverseTransformPoint(rightPos);
                uvs[i * 2] = new Vector2(0f, distAcc * 0.2f);
                uvs[i * 2 + 1] = new Vector2(1f, distAcc * 0.2f);

                if (i < n - 1)
                {
                    int ti = i * 6;
                    int vi = i * 2;
                    tris[ti] = vi; tris[ti + 1] = vi + 2; tris[ti + 2] = vi + 1;
                    tris[ti + 3] = vi + 1; tris[ti + 4] = vi + 2; tris[ti + 5] = vi + 3;
                }
            }

            var mesh = new Mesh { name = routeName + "_RibbonMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _meshFilter.sharedMesh = mesh;
        }

        private void AssignCategoryMaterial()
        {
            Color c;
            float smooth = 0.12f;
            switch (category)
            {
                case RouteCategory.PavedMountainRoad: c = new Color(0.24f, 0.25f, 0.27f); smooth = 0.22f; break;
                case RouteCategory.DirtMountainRoad: c = new Color(0.49f, 0.39f, 0.27f); break;
                case RouteCategory.RiverContour: c = new Color(0.16f, 0.50f, 0.72f); smooth = 0.85f; break;
                case RouteCategory.Waterfall: c = new Color(0.76f, 0.90f, 0.98f); smooth = 0.90f; break;
                default: c = new Color(0.54f, 0.46f, 0.34f); break;
            }
            Material mat = MaterialFactory.CreateLit($"RouteMat_{category}", c, smooth);
            mat.enableInstancing = true;
            _meshRenderer.sharedMaterial = mat;
        }

        private void RebuildRouteProps(List<Vector3> pts)
        {
            Transform existing = transform.Find("GeneratedRouteProps");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            if (!addRoadsideBarriers && !addSigns && category != RouteCategory.Waterfall) return;

            var propsRoot = new GameObject("GeneratedRouteProps").transform;
            propsRoot.SetParent(transform, false);

            Material barrierMat = MaterialFactory.CreateLit("RoadBarrierStone", new Color(0.86f, 0.86f, 0.84f), 0.15f);
            barrierMat.enableInstancing = true;
            Material signMat = MaterialFactory.CreateLit("RoadSignYellow", new Color(0.95f, 0.76f, 0.16f), 0.25f);
            signMat.enableInstancing = true;

            float dist = 0f;
            float nextBarrier = 8f;
            float nextSign = 45f;

            for (int i = 1; i < pts.Count; i++)
            {
                dist += Vector3.Distance(pts[i - 1], pts[i]);
                Vector3 fwd = (pts[i] - pts[i - 1]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                if (addRoadsideBarriers && dist >= nextBarrier)
                {
                    nextBarrier += Mathf.Max(6f, barrierSpacingMeters);
                    Vector3 bPos = pts[i] + right * (widthMeters * 0.56f);
                    bPos.y = SampleAnyTerrainHeight(bPos) + 0.38f;
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = "RoadsideBarrier_Placeholder";
                    post.transform.SetParent(propsRoot, false);
                    post.transform.position = bPos;
                    post.transform.rotation = Quaternion.LookRotation(fwd);
                    post.transform.localScale = new Vector3(0.32f, 0.76f, 0.9f);
                    post.GetComponent<Renderer>().sharedMaterial = barrierMat;
                }

                if (addSigns && dist >= nextSign)
                {
                    nextSign += 85f;
                    Vector3 sPos = pts[i] - right * (widthMeters * 0.58f);
                    sPos.y = SampleAnyTerrainHeight(sPos) + 1.1f;
                    var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sign.name = "RouteSign_Placeholder";
                    sign.transform.SetParent(propsRoot, false);
                    sign.transform.position = sPos;
                    sign.transform.rotation = Quaternion.LookRotation(fwd);
                    sign.transform.localScale = new Vector3(0.75f, 0.45f, 0.08f);
                    sign.GetComponent<Renderer>().sharedMaterial = signMat;
                }
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private void OnDrawGizmosSelected()
        {
            if (controlPoints.Count < 2) return;
            Gizmos.color = category == RouteCategory.RiverContour ? Color.cyan : Color.yellow;
            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Gizmos.DrawLine(controlPoints[i], controlPoints[i + 1]);
                Gizmos.DrawSphere(controlPoints[i], 0.8f);
            }
            Gizmos.DrawSphere(controlPoints[controlPoints.Count - 1], 0.8f);
        }
    }
}
