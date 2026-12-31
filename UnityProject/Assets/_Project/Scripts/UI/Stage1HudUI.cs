using NepalTrek.Character;
using NepalTrek.Core;
using NepalTrek.Gameplay;
using NepalTrek.Trekking;
using NepalTrek.Vehicles;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI
{
    /// <summary>
    /// Adventure HUD showing live altitude, compass, Stage 2 survival bars (Stamina, Hydration, Energy),
    /// acclimatization, interaction prompts, toast notifications, backpack inventory, and pause menu.
    /// </summary>
    public class Stage1HudUI : MonoBehaviour
    {
        private TrekkerController _trekker;
        private HimalayanTerrainGenerator _terrain;
        private Transform _cameraTransform;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private TrekInteractionDetector _detector;
        private MissionAndProgressionSystem _missions;
        private DynamicWeatherSystem _weather;
        private MotorcycleController _activeBike;

        private Text _altitudeText;
        private Text _gaitText;
        private Text _compassText;
        private Text _acclimText;
        private Text _missionText;
        private Text _vehicleText;
        private Text _promptText;
        private Text _toastText;
        private Text _inventoryListText;
        private Image _staminaBar;
        private Image _hydrationBar;
        private Image _energyBar;
        private GameObject _pauseOverlay;
        private GameObject _inventoryPanel;

        private float _toastTimer;
        private bool _isPaused;
        private bool _isInventoryOpen;

        public bool IsPaused => _isPaused;
        public bool IsAnyMenuOpen => _isPaused || _isInventoryOpen;

        public void Initialize(
            TrekkerController trekker,
            HimalayanTerrainGenerator terrain,
            Transform cameraTransform,
            TrekVitalsSystem vitals = null,
            BackpackInventory inventory = null,
            TrekInteractionDetector detector = null,
            MissionAndProgressionSystem missions = null,
            DynamicWeatherSystem weather = null)
        {
            _trekker = trekker;
            _terrain = terrain;
            _cameraTransform = cameraTransform;
            _vitals = vitals;
            _inventory = inventory;
            _detector = detector;
            _missions = missions;
            _weather = weather;

            BuildHudCanvas();

            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += RefreshInventoryText;
                RefreshInventoryText();
            }
        }

        public void SetActiveMotorcycle(MotorcycleController bike)
        {
            _activeBike = bike;
            if (_vehicleText != null) _vehicleText.gameObject.SetActive(bike != null);
        }

        public void ShowToast(string message, float duration = 3.5f)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastText.gameObject.SetActive(true);
            _toastTimer = duration;
        }

        public void TogglePause()
        {
            if (_isInventoryOpen) ToggleInventory();
            _isPaused = !_isPaused;
            if (_pauseOverlay != null) _pauseOverlay.SetActive(_isPaused);
            SyncCursorAndMovement();
        }

        public void ToggleInventory()
        {
            if (_isPaused) return;
            _isInventoryOpen = !_isInventoryOpen;
            if (_inventoryPanel != null) _inventoryPanel.SetActive(_isInventoryOpen);
            if (_isInventoryOpen) RefreshInventoryText();
            SyncCursorAndMovement();
        }

        private void SyncCursorAndMovement()
        {
            bool menuOpen = IsAnyMenuOpen;
            Cursor.lockState = menuOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menuOpen;
            if (_trekker != null) _trekker.SetMovementLocked(menuOpen);
        }

        private void Update()
        {
            if (_trekker == null || _terrain == null) return;

            float alt = _terrain.GetAltitudeMeters(_trekker.transform.position.y);
            _altitudeText.text = $"{Mathf.RoundToInt(alt):N0} m";
            _gaitText.text = $"Gait: {_trekker.CurrentGait} ({_trekker.CurrentHorizontalSpeed:0.0} m/s)";

            if (_cameraTransform != null)
            {
                float yaw = (_cameraTransform.eulerAngles.y % 360f + 360f) % 360f;
                _compassText.text = $"{GetCardinal(yaw)}  {Mathf.RoundToInt(yaw):000}°";
            }

            if (_vitals != null)
            {
                _staminaBar.fillAmount = _vitals.Stamina / 100f;
                _hydrationBar.fillAmount = _vitals.Hydration / 100f;
                _energyBar.fillAmount = _vitals.Energy / 100f;
                string polesTag = _vitals.TrekkingPolesEquipped ? "Poles: ON" : "Poles: OFF";
                string warn = _vitals.IsAltitudeStressed ? " · HIGH ALTITUDE!" : "";
                _acclimText.text = $"Acclim: {_vitals.AcclimatizationLevel}/{_vitals.MaxAcclimatizationLevel} (Safe {_vitals.SafeAltitudeMeters:N0}m) · {polesTag}{warn}";
            }

            if (_detector != null && _promptText != null)
            {
                string prompt = _detector.CurrentPrompt;
                _promptText.text = prompt;
                _promptText.gameObject.SetActive(!string.IsNullOrEmpty(prompt) && !IsAnyMenuOpen);
            }

            if (_missions != null && _missionText != null)
            {
                string weatherStr = _weather != null ? _weather.CurrentWeather.ToString() : "Clear";
                _missionText.text = $"{_missions.GetActiveObjectiveSummary()}\nLvl {_missions.PlayerLevel} · NPR {_missions.CurrencyNpr:N0} · Weather: {weatherStr} [G]";
            }

            if (_activeBike != null && _vehicleText != null)
            {
                _vehicleText.text = $"HIMALAYAN 450 · {_activeBike.SpeedKmh:0} km/h · Fuel: {_activeBike.FuelLiters:0.0}/{_activeBike.MaxFuelLiters:0} L";
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                {
                    _toastText.gameObject.SetActive(false);
                }
            }
        }

        private void RefreshInventoryText()
        {
            if (_inventory == null || _inventoryListText == null) return;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Carry Weight: {_inventory.TotalWeightKg:0.0} kg\n");
            for (int i = 0; i < _inventory.Items.Count; i++)
            {
                TrekItemStack item = _inventory.Items[i];
                sb.AppendLine($"• {item.DisplayName}  x{item.Quantity}  —  {item.Description}");
            }
            _inventoryListText.text = sb.ToString();
        }

        private static string GetCardinal(float yaw)
        {
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            int idx = Mathf.RoundToInt(yaw / 45f) % 8;
            return dirs[idx];
        }

        private void BuildHudCanvas()
        {
            var canvasGo = new GameObject("Stage1HudCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Top-center Himalayan telemetry bar
            RectTransform topBar = CreateBox("TopBar", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.75f));
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = new Vector2(0f, -18f);
            topBar.sizeDelta = new Vector2(640f, 56f);

            _altitudeText = CreateLabel("Altitude", topBar, "1,520 m", 26, FontStyle.Bold, new Color(0.98f, 0.76f, 0.34f),
                new Vector2(-205f, 0f), new Vector2(180f, 44f), TextAnchor.MiddleCenter);
            _compassText = CreateLabel("Compass", topBar, "N  000°", 22, FontStyle.Bold, Color.white,
                new Vector2(0f, 0f), new Vector2(160f, 44f), TextAnchor.MiddleCenter);
            CreateLabel("Region", topBar, "Pokhara -> Ghandruk", 18, FontStyle.Normal, new Color(0.78f, 0.86f, 0.94f),
                new Vector2(195f, 0f), new Vector2(230f, 44f), TextAnchor.MiddleCenter);

            // Toast notification banner
            _toastText = CreateLabel("ToastBanner", canvasGo.transform, "", 24, FontStyle.Bold, new Color(1f, 0.94f, 0.72f),
                new Vector2(0f, 380f), new Vector2(960f, 60f), TextAnchor.MiddleCenter);
            _toastText.gameObject.SetActive(false);

            // Interaction Prompt
            _promptText = CreateLabel("InteractionPrompt", canvasGo.transform, "", 24, FontStyle.Bold, Color.white,
                new Vector2(0f, -210f), new Vector2(680f, 48f), TextAnchor.MiddleCenter);
            _promptText.gameObject.SetActive(false);

            // Bottom-left Survival Vitals & Controls Panel
            RectTransform bottomLeft = CreateBox("VitalsBox", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.75f));
            bottomLeft.anchorMin = new Vector2(0f, 0f);
            bottomLeft.anchorMax = new Vector2(0f, 0f);
            bottomLeft.pivot = new Vector2(0f, 0f);
            bottomLeft.anchoredPosition = new Vector2(24f, 24f);
            bottomLeft.sizeDelta = new Vector2(510f, 198f);

            _staminaBar = CreateVitalBar(bottomLeft, "Stamina", 66f, new Color(0.36f, 0.82f, 0.44f));
            _hydrationBar = CreateVitalBar(bottomLeft, "Hydration", 36f, new Color(0.28f, 0.70f, 0.96f));
            _energyBar = CreateVitalBar(bottomLeft, "Energy", 6f, new Color(0.95f, 0.64f, 0.24f));

            _acclimText = CreateLabel("Acclim", bottomLeft, "Acclim: 0/5 · Poles: OFF", 16, FontStyle.Bold, new Color(0.96f, 0.82f, 0.46f),
                new Vector2(10f, -26f), new Vector2(470f, 26f), TextAnchor.MiddleLeft);
            _gaitText = CreateLabel("Gait", bottomLeft, "Gait: Idle", 16, FontStyle.Normal, Color.white,
                new Vector2(10f, -52f), new Vector2(470f, 26f), TextAnchor.MiddleLeft);
            CreateLabel("Controls", bottomLeft, "[I] Pack · [1-4] Water/Food · [P] Poles · [C] Camp · [F] Photo · [E] Interact",
                14, FontStyle.Normal, new Color(0.76f, 0.82f, 0.88f),
                new Vector2(10f, -78f), new Vector2(480f, 26f), TextAnchor.MiddleLeft);

            // Top-right Mission, Progression & Weather card
            RectTransform missionBox = CreateBox("MissionBox", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.72f));
            missionBox.anchorMin = new Vector2(1f, 1f);
            missionBox.anchorMax = new Vector2(1f, 1f);
            missionBox.pivot = new Vector2(1f, 1f);
            missionBox.anchoredPosition = new Vector2(-24f, -18f);
            missionBox.sizeDelta = new Vector2(420f, 76f);
            _missionText = CreateLabel("MissionText", missionBox, "Mission: Climb to Ghandruk Overlook", 16, FontStyle.Bold, new Color(0.96f, 0.88f, 0.66f),
                Vector2.zero, new Vector2(390f, 64f), TextAnchor.MiddleLeft);

            // Bottom-right Motorcycle Speedometer (visible when riding)
            _vehicleText = CreateLabel("VehicleTelemetry", canvasGo.transform, "", 22, FontStyle.Bold, new Color(0.98f, 0.72f, 0.28f),
                new Vector2(620f, -450f), new Vector2(520f, 44f), TextAnchor.MiddleRight);
            _vehicleText.gameObject.SetActive(false);

            BuildInventoryPanel(canvasGo.transform);
            BuildPauseOverlay(canvasGo.transform);
        }

        private static Image CreateVitalBar(Transform parent, string label, float posY, Color fillColor)
        {
            CreateLabel(label + "Lbl", parent, label, 16, FontStyle.Bold, Color.white,
                new Vector2(-180f, posY), new Vector2(110f, 22f), TextAnchor.MiddleLeft);

            RectTransform bg = CreateBox(label + "Bg", parent, new Color(1f, 1f, 1f, 0.14f));
            bg.anchoredPosition = new Vector2(58f, posY);
            bg.sizeDelta = new Vector2(340f, 16f);

            var fillGo = new GameObject(label + "Fill");
            fillGo.transform.SetParent(bg, false);
            var img = fillGo.AddComponent<Image>();
            img.color = fillColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        private void BuildInventoryPanel(Transform parent)
        {
            RectTransform panel = CreateBox("BackpackPanel", parent, new Color(0.06f, 0.09f, 0.14f, 0.92f));
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(680f, 480f);
            _inventoryPanel = panel.gameObject;

            CreateLabel("PackTitle", panel, "TREKKING BACKPACK", 30, FontStyle.Bold, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(0f, 195f), new Vector2(600f, 45f), TextAnchor.MiddleCenter);

            _inventoryListText = CreateLabel("PackItems", panel, "", 20, FontStyle.Normal, Color.white,
                new Vector2(0f, 35f), new Vector2(600f, 240f), TextAnchor.UpperLeft);

            CreateButton(panel, "DRINK WATER [1]", new Vector2(-165f, -120f), new Color(0.16f, 0.44f, 0.68f, 1f),
                () => _inventory?.UseItem(TrekItemType.WaterBottle), 280f);
            CreateButton(panel, "EAT DAL BHAT [2]", new Vector2(165f, -120f), new Color(0.74f, 0.40f, 0.16f, 1f),
                () => _inventory?.UseItem(TrekItemType.DalBhatMeal), 280f);
            CreateButton(panel, "CLOSE [I]", new Vector2(0f, -190f), new Color(0.24f, 0.28f, 0.34f, 1f), ToggleInventory, 220f);

            _inventoryPanel.SetActive(false);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            RectTransform pause = CreateBox("PauseOverlay", parent, new Color(0.04f, 0.06f, 0.10f, 0.84f));
            pause.anchorMin = Vector2.zero;
            pause.anchorMax = Vector2.one;
            pause.offsetMin = Vector2.zero;
            pause.offsetMax = Vector2.zero;
            _pauseOverlay = pause.gameObject;

            CreateLabel("PauseTitle", pause, "PAUSED — NEPAL TREK ADVENTURE", 38, FontStyle.Bold, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(0f, 120f), new Vector2(700f, 60f), TextAnchor.MiddleCenter);

            CreateButton(pause, "RESUME TREK", new Vector2(0f, 20f), new Color(0.86f, 0.34f, 0.18f, 1f), TogglePause, 320f);
            CreateButton(pause, "MAIN MENU", new Vector2(0f, -55f), new Color(0.16f, 0.25f, 0.36f, 1f), () => SceneLoader.LoadMainMenu(), 320f);
            CreateButton(pause, "QUIT", new Vector2(0f, -130f), new Color(0.28f, 0.16f, 0.18f, 1f), SceneLoader.QuitApplication, 320f);

            _pauseOverlay.SetActive(false);
        }

        private static RectTransform CreateBox(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        private static Text CreateLabel(string name, Transform parent, string text, int size, FontStyle style, Color color, Vector2 pos, Vector2 dims, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform rt = txt.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            return txt;
        }

        private static void CreateButton(Transform parent, string label, Vector2 pos, Color bg, UnityEngine.Events.UnityAction onClick, float width)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 50f);

            CreateLabel("Text", go.transform, label, 20, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(width, 50f), TextAnchor.MiddleCenter);
        }
    }
}
