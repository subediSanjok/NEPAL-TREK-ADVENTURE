using System;
using UnityEngine;

namespace NepalTrek.Trekking
{
    public enum InteractableKind
    {
        TeahouseRest,
        WaterSpring,
        TrailSignpost,
        CampTent
    }

    /// <summary>
    /// Reusable world interaction point for teahouses, mountain springs, trail signposts, and camp tents.
    /// </summary>
    public class TrekInteractablePoint : MonoBehaviour, IInteractable
    {
        [SerializeField] private InteractableKind kind = InteractableKind.TeahouseRest;
        [SerializeField] private string locationName = "Himalayan Teahouse";
        [SerializeField] private string customMessage = "Follow the stone trail north toward Ghandruk.";

        private bool _alreadyAcclimatizedHere;

        public static event Action<string> OnWorldInfoMessage;

        public string InteractionPrompt
        {
            get
            {
                switch (kind)
                {
                    case InteractableKind.TeahouseRest:
                        return _alreadyAcclimatizedHere
                            ? $"Rest at {locationName}"
                            : $"Rest & Acclimatize at {locationName}";
                    case InteractableKind.WaterSpring:
                        return $"Refill Water at {locationName}";
                    case InteractableKind.CampTent:
                        return "Sleep in Tent (Restore Stamina & Energy)";
                    default:
                        return $"Read {locationName}";
                }
            }
        }

        public void Configure(InteractableKind interactableKind, string title, string message = "")
        {
            kind = interactableKind;
            locationName = title;
            customMessage = message;
        }

        public void Interact(TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            switch (kind)
            {
                case InteractableKind.TeahouseRest:
                    if (vitals != null)
                    {
                        vitals.ApplyRest(!_alreadyAcclimatizedHere, locationName);
                        _alreadyAcclimatizedHere = true;
                    }
                    break;
                case InteractableKind.WaterSpring:
                    if (inventory != null) inventory.RefillWater(4);
                    break;
                case InteractableKind.CampTent:
                    if (vitals != null) vitals.ApplyRest(false, "Alpine Camp");
                    break;
                case InteractableKind.TrailSignpost:
                    OnWorldInfoMessage?.Invoke($"{locationName}: {customMessage}");
                    break;
            }
        }
    }
}
