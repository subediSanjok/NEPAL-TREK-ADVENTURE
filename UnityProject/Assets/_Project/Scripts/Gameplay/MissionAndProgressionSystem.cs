using System;
using System.Collections.Generic;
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
    /// </summary>
    public class MissionAndProgressionSystem : MonoBehaviour
    {
        private readonly List<TrekMission> _missions = new List<TrekMission>();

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

        public void CompleteMission(string missionId)
        {
            for (int i = 0; i < _missions.Count; i++)
            {
                TrekMission m = _missions[i];
                if (m.Id != missionId || m.IsCompleted) continue;

                m.IsCompleted = true;
                CurrencyNpr += m.RewardNpr;
                AddXp(m.RewardXp);
                OnProgressionMessage?.Invoke($"Mission Complete: {m.Title}! (+{m.RewardXp} XP, +NPR {m.RewardNpr})");
                return;
            }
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
