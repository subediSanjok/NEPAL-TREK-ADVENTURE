using NepalTrek.Trekking;
using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Trailhead motorcycle fuel & rental bay interaction point.
    /// </summary>
    public class FuelStationInteractable : MonoBehaviour, IInteractable
    {
        private MotorcycleController _targetBike;

        public string InteractionPrompt => "Refuel Himalayan Motorcycle (Full Tank)";

        public void Initialize(MotorcycleController bike)
        {
            _targetBike = bike;
        }

        public void Interact(TrekVitalsSystem vitals, BackpackInventory inventory)
        {
            if (_targetBike == null) _targetBike = FindFirstObjectByType<MotorcycleController>();
            if (_targetBike != null) _targetBike.RefuelFull();
        }
    }
}
