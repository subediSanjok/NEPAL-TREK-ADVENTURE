using System;
using NepalTrek.Core;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.Trekking
{
    /// <summary>
    /// Allows the trekker to pitch and pack a 3D Himalayan camping tent on flat ground
    /// to rest and recover Stamina & Energy during mountain expeditions.
    /// </summary>
    public class CampingSystem : MonoBehaviour
    {
        private HimalayanTerrainGenerator _terrain;
        private BackpackInventory _inventory;
        private GameObject _activeTent;

        public bool HasPitchedTent => _activeTent != null;
        public event Action<string> OnCampMessage;

        public void Initialize(HimalayanTerrainGenerator terrain, BackpackInventory inventory)
        {
            _terrain = terrain;
            _inventory = inventory;
        }

        public void ToggleCamp(Transform trekkerTransform)
        {
            if (_activeTent != null)
            {
                Destroy(_activeTent);
                _activeTent = null;
                OnCampMessage?.Invoke("Packed up Alpine Tent into backpack.");
                return;
            }

            if (_inventory == null || _inventory.GetCount(TrekItemType.TentKit) <= 0)
            {
                OnCampMessage?.Invoke("You need an Alpine Tent Kit to pitch camp.");
                return;
            }

            Vector3 pitchPos = trekkerTransform.position + trekkerTransform.forward * 3.0f;
            if (_terrain != null)
            {
                pitchPos.y = _terrain.SampleGroundHeight(pitchPos.x, pitchPos.z);
            }

            _activeTent = BuildTentMesh(pitchPos, trekkerTransform.rotation);
            OnCampMessage?.Invoke("Alpine Tent pitched! Press [E] near the tent to sleep, or [C] to pack it up.");
        }

        private static GameObject BuildTentMesh(Vector3 position, Quaternion rotation)
        {
            var tent = new GameObject("PlayerAlpineTent");
            tent.transform.position = position;
            tent.transform.rotation = rotation;

            Material fabricMat = MaterialFactory.CreateLit("TentOrange", new Color(0.92f, 0.42f, 0.12f), 0.2f);
            Material trimMat = MaterialFactory.CreateLit("TentTrim", new Color(0.18f, 0.22f, 0.28f), 0.15f);
            Material lanternMat = MaterialFactory.CreateEmissive("CampLantern", new Color(1f, 0.88f, 0.55f), new Color(1f, 0.72f, 0.25f));

            // Base mat
            CreatePart("Groundsheet", PrimitiveType.Cube, tent.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.2f, 0.1f, 2.8f), trimMat);

            // Sloped A-frame panels
            Transform leftWall = CreatePart("TentLeft", PrimitiveType.Cube, tent.transform, new Vector3(-0.55f, 0.82f, 0f), new Vector3(0.08f, 1.8f, 2.6f), fabricMat);
            leftWall.localRotation = Quaternion.Euler(0f, 0f, -32f);

            Transform rightWall = CreatePart("TentRight", PrimitiveType.Cube, tent.transform, new Vector3(0.55f, 0.82f, 0f), new Vector3(0.08f, 1.8f, 2.6f), fabricMat);
            rightWall.localRotation = Quaternion.Euler(0f, 0f, 32f);

            // Warm camp lantern at entrance
            CreatePart("CampLantern", PrimitiveType.Sphere, tent.transform, new Vector3(0f, 0.35f, 1.55f), new Vector3(0.24f, 0.32f, 0.24f), lanternMat);

            // Interaction trigger collider
            var trigger = tent.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.size = new Vector3(3.2f, 2.0f, 3.6f);

            var interactable = tent.AddComponent<TrekInteractablePoint>();
            interactable.Configure(InteractableKind.CampTent, "Alpine Tent");

            return tent;
        }

        private static Transform CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
