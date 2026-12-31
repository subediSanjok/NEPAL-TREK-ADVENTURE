using System.Collections;
using NepalTrek.Core;
using NepalTrek.UI.Components;
using NepalTrek.UI.DesignSystem;
using NepalTrek.UI.Themes;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NepalTrek.UI.MainMenu
{
    /// <summary>
    /// Stage 3 — Cinematic AAA Main Menu for Nepal Trek Adventure.
    /// Built over a live 3D Himalayan scene using HimalayanUITheme and reusable UI components.
    /// </summary>
    public class CinematicMainMenuController : MonoBehaviour
    {
        [SerializeField] private HimalayanUITheme theme;

        private GlassPanel _placeholderPanel;
        private Text _placeholderTitle;
        private Text _placeholderBody;
        private GlassPanel _settingsPanel;
        private GlassPanel _loadingOverlay;
        private Text _sensLabel;
        private Text _qualityLabel;

        private void Start()
        {
            GameManager.EnsureInstance();
            if (theme == null) theme = HimalayanUITheme.CreateDefault();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureEventSystem();
            BuildMenu();
        }

        private void BuildMenu()
        {
            RectTransform safe = AdventureUIFactory.CreateResponsiveCanvas("CinematicMainMenuCanvas", 10);

            // LEFT NAVIGATION COLUMN (#101713 translucent charcoal glass)
            GlassPanel sidebar = GlassPanel.Create("MainMenuSidebar", safe, theme, useSecondaryForestTint: false, goldOutline: true);
            sidebar.Rect.anchorMin = new Vector2(0f, 0f);
            sidebar.Rect.anchorMax = new Vector2(0f, 1f);
            sidebar.Rect.pivot = new Vector2(0f, 0.5f);
            sidebar.Rect.anchoredPosition = new Vector2(28f, 0f);
            sidebar.Rect.sizeDelta = new Vector2(430f, -56f);

            // Logo treatment (Himalayan Gold rule + crisp white title + tagline)
            var accentBar = new GameObject("NepalGoldAccent");
            accentBar.transform.SetParent(sidebar.transform, false);
            var barImg = accentBar.AddComponent<Image>();
            barImg.color = theme.primaryAccent;
            barImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            barImg.rectTransform.anchorMax = new Vector2(0f, 1f);
            barImg.rectTransform.pivot = new Vector2(0f, 1f);
            barImg.rectTransform.anchoredPosition = new Vector2(26f, -30f);
            barImg.rectTransform.sizeDelta = new Vector2(5f, 108f);

            CreateText("LogoTitle", sidebar.transform, "NEPAL TREK\nADVENTURE", 40, FontStyle.Bold, theme.primaryText,
                new Vector2(44f, -28f), new Vector2(360f, 96f), TextAnchor.UpperLeft);
            CreateText("LogoTagline", sidebar.transform, "Explore Nepal. Ride the Himalayas. Trek Together.", 14, FontStyle.Italic, theme.primaryAccent,
                new Vector2(44f, -124f), new Vector2(360f, 34f), TextAnchor.UpperLeft);

            // 9 Exact Main Menu Buttons
            float y = -176f;
            const float step = 56f;
            var playBtn = PrimaryButton.Create("Btn_PLAY", sidebar.transform, theme, "PLAY", () => StartCoroutine(LoadWorldWithTransition()), new Vector2(374f, 52f), 20);
            AnchorTopCenter(playBtn.Rect, y);
            y -= step + 10f;

            AddSecondary(sidebar.transform, "MULTIPLAYER", y, () =>
                ShowPlaceholder("MULTIPLAYER [AWAITING SDK]", "Regional Himalayan servers (10-20 concurrent trekkers) are architected in RegionalInstanceManager.cs.\n\nImport Photon Fusion 2 SDK and add your App ID (see docs/SDK_SETUP_GUIDE.md)."));
            y -= step;
            AddSecondary(sidebar.transform, "WORLD MAP", y, () =>
                ShowPlaceholder("WORLD MAP [PREVIEW]", $"Registered Nepal Regions ({NepalRegionCatalog.InitialRegions.Count}):\nKathmandu · Pokhara · Annapurna · Everest · Mustang.\n\nInteractive region selector screen coming next."));
            y -= step;
            AddSecondary(sidebar.transform, "CHARACTER", y, () =>
                ShowPlaceholder("CHARACTER [PLACEHOLDER]", "Character appearance & clothing customization screen is queued for the next UI milestone."));
            y -= step;
            AddSecondary(sidebar.transform, "GARAGE", y, () =>
                ShowPlaceholder("GARAGE [PLACEHOLDER]", "Motorcycle customization garage is queued next. Your Himalayan 450 is already parked and rideable in-game!"));
            y -= step;
            AddSecondary(sidebar.transform, "INVENTORY", y, () =>
                ShowPlaceholder("INVENTORY [IN-GAME READY]", "Manage Water, Dal Bhat, Masala Tea, Tent Kit, and Trekking Poles in-game via [I] or Quick Slots [1-5]."));
            y -= step;
            AddSecondary(sidebar.transform, "FRIENDS", y, () =>
                ShowPlaceholder("FRIENDS [AWAITING PLAYFAB]", "Local friend & group models exist in SocialChatManager.cs. Online friend sync requires PlayFab SDK."));
            y -= step;
            AddSecondary(sidebar.transform, "SETTINGS", y, OpenSettings);
            y -= step;
            AddSecondary(sidebar.transform, "EXIT GAME", y, SceneLoader.QuitApplication, dangerRed: true);

            // TOP-RIGHT: Player Profile Widget (no invented account/premium balances)
            PlayerProfileWidget profile = PlayerProfileWidget.Create("MainMenuProfile", safe, theme, new Vector2(330f, 76f));
            profile.Rect.anchorMin = new Vector2(1f, 1f);
            profile.Rect.anchorMax = new Vector2(1f, 1f);
            profile.Rect.pivot = new Vector2(1f, 1f);
            profile.Rect.anchoredPosition = new Vector2(-28f, -28f);
            string username = GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Himalayan Trekker";
            profile.SetProfile(username, 1, 0.1f, isOnline: false, extraInfo: "Local Profile");

            // BOTTOM-RIGHT: Version & Connection Status Footer
            GlassPanel footer = GlassPanel.Create("VersionFooter", safe, theme, useSecondaryForestTint: true);
            footer.Rect.anchorMin = new Vector2(1f, 0f);
            footer.Rect.anchorMax = new Vector2(1f, 0f);
            footer.Rect.pivot = new Vector2(1f, 0f);
            footer.Rect.anchoredPosition = new Vector2(-28f, 24f);
            footer.Rect.sizeDelta = new Vector2(440f, 40f);
            var fTxt = CreateText("FooterText", footer.transform, "v0.1.0-alpha  ·  Server: Offline (Single-Player Mode)", 13, FontStyle.Normal, theme.secondaryText, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            fTxt.rectTransform.anchorMin = Vector2.zero;
            fTxt.rectTransform.anchorMax = Vector2.one;
            fTxt.rectTransform.offsetMin = Vector2.zero;
            fTxt.rectTransform.offsetMax = Vector2.zero;

            BuildPlaceholderModal(safe);
            BuildSettingsModal(safe);
            BuildLoadingOverlay(safe);
        }

        private void AddSecondary(Transform parent, string label, float y, UnityEngine.Events.UnityAction onClick, bool dangerRed = false)
        {
            var btn = SecondaryButton.Create("Btn_" + label, parent, theme, label, onClick, new Vector2(374f, 46f), dangerRed, 16);
            AnchorTopCenter(btn.Rect, y);
        }

        private static void AnchorTopCenter(RectTransform rt, float y)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private void BuildPlaceholderModal(Transform parent)
        {
            _placeholderPanel = GlassPanel.Create("PlaceholderModal", parent, theme, useSecondaryForestTint: true, goldOutline: true);
            _placeholderPanel.Rect.anchoredPosition = new Vector2(200f, 0f);
            _placeholderPanel.Rect.sizeDelta = new Vector2(600f, 350f);

            _placeholderTitle = CreateText("Title", _placeholderPanel.transform, "", 24, FontStyle.Bold, theme.primaryAccent, new Vector2(28f, -24f), new Vector2(544f, 38f), TextAnchor.UpperLeft);
            _placeholderBody = CreateText("Body", _placeholderPanel.transform, "", 17, FontStyle.Normal, theme.primaryText, new Vector2(28f, -76f), new Vector2(544f, 185f), TextAnchor.UpperLeft);

            var close = SecondaryButton.Create("CloseModal", _placeholderPanel.transform, theme, "CLOSE", () => _placeholderPanel.SetVisible(false), new Vector2(160f, 42f));
            close.Rect.anchorMin = new Vector2(1f, 0f);
            close.Rect.anchorMax = new Vector2(1f, 0f);
            close.Rect.pivot = new Vector2(1f, 0f);
            close.Rect.anchoredPosition = new Vector2(-24f, 22f);
            _placeholderPanel.gameObject.SetActive(false);
        }

        private void BuildSettingsModal(Transform parent)
        {
            _settingsPanel = GlassPanel.Create("SettingsModal", parent, theme, useSecondaryForestTint: true, goldOutline: true);
            _settingsPanel.Rect.anchoredPosition = new Vector2(200f, 0f);
            _settingsPanel.Rect.sizeDelta = new Vector2(540f, 340f);

            CreateText("SettingsTitle", _settingsPanel.transform, "SETTINGS", 26, FontStyle.Bold, theme.primaryAccent, new Vector2(28f, -24f), new Vector2(480f, 38f), TextAnchor.UpperLeft);

            float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 0.18f;
            _sensLabel = CreateText("SensLabel", _settingsPanel.transform, $"Camera Sensitivity: {sens:0.00}", 17, FontStyle.Normal, theme.primaryText, new Vector2(28f, -84f), new Vector2(480f, 28f), TextAnchor.UpperLeft);

            var minus = SecondaryButton.Create("SensMinus", _settingsPanel.transform, theme, "SENSITIVITY -", () => AdjustSensitivity(-0.04f), new Vector2(220f, 42f));
            minus.Rect.anchoredPosition = new Vector2(-120f, 12f);
            var plus = SecondaryButton.Create("SensPlus", _settingsPanel.transform, theme, "SENSITIVITY +", () => AdjustSensitivity(0.04f), new Vector2(220f, 42f));
            plus.Rect.anchoredPosition = new Vector2(120f, 12f);

            string qName = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "Default";
            _qualityLabel = CreateText("QualLabel", _settingsPanel.transform, $"Graphics Quality: {qName}", 17, FontStyle.Normal, theme.primaryText, new Vector2(28f, -190f), new Vector2(480f, 28f), TextAnchor.UpperLeft);

            var cycle = SecondaryButton.Create("CycleQual", _settingsPanel.transform, theme, "CYCLE QUALITY", CycleQuality, new Vector2(220f, 42f));
            cycle.Rect.anchoredPosition = new Vector2(-120f, -104f);

            var done = PrimaryButton.Create("SettingsDone", _settingsPanel.transform, theme, "SAVE & CLOSE", () => _settingsPanel.SetVisible(false), new Vector2(200f, 42f), 16);
            done.Rect.anchoredPosition = new Vector2(120f, -104f);

            _settingsPanel.gameObject.SetActive(false);
        }

        private void BuildLoadingOverlay(Transform parent)
        {
            _loadingOverlay = GlassPanel.Create("LoadingScreen", parent, theme, useSecondaryForestTint: false);
            _loadingOverlay.Rect.anchorMin = Vector2.zero;
            _loadingOverlay.Rect.anchorMax = Vector2.one;
            _loadingOverlay.Rect.offsetMin = Vector2.zero;
            _loadingOverlay.Rect.offsetMax = Vector2.zero;

            var lbl = CreateText("LoadingTxt", _loadingOverlay.transform, "ENTERING THE HIMALAYAS...\nPreparing Nepal Valley", 30, FontStyle.Bold, theme.primaryAccent, Vector2.zero, new Vector2(680f, 100f), TextAnchor.MiddleCenter);
            lbl.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;

            _loadingOverlay.gameObject.SetActive(false);
        }

        private IEnumerator LoadWorldWithTransition()
        {
            _loadingOverlay.SetVisible(true, 0.25f);
            yield return new WaitForSecondsRealtime(0.35f);
            SceneLoader.LoadStage1Valley();
        }

        private void ShowPlaceholder(string title, string body)
        {
            _settingsPanel.SetVisible(false);
            _placeholderTitle.text = title;
            _placeholderBody.text = body;
            _placeholderPanel.SetVisible(true);
        }

        private void OpenSettings()
        {
            _placeholderPanel.SetVisible(false);
            _settingsPanel.SetVisible(true);
        }

        private void AdjustSensitivity(float delta)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.MouseSensitivity += delta;
            _sensLabel.text = $"Camera Sensitivity: {GameManager.Instance.MouseSensitivity:0.00}";
        }

        private void CycleQuality()
        {
            if (GameManager.Instance == null || QualitySettings.names.Length == 0) return;
            int next = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
            GameManager.Instance.QualityPresetIndex = next;
            _qualityLabel.text = $"Graphics Quality: {QualitySettings.names[next]}";
        }

        private Text CreateText(string name, Transform parent, string text, int size, FontStyle style, Color col, Vector2 pos, Vector2 dims, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = theme.GetFont();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            return t;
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
