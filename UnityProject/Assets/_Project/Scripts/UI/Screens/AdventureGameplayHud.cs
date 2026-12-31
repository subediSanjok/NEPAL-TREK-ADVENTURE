using NepalTrek.Character;
using NepalTrek.Core;
using NepalTrek.Gameplay;
using NepalTrek.Networking;
using NepalTrek.Social;
using NepalTrek.Trekking;
using NepalTrek.UI.DesignSystem;
using NepalTrek.Vehicles;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Screens
{
    /// <summary>
    /// Screen 3 of the Nepal Trek Adventure UI Design System:
    /// Complete responsive Gameplay HUD with dark translucent mountain-glass panels,
    /// Player Level/Profile, Health/Stamina/Hydration/Energy bars, Altitude/Compass/Distance,
    /// Mini-Map, Current Mission, 4-Slot Inventory Hotbar, Motorcycle Controls,
    /// Nearby Players indicator, Proximity Voice indicator, and Pause Overlay.
    /// </summary>
    public class AdventureGameplayHud : MonoBehaviour
    {
        [SerializeField] private AdventureUITheme theme;

        private TrekkerController _trekker;
        private HimalayanTerrainGenerator _terrain;
        private Transform _cameraTransform;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private TrekInteractionDetector _detector;
        private MissionAndProgressionSystem _missions;
        private DynamicWeatherSystem _weather;
        private VoiceChatManager _voice;
        private RegionalInstanceManager _network;
        private MotorcycleController _activeBike;

        private Text _profileHeader;
        private Image _healthBar;
        private Image _staminaBar;
        private Image _hydrationBar;
        private Image _energyBar;
        private Text _navCenterText;
        private Text _missionText;
        private Text _nearbyPlayersText;
        private Text _voiceStatusText;
        private Text _promptText;
        private Text _toastText;
        private Text _bikeText;
        private GameObject _bikePanel;
        private GameObject _pauseOverlay;
        private GameObject _inventoryOverlay;
        private Text _inventoryBody;
        private RectTransform _minimapPlayerDot;
        private readonly Text[] _hotbarLabels = new Text[4];

        private float _toastTimer;
        private bool _isPaused;
        private bool _isInventoryOpen;

        public bool IsPaused => _isPaused;
        public bool IsAnyMenuOpen => _isPaused || _isInventoryOpen;

        public void Initialize(
            TrekkerController trekker,
            HimalayanTerrainGenerator terrain,
            Transform cameraTransform,
            TrekVitalsSystem vitals,
            BackpackInventory inventory,
            TrekInteractionDetector detector,
            MissionAndProgressionSystem missions,
            DynamicWeatherSystem weather,
            VoiceChatManager voice = null,
            RegionalInstanceManager network = null)
        {
            if (theme == null) theme = AdventureUITheme.CreateRuntimeDefault();

            _trekker = trekker;
            _terrain = terrain;
            _cameraTransform = cameraTransform;
            _vitals = vitals;
            _inventory = inventory;
            _detector = detector;
            _missions = missions;
            _weather = weather;
            _voice = voice;
            _network = network;

            BuildHud();

            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += RefreshHotbarAndInventory;
                RefreshHotbarAndInventory();
            }
        }

        public void SetActiveMotorcycle(MotorcycleController bike)
        {
            _activeBike = bike;
            if (_bikePanel != null) _bikePanel.SetActive(bike != null);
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
            if (_inventoryOverlay != null) _inventoryOverlay.SetActive(_isInventoryOpen);
            if (_isInventoryOpen) RefreshHotbarAndInventory();
            SyncCursorAndMovement();
        }

        private void SyncCursorAndMovement()
        {
            bool open = IsAnyMenuOpen;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            if (_trekker != null) _trekker.SetMovementLocked(open);
        }

        private void Update()
        {
            if (_trekker == null || _terrain == null) return;

            // 1. Player Profile & Vitals
            string pName = GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Trekker";
            int lvl = _missions != null ? _missions.PlayerLevel : 1;
            int npr = _missions != null ? _missions.CurrencyNpr : 2500;
            _profileHeader.text = $"{pName}  ·  LVL {lvl}  ·  NPR {npr:N0}";

            if (_vitals != null)
            {
                float health = Mathf.Clamp01((_vitals.Hydration > 0f && _vitals.Energy > 0f) ? 1f : 0.45f);
                _healthBar.fillAmount = health;
                _staminaBar.fillAmount = _vitals.Stamina / 100f;
                _hydrationBar.fillAmount = _vitals.Hydration / 100f;
                _energyBar.fillAmount = _vitals.Energy / 100f;
            }

            // 2. Altitude, Compass & Distance to Next Objective
            float alt = _terrain.GetAltitudeMeters(_trekker.transform.position.y);
            float yaw = _cameraTransform != null ? (_cameraTransform.eulerAngles.y % 360f + 360f) % 360f : 0f;
            float distObj = Vector3.Distance(_trekker.transform.position, _terrain.UpperVillagePosition);
            _navCenterText.text = $"{Mathf.RoundToInt(alt):N0} m   |   {GetCardinal(yaw)} {Mathf.RoundToInt(yaw):000}°   |   Ghandruk: {Mathf.RoundToInt(distObj)} m";

            // 3. Mini-Map Player Dot
            if (_minimapPlayerDot != null && _terrain.TerrainWidth > 0f && _terrain.TerrainLength > 0f)
            {
                float nx = Mathf.Clamp01(_trekker.transform.position.x / _terrain.TerrainWidth);
                float nz = Mathf.Clamp01(_trekker.transform.position.z / _terrain.TerrainLength);
                _minimapPlayerDot.anchoredPosition = new Vector2((nx - 0.5f) * 144f, (nz - 0.5f) * 144f);
            }

            // 4. Mission & Weather
            if (_missions != null && _missionText != null)
            {
                string w = _weather != null ? _weather.CurrentWeather.ToString() : "Clear";
                _missionText.text = $"{_missions.GetActiveObjectiveSummary()}\nWeather: {w} [G]  ·  Acclim: {(_vitals != null ? _vitals.AcclimatizationLevel : 0)}/5";
            }

            // 5. Nearby Players & Proximity Voice
            if (_nearbyPlayersText != null)
            {
                _nearbyPlayersText.text = (_network != null && _network.IsConnected)
                    ? $"Region: {_network.ActiveRegion} (Online)"
                    : "Nearby Trekkers: Offline [Photon SDK Pending]";
            }

            if (_voiceStatusText != null)
            {
                if (_voice == null) _voiceStatusText.text = "Voice [V]: Unavailable";
                else if (_voice.IsTransmitting) _voiceStatusText.text = $"Voice [V]: TRANSMITTING ({_voice.ChannelMode})";
                else _voiceStatusText.text = $"Voice [V]: Ready ({_voice.ChannelMode})";
            }

            // 6. Contextual Interaction Prompt
            if (_detector != null && _promptText != null)
            {
                string p = _detector.CurrentPrompt;
                _promptText.text = p;
                _promptText.gameObject.SetActive(!string.IsNullOrEmpty(p) && !IsAnyMenuOpen);
            }

            // 7. Motorcycle Telemetry
            if (_activeBike != null && _bikeText != null)
            {
                _bikeText.text = $"HIMALAYAN 450\n{_activeBike.SpeedKmh:0} km/h  ·  Fuel {_activeBike.FuelLiters:0.0}/{_activeBike.MaxFuelLiters:0} L\n[E] Dismount Motorcycle";
            }

            // 8. Toast Timer
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.gameObject.SetActive(false);
            }
        }

        private void RefreshHotbarAndInventory()
        {
            if (_inventory == null) return;
            TrekItemType[] slots = { TrekItemType.WaterBottle, TrekItemType.DalBhatMeal, TrekItemType.MasalaTea, TrekItemType.EnergyBar };
            string[] names = { "[1] Water", "[2] Dal Bhat", "[3] Tea", "[4] Bar" };

            for (int i = 0; i < 4; i++)
            {
                if (_hotbarLabels[i] != null)
                    _hotbarLabels[i].text = $"{names[i]}\nx{_inventory.GetCount(slots[i])}";
            }

            if (_inventoryBody != null)
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"Carry Weight: {_inventory.TotalWeightKg:0.0} kg\n");
                for (int i = 0; i < _inventory.Items.Count; i++)
                {
                    TrekItemStack it = _inventory.Items[i];
                    sb.AppendLine($"• {it.DisplayName}  x{it.Quantity}  —  {it.Description}");
                }
                _inventoryBody.text = sb.ToString();
            }
        }

        private void BuildHud()
        {
            RectTransform safe = AdventureUIFactory.CreateResponsiveCanvas("AdventureGameplayHudCanvas", 5);

            // TOP-LEFT: Profile & Vitals Card
            RectTransform vitalsCard = AdventureUIFactory.CreateGlassPanel("VitalsCard", safe, theme);
            vitalsCard.anchorMin = new Vector2(0f, 1f);
            vitalsCard.anchorMax = new Vector2(0f, 1f);
            vitalsCard.pivot = new Vector2(0f, 1f);
            vitalsCard.anchoredPosition = new Vector2(20f, -20f);
            vitalsCard.sizeDelta = new Vector2(390f, 162f);

            _profileHeader = AdventureUIFactory.CreateLabel("ProfileHdr", vitalsCard, theme, "Trekker · LVL 1", 16, FontStyle.Bold, theme.textGold);
            _profileHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            _profileHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            _profileHeader.rectTransform.pivot = new Vector2(0.5f, 1f);
            _profileHeader.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            _profileHeader.rectTransform.sizeDelta = new Vector2(-28f, 24f);

            _healthBar = AdventureUIFactory.CreateStatBar("HealthBar", vitalsCard, theme, "HEALTH", theme.healthColor, new Vector2(16f, -44f), 255f);
            _staminaBar = AdventureUIFactory.CreateStatBar("StaminaBar", vitalsCard, theme, "STAMINA", theme.staminaColor, new Vector2(16f, -72f), 255f);
            _hydrationBar = AdventureUIFactory.CreateStatBar("HydrationBar", vitalsCard, theme, "WATER", theme.hydrationColor, new Vector2(16f, -100f), 255f);
            _energyBar = AdventureUIFactory.CreateStatBar("EnergyBar", vitalsCard, theme, "ENERGY", theme.energyColor, new Vector2(16f, -128f), 255f);

            // TOP-CENTER: Altitude, Compass & Objective Distance Pill
            RectTransform navPill = AdventureUIFactory.CreateGlassPanel("NavigationBar", safe, theme);
            navPill.anchorMin = new Vector2(0.5f, 1f);
            navPill.anchorMax = new Vector2(0.5f, 1f);
            navPill.pivot = new Vector2(0.5f, 1f);
            navPill.anchoredPosition = new Vector2(0f, -20f);
            navPill.sizeDelta = new Vector2(560f, 48f);

            _navCenterText = AdventureUIFactory.CreateLabel("NavText", navPill, theme, "1,520 m  |  N 000°  |  Ghandruk: 350 m", 19, FontStyle.Bold, theme.textPrimary, TextAnchor.MiddleCenter);
            _navCenterText.rectTransform.anchorMin = Vector2.zero;
            _navCenterText.rectTransform.anchorMax = Vector2.one;
            _navCenterText.rectTransform.offsetMin = Vector2.zero;
            _navCenterText.rectTransform.offsetMax = Vector2.zero;

            // TOP-RIGHT: Mini-Map + Active Mission Card
            BuildMiniMap(safe);

            RectTransform missionCard = AdventureUIFactory.CreateGlassPanel("MissionCard", safe, theme);
            missionCard.anchorMin = new Vector2(1f, 1f);
            missionCard.anchorMax = new Vector2(1f, 1f);
            missionCard.pivot = new Vector2(1f, 1f);
            missionCard.anchoredPosition = new Vector2(-20f, -206f);
            missionCard.sizeDelta = new Vector2(300f, 74f);

            _missionText = AdventureUIFactory.CreateLabel("MissionText", missionCard, theme, "Mission: Climb to Ghandruk", 15, FontStyle.Bold, theme.textGold, TextAnchor.MiddleLeft);
            _missionText.rectTransform.anchorMin = Vector2.zero;
            _missionText.rectTransform.anchorMax = Vector2.one;
            _missionText.rectTransform.offsetMin = new Vector2(14f, 6f);
            _missionText.rectTransform.offsetMax = new Vector2(-14f, -6f);

            // BOTTOM-LEFT: Nearby Players & Proximity Voice Status
            RectTransform socialCard = AdventureUIFactory.CreateGlassPanel("SocialVoiceCard", safe, theme);
            socialCard.anchorMin = new Vector2(0f, 0f);
            socialCard.anchorMax = new Vector2(0f, 0f);
            socialCard.pivot = new Vector2(0f, 0f);
            socialCard.anchoredPosition = new Vector2(20f, 20f);
            socialCard.sizeDelta = new Vector2(360f, 72f);

            _nearbyPlayersText = AdventureUIFactory.CreateLabel("NearbyTxt", socialCard, theme, "Nearby Trekkers: Offline", 14, FontStyle.Bold, theme.textSecondary);
            _nearbyPlayersText.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            _nearbyPlayersText.rectTransform.sizeDelta = new Vector2(332f, 24f);

            _voiceStatusText = AdventureUIFactory.CreateLabel("VoiceTxt", socialCard, theme, "Voice [V]: Ready", 14, FontStyle.Bold, theme.textGold);
            _voiceStatusText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            _voiceStatusText.rectTransform.sizeDelta = new Vector2(332f, 24f);

            // BOTTOM-CENTER: 4-Slot Inventory Hotbar + Quick Action Hints
            BuildHotbar(safe);

            // BOTTOM-RIGHT: Motorcycle Telemetry Panel
            RectTransform bikeCard = AdventureUIFactory.CreateGlassPanel("MotorcyclePanel", safe, theme, theme.panelHeaderGlass);
            bikeCard.anchorMin = new Vector2(1f, 0f);
            bikeCard.anchorMax = new Vector2(1f, 0f);
            bikeCard.pivot = new Vector2(1f, 0f);
            bikeCard.anchoredPosition = new Vector2(-20f, 20f);
            bikeCard.sizeDelta = new Vector2(310f, 92f);
            _bikePanel = bikeCard.gameObject;

            _bikeText = AdventureUIFactory.CreateLabel("BikeText", bikeCard, theme, "", 16, FontStyle.Bold, theme.textGold, TextAnchor.MiddleRight);
            _bikeText.rectTransform.anchorMin = Vector2.zero;
            _bikeText.rectTransform.anchorMax = Vector2.one;
            _bikeText.rectTransform.offsetMin = new Vector2(12f, 8f);
            _bikeText.rectTransform.offsetMax = new Vector2(-16f, -8f);
            _bikePanel.SetActive(false);

            // CENTER: Toast Banner & [E] Interaction Prompt
            _toastText = AdventureUIFactory.CreateLabel("ToastBanner", safe, theme, "", 22, FontStyle.Bold, theme.textGold, TextAnchor.MiddleCenter);
            _toastText.rectTransform.anchoredPosition = new Vector2(0f, 360f);
            _toastText.rectTransform.sizeDelta = new Vector2(920f, 52f);
            _toastText.gameObject.SetActive(false);

            _promptText = AdventureUIFactory.CreateLabel("InteractPrompt", safe, theme, "", 22, FontStyle.Bold, theme.textPrimary, TextAnchor.MiddleCenter);
            _promptText.rectTransform.anchoredPosition = new Vector2(0f, -210f);
            _promptText.rectTransform.sizeDelta = new Vector2(680f, 44f);
            _promptText.gameObject.SetActive(false);

            BuildInventoryOverlay(safe);
            BuildPauseOverlay(safe);
        }

        private void BuildMiniMap(Transform parent)
        {
            RectTransform frame = AdventureUIFactory.CreateGlassPanel("MiniMapFrame", parent, theme);
            frame.anchorMin = new Vector2(1f, 1f);
            frame.anchorMax = new Vector2(1f, 1f);
            frame.pivot = new Vector2(1f, 1f);
            frame.anchoredPosition = new Vector2(-20f, -20f);
            frame.sizeDelta = new Vector2(174f, 174f);

            var mapGo = new GameObject("MiniMapTexture");
            mapGo.transform.SetParent(frame, false);
            var raw = mapGo.AddComponent<RawImage>();
            raw.texture = GenerateMiniMapTexture();
            RectTransform mrt = raw.rectTransform;
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = new Vector2(10f, 10f);
            mrt.offsetMax = new Vector2(-10f, -10f);

            var dotGo = new GameObject("PlayerArrow");
            dotGo.transform.SetParent(mapGo.transform, false);
            var dotImg = dotGo.AddComponent<Image>();
            dotImg.color = theme.goldHighlight;
            _minimapPlayerDot = dotImg.rectTransform;
            _minimapPlayerDot.sizeDelta = new Vector2(10f, 10f);
        }

        private Texture2D GenerateMiniMapTexture()
        {
            const int sz = 96;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                float wz = ((float)y / (sz - 1)) * _terrain.TerrainLength;
                for (int x = 0; x < sz; x++)
                {
                    float wx = ((float)x / (sz - 1)) * _terrain.TerrainWidth;
                    float h = _terrain.SampleGroundHeight(wx, wz) / 160f;
                    bool onTrail = _terrain.DistanceToTrail(wx, wz) < 8f;
                    Color c = onTrail ? new Color(0.92f, 0.78f, 0.45f) : Color.Lerp(new Color(0.14f, 0.28f, 0.16f), new Color(0.76f, 0.80f, 0.85f), h);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private void BuildHotbar(Transform parent)
        {
            RectTransform bar = AdventureUIFactory.CreateGlassPanel("InventoryHotbar", parent, theme);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 20f);
            bar.sizeDelta = new Vector2(460f, 84f);

            TrekItemType[] types = { TrekItemType.WaterBottle, TrekItemType.DalBhatMeal, TrekItemType.MasalaTea, TrekItemType.EnergyBar };
            for (int i = 0; i < 4; i++)
            {
                TrekItemType itemType = types[i];
                Button slot = AdventureUIFactory.CreateRoundedButton($"HotbarSlot_{i + 1}", bar, theme, $"[{i + 1}]", theme.buttonSlate,
                    () => _inventory?.UseItem(itemType), new Vector2(100f, 62f), 14);
                RectTransform srt = slot.GetComponent<RectTransform>();
                srt.anchoredPosition = new Vector2(-162f + i * 108f, 0f);
                _hotbarLabels[i] = slot.GetComponentInChildren<Text>();
            }
        }

        private void BuildInventoryOverlay(Transform parent)
        {
            RectTransform panel = AdventureUIFactory.CreateGlassPanel("InventoryOverlay", parent, theme, theme.panelHeaderGlass);
            panel.sizeDelta = new Vector2(640f, 440f);
            _inventoryOverlay = panel.gameObject;

            Text title = AdventureUIFactory.CreateLabel("Title", panel, theme, "TREKKING BACKPACK", 28, FontStyle.Bold, theme.textGold, TextAnchor.MiddleCenter);
            title.rectTransform.anchoredPosition = new Vector2(0f, 175f);
            title.rectTransform.sizeDelta = new Vector2(560f, 44f);

            _inventoryBody = AdventureUIFactory.CreateLabel("Body", panel, theme, "", 19, FontStyle.Normal, theme.textPrimary, TextAnchor.UpperLeft);
            _inventoryBody.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            _inventoryBody.rectTransform.sizeDelta = new Vector2(560f, 250f);

            Button close = AdventureUIFactory.CreateRoundedButton("CloseInv", panel, theme, "CLOSE [I]", theme.warmAmberAction, ToggleInventory, new Vector2(200f, 46f), 17);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -165f);
            _inventoryOverlay.SetActive(false);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            RectTransform overlay = AdventureUIFactory.CreateGlassPanel("PauseOverlay", parent, theme, new Color(0.03f, 0.05f, 0.09f, 0.88f));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _pauseOverlay = overlay.gameObject;

            Text title = AdventureUIFactory.CreateLabel("PauseTitle", overlay, theme, "EXPEDITION PAUSED", 38, FontStyle.Bold, theme.textGold, TextAnchor.MiddleCenter);
            title.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            title.rectTransform.sizeDelta = new Vector2(600f, 56f);

            Button resume = AdventureUIFactory.CreateRoundedButton("Resume", overlay, theme, "RESUME TREK", theme.warmAmberAction, TogglePause, new Vector2(300f, 52f), 19);
            resume.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 32f);

            Button menu = AdventureUIFactory.CreateRoundedButton("Menu", overlay, theme, "MAIN MENU", theme.buttonSlate, () => SceneLoader.LoadMainMenu(), new Vector2(300f, 52f), 19);
            menu.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -34f);

            Button quit = AdventureUIFactory.CreateRoundedButton("Quit", overlay, theme, "QUIT GAME", theme.buttonDanger, SceneLoader.QuitApplication, new Vector2(300f, 52f), 19);
            quit.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -100f);

            _pauseOverlay.SetActive(false);
        }

        private static string GetCardinal(float yaw)
        {
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return dirs[Mathf.RoundToInt(yaw / 45f) % 8];
        }
    }
}
