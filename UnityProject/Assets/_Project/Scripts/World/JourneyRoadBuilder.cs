using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.World
{
    /// <summary>
    /// Adds journey markers around the vehicle road: start gate at Kathmandu,
    /// roadside stones along the road, and a barrier with a signboard at
    /// Nayapul Trailhead where the road ends.
    /// </summary>
    public static class JourneyRoadBuilder
    {
        public static void Build(HimalayanTerrainGenerator terrain, Transform parent)
        {
            if (terrain == null || parent == null) return;

            var root = new GameObject("JourneyRoadMarkers").transform;
            root.SetParent(parent, false);

            Material postMat = MaterialFactory.CreateLit("RoadPostWood", new Color(0.42f, 0.28f, 0.15f), 0.15f);
            Material railMat = MaterialFactory.CreateLit("RoadRailRed", new Color(0.80f, 0.22f, 0.16f), 0.3f);
            Material signMat = MaterialFactory.CreateLit("TrailheadSign", new Color(0.95f, 0.66f, 0.0f), 0.35f);
            Material stoneMat = MaterialFactory.CreateLit("RoadStone", new Color(0.56f, 0.55f, 0.52f), 0.1f);

            // 1. Start gate at Kathmandu (spawn).
            float startZ = terrain.SpawnPosition.z;
            float startX = terrain.GetTrailCenterX(startZ);
            float gateOffset = HimalayanTerrainGenerator.RoadHalfWidth + 1.0f;
            CreatePost(root, "StartGateLeft", terrain, startX - gateOffset, startZ, 3.4f, 0.30f, postMat);
            CreatePost(root, "StartGateRight", terrain, startX + gateOffset, startZ, 3.4f, 0.30f, postMat);
            CreateRail(root, "StartGateBeam", terrain, startX - gateOffset, startX + gateOffset, startZ, 3.2f, 0.16f, signMat);

            // 2. Roadside stones every 20 m from start to trailhead.
            int index = 0;
            for (float z = startZ + 12f; z < HimalayanTerrainGenerator.RoadEndZ - 4f; z += 20f)
            {
                float cx = terrain.GetTrailCenterX(z);
                float side = HimalayanTerrainGenerator.RoadHalfWidth + 0.6f;
                CreateStone(root, "RoadStoneL" + index, terrain, cx - side, z, stoneMat);
                CreateStone(root, "RoadStoneR" + index, terrain, cx + side, z, stoneMat);
                index++;
            }

            // 3. Nayapul Trailhead barrier across the road.
            float endZ = HimalayanTerrainGenerator.RoadEndZ + 0.5f;
            float endX = terrain.GetTrailCenterX(endZ);
            float barrierHalf = HimalayanTerrainGenerator.RoadHalfWidth + 0.8f;
            CreatePost(root, "BarrierLeft", terrain, endX - barrierHalf, endZ, 1.5f, 0.26f, postMat);
            CreatePost(root, "BarrierCenter", terrain, endX, endZ, 1.5f, 0.26f, postMat);
            CreatePost(root, "BarrierRight", terrain, endX + barrierHalf, endZ, 1.5f, 0.26f, postMat);
            CreateRail(root, "BarrierRailLow", terrain, endX - barrierHalf, endX + barrierHalf, endZ, 0.55f, 0.14f, railMat);
            CreateRail(root, "BarrierRailHigh", terrain, endX - barrierHalf, endX + barrierHalf, endZ, 1.05f, 0.14f, railMat);

            // 4. Trailhead signboard beside the road end.
            float signX = endX + barrierHalf + 1.6f;
            CreatePost(root, "TrailheadSignPost", terrain, signX, endZ + 0.4f, 2.6f, 0.18f, postMat);
            GameObject board = CreateBox(root, "TrailheadSignBoard", terrain, signX, endZ + 0.4f, 2.5f, new Vector3(2.4f, 0.9f, 0.12f), signMat);
            board.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        }

        private static void CreatePost(Transform parent, string name, HimalayanTerrainGenerator terrain, float x, float z, float height, float width, Material mat)
        {
            CreateBox(parent, name, terrain, x, z, height * 0.5f, new Vector3(width, height, width), mat);
        }

        private static void CreateRail(Transform parent, string name, HimalayanTerrainGenerator terrain, float xFrom, float xTo, float z, float height, float thickness, Material mat)
        {
            float cx = (xFrom + xTo) * 0.5f;
            float length = Mathf.Abs(xTo - xFrom);
            CreateBox(parent, name, terrain, cx, z, height, new Vector3(length, thickness, thickness * 1.2f), mat);
        }

        private static void CreateStone(Transform parent, string name, HimalayanTerrainGenerator terrain, float x, float z, Material mat)
        {
            CreateBox(parent, name, terrain, x, z, 0.35f, new Vector3(0.45f, 0.7f, 0.45f), mat);
        }

        private static GameObject CreateBox(Transform parent, string name, HimalayanTerrainGenerator terrain, float x, float z, float yOffset, Vector3 scale, Material mat)
        {
            float ground = terrain.SampleGroundHeight(x, z);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, ground + yOffset, z);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = GetCubeMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            go.transform.localScale = scale;
            return go;
        }

        private static Mesh _cubeMesh;

        private static Mesh GetCubeMesh()
        {
            if (_cubeMesh != null) return _cubeMesh;
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return _cubeMesh;
        }
    }
}
