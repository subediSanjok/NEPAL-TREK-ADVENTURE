using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.Trekking
{
    public enum TrekItemType
    {
        WaterBottle,
        DalBhatMeal,
        MasalaTea,
        EnergyBar,
        TentKit,
        TrekkingPoles
    }

    [Serializable]
    public class TrekItemStack
    {
        public TrekItemType Type;
        public string DisplayName;
        public string Description;
        public int Quantity;
        public float UnitWeightKg;
        public bool IsConsumable;

        public TrekItemStack(TrekItemType type, string displayName, string description, int quantity, float unitWeightKg, bool isConsumable)
        {
            Type = type;
            DisplayName = displayName;
            Description = description;
            Quantity = quantity;
            UnitWeightKg = unitWeightKg;
            IsConsumable = isConsumable;
        }
    }

    /// <summary>
    /// Modular trekking backpack inventory tracking food, water, camping gear, and trekking poles.
    /// </summary>
    public class BackpackInventory : MonoBehaviour
    {
        private readonly List<TrekItemStack> _items = new List<TrekItemStack>();
        private TrekVitalsSystem _vitals;

        public IReadOnlyList<TrekItemStack> Items => _items;
        public event Action OnInventoryChanged;
        public event Action<string> OnItemMessage;

        public void Initialize(TrekVitalsSystem vitals)
        {
            _vitals = vitals;
            _items.Clear();

            _items.Add(new TrekItemStack(TrekItemType.WaterBottle, "Spring Water", "+35 Hydration", 3, 0.7f, true));
            _items.Add(new TrekItemStack(TrekItemType.DalBhatMeal, "Dal Bhat Pack", "+45 Energy, +15 Stamina", 2, 0.6f, true));
            _items.Add(new TrekItemStack(TrekItemType.MasalaTea, "Himalayan Masala Tea", "+25 Hydration, +20 Energy", 2, 0.35f, true));
            _items.Add(new TrekItemStack(TrekItemType.EnergyBar, "Yak Cheese Bar", "+22 Energy, +25 Stamina", 3, 0.15f, true));
            _items.Add(new TrekItemStack(TrekItemType.TentKit, "Alpine Tent Kit", "Press C to pitch camp", 1, 2.2f, false));
            _items.Add(new TrekItemStack(TrekItemType.TrekkingPoles, "Trekking Poles", "Press P to equip (-25% climb drain)", 1, 0.55f, false));

            SyncWeight();
            OnInventoryChanged?.Invoke();
        }

        public float TotalWeightKg
        {
            get
            {
                float total = 1.5f; // Base backpack frame weight
                for (int i = 0; i < _items.Count; i++)
                    total += _items[i].Quantity * _items[i].UnitWeightKg;
                return total;
            }
        }

        public int GetCount(TrekItemType type)
        {
            TrekItemStack stack = Find(type);
            return stack != null ? stack.Quantity : 0;
        }

        public void AddItem(TrekItemType type, int amount)
        {
            TrekItemStack stack = Find(type);
            if (stack == null || amount <= 0) return;
            stack.Quantity += amount;
            SyncWeight();
            OnInventoryChanged?.Invoke();
        }

        public bool UseItem(TrekItemType type)
        {
            TrekItemStack stack = Find(type);
            if (stack == null || stack.Quantity <= 0 || !stack.IsConsumable || _vitals == null)
            {
                OnItemMessage?.Invoke($"No {type} available in backpack.");
                return false;
            }

            stack.Quantity--;
            switch (type)
            {
                case TrekItemType.WaterBottle:
                    _vitals.RestoreHydration(35f);
                    OnItemMessage?.Invoke("Drank fresh Himalayan spring water (+35 Hydration).");
                    break;
                case TrekItemType.DalBhatMeal:
                    _vitals.RestoreEnergy(45f);
                    _vitals.RestoreStamina(15f);
                    OnItemMessage?.Invoke("Ate Dal Bhat — Dal Bhat Power, 24 Hour! (+45 Energy).");
                    break;
                case TrekItemType.MasalaTea:
                    _vitals.RestoreHydration(25f);
                    _vitals.RestoreEnergy(20f);
                    OnItemMessage?.Invoke("Drank warm Masala Tea (+25 Hydration, +20 Energy).");
                    break;
                case TrekItemType.EnergyBar:
                    _vitals.RestoreEnergy(22f);
                    _vitals.RestoreStamina(25f);
                    OnItemMessage?.Invoke("Ate Yak Cheese Energy Bar (+22 Energy, +25 Stamina).");
                    break;
            }

            SyncWeight();
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void RefillWater(int maxBottles = 4)
        {
            TrekItemStack stack = Find(TrekItemType.WaterBottle);
            if (stack == null) return;
            if (stack.Quantity >= maxBottles)
            {
                OnItemMessage?.Invoke("Water bottles are already full.");
                return;
            }
            stack.Quantity = maxBottles;
            SyncWeight();
            OnInventoryChanged?.Invoke();
            OnItemMessage?.Invoke($"Refilled water bottles at the mountain spring ({maxBottles}/{maxBottles}).");
        }

        private TrekItemStack Find(TrekItemType type)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Type == type) return _items[i];
            }
            return null;
        }

        private void SyncWeight()
        {
            if (_vitals != null) _vitals.SetCarryWeight(TotalWeightKg);
        }
    }
}
