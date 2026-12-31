using NepalTrek.Core;
using UnityEngine;

namespace NepalTrek.Character
{
    /// <summary>
    /// Builds a clean, articulated third-person trekking character mesh with backpack and gear.
    /// Designed to be replaced seamlessly by a Blender FBX humanoid character prefab in later stages.
    /// </summary>
    public class TrekkerVisualBuilder : MonoBehaviour
    {
        public Transform VisualRoot { get; private set; }
        public Transform Torso { get; private set; }
        public Transform Head { get; private set; }
        public Transform LeftArmPivot { get; private set; }
        public Transform RightArmPivot { get; private set; }
        public Transform LeftLegPivot { get; private set; }
        public Transform RightLegPivot { get; private set; }

        private GameObject _leftPole;
        private GameObject _rightPole;

        public void BuildVisuals(Color jacketColor)
        {
            if (VisualRoot != null) return;

            var root = new GameObject("TrekkerVisuals").transform;
            root.SetParent(transform, false);
            VisualRoot = root;

            Material jacketMat = MaterialFactory.CreateLit("TrekkerJacket", jacketColor, 0.25f);
            Material pantsMat = MaterialFactory.CreateLit("TrekkerPants", new Color(0.18f, 0.21f, 0.26f), 0.15f);
            Material bootMat = MaterialFactory.CreateLit("TrekkerBoots", new Color(0.28f, 0.18f, 0.12f), 0.2f);
            Material skinMat = MaterialFactory.CreateLit("TrekkerSkin", new Color(0.84f, 0.66f, 0.50f), 0.2f);
            Material beanieMat = MaterialFactory.CreateLit("TrekkerBeanie", new Color(0.14f, 0.17f, 0.22f), 0.1f);
            Material packMat = MaterialFactory.CreateLit("TrekkerBackpack", new Color(0.22f, 0.36f, 0.24f), 0.18f);
            Material padMat = MaterialFactory.CreateLit("SleepingPad", new Color(0.88f, 0.62f, 0.18f), 0.15f);

            // Torso
            Torso = CreatePart("Torso", PrimitiveType.Cube, root, new Vector3(0f, 1.22f, 0f), new Vector3(0.46f, 0.62f, 0.28f), jacketMat);

            // Head & Beanie
            Head = CreatePart("Head", PrimitiveType.Sphere, Torso, new Vector3(0f, 0.52f, 0f), new Vector3(0.28f, 0.30f, 0.28f), skinMat);
            CreatePart("Beanie", PrimitiveType.Sphere, Head, new Vector3(0f, 0.22f, 0f), new Vector3(1.06f, 0.72f, 1.06f), beanieMat);

            // Trekking Backpack + Rolled Sleeping Pad
            Transform pack = CreatePart("Backpack", PrimitiveType.Cube, Torso, new Vector3(0f, 0.04f, -0.25f), new Vector3(0.38f, 0.54f, 0.24f), packMat);
            Transform pad = CreatePart("SleepingPad", PrimitiveType.Cylinder, pack, new Vector3(0f, 0.58f, 0f), new Vector3(0.32f, 0.55f, 0.32f), padMat);
            pad.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Articulated Arms
            LeftArmPivot = CreateLimb("LeftArm", root, new Vector3(-0.32f, 1.46f, 0f), new Vector3(0.15f, 0.60f, 0.15f), jacketMat, bootMat, isLeg: false);
            RightArmPivot = CreateLimb("RightArm", root, new Vector3(0.32f, 1.46f, 0f), new Vector3(0.15f, 0.60f, 0.15f), jacketMat, bootMat, isLeg: false);

            // Optional Trekking Poles (toggled in Stage 2 via P)
            Material poleMat = MaterialFactory.CreateLit("TrekkingPoleMetal", new Color(0.75f, 0.78f, 0.82f), 0.6f, 0.7f);
            _leftPole = CreatePart("LeftTrekkingPole", PrimitiveType.Cylinder, LeftArmPivot, new Vector3(0f, -0.78f, 0.16f), new Vector3(0.03f, 0.62f, 0.03f), poleMat).gameObject;
            _rightPole = CreatePart("RightTrekkingPole", PrimitiveType.Cylinder, RightArmPivot, new Vector3(0f, -0.78f, 0.16f), new Vector3(0.03f, 0.62f, 0.03f), poleMat).gameObject;
            _leftPole.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            _rightPole.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            SetTrekkingPolesVisible(false);

            // Articulated Legs with Hiking Boots
            LeftLegPivot = CreateLimb("LeftLeg", root, new Vector3(-0.13f, 0.88f, 0f), new Vector3(0.18f, 0.76f, 0.18f), pantsMat, bootMat, isLeg: true);
            RightLegPivot = CreateLimb("RightLeg", root, new Vector3(0.13f, 0.88f, 0f), new Vector3(0.18f, 0.76f, 0.18f), pantsMat, bootMat, isLeg: true);
        }

        public void SetTrekkingPolesVisible(bool visible)
        {
            if (_leftPole != null) _leftPole.SetActive(visible);
            if (_rightPole != null) _rightPole.SetActive(visible);
        }

        private static Transform CreateLimb(string name, Transform parent, Vector3 pivotPos, Vector3 size, Material mainMat, Material bootMat, bool isLeg)
        {
            var pivot = new GameObject(name + "Pivot").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotPos;

            CreatePart(name + "Mesh", PrimitiveType.Cube, pivot, new Vector3(0f, -size.y * 0.5f, 0f), size, mainMat);

            if (isLeg)
            {
                CreatePart(name + "Boot", PrimitiveType.Cube, pivot, new Vector3(0f, -size.y - 0.06f, 0.05f), new Vector3(0.19f, 0.14f, 0.28f), bootMat);
            }

            return pivot;
        }

        private static Transform CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
