using System;
using NepalTrek.Character;
using NepalTrek.Trekking;
using NepalTrek.World;
using UnityEngine;

namespace NepalTrek.NPC
{
    public enum NpcRole
    {
        SherpaGuide,
        TeahouseOwner,
        MotorcycleMechanic,
        GearShopkeeper,
        Villager,
        MountainRescuer
    }

    /// <summary>
    /// Pluggable dialogue provider allowing rule-based responses offline and AI-powered NLP responses online.
    /// </summary>
    public interface INpcDialogueProvider
    {
        string GetReply(NpcRole role, string npcName, string playerQuery);
    }

    /// <summary>
    /// Modular Nepali NPC with walking patrol routine, interactive conversation/shop/directions,
    /// and AI dialogue provider hook.
    /// </summary>
    public class NepalNpcController : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcName = "Tenzing";
        [SerializeField] private NpcRole role = NpcRole.SherpaGuide;
        [SerializeField] private float patrolRadius = 6f;
        [SerializeField] private float walkSpeed = 1.6f;

        private HimalayanTerrainGenerator _terrain;
        private TrekkerAnimator _animator;
        private Vector3 _homePos;
        private Vector3 _patrolTarget;
        private float _waitTimer;

        public static event Action<string> OnNpcDialogue;
        public static INpcDialogueProvider CustomDialogueProvider { get; set; }

        public string InteractionPrompt => $"Talk to {npcName} ({role})";

        public void Initialize(string displayName, NpcRole npcRole, Color outfitColor, HimalayanTerrainGenerator terrain)
        {
            npcName = displayName;
            role = npcRole;
            _terrain = terrain;
            _homePos = transform.position;
            _patrolTarget = _homePos;

            var visuals = gameObject.AddComponent<TrekkerVisualBuilder>();
            visuals.BuildVisuals(outfitColor);

            _animator = gameObject.AddComponent<TrekkerAnimator>();
            _animator.Initialize(visuals);

            var trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.6f;
            trigger.center = new Vector3(0f, 1.0f, 0f);
        }

        public void Interact(TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            string reply = CustomDialogueProvider != null
                ? CustomDialogueProvider.GetReply(role, npcName, "greeting")
                : GetDefaultReply(vitals, inventory);

            OnNpcDialogue?.Invoke($"{npcName} ({role}): \"{reply}\"");
        }

        private string GetDefaultReply(TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            switch (role)
            {
                case NpcRole.SherpaGuide:
                    return "Namaste! Follow the prayer flags north to Ghandruk Overlook. Press [P] for trekking poles on steep climbs.";
                case NpcRole.TeahouseOwner:
                    if (vitals != null) vitals.RestoreHydration(20f);
                    return "Namaste! Welcome to our teahouse — enjoy a complimentary cup of hot Himalayan tea (+20 Hydration).";
                case NpcRole.MotorcycleMechanic:
                    return "Namaste! Your Himalayan 450 is parked by the trailhead. Watch your fuel gauge on mountain roads!";
                case NpcRole.GearShopkeeper:
                    if (inventory != null) inventory.AddItem(TrekItemType.EnergyBar, 1);
                    return "Namaste! Take a Yak Cheese Bar for the trail ahead (+1 added to backpack).";
                case NpcRole.MountainRescuer:
                    return "Stay hydrated and acclimatize at village teahouses before climbing above 1,850 meters.";
                default:
                    return "Namaste! Safe travels through the Himalayas.";
            }
        }

        private void Update()
        {
            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.deltaTime;
                if (_animator != null) _animator.UpdateLocomotion(0f, true, false, Time.deltaTime);
                return;
            }

            Vector3 toTarget = _patrolTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude < 0.6f)
            {
                Vector2 rnd = UnityEngine.Random.insideUnitCircle * patrolRadius;
                _patrolTarget = _homePos + new Vector3(rnd.x, 0f, rnd.y);
                _waitTimer = UnityEngine.Random.Range(2f, 5f);
                return;
            }

            Vector3 dir = toTarget.normalized;
            Vector3 next = transform.position + dir * (walkSpeed * Time.deltaTime);
            if (_terrain != null) next.y = _terrain.SampleGroundHeight(next.x, next.z);
            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);

            if (_animator != null) _animator.UpdateLocomotion(walkSpeed, true, false, Time.deltaTime);
        }
    }
}
