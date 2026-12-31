using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.UI.DesignSystem
{
    public enum UIScreenId
    {
        MainMenu,
        CharacterProfile,
        GameplayHud,
        WorldMap,
        MissionSystem,
        Inventory,
        MotorcycleGarage,
        FriendsAndGroups,
        MultiplayerChat,
        Settings
    }

    /// <summary>
    /// Central navigation router across all 10 screens of Nepal Trek Adventure.
    /// Allows screens to be implemented incrementally while guaranteeing every menu button has a clear action.
    /// </summary>
    public class UIScreenRouter : MonoBehaviour
    {
        private readonly Dictionary<UIScreenId, GameObject> _registeredScreens = new Dictionary<UIScreenId, GameObject>();

        public UIScreenId? ActiveOverlay { get; private set; }
        public event Action<UIScreenId?> OnOverlayChanged;

        public void RegisterScreen(UIScreenId id, GameObject panel)
        {
            if (panel == null) return;
            _registeredScreens[id] = panel;
            panel.SetActive(false);
        }

        public bool HasImplementedScreen(UIScreenId id)
        {
            return _registeredScreens.ContainsKey(id);
        }

        public bool OpenOverlay(UIScreenId id)
        {
            CloseAllOverlays();
            if (!_registeredScreens.TryGetValue(id, out GameObject panel) || panel == null)
                return false;

            panel.SetActive(true);
            ActiveOverlay = id;
            OnOverlayChanged?.Invoke(ActiveOverlay);
            return true;
        }

        public void CloseAllOverlays()
        {
            foreach (var kv in _registeredScreens)
            {
                if (kv.Value != null) kv.Value.SetActive(false);
            }
            ActiveOverlay = null;
            OnOverlayChanged?.Invoke(null);
        }
    }
}
