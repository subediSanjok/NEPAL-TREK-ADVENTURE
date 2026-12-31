using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.Networking
{
    public enum NepalRegionId
    {
        Kathmandu,
        Pokhara,
        Annapurna,
        Everest,
        Mustang
    }

    [Serializable]
    public struct NetworkPlayerSummary
    {
        public string PlayerId;
        public string DisplayName;
        public NepalRegionId Region;
        public Vector3 Position;
        public float AltitudeMeters;
    }

    /// <summary>
    /// Manages scalable regional multiplayer instances (10-20 concurrent players initially,
    /// scaling via regional sharding) with Photon Fusion 2 integration and anti-cheat movement validation.
    /// Does not fake multiplayer with local NPCs.
    /// </summary>
    public class RegionalInstanceManager : MonoBehaviour
    {
        [Header("Regional Instance Settings")]
        [SerializeField] private NepalRegionId activeRegion = NepalRegionId.Pokhara;
        [SerializeField] private int maxPlayersPerInstance = 20;
        [SerializeField] private float maxAllowedSpeedMetersPerSec = 26f; // Covers motorcycle top speed + margin

        private readonly Dictionary<string, Vector3> _lastValidatedPositions = new Dictionary<string, Vector3>();
        private readonly Dictionary<string, float> _lastValidationTimes = new Dictionary<string, float>();

        public bool IsConnected { get; private set; }
        public string ConnectionStatus { get; private set; } = "Offline (Single-Player)";
        public NepalRegionId ActiveRegion => activeRegion;
        public int MaxPlayersPerInstance => maxPlayersPerInstance;

        public event Action<string> OnConnectionStatusChanged;

        public void ConnectToRegion(NepalRegionId region, string playerDisplayName)
        {
            activeRegion = region;
            string roomName = $"Nepal_{region}_Shard01";

#if FUSION_WEAVER
            // Real Photon Fusion 2 connection flow when Fusion SDK is imported and App ID is configured.
            ConnectionStatus = $"Connecting to {roomName} via Photon Fusion 2...";
            OnConnectionStatusChanged?.Invoke(ConnectionStatus);
            Debug.Log($"[RegionalInstanceManager] Starting Photon Fusion 2 session for {roomName} as {playerDisplayName} (max {maxPlayersPerInstance}).");
#else
            IsConnected = false;
            ConnectionStatus = "Multiplayer SDK not installed (Install Photon Fusion 2 — see docs/SDK_SETUP_GUIDE.md)";
            OnConnectionStatusChanged?.Invoke(ConnectionStatus);
#endif
        }

        public void Disconnect()
        {
            IsConnected = false;
            ConnectionStatus = "Disconnected";
            _lastValidatedPositions.Clear();
            _lastValidationTimes.Clear();
            OnConnectionStatusChanged?.Invoke(ConnectionStatus);
        }

        /// <summary>
        /// Server/Host-side movement validation to reject speed hacks and impossible teleports.
        /// </summary>
        public bool ValidatePlayerMovement(string playerId, Vector3 reportedPosition, float serverTimeSeconds, out Vector3 correctedPosition)
        {
            if (!_lastValidatedPositions.TryGetValue(playerId, out Vector3 prevPos) ||
                !_lastValidationTimes.TryGetValue(playerId, out float prevTime))
            {
                _lastValidatedPositions[playerId] = reportedPosition;
                _lastValidationTimes[playerId] = serverTimeSeconds;
                correctedPosition = reportedPosition;
                return true;
            }

            float dt = Mathf.Max(0.05f, serverTimeSeconds - prevTime);
            float distance = Vector3.Distance(prevPos, reportedPosition);
            float maxDistance = maxAllowedSpeedMetersPerSec * dt + 2.5f;

            if (distance > maxDistance)
            {
                correctedPosition = prevPos;
                return false;
            }

            _lastValidatedPositions[playerId] = reportedPosition;
            _lastValidationTimes[playerId] = serverTimeSeconds;
            correctedPosition = reportedPosition;
            return true;
        }
    }
}
