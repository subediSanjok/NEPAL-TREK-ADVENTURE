using NepalTrek.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace NepalTrek.UI
{
    /// <summary>
    /// Adventure-styled Stage 1 Main Menu UI built cleanly with Unity uGUI.
    /// Includes Play, Multiplayer, World Map, Character, Garage, Settings, and Quit.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        private Text _infoPanelTitle;
        private Text _infoPanelBody;
        private GameObject _infoPanel;
        private GameObject _settingsPanel;
        private Text _sensLabel;

        private void Start()
        {
            GameManager.EnsureInstance();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureEventSystem();
            BuildMenuCanvas();
        }

        private void EnsureEventSystem()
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

        private void BuildMenuCanvas()
        {
            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Left Himalayan Adventure Sidebar
            RectTransform sidebar = CreatePanel("Sidebar", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.86f));
            sidebar.anchorMin = new Vector2(0f, 0f);
            sidebar.anchorMax = new Vector2(0f, 1f);
            sidebar.pivot = new Vector2(0f, 0.5f);
            sidebar.sizeDelta = new Vector2(520f, 0f);

            // Accent gold prayer-flag stripe
            RectTransform stripe = CreatePanel("AccentStripe", sidebar, new Color(0.92f, 0.58f, 0.18f, 1f));
            stripe.anchorMin = new Vector2(1f, 0f);
            stripe.anchorMax = new Vector2(1f, 1f);
            stripe.pivot = new Vector2(1f, 0.5f);
            stripe.sizeDelta = new Vector2(5f, 0f);

            CreateText("Title", sidebar, "NEPAL TREK\nADVENTURE", 52, FontStyle.Bold, new Color(1f, 0.96f, 0.88f),
                new Vector2(45f, -55f), new Vector2(430f, 140f), TextAnchor.UpperLeft);

            CreateText("Tagline", sidebar, "Explore Nepal. Ride the Himalayas. Trek Together.", 20, FontStyle.Italic, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(45f, -195f), new Vector2(430f, 55f), TextAnchor.UpperLeft);

            // Primary Menu Buttons
            float y = -280f;
            CreateMenuButton(sidebar, "PLAY — STAGE 1 VALLEY", y, new Color(0.86f, 0.34f, 0.18f, 1f), () => SceneLoader.LoadStage1Valley());
            y -= 74f;
            CreateMenuButton(sidebar, "MULTIPLAYER (STAGE 4)", y, new Color(0.14f, 0.22f, 0.32f, 0.95f), () =>
                ShowInfo("Multiplayer — Photon Fusion 2", "Stage 4 will connect regional Nepal instances (10–20 concurrent trekkers initially, scaling to hundreds) with PlayFab accounts, friends, and Photon Voice proximity chat."));
            y -= 66f;
            CreateMenuButton(sidebar, "WORLD MAP", y, new Color(0.14f, 0.22f, 0.32f, 0.95f), () =>
                ShowInfo("Nepal Regions", "Stage 1 Active: Himalayan Foothills Valley.\n\nPlanned Regions:\n• Kathmandu (Thamel, Temples, Moto Shops)\n• Pokhara (Phewa Lake & Lakeside)\n• Annapurna (Ghandruk, Ghorepani, Poon Hill)\n• Everest (Namche Bazaar & Monasteries)\n• Mustang (Jomsom, Marpha, Lo Manthang)"));
            y -= 66f;
            CreateMenuButton(sidebar, "CHARACTER & GARAGE", y, new Color(0.14f, 0.22f, 0.32f, 0.95f), () =>
                ShowInfo("Character & Motorcycle Garage", "Stage 2 adds trekking backpacks, clothing customization, and camping gear.\nStage 3 adds realistic Himalayan motorcycles, rentals, fuel, and garage tuning."));
            y -= 66f;
            CreateMenuButton(sidebar, "SETTINGS", y, new Color(0.14f, 0.22f, 0.32f, 0.95f), ToggleSettings);
            y -= 66f;
            CreateMenuButton(sidebar, "QUIT", y, new Color(0.24f, 0.14f, 0.16f, 0.95f), SceneLoader.QuitApplication);

            CreateText("VersionFooter", sidebar, "Stage 1 Foundation · Unity 6 LTS (URP)", 16, FontStyle.Normal, new Color(0.68f, 0.75f, 0.84f),
                new Vector2(45f, -990f), new Vector2(430f, 40f), TextAnchor.LowerLeft);

            BuildInfoPanel(canvasGo.transform);
            BuildSettingsPanel(canvasGo.transform);
        }

        private void BuildInfoPanel(Transform parent)
        {
            RectTransform panel = CreatePanel("InfoPanel", parent, new Color(0.06f, 0.09f, 0.14f, 0.90f));
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(220f, 0f);
            panel.sizeDelta = new Vector2(680f, 440f);
            _infoPanel = panel.gameObject;

            _infoPanelTitle = CreateText("InfoTitle", panel, "", 32, FontStyle.Bold, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(36f, -30f), new Vector2(600f, 50f), TextAnchor.UpperLeft);
            _infoPanelBody = CreateText("InfoBody", panel, "", 22, FontStyle.Normal, Color.white,
                new Vector2(36f, -95f), new Vector2(600f, 260f), TextAnchor.UpperLeft);

            CreateMenuButton(panel, "CLOSE", -360f, new Color(0.22f, 0.30f, 0.40f, 1f), () => _infoPanel.SetActive(false), 180f);
            _infoPanel.SetActive(false);
        }

        private void BuildSettingsPanel(Transform parent)
        {
            RectTransform panel = CreatePanel("SettingsPanel", parent, new Color(0.06f, 0.09f, 0.14f, 0.92f));
            panel.anchorMin = new Vector2(0.5f, 0.5f);
            panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = new Vector2(220f, 0f);
            panel.sizeDelta = new Vector2(560f, 340f);
            _settingsPanel = panel.gameObject;

            CreateText("SettingsTitle", panel, "SETTINGS", 32, FontStyle.Bold, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(36f, -30f), new Vector2(480f, 50f), TextAnchor.UpperLeft);

            float sens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 0.18f;
            _sensLabel = CreateText("SensLabel", panel, $"Camera Sensitivity: {sens:0.00}", 22, FontStyle.Normal, Color.white,
                new Vector2(36f, -100f), new Vector2(480f, 40f), TextAnchor.UpperLeft);

            CreateMenuButton(panel, "SENSITIVITY -", -155f, new Color(0.18f, 0.28f, 0.40f, 1f), () => AdjustSensitivity(-0.04f), 220f);
            CreateMenuButton(panel, "SENSITIVITY +", -220f, new Color(0.18f, 0.28f, 0.40f, 1f), () => AdjustSensitivity(0.04f), 220f);
            CreateMenuButton(panel, "CLOSE", -280f, new Color(0.28f, 0.22f, 0.22f, 1f), () => _settingsPanel.SetActive(false), 180f);

            _settingsPanel.SetActive(false);
        }

        private void AdjustSensitivity(float delta)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.MouseSensitivity += delta;
            _sensLabel.text = $"Camera Sensitivity: {GameManager.Instance.MouseSensitivity:0.00}";
        }

        private void ShowInfo(string title, string body)
        {
            _settingsPanel.SetActive(false);
            _infoPanelTitle.text = title;
            _infoPanelBody.text = body;
            _infoPanel.SetActive(true);
        }

        private void ToggleSettings()
        {
            _infoPanel.SetActive(false);
            _settingsPanel.SetActive(!_settingsPanel.activeSelf);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            return go.GetComponent<RectTransform>();
        }

        private static Text CreateText(string name, Transform parent, string text, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static void CreateMenuButton(Transform parent, string label, float posY, Color bg, UnityEngine.Events.UnityAction onClick, float width = 420f)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(45f, posY);
            rt.sizeDelta = new Vector2(width, 54f);

            Text txt = CreateText("Label", go.transform, label, 22, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(width, 54f), TextAnchor.MiddleCenter);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
