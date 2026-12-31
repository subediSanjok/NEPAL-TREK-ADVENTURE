using NepalTrek.Input;
using UnityEngine;

namespace NepalTrek.Trekking
{
    /// <summary>
    /// Scans around the trekker for nearby IInteractable targets and triggers them on [E].
    /// </summary>
    public class TrekInteractionDetector : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 4.2f;

        private TrekInputReader _input;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private readonly Collider[] _hits = new Collider[24];

        public IInteractable CurrentTarget { get; private set; }
        public string CurrentPrompt => CurrentTarget != null ? $"[E] {CurrentTarget.InteractionPrompt}" : string.Empty;

        public void Initialize(TrekInputReader input, TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            _input = input;
            _vitals = vitals;
            _inventory = inventory;
        }

        private void Update()
        {
            CurrentTarget = FindNearestInteractable();

            if (CurrentTarget != null && _input != null && _input.InteractPressedThisFrame)
            {
                CurrentTarget.Interact(_vitals, _inventory);
            }
        }

        private IInteractable FindNearestInteractable()
        {
            Vector3 center = transform.position + Vector3.up * 1.0f;
            int count = Physics.OverlapSphereNonAlloc(center, interactionRadius, _hits, ~0, QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider col = _hits[i];
                if (col == null) continue;

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null) continue;

                float distSq = (col.transform.position - transform.position).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = interactable;
                }
            }

            return best;
        }
    }
}
