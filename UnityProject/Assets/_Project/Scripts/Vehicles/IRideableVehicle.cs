using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>Common face of every rideable vehicle (bike, car) for HUD and journey code.</summary>
    public interface IRideableVehicle
    {
        string VehicleId { get; }
        string DisplayName { get; }
        float SpeedKmh { get; }
        float FuelLiters { get; }
        float MaxFuelLiters { get; }
        bool IsMounted { get; }
        Transform Transform { get; }
        void Dismount();
    }
}
