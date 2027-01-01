using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Builds a simple boxy Himalayan cab (local jeep / taxi) with wheels,
    /// windows, roof rack, lights, rider seat anchor and dismount point.
    /// Swap it for an FBX car model later if you have one.
    /// </summary>
    public class CarVisualBuilder : MonoBehaviour
    {
        public Transform ChassisVisual { get; private set; }
        public Transform FrontLeftWheel { get; private set; }
        public Transform FrontRightWheel { get; private set; }
        public Transform RearLeftWheel { get; private set; }
        public Transform RearRightWheel { get; private set; }
        public Transform RiderSeatAnchor { get; private set; }
        public Transform DismountPoint { get; private set; }

        public void BuildVisuals(Color bodyColor)
        {
            if (ChassisVisual != null) return;

            var visual = new GameObject("CarVisual").transform;
            visual.SetParent(transform, false);
            ChassisVisual = visual;

            Material bodyMat = MaterialFactory.CreateLit("CarBody", bodyColor, 0.55f, 0.3f);
            Material darkMat = MaterialFactory.CreateLit("CarTrim", new Color(0.13f, 0.14f, 0.16f), 0.4f, 0.5f);
            Material tireMat = MaterialFactory.CreateLit("CarTire", new Color(0.08f, 0.08f, 0.09f), 0.1f);
            Material rimMat = MaterialFactory.CreateLit("CarRim", new Color(0.78f, 0.80f, 0.82f), 0.8f, 0.8f);
            Material glassMat = MaterialFactory.CreateLit("CarGlass", new Color(0.20f, 0.28f, 0.34f), 0.9f, 0.2f);
            Material headlightMat = MaterialFactory.CreateEmissive("CarHeadlight", Color.white, new Color(1f, 0.95f, 0.8f) * 2f);
            Material tailMat = MaterialFactory.CreateEmissive("CarTaillight", Color.red, new Color(1f, 0.15f, 0.1f) * 1.5f);

            // Lower body and cabin
            CreatePart("Body", PrimitiveType.Cube, visual, new Vector3(0f, 0.78f, 0f), new Vector3(1.9f, 0.72f, 4.0f), bodyMat);
            CreatePart("Cabin", PrimitiveType.Cube, visual, new Vector3(0f, 1.45f, -0.25f), new Vector3(1.72f, 0.68f, 2.1f), bodyMat);
            CreatePart("CabinGlassLeft", PrimitiveType.Cube, visual, new Vector3(-0.87f, 1.48f, -0.25f), new Vector3(0.04f, 0.44f, 1.8f), glassMat);
            CreatePart("CabinGlassRight", PrimitiveType.Cube, visual, new Vector3(0.87f, 1.48f, -0.25f), new Vector3(0.04f, 0.44f, 1.8f), glassMat);
            CreatePart("Windshield", PrimitiveType.Cube, visual, new Vector3(0f, 1.46f, 0.82f), new Vector3(1.6f, 0.46f, 0.06f), glassMat, Quaternion.Euler(-18f, 0f, 0f));

            // Bumpers, roof rack, lights
            CreatePart("FrontBumper", PrimitiveType.Cube, visual, new Vector3(0f, 0.55f, 2.02f), new Vector3(1.95f, 0.22f, 0.18f), darkMat);
            CreatePart("RearBumper", PrimitiveType.Cube, visual, new Vector3(0f, 0.55f, -2.02f), new Vector3(1.95f, 0.22f, 0.18f), darkMat);
            CreatePart("RoofRack", PrimitiveType.Cube, visual, new Vector3(0f, 1.88f, -0.35f), new Vector3(1.5f, 0.08f, 1.7f), darkMat);
            CreatePart("RoofBag", PrimitiveType.Cube, visual, new Vector3(0f, 2.04f, -0.45f), new Vector3(1.0f, 0.26f, 1.1f), MaterialFactory.CreateLit("CarBag", new Color(0.38f, 0.30f, 0.20f), 0.2f));
            CreatePart("HeadlightLeft", PrimitiveType.Cube, visual, new Vector3(-0.62f, 0.82f, 2.01f), new Vector3(0.32f, 0.18f, 0.06f), headlightMat);
            CreatePart("HeadlightRight", PrimitiveType.Cube, visual, new Vector3(0.62f, 0.82f, 2.01f), new Vector3(0.32f, 0.18f, 0.06f), headlightMat);
            CreatePart("TaillightLeft", PrimitiveType.Cube, visual, new Vector3(-0.66f, 0.86f, -2.01f), new Vector3(0.24f, 0.14f, 0.06f), tailMat);
            CreatePart("TaillightRight", PrimitiveType.Cube, visual, new Vector3(0.66f, 0.86f, -2.01f), new Vector3(0.24f, 0.14f, 0.06f), tailMat);

            // Four wheels
            FrontLeftWheel = BuildWheel("FrontLeftWheel", visual, new Vector3(-0.95f, 0.42f, 1.28f), tireMat, rimMat);
            FrontRightWheel = BuildWheel("FrontRightWheel", visual, new Vector3(0.95f, 0.42f, 1.28f), tireMat, rimMat);
            RearLeftWheel = BuildWheel("RearLeftWheel", visual, new Vector3(-0.95f, 0.42f, -1.28f), tireMat, rimMat);
            RearRightWheel = BuildWheel("RearRightWheel", visual, new Vector3(0.95f, 0.42f, -1.28f), tireMat, rimMat);

            // Anchors
            RiderSeatAnchor = new GameObject("RiderSeatAnchor").transform;
            RiderSeatAnchor.SetParent(visual, false);
            RiderSeatAnchor.localPosition = new Vector3(-0.45f, 1.06f, 0.35f);

            DismountPoint = new GameObject("DismountPoint").transform;
            DismountPoint.SetParent(transform, false);
            DismountPoint.localPosition = new Vector3(-1.9f, 0.15f, 0f);
        }

        private static Transform BuildWheel(string name, Transform parent, Vector3 localPos, Material tireMat, Material rimMat)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(parent, false);
            wheel.localPosition = localPos;
            CreatePart("Tire", PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(0.84f, 0.16f, 0.84f), tireMat, Quaternion.Euler(0f, 0f, 90f));
            CreatePart("Rim", PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(0.46f, 0.18f, 0.46f), rimMat, Quaternion.Euler(0f, 0f, 90f));
            return wheel;
        }

        private static Transform CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
