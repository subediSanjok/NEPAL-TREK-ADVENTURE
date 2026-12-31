using System;
using UnityEngine;

namespace NepalTrek.Trekking
{
    /// <summary>
    /// Manages realistic Himalayan trekking vitals: Stamina, Hydration, Energy, and Altitude Acclimatization.
    /// </summary>
    public class TrekVitalsSystem : MonoBehaviour
    {
        [Header("Base Rates (per second)")]
        [SerializeField] private float sprintStaminaDrain = 14f;
        [SerializeField] private float climbStaminaDrain = 8f;
        [SerializeField] private float idleStaminaRecovery = 16f;
        [SerializeField] private float walkStaminaRecovery = 6f;
        [SerializeField] private float baseHydrationDrain = 0.28f;
        [SerializeField] private float baseEnergyDrain = 0.18f;

        [Header("Altitude Settings")]
        [SerializeField] private float baseSafeAltitudeMeters = 1850f;
        [SerializeField] private float altitudeGainPerAcclimLevel = 350f;
        [SerializeField] private int maxAcclimatizationLevel = 5;

        public float Stamina { get; private set; } = 100f;
        public float Hydration { get; private set; } = 100f;
        public float Energy { get; private set; } = 100f;
        public float CurrentAltitudeMeters { get; private set; } = 1520f;
        public int AcclimatizationLevel { get; private set; }
        public int MaxAcclimatizationLevel => maxAcclimatizationLevel;
        public bool IsExhausted { get; private set; }
        public bool IsAltitudeStressed { get; private set; }
        public bool TrekkingPolesEquipped { get; private set; }
        public float CarryWeightKg { get; private set; } = 6f;

        public float SafeAltitudeMeters => baseSafeAltitudeMeters + AcclimatizationLevel * altitudeGainPerAcclimLevel;
        public bool CanSprint => !IsExhausted && Stamina > 5f && Energy > 10f;

        public event Action<string> OnStatusMessage;

        public void SetTrekkingPolesEquipped(bool equipped)
        {
            TrekkingPolesEquipped = equipped;
            OnStatusMessage?.Invoke(equipped
                ? "Trekking poles equipped (-25% uphill stamina drain)."
                : "Trekking poles stowed on backpack.");
        }

        public void SetCarryWeight(float weightKg)
        {
            CarryWeightKg = Mathf.Max(0f, weightKg);
        }

        public void UpdateVitals(float dt, float altitudeMeters, bool isMoving, bool isSprinting, bool isRunning, float slopeDegrees)
        {
            CurrentAltitudeMeters = altitudeMeters;

            float altitudeOver = Mathf.Max(0f, altitudeMeters - SafeAltitudeMeters);
            IsAltitudeStressed = altitudeOver > 50f;
            float altitudePenalty = 1f + (altitudeOver / 600f);

            float weightPenalty = 1f + Mathf.Max(0f, (CarryWeightKg - 8f) * 0.03f);
            float uphillFactor = Mathf.Clamp01(slopeDegrees / 35f);
            float poleBonus = TrekkingPolesEquipped ? 0.75f : 1f;

            // 1. Stamina
            if (isSprinting && isMoving)
            {
                float drain = (sprintStaminaDrain + uphillFactor * climbStaminaDrain) * altitudePenalty * weightPenalty * poleBonus;
                Stamina = Mathf.Max(0f, Stamina - drain * dt);
            }
            else if (isRunning && isMoving)
            {
                float drain = uphillFactor * climbStaminaDrain * 0.7f * altitudePenalty * weightPenalty * poleBonus;
                float net = (walkStaminaRecovery * 0.45f) - drain;
                Stamina = Mathf.Clamp(Stamina + net * dt, 0f, 100f);
            }
            else if (isMoving)
            {
                float recovery = walkStaminaRecovery * (1f - uphillFactor * 0.5f) / altitudePenalty;
                Stamina = Mathf.Clamp(Stamina + recovery * dt, 0f, 100f);
            }
            else
            {
                Stamina = Mathf.Clamp(Stamina + (idleStaminaRecovery / altitudePenalty) * dt, 0f, 100f);
            }

            if (Stamina <= 0.5f) IsExhausted = true;
            else if (Stamina >= 25f) IsExhausted = false;

            // 2. Hydration & Energy
            float exertionMul = isSprinting ? 2.4f : (isRunning ? 1.5f : (isMoving ? 1.0f : 0.35f));
            Hydration = Mathf.Clamp(Hydration - baseHydrationDrain * exertionMul * altitudePenalty * dt, 0f, 100f);
            Energy = Mathf.Clamp(Energy - baseEnergyDrain * exertionMul * weightPenalty * dt, 0f, 100f);
        }

        public void OnJumpUsed()
        {
            Stamina = Mathf.Max(0f, Stamina - 8f);
        }

        public float GetMovementSpeedMultiplier()
        {
            float mul = 1f;
            if (Hydration < 25f) mul *= Mathf.Lerp(0.72f, 1f, Hydration / 25f);
            if (Energy < 25f) mul *= Mathf.Lerp(0.70f, 1f, Energy / 25f);
            if (IsAltitudeStressed) mul *= 0.85f;
            return mul;
        }

        public void RestoreHydration(float amount)
        {
            Hydration = Mathf.Clamp(Hydration + amount, 0f, 100f);
        }

        public void RestoreEnergy(float amount)
        {
            Energy = Mathf.Clamp(Energy + amount, 0f, 100f);
        }

        public void RestoreStamina(float amount)
        {
            Stamina = Mathf.Clamp(Stamina + amount, 0f, 100f);
            if (Stamina >= 25f) IsExhausted = false;
        }

        public void ApplyRest(bool grantsAcclimatization, string locationName)
        {
            RestoreStamina(100f);
            RestoreEnergy(45f);
            RestoreHydration(20f);

            if (grantsAcclimatization && AcclimatizationLevel < maxAcclimatizationLevel)
            {
                AcclimatizationLevel++;
                OnStatusMessage?.Invoke($"Rested at {locationName}. Acclimatization {AcclimatizationLevel}/{maxAcclimatizationLevel} (Safe up to {SafeAltitudeMeters:N0} m).");
            }
            else
            {
                OnStatusMessage?.Invoke($"Rested at {locationName}. Stamina and Energy restored.");
            }
        }
    }
}
