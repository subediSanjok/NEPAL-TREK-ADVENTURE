using NepalTrek.Core;
using NepalTrek.UI.DesignSystem;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NepalTrek.UI.Screens
{
    /// <summary>
    /// Screen 1 of the Nepal Trek Adventure UI Design System:
    /// Premium open-world adventure Main Menu with dark translucent panels, gold highlights,
    /// rounded buttons, working Play/Settings/Quit actions, and honest [PLACEHOLDER] drawers
    /// for upcoming screens (Character, Map, Garage, Inventory, Friends, Missions, Multiplayer).
    /// </summary>
    public class AdventureMainMenuScreen : MonoBehaviour
    {
        [SerializeField] private AdventureUITheme theme;

        private UIScreenRouter _router;
        private GameObject _placeholderModal;
        private Text _placeholderTitle;
        private Text _placeholderBody;
        private GameObject _settingsModal;
        private Text _sensText;
        private Text _qualityText;

        private void Start()
        {
            GameManager.EnsureInstance();
            if (theme == null) theme = AdventureUITheme.CreateRuntimeDefault();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureEventSystem();
            _router = gameObject.AddComponent<UIScreenRouter>();
            BuildLayout();
        }

        private void BuildLayout()
        {
            RectTransform safeRoot = AdventureUIFactory.CreateResponsiveCanvas("AdventureMainMenuCanvas", 10);

            // Left translucent adventure menu column
            RectTransform sidebar = AdventureUIFactory.CreateGlassPanel("MenuSidebar", safeRoot, theme);
            sidebar.anchorMin = new Vector2(0f, 0f);
            sidebar.anchorMax = new Vector2(0f, 1f);
            sidebar.pivot = new Vector2(0f, 0.5f);
            sidebar.anchoredPosition = new Vector2(28f, 0f);
            sidebar.sizeDelta = new Vector2(460f, -56f);

            // Gold accent vertical bar
            RectTransform goldRule = AdventureUIFactory.CreateGlassPanel("GoldAccent", sidebar, theme, theme.goldHighlight);
            goldRule.anchorMin = new Vector2(0f, 1f);
            goldRule.anchorMax = new Vector2(0f, 1f);
            goldRule.pivot = new Vector2(0f, 1f);
            goldRule.anchoredPosition = new Vector2(28f, -34f);
            goldRule.sizeDelta = new Vector2(6f, 118f);

            Text title = AdventureUIFactory.CreateLabel("GameTitle", sidebar, theme, "NEPAL TREK\nADVENTURE", 44, FontStyle.Bold, theme.textPrimary, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(48f, -32f);
            title.rectTransform.sizeDelta = new Vector2(380f, 110f);

            Text tagline = AdventureUIFactory.CreateLabel("Tagline", sidebar, theme, "Explore Nepal. Ride the Himalayas. Trek Together.", 16, FontStyle.Italic, theme.textGold, TextAnchor.UpperLeft);
            tagline.rectTransform.anchorMin = new Vector2(0f, 1f);
            tagline.rectTransform.anchorMax = new Vector2(0f, 1f);
            tagline.rectTransform.pivot = new Vector2(0f, 1f);
            tagline.rectTransform.anchoredPosition = new Vector2(48f, -142f);
            tagline.rectTransform.sizeDelta = new Vector2(380f, 36f);

            // Navigation Buttons (all 10 screens mapped cleanly)
            float y = -200f;
            const float step = 58f;
            AddNavBtn(sidebar, "PLAY EXPEDITION", y, theme.warmAmberAction, () => SceneLoader.LoadStage1Valley());
            y -= step + 6f;
            AddNavBtn(sidebar, "MULTIPLAYER  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Multiplayer — Photon Fusion 2", "Regional Himalayan instances (10-20 concurrent players initially) are architecturally wired in RegionalInstanceManager.cs.\n\nRequires importing Photon Fusion 2 SDK and configuring your App ID (see docs/SDK_SETUP_GUIDE.md)."));
            y -= step;
            AddNavBtn(sidebar, "WORLD MAP  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("World Map — Nepal Regions", $"Initial Regions ({NepalRegionCatalog.InitialRegions.Count}): Kathmandu, Pokhara, Annapurna, Everest, Mustang.\n\nDedicated interactive World Map screen will be built in the next UI iteration."));
            y -= step;
            AddNavBtn(sidebar, "CHARACTER PROFILE  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Character Profile", "Dedicated Character Profile & Appearance Customization screen is queued next in the UI roadmap."));
            y -= step;
            AddNavBtn(sidebar, "MOTORCYCLE GARAGE  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Motorcycle Garage", "Dedicated Himalayan 450 Garage & Customization screen is queued next. You can already ride and refuel the motorcycle in-game!"));
            y -= step;
            AddNavBtn(sidebar, "INVENTORY  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Trekking Inventory", "Full-screen Inventory management is queued next. In-game, press [I] or use the Gameplay HUD Hotbar [1-4] to use real backpack items."));
            y -= step;
            AddNavBtn(sidebar, "FRIENDS & GROUPS  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Friends & Groups", "SocialChatManager.cs provides the local friend/group data model. Live friend sync requires PlayFab SDK integration."));
            y -= step;
            AddNavBtn(sidebar, "MISSIONS  [PLACEHOLDER]", y, theme.buttonSlate, () =>
                ShowPlaceholder("Mission System", "Full Mission Journal screen is queued next. Active missions, XP, and NPR rewards already run live in the Gameplay HUD!"));
            y -= step;
            AddNavBtn(sidebar, "SETTINGS", y, theme.buttonSlate, OpenSettings);
            y -= step;
            AddNavBtn(sidebar, "QUIT", y, theme.buttonDanger, SceneLoader.QuitApplication);

            // Top-right Trekker Identity Pill
            RectTransform profilePill = AdventureUIFactory.CreateGlassPanel("ProfilePill", safeRoot, theme);
            profilePill.anchorMin = new Vector2(1f, 1f);
            profilePill.anchorMax = new Vector2(1f, 1f);
            profilePill.pivot = new Vector2(1f, 1f);
            profilePill.anchoredPosition = new Vector2(-28f, -28f);
            profilePill.sizeDelta = new Vector2(340f, 64f);

            string pName = GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Himalayan Trekker";
            Text pText = AdventureUIFactory.CreateLabel("ProfileInfo", profilePill, theme, $"{pName}\nMode: Offline Single-Player", 16, FontStyle.Bold, theme.textPrimary, TextAnchor.MiddleLeft);
            pText.rectTransform.anchorMin = Vector2.zero;
            pText.rectTransform.anchorMax = Vector2.one;
            pText.rectTransform.offsetMin = new Vector2(18f, 6f);
            pText.rectTransform.offsetMax = new Vector2(-18f, -6f);

            BuildPlaceholderModal(safeRoot);
            BuildSettingsModal(safeRoot);
        }

        private void AddNavBtn(Transform parent, string label, float yPos, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = AdventureUIFactory.CreateRoundedButton("Nav_" + label, parent, theme, label, bg, onClick, new Vector2(400f, 48f), 17);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yPos);
        }

        private void BuildPlaceholderModal(Transform parent)
        {
            RectTransform modal = AdventureUIFactory.CreateGlassPanel("PlaceholderModal", parent, theme, theme.panelHeaderGlass);
            modal.anchorMin = new Vector2(0.5f, 0.5f);
            modal.anchorMax = new Vector2(0.5f, 0.5f);
            modal.anchoredPosition = new Vector2(210f, 0f);
            modal.sizeDelta = new Vector2(640f, 380f);
            _placeholderModal = modal.gameObject;

            _placeholderTitle = AdventureUIFactory.CreateLabel("Title", modal, theme, "", 28, FontStyle.Bold, theme.textGold, TextAnchor.UpperLeft);
            _placeholderTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            _placeholderTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            _placeholderTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            _placeholderTitle.rectTransform.anchoredPosition = new Vector2(0f, -26f);
            _placeholderTitle.rectTransform.sizeDelta = new Vector2(-56f, 46f);

            _placeholderBody = AdventureUIFactory.CreateLabel("Body", modal, theme, "", 19, FontStyle.Normal, theme.textPrimary, TextAnchor.UpperLeft);
            _placeholderBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            _placeholderBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            _placeholderBody.rectTransform.offsetMin = new Vector2(28f, 92f);
            _placeholderBody.rectTransform.offsetMax = new Vector2(-28f, -86f);

            Button closeBtn = AdventureUIFactory.CreateRoundedButton("ClosePlaceholder", modal, theme, "CLOSE", theme.buttonSlate, () => _placeholderModal.SetActive(false), new Vector2(180f, 46f), 17);
            RectTransform crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 0f);
            crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(1f, 0f);
            crt.anchoredPosition = new Vector2(-28f, 24f);

            _placeholderModal.SetActive(false);
        }

        private void BuildSettingsModal(Transform parent)
        {
            RectTransform modal = AdventureUIFactory.CreateGlassPanel("SettingsModal", parent, theme, theme.panelHeaderGlass);
            modal.anchorMin = new Vector2(0.5f, 0.5f);
            modal.anchorMax = new Vector2(0.5f, 0.5f);
            modal.anchoredPosition = new Vector2(210f, 0f);
            modal.sizeDelta = new Vector2(560f, 360f);
            _settingsModal = modal.gameObject;

            Text hdr = AdventureUIFactory.CreateLabel("Hdr", modal, theme, "SETTINGS", 28, FontStyle.Bold, theme.textGold, TextAnchor.UpperLeft);
            hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            hdr.rectTransform.pivot = new Vector2(0.5f, 1f);
            hdr.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            hdr.rectTransform.sizeDelta = new Vector2(-56f, 42f);

            float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 0.18f;
            _sensText = AdventureUIFactory.CreateLabel("Sens", modal, theme, $"Mouse / Look Sensitivity: {sens:0.00}", 19, FontStyle.Normal, theme.textPrimary);
            _sensText.rectTransform.anchoredPosition = new Vector2(0f, 55f);
            _sensText.rectTransform.sizeDelta = new Vector2(490f, 32f);

            Button minus = AdventureUIFactory.CreateRoundedButton("SensMinus", modal, theme, "SENSITIVITY -", theme.buttonSlate, () => AdjustSensitivity(-0.04f), new Vector2(220f, 44f), 16);
            minus.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, 4f);
            Button plus = AdventureUIFactory.CreateRoundedButton("SensPlus", modal, theme, "SENSITIVITY +", theme.buttonSlate, () => AdjustSensitivity(0.04f), new Vector2(220f, 44f), 16);
            plus.GetComponent<RectTransform>().anchoredPosition = new Vector2(120f, 4f);

            _qualityText = AdventureUIFactory.CreateLabel("Quality", modal, theme, $"Graphics Quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}", 19, FontStyle.Normal, theme.textPrimary);
            _qualityText.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            _qualityText.rectTransform.sizeDelta = new Vector2(490f, 32f);

            Button cycleQ = AdventureUIFactory.CreateRoundedButton("CycleQuality", modal, theme, "CYCLE QUALITY PRESET", theme.buttonSlate, CycleQuality, new Vector2(260f, 44f), 16);
            cycleQ.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100f, -104f);

            Button close = AdventureUIFactory.CreateRoundedButton("CloseSettings", modal, theme, "DONE", theme.warmAmberAction, () => _settingsModal.SetActive(false), new Vector2(160f, 44f), 16);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(160f, -104f);

            _router.RegisterScreen(UIScreenId.Settings, _settingsModal);
        }

        private void ShowPlaceholder(string title, string body)
        {
            _router.CloseAllOverlays();
            _placeholderTitle.text = title;
            _placeholderBody.text = body;
            _placeholderModal.SetActive(true);
        }

        private void OpenSettings()
        {
            _placeholderModal.SetActive(false);
            _router.OpenOverlay(UIScreenId.Settings);
        }

        private void AdjustSensitivity(float delta)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.MouseSensitivity += delta;
            _sensText.text = $"Mouse / Look Sensitivity: {GameManager.Instance.MouseSensitivity:0.00}";
        }

        private void CycleQuality()
        {
            if (GameManager.Instance == null || QualitySettings.names.Length == 0) return;
            int next = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
            GameManager.Instance.QualityPresetIndex = next;
            _qualityText.text = $"Graphics Quality: {QualitySettings.names[next]}";
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
