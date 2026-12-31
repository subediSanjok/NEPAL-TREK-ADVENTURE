using NepalTrek.Character;
using NepalTrek.Core;
using NepalTrek.Gameplay;
using NepalTrek.Networking;
using NepalTrek.Social;
using NepalTrek.Trekking;
using NepalTrek.UI.Components;
using NepalTrek.UI.DesignSystem;
using NepalTrek.UI.Themes;
using NepalTrek.Vehicles;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.GameplayHUD
{
    public enum HudActivityMode
    {
        WalkingTrekking,
        Motorcycle,
        Camping
    }

    /// <summary>
    /// Stages 4 & 5 — Contextual AAA Gameplay HUD for Nepal Trek Adventure.
    /// Dynamically adapts between Walking/Trekking Mode, Motorcycle Mode, and Camping Mode
    /// using modular reusable components under Assets/_Project/UI/Components/.
    /// </summary>
    public class ContextualGameplayHudController : MonoBehaviour
    {
        [SerializeField] private HimalayanUITheme theme;

        private TrekkerController _trekker;
        private HimalayanTerrainGenerator _terrain;
        private Transform _cameraTransform;
        private TrekVitalsSystem _vitals;
        private BackpackInventory _inventory;
        private TrekInteractionDetector _detector;
        private MissionAndProgressionSystem _missions;
        private DynamicWeatherSystem _weather;
        private CampingSystem _camping;
        private VoiceChatManager _voice;
        private RegionalInstanceManager _network;
        private SocialChatManager _chat;
        private MotorcycleController _activeBike;

        // Reusable Widgets
        private PlayerProfileWidget _profileWidget;
        private StatusBar _healthBar;
        private StatusBar _staminaBar;
        private StatusBar _hydrationBar;
        private StatusBar _energyBar;
        private QuestTracker _questTracker;
        private MiniMapWidget _miniMap;
        private ChatPanel _chatPanel;
        private readonly InventorySlot[] _quickSlots = new InventorySlot[5];

        // Contextual Mode Panels
        private GlassPanel _trekModePanel;
        private Text _trekModeText;
        private GlassPanel _motoModePanel;
        private Text _motoSpeedGearText;
        private StatusBar _motoFuelBar;
        private GlassPanel _campModePanel;
        private Text _campModeText;

        // Left Collapsible Menu, Prompts & Overlays
        private GameObject _leftMenuList;
        private bool _leftMenuExpanded;
        private Text _promptText;
        private Text _toastText;
        private GlassPanel _pauseOverlay;
        private GlassPanel _inventoryOverlay;
        private Text _inventoryBody;

        private float _toastTimer;
        private float _trekDistanceMeters;
        private Vector3 _lastTrekPos;
        private HudActivityMode _currentMode = HudActivityMode.WalkingTrekking;
        private bool _isPaused;
        private bool _isInventoryOpen;

        public bool IsPaused => _isPaused;
        public bool IsAnyMenuOpen => _isPaused || _isInventoryOpen;
        public HudActivityMode CurrentMode => _currentMode;

        public void Initialize(
            TrekkerController trekker,
            HimalayanTerrainGenerator terrain,
            Transform cameraTransform,
            TrekVitalsSystem vitals,
            BackpackInventory inventory,
            TrekInteractionDetector detector,
            MissionAndProgressionSystem missions,
            DynamicWeatherSystem weather,
            CampingSystem camping,
            VoiceChatManager voice,
            RegionalInstanceManager network,
            SocialChatManager chat)
        {
            if (theme == null) theme = HimalayanUITheme.CreateDefault();

            _trekker = trekker;
            _terrain = terrain;
            _cameraTransform = cameraTransform;
            _vitals = vitals;
            _inventory = inventory;
            _detector = detector;
            _missions = missions;
            _weather = weather;
            _camping = camping;
            _voice = voice;
            _network = network;
            _chat = chat;

            if (_trekker != null) _lastTrekPos = _trekker.transform.position;

            BuildHudLayout();
            SetActivityMode(HudActivityMode.WalkingTrekking);

            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += RefreshInventorySlots;
                RefreshInventorySlots();
            }
        }

        public void SetActiveMotorcycle(MotorcycleController bike)
        {
            _activeBike = bike;
            SetActivityMode(bike != null ? HudActivityMode.Motorcycle : HudActivityMode.WalkingTrekking);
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
            if (_pauseOverlay != null) _pauseOverlay.SetVisible(_isPaused);
            SyncCursorAndMovement();
        }

        public void ToggleInventory()
        {
            if (_isPaused) return;
            _isInventoryOpen = !_isInventoryOpen;
            if (_inventoryOverlay != null) _inventoryOverlay.SetVisible(_isInventoryOpen);
            if (_isInventoryOpen) RefreshInventorySlots();
            SyncCursorAndMovement();
        }

        private void SyncCursorAndMovement()
        {
            bool open = IsAnyMenuOpen;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            if (_trekker != null) _trekker.SetMovementLocked(open);
        }

        private void SetActivityMode(HudActivityMode mode)
        {
            _currentMode = mode;
            if (_trekModePanel != null) _trekModePanel.gameObject.SetActive(mode == HudActivityMode.WalkingTrekking);
            if (_motoModePanel != null) _motoModePanel.gameObject.SetActive(mode == HudActivityMode.Motorcycle);
            if (_campModePanel != null) _campModePanel.gameObject.SetActive(mode == HudActivityMode.Camping);
        }

        private void Update()
        {
            if (_trekker == null || _terrain == null) return;

            // Detect Camping Mode when tent is pitched and not on motorcycle
            if (_activeBike == null && _camping != null)
            {
                HudActivityMode desired = _camping.HasPitchedTent ? HudActivityMode.Camping : HudActivityMode.WalkingTrekking;
                if (desired != _currentMode) SetActivityMode(desired);
            }

            // Track trekking distance
            float step = Vector3.Distance(_lastTrekPos, _trekker.transform.position);
            if (step > 0.02f && step < 15f && _activeBike == null) _trekDistanceMeters += step;
            _lastTrekPos = _trekker.transform.position;

            // 1. Top-Left Profile & Vitals
            string pName = GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Trekker";
            int lvl = _missions != null ? _missions.PlayerLevel : 1;
            float xp01 = _missions != null ? Mathf.Clamp01(_missions.CurrentXp / (lvl * 300f)) : 0f;
            bool online = _network != null && _network.IsConnected;
            _profileWidget.SetProfile(pName, lvl, xp01, online, _missions != null ? $"NPR {_missions.CurrencyNpr:N0}" : "");

            if (_vitals != null)
            {
                float hp = (_vitals.Hydration > 0f && _vitals.Energy > 0f) ? 1f : 0.45f;
                _healthBar.SetValue(hp);
                _staminaBar.SetValue(_vitals.Stamina / 100f);
                _hydrationBar.SetValue(_vitals.Hydration / 100f);
                _energyBar.SetValue(_vitals.Energy / 100f);
            }

            // 2. Top-Center Quest Tracker
            float alt = _terrain.GetAltitudeMeters(_trekker.transform.position.y);
            float distDest = Vector3.Distance(_trekker.transform.position, _terrain.UpperVillagePosition);
            string missionTitle = _missions != null ? _missions.GetActiveObjectiveSummary().Replace("Mission: ", "") : "Explore the Himalayas";
            _questTracker.SetObjective(missionTitle, distDest, alt);

            // 3. Top-Right Circular Mini-Map & Compass
            float yaw = _cameraTransform != null ? _cameraTransform.eulerAngles.y : 0f;
            Vector2 pNorm = new Vector2(
                Mathf.Clamp01(_trekker.transform.position.x / _terrain.TerrainWidth),
                Mathf.Clamp01(_trekker.transform.position.z / _terrain.TerrainLength));
            Vector2 qNorm = new Vector2(
                Mathf.Clamp01(_terrain.UpperVillagePosition.x / _terrain.TerrainWidth),
                Mathf.Clamp01(_terrain.UpperVillagePosition.z / _terrain.TerrainLength));
            _miniMap.UpdateMarkers(pNorm, qNorm, yaw);

            // 4. Contextual Mode Telemetry
            if (_currentMode == HudActivityMode.WalkingTrekking && _trekModeText != null)
            {
                string poles = (_vitals != null && _vitals.TrekkingPolesEquipped) ? "ON" : "OFF";
                _trekModeText.text = $"TREKKING MODE\nAltitude: {Mathf.RoundToInt(alt):N0} m · Distance: {_trekDistanceMeters / 1000f:0.00} km\nPoles [P]: {poles} · Camp [C] · Photo [F]";
            }
            else if (_currentMode == HudActivityMode.Motorcycle && _activeBike != null)
            {
                float spd = _activeBike.SpeedKmh;
                string gear = spd < 2f ? "N" : Mathf.Clamp(Mathf.CeilToInt(spd / 16f), 1, 5).ToString();
                _motoSpeedGearText.text = $"MOTORCYCLE MODE\n{spd:0} km/h  ·  GEAR {gear}  ·  Engine: 100%\n[E] Dismount Motorcycle";
                _motoFuelBar.SetValue(_activeBike.FuelLiters / Mathf.Max(1f, _activeBike.MaxFuelLiters), $"{_activeBike.FuelLiters:0.0}L");
            }
            else if (_currentMode == HudActivityMode.Camping && _campModeText != null)
            {
                string w = _weather != null ? _weather.CurrentWeather.ToString() : "Clear";
                _campModeText.text = $"CAMPING MODE\nAlpine Tent Pitched · Weather: {w}\n[E] Sleep & Restore · [C] Pack Tent · [1-3] Eat/Drink";
            }

            // 5. Interaction Prompt & Toast
            if (_detector != null && _promptText != null)
            {
                string prompt = _detector.CurrentPrompt;
                _promptText.text = prompt;
                _promptText.gameObject.SetActive(!string.IsNullOrEmpty(prompt) && !IsAnyMenuOpen);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.gameObject.SetActive(false);
            }
        }

        private void RefreshInventorySlots()
        {
            if (_inventory == null) return;
            _quickSlots[0]?.SetQuantity(-1, _isInventoryOpen);
            _quickSlots[1]?.SetQuantity(_inventory.GetCount(TrekItemType.WaterBottle));
            _quickSlots[2]?.SetQuantity(_inventory.GetCount(TrekItemType.DalBhatMeal));
            _quickSlots[3]?.SetQuantity(_inventory.GetCount(TrekItemType.TentKit), _camping != null && _camping.HasPitchedTent);
            _quickSlots[4]?.SetQuantity(_inventory.GetCount(TrekItemType.MasalaTea));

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

        private void BuildHudLayout()
        {
            RectTransform safe = AdventureUIFactory.CreateResponsiveCanvas("ContextualGameplayHudCanvas", 5);

            // TOP-LEFT: Player Status (Profile + 4 Compact Horizontal Bars)
            _profileWidget = PlayerProfileWidget.Create("TopLeftProfile", safe, theme, new Vector2(334f, 70f));
            _profileWidget.Rect.anchorMin = new Vector2(0f, 1f);
            _profileWidget.Rect.anchorMax = new Vector2(0f, 1f);
            _profileWidget.Rect.pivot = new Vector2(0f, 1f);
            _profileWidget.Rect.anchoredPosition = new Vector2(20f, -18f);

            GlassPanel vitalsBox = GlassPanel.Create("VitalsStack", safe, theme);
            vitalsBox.Rect.anchorMin = new Vector2(0f, 1f);
            vitalsBox.Rect.anchorMax = new Vector2(0f, 1f);
            vitalsBox.Rect.pivot = new Vector2(0f, 1f);
            vitalsBox.Rect.anchoredPosition = new Vector2(20f, -94f);
            vitalsBox.Rect.sizeDelta = new Vector2(334f, 108f);

            _healthBar = PlaceBar(vitalsBox.transform, "HEALTH", theme.healthBar, -10f);
            _staminaBar = PlaceBar(vitalsBox.transform, "STAMINA", theme.staminaBar, -34f);
            _hydrationBar = PlaceBar(vitalsBox.transform, "HYDRATION", theme.hydrationBar, -58f);
            _energyBar = PlaceBar(vitalsBox.transform, "ENERGY", theme.energyBar, -82f);

            // LEFT SIDE: Collapsible Game Menus
            BuildLeftCollapsibleMenus(safe);

            // TOP-CENTER: Quest Tracker
            _questTracker = QuestTracker.Create("QuestTracker", safe, theme);
            _questTracker.Rect.anchorMin = new Vector2(0.5f, 1f);
            _questTracker.Rect.anchorMax = new Vector2(0.5f, 1f);
            _questTracker.Rect.pivot = new Vector2(0.5f, 1f);
            _questTracker.Rect.anchoredPosition = new Vector2(0f, -18f);

            // TOP-RIGHT: Circular Mini-Map + Compass
            _miniMap = MiniMapWidget.Create("CircularMiniMap", safe, theme, 174f);
            _miniMap.Rect.anchorMin = new Vector2(1f, 1f);
            _miniMap.Rect.anchorMax = new Vector2(1f, 1f);
            _miniMap.Rect.pivot = new Vector2(1f, 1f);
            _miniMap.Rect.anchoredPosition = new Vector2(-20f, -18f);
            _miniMap.SetMapTexture(BuildMiniMapTex());

            // BOTTOM-LEFT: Collapsible Chat Panel
            _chatPanel = ChatPanel.Create("MultiplayerChatPanel", safe, theme, _chat);
            _chatPanel.Rect.anchorMin = new Vector2(0f, 0f);
            _chatPanel.Rect.anchorMax = new Vector2(0f, 0f);
            _chatPanel.Rect.pivot = new Vector2(0f, 0f);
            _chatPanel.Rect.anchoredPosition = new Vector2(20f, 18f);

            // BOTTOM-CENTER: 5 Quick Inventory Slots (Backpack, Water, Food, Tent, Tea/Aid)
            BuildQuickInventoryBar(safe);

            // RIGHT SIDE: Contextual Mode Panels (Walking/Trekking, Motorcycle, Camping) + Voice PTT Button
            BuildContextualModePanels(safe);

            // CENTER: Prompts & Toasts
            _toastText = CreateCenteredLabel("ToastText", safe, 21, theme.primaryAccent, new Vector2(0f, 340f), new Vector2(860f, 48f));
            _toastText.gameObject.SetActive(false);

            _promptText = CreateCenteredLabel("PromptText", safe, 20, theme.primaryText, new Vector2(0f, -200f), new Vector2(640f, 42f));
            _promptText.gameObject.SetActive(false);

            BuildInventoryOverlay(safe);
            BuildPauseOverlay(safe);
        }

        private StatusBar PlaceBar(Transform parent, string label, Color color, float y)
        {
            var b = StatusBar.Create("Bar_" + label, parent, theme, label, color, 216f);
            b.Rect.anchorMin = new Vector2(0f, 1f);
            b.Rect.anchorMax = new Vector2(0f, 1f);
            b.Rect.pivot = new Vector2(0f, 1f);
            b.Rect.anchoredPosition = new Vector2(14f, y);
            return b;
        }

        private void BuildLeftCollapsibleMenus(Transform parent)
        {
            var toggle = SecondaryButton.Create("Btn_MenuDrawer", parent, theme, "MENUS [TAB]", () =>
            {
                _leftMenuExpanded = !_leftMenuExpanded;
                if (_leftMenuList != null) _leftMenuList.SetActive(_leftMenuExpanded);
            }, new Vector2(150f, 34f), false, 13);
            toggle.Rect.anchorMin = new Vector2(0f, 1f);
            toggle.Rect.anchorMax = new Vector2(0f, 1f);
            toggle.Rect.pivot = new Vector2(0f, 1f);
            toggle.Rect.anchoredPosition = new Vector2(20f, -214f);

            var list = GlassPanel.Create("LeftMenuDrawer", parent, theme, useSecondaryForestTint: true);
            list.Rect.anchorMin = new Vector2(0f, 1f);
            list.Rect.anchorMax = new Vector2(0f, 1f);
            list.Rect.pivot = new Vector2(0f, 1f);
            list.Rect.anchoredPosition = new Vector2(20f, -254f);
            list.Rect.sizeDelta = new Vector2(166f, 224f);
            _leftMenuList = list.gameObject;

            string[] items = { "Missions", "Inventory", "World Map", "Friends", "Groups", "Social Chat" };
            for (int i = 0; i < items.Length; i++)
            {
                string itemName = items[i];
                var b = SecondaryButton.Create("Drawer_" + itemName, list.transform, theme, itemName, () =>
                {
                    if (itemName == "Inventory") ToggleInventory();
                    else if (itemName == "Social Chat") _chatPanel?.ToggleCollapse();
                    else ShowToast($"{itemName} screen: queued in UI roadmap (placeholder).", 2.5f);
                }, new Vector2(148f, 30f), false, 13);
                b.Rect.anchorMin = new Vector2(0.5f, 1f);
                b.Rect.anchorMax = new Vector2(0.5f, 1f);
                b.Rect.pivot = new Vector2(0.5f, 1f);
                b.Rect.anchoredPosition = new Vector2(0f, -10f - i * 34f);
            }
            _leftMenuList.SetActive(false);
        }

        private void BuildQuickInventoryBar(Transform parent)
        {
            GlassPanel bar = GlassPanel.Create("QuickInventoryBar", parent, theme, useSecondaryForestTint: false, goldOutline: true);
            bar.Rect.anchorMin = new Vector2(0.5f, 0f);
            bar.Rect.anchorMax = new Vector2(0.5f, 0f);
            bar.Rect.pivot = new Vector2(0.5f, 0f);
            bar.Rect.anchoredPosition = new Vector2(0f, 18f);
            bar.Rect.sizeDelta = new Vector2(490f, 84f);

            _quickSlots[0] = InventorySlot.Create("Slot1_Pack", bar.transform, theme, 1, "Backpack", ToggleInventory);
            _quickSlots[1] = InventorySlot.Create("Slot2_Water", bar.transform, theme, 2, "Water", () => _inventory?.UseItem(TrekItemType.WaterBottle));
            _quickSlots[2] = InventorySlot.Create("Slot3_Food", bar.transform, theme, 3, "Food", () => _inventory?.UseItem(TrekItemType.DalBhatMeal));
            _quickSlots[3] = InventorySlot.Create("Slot4_Tent", bar.transform, theme, 4, "Tent", () => { if (_camping != null && _trekker != null) _camping.ToggleCamp(_trekker.transform); });
            _quickSlots[4] = InventorySlot.Create("Slot5_Tea", bar.transform, theme, 5, "Aid/Tea", () => _inventory?.UseItem(TrekItemType.MasalaTea));

            for (int i = 0; i < 5; i++)
            {
                _quickSlots[i].Rect.anchoredPosition = new Vector2(-190f + i * 95f, 0f);
            }
        }

        private void BuildContextualModePanels(Transform parent)
        {
            // Walking / Trekking Mode Card
            _trekModePanel = GlassPanel.Create("WalkingModeCard", parent, theme);
            AnchorBottomRight(_trekModePanel.Rect, new Vector2(-20f, 18f), new Vector2(340f, 92f));
            _trekModeText = CreateBoxLabel("TrekModeTxt", _trekModePanel.transform, 14, theme.secondaryText);

            // Motorcycle Mode Card (Speed, Gear, Fuel, Engine Condition)
            _motoModePanel = GlassPanel.Create("MotorcycleModeCard", parent, theme, useSecondaryForestTint: true, goldOutline: true);
            AnchorBottomRight(_motoModePanel.Rect, new Vector2(-20f, 18f), new Vector2(350f, 126f));
            _motoSpeedGearText = CreateBoxLabel("MotoTxt", _motoModePanel.transform, 15, theme.primaryAccent);
            _motoSpeedGearText.rectTransform.offsetMin = new Vector2(14f, 40f);
            _motoFuelBar = StatusBar.Create("MotoFuel", _motoModePanel.transform, theme, "FUEL", theme.primaryAccent, 224f, showNumericValue: true);
            _motoFuelBar.Rect.anchorMin = new Vector2(0f, 0f);
            _motoFuelBar.Rect.anchorMax = new Vector2(0f, 0f);
            _motoFuelBar.Rect.pivot = new Vector2(0f, 0f);
            _motoFuelBar.Rect.anchoredPosition = new Vector2(14f, 14f);

            // Camping Mode Card
            _campModePanel = GlassPanel.Create("CampingModeCard", parent, theme, useSecondaryForestTint: true, goldOutline: true);
            AnchorBottomRight(_campModePanel.Rect, new Vector2(-20f, 18f), new Vector2(350f, 96f));
            _campModeText = CreateBoxLabel("CampTxt", _campModePanel.transform, 14, theme.primaryAccent);

            // Push-To-Talk Voice Action Button above right mode card
            var pttBtn = ActionButton.Create("Btn_VoicePTT", parent, theme, "VOICE", "V", theme.secondaryAccent, () =>
            {
                if (_voice != null) _voice.RequestMicrophonePermission();
                ShowToast("Voice PTT [V] ready (Photon Voice 2 SDK required for live audio).", 3f);
            }, 62f);
            pttBtn.Rect.anchorMin = new Vector2(1f, 0f);
            pttBtn.Rect.anchorMax = new Vector2(1f, 0f);
            pttBtn.Rect.pivot = new Vector2(1f, 0f);
            pttBtn.Rect.anchoredPosition = new Vector2(-20f, 154f);
        }

        private static void AnchorBottomRight(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private Text CreateBoxLabel(string name, Transform parent, int size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = theme.GetFont();
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = TextAnchor.MiddleLeft;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(14f, 8f);
            t.rectTransform.offsetMax = new Vector2(-14f, -8f);
            return t;
        }

        private Text CreateCenteredLabel(string name, Transform parent, int size, Color col, Vector2 pos, Vector2 dims)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = theme.GetFont();
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = dims;
            return t;
        }

        private Texture2D BuildMiniMapTex()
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
                    Color c = onTrail ? theme.primaryAccent : Color.Lerp(new Color32(0x17, 0x24, 0x1F, 0xFF), new Color(0.78f, 0.82f, 0.86f), h);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private void BuildInventoryOverlay(Transform parent)
        {
            _inventoryOverlay = GlassPanel.Create("InventoryOverlay", parent, theme, useSecondaryForestTint: true, goldOutline: true);
            _inventoryOverlay.Rect.sizeDelta = new Vector2(620f, 420f);
            CreateCenteredLabel("InvTitle", _inventoryOverlay.transform, 26, theme.primaryAccent, new Vector2(0f, 168f), new Vector2(560f, 40f)).text = "TREKKING BACKPACK";
            _inventoryBody = CreateCenteredLabel("InvBody", _inventoryOverlay.transform, 17, theme.primaryText, new Vector2(0f, 10f), new Vector2(550f, 240f));
            _inventoryBody.alignment = TextAnchor.UpperLeft;
            var close = PrimaryButton.Create("CloseInv", _inventoryOverlay.transform, theme, "CLOSE [I]", ToggleInventory, new Vector2(180f, 44f), 16);
            close.Rect.anchoredPosition = new Vector2(0f, -158f);
            _inventoryOverlay.gameObject.SetActive(false);
        }

        private void BuildPauseOverlay(Transform parent)
        {
            _pauseOverlay = GlassPanel.Create("PauseOverlay", parent, theme, useSecondaryForestTint: false);
            _pauseOverlay.Rect.anchorMin = Vector2.zero;
            _pauseOverlay.Rect.anchorMax = Vector2.one;
            _pauseOverlay.Rect.offsetMin = Vector2.zero;
            _pauseOverlay.Rect.offsetMax = Vector2.zero;

            CreateCenteredLabel("PauseTitle", _pauseOverlay.transform, 36, theme.primaryAccent, new Vector2(0f, 120f), new Vector2(600f, 54f)).text = "EXPEDITION PAUSED";
            PrimaryButton.Create("ResumeBtn", _pauseOverlay.transform, theme, "RESUME TREK", TogglePause, new Vector2(290f, 50f), 18).Rect.anchoredPosition = new Vector2(0f, 28f);
            SecondaryButton.Create("MenuBtn", _pauseOverlay.transform, theme, "MAIN MENU", () => SceneLoader.LoadMainMenu(), new Vector2(290f, 48f)).Rect.anchoredPosition = new Vector2(0f, -34f);
            SecondaryButton.Create("QuitBtn", _pauseOverlay.transform, theme, "EXIT GAME", SceneLoader.QuitApplication, new Vector2(290f, 48f), dangerRed: true).Rect.anchoredPosition = new Vector2(0f, -94f);
            _pauseOverlay.gameObject.SetActive(false);
        }
    }
}
