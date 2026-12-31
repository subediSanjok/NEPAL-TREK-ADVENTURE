using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Builds a rugged Himalayan adventure motorcycle (inspired by mountain dual-sport bikes)
    /// with spinning wheels, handlebars, pannier boxes, headlight, and rider seat anchor.
    /// Ready to be swapped for a Blender FBX motorcycle mesh in Assets/_Project/Art/Models/.
    /// </summary>
    public class MotorcycleVisualBuilder : MonoBehaviour
    {
        public Transform ChassisVisual { get; private set; }
        public Transform FrontWheel { get; private set; }
        public Transform RearWheel { get; private set; }
        public Transform HandlebarPivot { get; private set; }
        public Transform RiderSeatAnchor { get; private set; }
        public Transform DismountPoint { get; private set; }

        public void BuildVisuals(Color tankColor)
        {
            if (ChassisVisual != null) return;

            var visual = new GameObject("MotorcycleVisual").transform;
            visual.SetParent(transform, false);
            ChassisVisual = visual;

            Material frameMat = MaterialFactory.CreateLit("MotoFrame", new Color(0.14f, 0.15f, 0.17f), 0.45f, 0.6f);
            Material tankMat = MaterialFactory.CreateLit("MotoTank", tankColor, 0.55f, 0.3f);
            Material tireMat = MaterialFactory.CreateLit("MotoTire", new Color(0.08f, 0.08f, 0.09f), 0.1f);
            Material chromeMat = MaterialFactory.CreateLit("MotoChrome", new Color(0.82f, 0.84f, 0.86f), 0.85f, 0.9f);
            Material seatMat = MaterialFactory.CreateLit("MotoSeat", new Color(0.16f, 0.12f, 0.10f), 0.15f);
            Material pannierMat = MaterialFactory.CreateLit("MotoPannier", new Color(0.66f, 0.68f, 0.70f), 0.45f, 0.7f);
            Material headlightMat = MaterialFactory.CreateEmissive("MotoHeadlight", Color.white, new Color(1f, 0.95f, 0.8f) * 2f);
            Material tailMat = MaterialFactory.CreateEmissive("MotoTaillight", Color.red, new Color(1f, 0.15f, 0.1f) * 1.5f);

            // Main frame & engine block
            CreatePart("EngineBlock", PrimitiveType.Cube, visual, new Vector3(0f, 0.58f, 0.05f), new Vector3(0.38f, 0.42f, 0.62f), frameMat);
            CreatePart("ExhaustPipe", PrimitiveType.Cylinder, visual, new Vector3(0.24f, 0.48f, -0.45f), new Vector3(0.10f, 0.48f, 0.10f), chromeMat, Quaternion.Euler(82f, 0f, 0f));

            // Fuel tank & rider seat
            CreatePart("FuelTank", PrimitiveType.Cube, visual, new Vector3(0f, 0.95f, 0.25f), new Vector3(0.36f, 0.28f, 0.58f), tankMat);
            CreatePart("Seat", PrimitiveType.Cube, visual, new Vector3(0f, 0.86f, -0.35f), new Vector3(0.32f, 0.16f, 0.68f), seatMat);

            // Aluminum expedition pannier boxes (Nepal Mustang touring style)
            CreatePart("LeftPannier", PrimitiveType.Cube, visual, new Vector3(-0.34f, 0.74f, -0.62f), new Vector3(0.22f, 0.34f, 0.44f), pannierMat);
            CreatePart("RightPannier", PrimitiveType.Cube, visual, new Vector3(0.34f, 0.74f, -0.62f), new Vector3(0.22f, 0.34f, 0.44f), pannierMat);
            CreatePart("Taillight", PrimitiveType.Cube, visual, new Vector3(0f, 0.88f, -0.88f), new Vector3(0.18f, 0.10f, 0.08f), tailMat);

            // Steering fork & handlebars
            HandlebarPivot = new GameObject("HandlebarPivot").transform;
            HandlebarPivot.SetParent(visual, false);
            HandlebarPivot.localPosition = new Vector3(0f, 1.05f, 0.62f);

            CreatePart("ForkLeft", PrimitiveType.Cylinder, HandlebarPivot, new Vector3(-0.14f, -0.36f, 0.14f), new Vector3(0.06f, 0.44f, 0.06f), chromeMat, Quaternion.Euler(-22f, 0f, 0f));
            CreatePart("ForkRight", PrimitiveType.Cylinder, HandlebarPivot, new Vector3(0.14f, -0.36f, 0.14f), new Vector3(0.06f, 0.44f, 0.06f), chromeMat, Quaternion.Euler(-22f, 0f, 0f));
            CreatePart("Handlebar", PrimitiveType.Cylinder, HandlebarPivot, new Vector3(0f, 0.10f, -0.02f), new Vector3(0.04f, 0.42f, 0.04f), frameMat, Quaternion.Euler(0f, 0f, 90f));
            CreatePart("Headlight", PrimitiveType.Sphere, HandlebarPivot, new Vector3(0f, -0.05f, 0.22f), new Vector3(0.22f, 0.22f, 0.16f), headlightMat);
            CreatePart("Windscreen", PrimitiveType.Cube, HandlebarPivot, new Vector3(0f, 0.20f, 0.18f), new Vector3(0.32f, 0.32f, 0.03f), chromeMat, Quaternion.Euler(-25f, 0f, 0f));

            // Wheels
            FrontWheel = BuildWheel("FrontWheel", visual, new Vector3(0f, 0.38f, 0.88f), tireMat, chromeMat);
            RearWheel = BuildWheel("RearWheel", visual, new Vector3(0f, 0.38f, -0.78f), tireMat, chromeMat);

            // Anchors
            RiderSeatAnchor = new GameObject("RiderSeatAnchor").transform;
            RiderSeatAnchor.SetParent(visual, false);
            RiderSeatAnchor.localPosition = new Vector3(0f, 0.92f, -0.25f);

            DismountPoint = new GameObject("DismountPoint").transform;
            DismountPoint.SetParent(transform, false);
            DismountPoint.localPosition = new Vector3(-1.35f, 0.15f, 0f);
        }

        private static Transform BuildWheel(string name, Transform parent, Vector3 localPos, Material tireMat, Material rimMat)
        {
            var wheel = new GameObject(name).transform;
            wheel.SetParent(parent, false);
            wheel.localPosition = localPos;
            CreatePart("Tire", PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(0.76f, 0.14f, 0.76f), tireMat, Quaternion.Euler(0f, 0f, 90f));
            CreatePart("Rim", PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(0.46f, 0.16f, 0.46f), rimMat, Quaternion.Euler(0f, 0f, 90f));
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
