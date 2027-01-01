using System;

namespace NepalTrek.Gameplay
{
    /// <summary>One journey has four phases: choose start, ride, trek and arrive.</summary>
    public enum JourneyPhase
    {
        Start = 0,
        Vehicle = 1,
        Trek = 2,
        Arrival = 3
    }

    /// <summary>
    /// Holds the current journey phase and the vehicle the player picked
    /// ('bike', 'car' or 'trek' for a foot-only journey).
    /// Stage1WorldBootstrap moves the phases and the HUD/missions read them.
    /// </summary>
    public class JourneyPhaseSystem : UnityEngine.MonoBehaviour
    {
        public const string VehicleBike = "bike";
        public const string VehicleCar = "car";
        public const string VehicleNone = "trek";

        public JourneyPhase Phase { get; private set; } = JourneyPhase.Start;
        public string SelectedVehicleId { get; private set; } = VehicleBike;

        /// <summary>Fires when the phase changes to a new value.</summary>
        public event Action<JourneyPhase> OnPhaseChanged;

        public bool HasVehicle => SelectedVehicleId == VehicleBike || SelectedVehicleId == VehicleCar;

        public void BeginVehiclePhase(string vehicleId)
        {
            SelectedVehicleId = string.IsNullOrEmpty(vehicleId) ? VehicleBike : vehicleId;
            SetPhase(JourneyPhase.Vehicle);
        }

        public void BeginTrekPhase(string selectedVehicleId)
        {
            if (!string.IsNullOrEmpty(selectedVehicleId)) SelectedVehicleId = selectedVehicleId;
            SetPhase(JourneyPhase.Trek);
        }

        public void CompleteJourney()
        {
            SetPhase(JourneyPhase.Arrival);
        }

        public void ResetToStart()
        {
            SetPhase(JourneyPhase.Start);
        }

        private void SetPhase(JourneyPhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            OnPhaseChanged?.Invoke(phase);
        }

        /// <summary>Short phase title for the HUD objective line.</summary>
        public static string PhaseTitle(JourneyPhase phase)
        {
            switch (phase)
            {
                case JourneyPhase.Vehicle: return "PHASE 2 OF 4 · RIDE TO NAYAPUL TRAILHEAD";
                case JourneyPhase.Trek: return "PHASE 3 OF 4 · TREK TO THE MOUNTAIN VILLAGE";
                case JourneyPhase.Arrival: return "PHASE 4 OF 4 · JOURNEY COMPLETE";
                default: return "PHASE 1 OF 4 · CHOOSE YOUR JOURNEY";
            }
        }

        /// <summary>Mission phase tag used by MissionAndProgressionSystem ('vehicle', 'trek', 'arrival').</summary>
        public static string PhaseTag(JourneyPhase phase)
        {
            switch (phase)
            {
                case JourneyPhase.Vehicle: return "vehicle";
                case JourneyPhase.Trek: return "trek";
                case JourneyPhase.Arrival: return "arrival";
                default: return "start";
            }
        }
    }
}
