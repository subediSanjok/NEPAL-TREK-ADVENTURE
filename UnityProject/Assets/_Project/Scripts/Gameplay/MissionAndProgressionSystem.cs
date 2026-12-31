using System;
using System.Collections.Generic;
using NepalTrek.Networking;
using UnityEngine;

namespace NepalTrek.Gameplay
{
    [Serializable]
    public class TrekMission
    {
        public string Id;
        public string Title;
        public string Description;
        public int RewardXp;
        public int RewardNpr;
        public bool IsCompleted;
    }

    /// <summary>
    /// Tracks Nepal Trek Adventure missions, XP, player level, NPR currency, and achievements.
    /// When a NepalBackendClient is bound and the player is signed in, mission claims and
    /// the profile (level, XP, NPR) come from the backend server. Rewards are never granted
    /// locally in that case.
    /// </summary>
    public class MissionAndProgressionSystem : MonoBehaviour
    {
        private readonly List<TrekMission> _missions = new List<TrekMission>();
        private readonly Dictionary<string, float> _claimRetryAt = new Dictionary<string, float>();
        private NepalBackendClient _backend;
        private Func<Vector3> _positionProvider;
        private Func<bool> _mountedProvider;
        private bool _signInHintShown;

        public int PlayerLevel { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int CurrencyNpr { get; private set; } = 2500;
        public IReadOnlyList<TrekMission> Missions => _missions;

        public event Action<string> OnProgressionMessage;

        public void Initialize()
        {
            _missions.Clear();
            _missions.Add(new TrekMission
            {
                Id = "reach_ghandruk",
                Title = "Climb to Ghandruk Overlook",
                Description = "Follow the stone trekking trail north to the upper mountain village.",
                RewardXp = 250,
                RewardNpr = 1000
            });
            _missions.Add(new TrekMission
            {
                Id = "first_photo",
                Title = "Himalayan Photographer",
                Description = "Press [F] to capture a mountain vista photograph.",
                RewardXp = 100,
                RewardNpr = 400
            });
            _missions.Add(new TrekMission
            {
                Id = "ride_moto",
                Title = "Ride the Himalayas",
                Description = "Mount the Himalayan adventure motorcycle at the trailhead.",
                RewardXp = 150,
                RewardNpr = 600
            });
            _missions.Add(new TrekMission
            {
                Id = "pitch_camp",
                Title = "Alpine Camper",
                Description = "Press [C] to pitch your Alpine Tent along the trail.",
                RewardXp = 120,
                RewardNpr = 500
            });
        }

        /// <summary>
        /// Sends mission claims and profile updates to the backend server.
        /// positionProvider gives the player world position, mountedProvider tells if the player rides the bike.
        /// </summary>
        public void BindBackend(NepalBackendClient backend, Func<Vector3> positionProvider, Func<bool> mountedProvider)
        {
            _backend = backend;
            _positionProvider = positionProvider;
            _mountedProvider = mountedProvider;
            ResetServerSession();
        }

        /// <summary>Copies level, XP and NPR from a server profile.</summary>
        public void ApplyServerProfile(BackendProfile profile)
        {
            if (profile == null) return;
            PlayerLevel = Mathf.Max(1, profile.level);
            CurrentXp = Mathf.Max(0, profile.xp);
            CurrencyNpr = Mathf.Max(0, profile.npr_balance);
        }

        /// <summary>Updates titles and rewards of the local missions from the server game-config.</summary>
        public void ApplyServerMissions(MissionConfig[] serverMissions)
        {
            if (serverMissions == null) return;
            for (int i = 0; i < serverMissions.Length; i++)
            {
                MissionConfig cfg = serverMissions[i];
                if (cfg == null || string.IsNullOrEmpty(cfg.id)) continue;
                for (int m = 0; m < _missions.Count; m++)
                {
                    if (_missions[m].Id != cfg.id) continue;
                    if (!string.IsNullOrWhiteSpace(cfg.title)) _missions[m].Title = cfg.title;
                    if (cfg.rewardXp > 0) _missions[m].RewardXp = cfg.rewardXp;
                    if (cfg.rewardNpr > 0) _missions[m].RewardNpr = cfg.rewardNpr;
                }
            }
        }

        /// <summary>Clears pending claim timers. Call this after sign-out.</summary>
        public void ResetServerSession()
        {
            _claimRetryAt.Clear();
            _signInHintShown = false;
        }

        public void CompleteMission(string missionId)
        {
            TrekMission mission = Find(missionId);
            if (mission == null || mission.IsCompleted) return;

            float now = Time.unscaledTime;
            if (_claimRetryAt.TryGetValue(missionId, out float retryAt) && now < retryAt) return;

            // No backend in this scene: keep the old offline behaviour.
            if (_backend == null)
            {
                CompleteLocally(mission);
                return;
            }

            if (!_backend.IsSignedIn)
            {
                if (!_signInHintShown)
                {
                    _signInHintShown = true;
                    OnProgressionMessage?.Invoke("Sign in to claim mission rewards from the server.");
                }
                return;
            }

            Vector3 position = _positionProvider != null ? _positionProvider() : Vector3.zero;
            bool mounted = _mountedProvider != null && _mountedProvider();
            _claimRetryAt[missionId] = now + 3f; // wait while the request is running

            _backend.ClaimMission(missionId, position.x, position.z, mounted, (ok, message, reward) =>
            {
                if (this == null || mission.IsCompleted) return;

                if (ok && reward != null)
                {
                    ApplyServerProfile(reward.profile);
                    mission.IsCompleted = true;
                    _claimRetryAt.Remove(missionId);
                    OnProgressionMessage?.Invoke($"Mission Complete: {mission.Title} (+{reward.rewardXp} XP, +NPR {reward.rewardNpr})");
                    return;
                }

                // The server already paid this mission earlier: do not pay it again.
                if (!ok && message != null && message.IndexOf("already claimed", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    mission.IsCompleted = true;
                    _claimRetryAt.Remove(missionId);
                    return;
                }

                _claimRetryAt[missionId] = Time.unscaledTime + 12f;
                OnProgressionMessage?.Invoke("Mission not saved: " + message);
            });
        }

        public string GetActiveObjectiveSummary()
        {
            for (int i = 0; i < _missions.Count; i++)
            {
                if (!_missions[i].IsCompleted)
                    return $"Mission: {_missions[i].Title}";
            }
            return "All Stage Missions Completed!";
        }

        private TrekMission Find(string missionId)
        {
            for (int i = 0; i < _missions.Count; i++)
            {
                if (_missions[i].Id == missionId) return _missions[i];
            }
            return null;
        }

        private void CompleteLocally(TrekMission m)
        {
            m.IsCompleted = true;
            CurrencyNpr += m.RewardNpr;
            AddXp(m.RewardXp);
            OnProgressionMessage?.Invoke($"Mission Complete: {m.Title}! (+{m.RewardXp} XP, +NPR {m.RewardNpr})");
        }

        private void AddXp(int amount)
        {
            CurrentXp += amount;
            int required = PlayerLevel * 300;
            while (CurrentXp >= required)
            {
                CurrentXp -= required;
                PlayerLevel++;
                required = PlayerLevel * 300;
                OnProgressionMessage?.Invoke($"Level Up! You are now Trekker Level {PlayerLevel}.");
            }
        }
    }
}
