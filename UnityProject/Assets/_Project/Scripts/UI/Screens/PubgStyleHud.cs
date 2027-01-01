using System;
using System.Globalization;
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
    /// PUBG-style gameplay HUD for Nepal Trek Adventure (uGUI, built at runtime).
    /// Layout follows battle-royale HUD habits:
    ///   Top-left      : level badge, name, NPR, stamina
    ///   Top-center    : compass strip (heading + cardinal point) and current objective
    ///   Top-right     : square mini-map with corner marks
    ///   Bottom-center : health / boost bars (hydration, energy, stamina)
    ///   Bottom-right  : vehicle card (speed, gear, fuel) when riding
    ///   Center        : interaction prompt and toast message
    ///
    /// Colours and labels come from the server game-config (GET /api/v1/game-config).
    /// Call ApplyUiConfig() with the catalog `ui` object to re-skin the HUD without a new build.
    ///
    /// When a NepalBackendClient is given, the HUD also shows an account overlay for
    /// sign in / sign up / sign out. Stage1WorldBootstrap.cs wires all of this.
    /// </summary>
    public class PubgStyleHud : MonoBehaviour
    {
        // PUBG-like palette. ApplyUiConfig() replaces these from the server game-config.
        private Color _panel = new Color(0.045f, 0.055f, 0.065f, 0.78f);
        private Color _panelStrong = new Color(0.03f, 0.04f, 0.05f, 0.9f);
        private Color _accent = new Color(0.95f, 0.66f, 0.0f, 1f);
        private Color _accentText = new Color(0.06f, 0.07f, 0.08f, 1f);
        private Color _textMain = new Color(0.96f, 0.96f, 0.96f, 1f);
        private Color _textMuted = new Color(0.66f, 0.69f, 0.72f, 1f);
        private Color _danger = new Color(0.84f, 0.27f, 0.25f, 1f);
        private Color _success = new Color(0.37f, 0.77f, 0.42f, 1f);
        private static readonly Color HydrationBlue = new Color(0.28f, 0.70f, 0.96f, 1f);
        private static readonly Color EnergyAmber = new Color(0.96f, 0.66f, 0.22f, 1f);

        // Labels from the server game-config.
        private string _title = "NEPAL TREK ADVENTURE";
        private string _tagline = "Explore Nepal. Ride the Himalayas. Trek Together.";
        private string _playLabel = "RESUME";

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
        private IRideableVehicle _activeVehicle;
        private NepalBackendClient _backend;
        private JourneyPhaseSystem _journey;
        private Func<Vector3> _nextTargetProvider;
        private Func<string> _nextTargetLabelProvider;

        private RectTransform _root;
        private Texture2D _miniMapTexture;

        private Text _profileText;
        private Text _moneyText;
        private Image _staminaTopBar;
        private Text _compassText;
        private Text _objectiveTitle;
        private Text _objectiveDist;
        private RectTransform _minimapPlayerArrow;
        private Image _healthBar;
        private Image _boostBar;
        private Image _hydrationBar;
        private Image _energyBar;
        private Text _promptText;
        private Text _promptKeyText;
        private GameObject _promptRoot;
        private RectTransform _objectiveArrow;
        private Text _toastText;
        private float _toastTimer;

        private GameObject _phaseCard;
        private Text _phaseCardTitle;
        private Text _phaseCardSubtitle;
        private float _phaseCardTimer;

        private GameObject _journeyOverlay;
        private Text _journeySubtitle;
        private Action<string> _journeyChoose;
        private string _journeySubtitleText = string.Empty;
        private bool _journeySelectOpen;

        private GameObject _vehiclePanel;
        private Text _vehicleSpeedText;
        private Text _vehicleGearText;
        private Image _vehicleFuelBar;

        private GameObject _pauseOverlay;
        private Text _pauseTitle;
        private Text _pauseSubtitle;
        private Text _resumeLabel;
        private GameObject _inventoryOverlay;
        private Text _inventoryBody;
        private bool _isPaused;
        private bool _isInventoryOpen;

        private GameObject _accountOverlay;
        private GameObject _signedOutGroup;
        private GameObject _signedInGroup;
        private InputField _emailInput;
        private InputField _passwordInput;
        private Text _accountTitle;
        private Text _accountTagline;
        private Text _accountUserText;
        private Text _accountStatus;
        private Text _accountCloseLabel;
        private bool _accountOpen;
        private bool _accountFromPause;

        public bool IsPaused => _isPaused;
        public bool IsAnyMenuOpen => _isPaused || _isInventoryOpen || _accountOpen || _journeySelectOpen;
        public bool IsAccountOpen => _accountOpen;

        /// <summary>Fires after the account overlay closes (sign in done or PLAY OFFLINE).</summary>
        public event Action OnAccountOverlayClosed;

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
            RegionalInstanceManager network = null,
            NepalBackendClient backend = null)
        {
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
            SetBackend(backend);

            BuildHud();

            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += RefreshInventory;
                RefreshInventory();
            }
        }

        /// <summary>Connects the HUD account overlay to the backend server.</summary>
        public void SetBackend(NepalBackendClient backend)
        {
            if (_backend != null)
            {
                _backend.OnSignedIn -= HandleBackendSignedIn;
                _backend.OnSignedOut -= HandleBackendSignedOut;
            }
            _backend = backend;
            if (_backend != null)
            {
                _backend.OnSignedIn += HandleBackendSignedIn;
                _backend.OnSignedOut += HandleBackendSignedOut;
            }
        }

        /// <summary>
        /// Applies colours and labels from the server game-config (`ui` object).
        /// The HUD is rebuilt with the new style.
        /// </summary>
        public void ApplyUiConfig(UiThemeConfig ui)
        {
            if (ui == null) return;

            if (!string.IsNullOrWhiteSpace(ui.title)) _title = ui.title.Trim();
            if (!string.IsNullOrWhiteSpace(ui.tagline)) _tagline = ui.tagline.Trim();
            if (!string.IsNullOrWhiteSpace(ui.playLabel)) _playLabel = ui.playLabel.Trim();

            _accent = ParseColor(ui.accent, _accent);
            _accentText = ParseColor(ui.accentText, _accentText);
            _panel = ParseColor(ui.panel, _panel);
            _panelStrong = new Color(_panel.r, _panel.g, _panel.b, Mathf.Clamp01(Mathf.Max(_panel.a, 0.9f)));
            _textMain = ParseColor(ui.text, _textMain);
            _textMuted = ParseColor(ui.textMuted, _textMuted);
            _danger = ParseColor(ui.danger, _danger);
            _success = ParseColor(ui.success, _success);

            RebuildHud();
        }

        public void SetActiveVehicle(IRideableVehicle vehicle)
        {
            _activeVehicle = vehicle;
            if (_vehiclePanel != null) _vehiclePanel.SetActive(vehicle != null);
        }

        /// <summary>Gives the HUD the journey phases, the next target point and its label.</summary>
        public void SetJourney(JourneyPhaseSystem journey, Func<Vector3> nextTargetProvider, Func<string> nextTargetLabelProvider)
        {
            _journey = journey;
            _nextTargetProvider = nextTargetProvider;
            _nextTargetLabelProvider = nextTargetLabelProvider;
        }

        /// <summary>Opens the journey start overlay (pick a bike, a car, or trek only).</summary>
        public void ShowJourneySelect(Action<string> onChoose, string subtitle)
        {
            _journeyChoose = onChoose;
            _journeySubtitleText = subtitle ?? string.Empty;
            _journeySelectOpen = true;
            if (_journeySubtitle != null) _journeySubtitle.text = _journeySubtitleText;
            if (_journeyOverlay != null)
            {
                _journeyOverlay.transform.SetAsLastSibling();
                _journeyOverlay.SetActive(true);
            }
            SyncCursorAndMovement();
        }

        public void CloseJourneySelect()
        {
            _journeySelectOpen = false;
            if (_journeyOverlay != null) _journeyOverlay.SetActive(false);
            SyncCursorAndMovement();
        }

        /// <summary>Shows a short card in the centre when a new phase starts.</summary>
        public void ShowPhaseCard(string title, string subtitle, float seconds = 4.5f)
        {
            if (_phaseCard == null) return;
            if (_phaseCardTitle != null) _phaseCardTitle.text = title ?? string.Empty;
            if (_phaseCardSubtitle != null) _phaseCardSubtitle.text = subtitle ?? string.Empty;
            _phaseCard.SetActive(true);
            _phaseCardTimer = seconds;
        }

        private void ChooseJourney(string vehicleId)
        {
            Action<string> cb = _journeyChoose;
            _journeyChoose = null;
            CloseJourneySelect();
            cb?.Invoke(vehicleId);
        }

        public void ShowToast(string message, float duration = 3.5f)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastText.gameObject.SetActive(true);
            _toastTimer = duration;
        }

        /// <summary>Opens the account overlay so the player can sign in or play offline.</summary>
        public void ShowSignIn()
        {
            OpenAccount(false);
        }

        public void TogglePause()
        {
            if (_accountOpen) return;
            if (_isInventoryOpen) ToggleInventory();
            _isPaused = !_isPaused;
            if (_pauseOverlay != null) _pauseOverlay.SetActive(_isPaused);
            if (_isPaused) RefreshPauseTexts();
            SyncCursorAndMovement();
        }

        public void ToggleInventory()
        {
            if (_isPaused || _accountOpen) return;
            _isInventoryOpen = !_isInventoryOpen;
            if (_inventoryOverlay != null) _inventoryOverlay.SetActive(_isInventoryOpen);
            if (_isInventoryOpen) RefreshInventory();
            SyncCursorAndMovement();
        }

        private void SyncCursorAndMovement()
        {
            bool open = IsAnyMenuOpen;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
            if (_trekker != null) _trekker.SetMovementLocked(open);
        }

        // ---------- account overlay ----------

        private void OpenAccount(bool fromPause)
        {
            if (_accountOverlay == null) return;
            _accountFromPause = fromPause;
            _accountOpen = true;
            RefreshAccountState();
            SetAccountStatus(string.Empty, false);
            _accountOverlay.transform.SetAsLastSibling();
            _accountOverlay.SetActive(true);
            SyncCursorAndMovement();
        }

        private void CloseAccount()
        {
            _accountOpen = false;
            _accountFromPause = false;
            if (_accountOverlay != null) _accountOverlay.SetActive(false);
            SyncCursorAndMovement();
            OnAccountOverlayClosed?.Invoke();
        }

        private void RefreshAccountState()
        {
            bool signedIn = _backend != null && _backend.IsSignedIn;
            if (_signedOutGroup != null) _signedOutGroup.SetActive(!signedIn);
            if (_signedInGroup != null) _signedInGroup.SetActive(signedIn);
            if (_accountCloseLabel != null) _accountCloseLabel.text = signedIn ? "CLOSE" : "PLAY OFFLINE";
            if (_accountUserText != null)
            {
                string name = _backend != null && _backend.User != null && !string.IsNullOrEmpty(_backend.User.username)
                    ? _backend.User.username
                    : (GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Trekker");
                _accountUserText.text = "Signed in as " + name;
            }
            RefreshPauseTexts();
        }

        private void RefreshPauseTexts()
        {
            if (_pauseTitle != null) _pauseTitle.text = _title;
            if (_pauseSubtitle != null) _pauseSubtitle.text = _tagline;
            if (_resumeLabel != null) _resumeLabel.text = _playLabel;
        }

        private void SetAccountStatus(string message, bool ok)
        {
            if (_accountStatus == null) return;
            _accountStatus.text = message ?? string.Empty;
            _accountStatus.color = ok ? _success : _danger;
        }

        private void SubmitAuth(bool signUp)
        {
            if (_backend == null)
            {
                SetAccountStatus("No backend is set in this scene.", false);
                return;
            }
            string email = _emailInput != null ? _emailInput.text.Trim() : string.Empty;
            string password = _passwordInput != null ? _passwordInput.text : string.Empty;
            if (email.Length < 3 || password.Length < 6)
            {
                SetAccountStatus("Enter your email and a password with 6 or more characters.", false);
                return;
            }

            SetAccountStatus(signUp ? "Creating account..." : "Signing in...", true);
            Action<bool, string> done = (ok, message) =>
            {
                if (this == null) return;
                SetAccountStatus(message, ok);
                if (!ok) return;
                if (_passwordInput != null) _passwordInput.text = string.Empty;
                RefreshAccountState();
                if (!_accountFromPause) CloseAccount();
            };

            if (signUp)
            {
                string username = email.Contains("@") ? email.Substring(0, email.IndexOf('@')) : email;
                _backend.SignUp(email, password, username, done);
            }
            else
            {
                _backend.SignIn(email, password, done);
            }
        }

        private void SubmitSignOut()
        {
            if (_backend == null) return;
            SetAccountStatus("Signing out...", true);
            _backend.SignOut((ok, message) =>
            {
                if (this == null) return;
                SetAccountStatus(message, ok);
                RefreshAccountState();
            });
        }

        private void HandleBackendSignedIn(BackendUser user, BackendProfile profile)
        {
            RefreshAccountState();
            if (_accountOpen && !_accountFromPause) CloseAccount();
        }

        private void HandleBackendSignedOut()
        {
            RefreshAccountState();
        }

        // ---------- per-frame ----------

        private void Update()
        {
            if (_trekker == null || _terrain == null) return;

            int lvl = _missions != null ? _missions.PlayerLevel : 1;
            int npr = _missions != null ? _missions.CurrencyNpr : 2500;
            string name = GameManager.Instance != null ? GameManager.Instance.PlayerDisplayName : "Trekker";
            _profileText.text = name.ToUpperInvariant() + "  ·  LVL " + lvl;
            _moneyText.text = "NPR " + npr.ToString("N0");

            if (_vitals != null)
            {
                _staminaTopBar.fillAmount = Mathf.Clamp01(_vitals.Stamina / 100f);
                _boostBar.fillAmount = Mathf.Clamp01(_vitals.Stamina / 100f);
                _hydrationBar.fillAmount = Mathf.Clamp01(_vitals.Hydration / 100f);
                _energyBar.fillAmount = Mathf.Clamp01(_vitals.Energy / 100f);
                bool healthy = _vitals.Hydration > 0f && _vitals.Energy > 0f;
                _healthBar.fillAmount = Mathf.MoveTowards(_healthBar.fillAmount, healthy ? 1f : 0.45f, Time.deltaTime * 0.5f);
            }

            // Compass + objective
            float yaw = _cameraTransform != null ? (_cameraTransform.eulerAngles.y % 360f + 360f) % 360f : 0f;
            _compassText.text = GetCardinal(yaw) + "  " + Mathf.RoundToInt(yaw).ToString("000") + "°";

            if (_journey != null)
            {
                // Phase objective, distance to the next target and a direction arrow.
                _objectiveTitle.text = JourneyPhaseSystem.PhaseTitle(_journey.Phase);
                Vector3 target = _nextTargetProvider != null ? _nextTargetProvider() : _trekker.transform.position;
                string targetLabel = _nextTargetLabelProvider != null ? _nextTargetLabelProvider() : string.Empty;
                Vector3 toTarget = target - _trekker.transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                float alt = _terrain.GetAltitudeMeters(_trekker.transform.position.y);
                string line = string.IsNullOrEmpty(targetLabel) ? string.Empty : "NEXT " + targetLabel + "  ·  ";
                line += Mathf.RoundToInt(dist) + " m  ·  ALT " + Mathf.RoundToInt(alt).ToString("N0") + " m";
                TrekMission activeMission = _missions != null ? _missions.GetActiveMission() : null;
                if (activeMission != null) line = activeMission.Title.ToUpperInvariant() + "  ·  " + line;
                _objectiveDist.text = line;
                if (_objectiveArrow != null)
                {
                    bool showArrow = dist > 1f;
                    if (_objectiveArrow.gameObject.activeSelf != showArrow) _objectiveArrow.gameObject.SetActive(showArrow);
                    if (showArrow)
                    {
                        float bearing = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                        _objectiveArrow.localRotation = Quaternion.Euler(0f, 0f, -(bearing - yaw));
                    }
                }
            }
            else if (_missions != null)
            {
                _objectiveTitle.text = _missions.GetActiveObjectiveSummary().Replace("Mission: ", string.Empty).ToUpperInvariant();
                float dist = Vector3.Distance(_trekker.transform.position, _terrain.UpperVillagePosition);
                float alt = _terrain.GetAltitudeMeters(_trekker.transform.position.y);
                _objectiveDist.text = Mathf.RoundToInt(dist) + " m  ·  ALT " + Mathf.RoundToInt(alt).ToString("N0") + " m";
            }

            // Mini-map player arrow
            if (_minimapPlayerArrow != null && _terrain.TerrainWidth > 0f && _terrain.TerrainLength > 0f)
            {
                float nx = Mathf.Clamp01(_trekker.transform.position.x / _terrain.TerrainWidth);
                float nz = Mathf.Clamp01(_trekker.transform.position.z / _terrain.TerrainLength);
                _minimapPlayerArrow.anchoredPosition = new Vector2((nx - 0.5f) * 140f, (nz - 0.5f) * 140f);
                _minimapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }

            // Interaction prompt
            string prompt = _detector != null ? _detector.CurrentPrompt : string.Empty;
            if (_promptRoot != null)
            {
                bool show = !string.IsNullOrEmpty(prompt) && !IsAnyMenuOpen;
                _promptRoot.SetActive(show);
                if (show)
                {
                    SplitPrompt(prompt, out string key, out string text);
                    _promptKeyText.text = key;
                    _promptText.text = text;
                }
            }

            // Vehicle card
            if (_activeVehicle != null && _vehicleSpeedText != null)
            {
                float spd = _activeVehicle.SpeedKmh;
                string gear = spd < 2f ? "N" : Mathf.Clamp(Mathf.CeilToInt(spd / 16f), 1, 5).ToString();
                _vehicleSpeedText.text = Mathf.RoundToInt(spd).ToString();
                _vehicleGearText.text = _activeVehicle.DisplayName + "  ·  GEAR " + gear;
                _vehicleFuelBar.fillAmount = Mathf.Clamp01(_activeVehicle.FuelLiters / Mathf.Max(1f, _activeVehicle.MaxFuelLiters));
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.gameObject.SetActive(false);
            }

            if (_phaseCardTimer > 0f)
            {
                _phaseCardTimer -= Time.deltaTime;
                if (_phaseCardTimer <= 0f && _phaseCard != null) _phaseCard.SetActive(false);
            }
        }

        private static void SplitPrompt(string prompt, out string key, out string text)
        {
            // Turns "[E] Board bus" into key "E" and text "Board bus".
            if (prompt.StartsWith("[") && prompt.IndexOf(']') > 1)
            {
                int end = prompt.IndexOf(']');
                key = prompt.Substring(1, end - 1);
                text = prompt.Substring(end + 1).Trim();
            }
            else
            {
                key = "E";
                text = prompt;
            }
        }

        private void RefreshInventory()
        {
            if (_inventory == null || _inventoryBody == null) return;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("CARRY WEIGHT: " + _inventory.TotalWeightKg.ToString("0.0") + " kg");
            sb.AppendLine();
            for (int i = 0; i < _inventory.Items.Count; i++)
            {
                TrekItemStack it = _inventory.Items[i];
                sb.AppendLine("• " + it.DisplayName + "  x" + it.Quantity + "  —  " + it.Description);
            }
            _inventoryBody.text = sb.ToString();
        }

        private void OnDestroy()
        {
            if (_inventory != null) _inventory.OnInventoryChanged -= RefreshInventory;
            SetBackend(null);
            if (_miniMapTexture != null) Destroy(_miniMapTexture);
        }

        // ---------- layout ----------

        private void RebuildHud()
        {
            bool accountWasOpen = _accountOpen;
            bool accountFromPause = _accountFromPause;
            bool journeyWasOpen = _journeySelectOpen;
            Action<string> journeyChoose = _journeyChoose;
            string journeySubtitle = _journeySubtitleText;

            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _isPaused = false;
            _isInventoryOpen = false;
            _accountOpen = false;
            _accountFromPause = false;
            _journeySelectOpen = false;

            BuildHud();

            if (_activeVehicle != null && _vehiclePanel != null) _vehiclePanel.SetActive(true);
            if (accountWasOpen) OpenAccount(accountFromPause);
            if (journeyWasOpen && journeyChoose != null) ShowJourneySelect(journeyChoose, journeySubtitle);
        }

        private RectTransform BuildRoot()
        {
            var canvasGo = new GameObject("PubgStyleHudCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo.GetComponent<RectTransform>();
        }

        private void BuildHud()
        {
            _root = BuildRoot();
            RectTransform root = _root;

            // TOP-LEFT: player card
            RectTransform topLeft = Panel("PlayerCard", root, _panel);
            Anchor(topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(330f, 96f));
            // Accent bar on the left edge
            RectTransform edge = Panel("Edge", topLeft, _accent);
            edge.anchorMin = new Vector2(0f, 0f);
            edge.anchorMax = new Vector2(0f, 1f);
            edge.pivot = new Vector2(0f, 0.5f);
            edge.sizeDelta = new Vector2(4f, 0f);
            edge.anchoredPosition = Vector2.zero;

            Text lvlBadge = Label("LevelBadge", topLeft, "LVL 1", 18, FontStyle.Bold, _accentText, TextAnchor.MiddleCenter);
            Place(lvlBadge.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(78f, 26f));
            RectTransform badgeBg = Panel("LevelBadgeBg", topLeft, _accent);
            Place(badgeBg, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(78f, 26f));
            badgeBg.SetAsFirstSibling();
            lvlBadge.rectTransform.SetAsLastSibling();

            _profileText = Label("Profile", topLeft, "TREKKER  ·  LVL 1", 16, FontStyle.Bold, _textMain, TextAnchor.MiddleLeft);
            Place(_profileText.rectTransform, new Vector2(0f, 1f), new Vector2(106f, -14f), new Vector2(216f, 26f));

            _moneyText = Label("Money", topLeft, "NPR 2,500", 15, FontStyle.Bold, _accent, TextAnchor.MiddleLeft);
            Place(_moneyText.rectTransform, new Vector2(0f, 1f), new Vector2(106f, -40f), new Vector2(216f, 22f));

            _staminaTopBar = Bar("StaminaBar", topLeft, new Vector2(18f, -72f), new Vector2(296f, 6f), _success);

            // TOP-CENTER: compass + objective
            RectTransform compass = Panel("Compass", root, _panelStrong);
            Anchor(compass, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(520f, 66f));
            _compassText = Label("CompassText", compass, "N  000°", 22, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Stretch(_compassText.rectTransform);

            RectTransform objective = Panel("Objective", root, _panel);
            Anchor(objective, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(520f, 64f));
            RectTransform objTop = Panel("ObjTopLine", objective, _accent);
            objTop.anchorMin = new Vector2(0f, 1f);
            objTop.anchorMax = new Vector2(1f, 1f);
            objTop.pivot = new Vector2(0.5f, 1f);
            objTop.sizeDelta = new Vector2(0f, 3f);
            objTop.anchoredPosition = Vector2.zero;

            _objectiveTitle = Label("ObjTitle", objective, "CURRENT ADVENTURE", 17, FontStyle.Bold, _textMain, TextAnchor.MiddleCenter);
            Place(_objectiveTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(496f, 26f));
            _objectiveDist = Label("ObjDist", objective, "0 m", 14, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Place(_objectiveDist.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(496f, 22f));

            // Direction arrow to the next journey target (points up when the target is ahead).
            var arrowGo = new GameObject("ObjectiveArrow");
            arrowGo.transform.SetParent(objective, false);
            var arrowImg = arrowGo.AddComponent<Image>();
            arrowImg.sprite = GetArrowSprite();
            arrowImg.color = _accent;
            arrowImg.raycastTarget = false;
            _objectiveArrow = arrowImg.rectTransform;
            Place(_objectiveArrow, new Vector2(0f, 0.5f), new Vector2(-40f, 0f), new Vector2(26f, 26f));

            // TOP-RIGHT: square mini-map + corner marks
            RectTransform miniFrame = Panel("MiniMapFrame", root, _panelStrong);
            Anchor(miniFrame, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(180f, 180f));
            AddCornerMarks(miniFrame);

            var mapGo = new GameObject("MiniMapTexture");
            mapGo.transform.SetParent(miniFrame, false);
            var raw = mapGo.AddComponent<RawImage>();
            if (_miniMapTexture != null) Destroy(_miniMapTexture);
            _miniMapTexture = GenerateMiniMapTexture();
            raw.texture = _miniMapTexture;
            RectTransform mrt = raw.rectTransform;
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = new Vector2(6f, 6f);
            mrt.offsetMax = new Vector2(-6f, -6f);

            var arrowGo = new GameObject("PlayerArrow");
            arrowGo.transform.SetParent(miniFrame, false);
            var arrowImg = arrowGo.AddComponent<Image>();
            arrowImg.color = _accent;
            _minimapPlayerArrow = arrowImg.rectTransform;
            _minimapPlayerArrow.anchorMin = new Vector2(0.5f, 0.5f);
            _minimapPlayerArrow.anchorMax = new Vector2(0.5f, 0.5f);
            _minimapPlayerArrow.pivot = new Vector2(0.5f, 0.5f);
            _minimapPlayerArrow.sizeDelta = new Vector2(12f, 16f);

            // BOTTOM-CENTER: PUBG-style health + boost bars
            RectTransform vitals = Panel("VitalsBar", root, _panel);
            Anchor(vitals, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(520f, 62f));
            _boostBar = Bar("BoostBar", vitals, new Vector2(14f, -10f), new Vector2(492f, 5f), _accent);
            _healthBar = Bar("HealthBar", vitals, new Vector2(14f, -20f), new Vector2(492f, 14f), _textMain);
            _hydrationBar = Bar("HydrationBar", vitals, new Vector2(14f, -40f), new Vector2(242f, 6f), HydrationBlue);
            _energyBar = Bar("EnergyBar", vitals, new Vector2(264f, -40f), new Vector2(242f, 6f), EnergyAmber);

            // BOTTOM-RIGHT: vehicle card
            RectTransform vehicle = Panel("VehicleCard", root, _panel);
            Anchor(vehicle, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(280f, 130f));
            _vehiclePanel = vehicle.gameObject;
            _vehicleGearText = Label("VehicleGear", vehicle, "HIMALAYAN 450  ·  GEAR N", 13, FontStyle.Bold, _textMuted, TextAnchor.MiddleLeft);
            Place(_vehicleGearText.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(250f, 20f));
            _vehicleSpeedText = Label("VehicleSpeed", vehicle, "0", 54, FontStyle.Bold, _textMain, TextAnchor.MiddleLeft);
            Place(_vehicleSpeedText.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -30f), new Vector2(130f, 58f));
            Text unit = Label("VehicleUnit", vehicle, "km/h", 15, FontStyle.Bold, _textMuted, TextAnchor.LowerLeft);
            Place(unit.rectTransform, new Vector2(0f, 1f), new Vector2(140f, -68f), new Vector2(80f, 24f));
            _vehicleFuelBar = Bar("VehicleFuel", vehicle, new Vector2(16f, 14f), new Vector2(248f, 6f), _accent);
            _vehiclePanel.SetActive(false);

            // CENTER: prompt (key box + text) and toast
            RectTransform prompt = Panel("Prompt", root, _panelStrong);
            Anchor(_promptRoot = prompt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -176f), new Vector2(430f, 46f));
            RectTransform keyBg = Panel("PromptKeyBg", prompt, _accent);
            Place(keyBg, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(34f, 30f));
            keyBg.pivot = new Vector2(0f, 0.5f);
            _promptKeyText = Label("PromptKey", prompt, "E", 18, FontStyle.Bold, _accentText, TextAnchor.MiddleCenter);
            Place(_promptKeyText.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(34f, 30f));
            _promptKeyText.rectTransform.pivot = new Vector2(0f, 0.5f);
            _promptText = Label("PromptText", prompt, "", 18, FontStyle.Bold, _textMain, TextAnchor.MiddleLeft);
            Place(_promptText.rectTransform, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(362f, 34f));
            _promptText.rectTransform.pivot = new Vector2(0f, 0.5f);
            prompt.gameObject.SetActive(false);

            RectTransform toast = Panel("Toast", root, _panelStrong);
            Anchor(toast, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(900f, 48f));
            _toastText = Label("ToastText", toast, "", 20, FontStyle.Bold, _textMain, TextAnchor.MiddleCenter);
            Stretch(_toastText.rectTransform);
            toast.gameObject.SetActive(false);

            BuildPhaseCard(root);
            BuildInventoryOverlay(root);
            BuildAccountOverlay(root);
            BuildJourneyOverlay(root);
            BuildPauseOverlay(root);
        }

        private void BuildPhaseCard(RectTransform parent)
        {
            RectTransform card = Panel("PhaseCard", parent, _panelStrong);
            Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(680f, 104f));
            _phaseCard = card.gameObject;
            _phaseCardTitle = Label("PhaseTitle", card, "", 26, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Place(_phaseCardTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(640f, 38f));
            _phaseCardSubtitle = Label("PhaseSubtitle", card, "", 16, FontStyle.Normal, _textMain, TextAnchor.MiddleCenter);
            Place(_phaseCardSubtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(640f, 34f));
            _phaseCard.SetActive(false);
        }

        private void BuildJourneyOverlay(RectTransform parent)
        {
            RectTransform panel = Panel("JourneyOverlay", parent, _panelStrong);
            Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 400f));
            _journeyOverlay = panel.gameObject;

            Text title = Label("Title", panel, "START YOUR JOURNEY", 28, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(560f, 40f));

            _journeySubtitle = Label("Subtitle", panel, "", 15, FontStyle.Bold, _textMuted, TextAnchor.MiddleCenter);
            Place(_journeySubtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(560f, 34f));

            Button bike = CreateButton("PickBike", panel, "BIKE — HIMALAYAN 450", _accent, () => ChooseJourney("bike"), _accentText);
            Place(bike.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(400f, 56f));

            Button car = CreateButton("PickCar", panel, "CAR — HIMALAYAN CAB", _panel, () => ChooseJourney("car"), _textMain);
            Place(car.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(400f, 56f));

            Button trek = CreateButton("PickTrek", panel, "TREK ONLY — ON FOOT", _panel, () => ChooseJourney("trek"), _textMain);
            Place(trek.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -256f), new Vector2(400f, 56f));

            Text hint = Label("Hint", panel, "The road ends at Nayapul Trailhead. After that you walk to the mountain village.", 13, FontStyle.Normal, _textMuted, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(560f, 28f));

            _journeyOverlay.SetActive(false);
        }

        private void BuildInventoryOverlay(RectTransform parent)
        {
            RectTransform panel = Panel("InventoryOverlay", parent, _panelStrong);
            Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 440f));
            _inventoryOverlay = panel.gameObject;

            Text title = Label("Title", panel, "TREKKING BACKPACK", 26, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(580f, 40f));

            _inventoryBody = Label("Body", panel, "", 18, FontStyle.Normal, _textMain, TextAnchor.UpperLeft);
            Place(_inventoryBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(560f, 270f));

            Button close = CreateButton("CloseInventory", panel, "CLOSE [I]", _panel, ToggleInventory, _textMain);
            Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(200f, 44f));
            _inventoryOverlay.SetActive(false);
        }

        private void BuildAccountOverlay(RectTransform parent)
        {
            RectTransform panel = Panel("AccountOverlay", parent, _panelStrong);
            Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 470f));
            _accountOverlay = panel.gameObject;

            _accountTitle = Label("AccountTitle", panel, _title, 24, FontStyle.Bold, _accent, TextAnchor.MiddleCenter);
            Place(_accountTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(520f, 36f));

            _accountTagline = Label("AccountTagline", panel, _tagline, 14, FontStyle.Normal, _textMuted, TextAnchor.MiddleCenter);
            Place(_accountTagline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(500f, 34f));

            // --- signed-out group: email + password + sign in / create account ---
            _signedOutGroup = Group("SignedOutGroup", panel);
            _emailInput = InputBox("Email", _signedOutGroup.transform, "Email", new Vector2(0f, -112f), new Vector2(440f, 46f), false);
            _passwordInput = InputBox("Password", _signedOutGroup.transform, "Password (6+ characters)", new Vector2(0f, -168f), new Vector2(440f, 46f), true);

            Button signIn = CreateButton("SignInButton", _signedOutGroup.transform, "SIGN IN", _accent, () => SubmitAuth(false), _accentText);
            Place(signIn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(-110f, -230f), new Vector2(210f, 46f));

            Button signUp = CreateButton("SignUpButton", _signedOutGroup.transform, "CREATE ACCOUNT", _panel, () => SubmitAuth(true), _textMain);
            Place(signUp.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(110f, -230f), new Vector2(210f, 46f));

            // --- signed-in group: user name + sign out ---
            _signedInGroup = Group("SignedInGroup", panel);
            _accountUserText = Label("AccountUser", _signedInGroup.transform, "Signed in as Trekker", 20, FontStyle.Bold, _textMain, TextAnchor.MiddleCenter);
            Place(_accountUserText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(480f, 32f));

            Button signOut = CreateButton("SignOutButton", _signedInGroup.transform, "SIGN OUT", _danger, SubmitSignOut, _textMain);
            Place(signOut.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(220f, 46f));
            _signedInGroup.SetActive(false);

            _accountStatus = Label("AccountStatus", panel, "", 15, FontStyle.Bold, _textMuted, TextAnchor.MiddleCenter);
            Place(_accountStatus.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(500f, 60f));

            Button close = CreateButton("AccountCloseButton", panel, "PLAY OFFLINE", _panel, CloseAccount, _textMain);
            Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(260f, 44f));
            _accountCloseLabel = close.GetComponentInChildren<Text>();

            _accountOverlay.SetActive(false);
        }

        private void BuildPauseOverlay(RectTransform parent)
        {
            RectTransform overlay = Panel("PauseOverlay", parent, new Color(0.02f, 0.025f, 0.03f, 0.88f));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _pauseOverlay = overlay.gameObject;

            _pauseTitle = Label("PauseTitle", overlay, _title, 38, FontStyle.Bold, _textMain, TextAnchor.MiddleCenter);
            Place(_pauseTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(900f, 54f));

            _pauseSubtitle = Label("PauseSubtitle", overlay, _tagline, 17, FontStyle.Normal, _textMuted, TextAnchor.MiddleCenter);
            Place(_pauseSubtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 146f), new Vector2(900f, 30f));

            Button resume = CreateButton("Resume", overlay, _playLabel, _accent, TogglePause, _accentText);
            Place(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(440f, 50f));
            _resumeLabel = resume.GetComponentInChildren<Text>();

            Button account = CreateButton("Account", overlay, "ACCOUNT", _panel, () => OpenAccount(true), _textMain);
            Place(account.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(300f, 50f));

            Button menu = CreateButton("Menu", overlay, "MAIN MENU", _panel, () => SceneLoader.LoadMainMenu(), _textMain);
            Place(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -56f), new Vector2(300f, 50f));

            Button quit = CreateButton("Quit", overlay, "QUIT GAME", _danger, SceneLoader.QuitApplication, _textMain);
            Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -116f), new Vector2(300f, 50f));

            _pauseOverlay.SetActive(false);
        }

        // ---------- uGUI helpers ----------

        private static RectTransform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            Stretch(rt);
            return rt;
        }

        private InputField InputBox(string name, Transform parent, string placeholder, Vector2 posFromTopCenter, Vector2 size, bool password)
        {
            RectTransform bg = Panel(name + "Bg", parent, new Color(1f, 1f, 1f, 0.10f));
            Place(bg, new Vector2(0.5f, 1f), posFromTopCenter, size);

            var go = new GameObject(name + "Input");
            go.transform.SetParent(bg, false);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.02f);
            Stretch(hit.rectTransform);
            var input = go.AddComponent<InputField>();

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.color = _textMain;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12f, 0f);
            text.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var phGo = new GameObject("Placeholder");
            phGo.transform.SetParent(go.transform, false);
            var ph = phGo.AddComponent<Text>();
            ph.font = text.font;
            ph.fontSize = 17;
            ph.fontStyle = FontStyle.Italic;
            ph.color = _textMuted;
            ph.text = placeholder;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.supportRichText = false;
            Stretch(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(12f, 0f);
            ph.rectTransform.offsetMax = new Vector2(-12f, 0f);

            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = hit;
            input.characterLimit = 120;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.EmailAddress;
            return input;
        }

        private RectTransform Panel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            return rt;
        }

        private RectTransform Panel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform rt = Panel(name, parent, color);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Text Label(string name, Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align)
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
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(1f, -1f);
            return txt;
        }

        private Button CreateButton(string name, Transform parent, string label, Color bg, UnityEngine.Events.UnityAction onClick, Color textColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            Text txt = Label("Label", go.transform, label, 19, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            return btn;
        }

        private Image Bar(string name, Transform parent, Vector2 posFromTopLeft, Vector2 size, Color fill)
        {
            RectTransform bg = Panel(name + "Bg", parent, new Color(1f, 1f, 1f, 0.14f));
            Place(bg, new Vector2(0f, 1f), posFromTopLeft, size);

            var fillGo = new GameObject(name);
            fillGo.transform.SetParent(bg, false);
            var img = fillGo.AddComponent<Image>();
            img.color = fill;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            Stretch(img.rectTransform);
            return img;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private void AddCornerMarks(RectTransform frame)
        {
            Vector2[] anchors = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            for (int i = 0; i < anchors.Length; i++)
            {
                Vector2 a = anchors[i];
                RectTransform h = Panel("CornerH" + i, frame, _accent);
                RectTransform v = Panel("CornerV" + i, frame, _accent);
                h.anchorMin = h.anchorMax = a;
                v.anchorMin = v.anchorMax = a;
                h.anchoredPosition = v.anchoredPosition = a;
                h.pivot = v.pivot = a;
                h.sizeDelta = new Vector2(14f, 2f);
                v.sizeDelta = new Vector2(2f, 14f);
            }
        }

        private Texture2D GenerateMiniMapTexture()
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Color trail = _accent;
            for (int y = 0; y < sz; y++)
            {
                float wz = ((float)y / (sz - 1)) * _terrain.TerrainLength;
                for (int x = 0; x < sz; x++)
                {
                    float wx = ((float)x / (sz - 1)) * _terrain.TerrainWidth;
                    float h = _terrain.SampleGroundHeight(wx, wz) / 160f;
                    bool onRoad = _terrain.IsOnRoad(wx, wz);
                    bool onTrail = _terrain.DistanceToTrail(wx, wz) < 8f;
                    Color c = onRoad
                        ? new Color(0.72f, 0.70f, 0.66f)
                        : (onTrail
                            ? trail
                            : Color.Lerp(new Color(0.14f, 0.24f, 0.16f), new Color(0.72f, 0.76f, 0.80f), h));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Sprite _arrowSprite;

        private static Sprite GetArrowSprite()
        {
            if (_arrowSprite != null) return _arrowSprite;
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / sz - 0.5f) * 2f;
                    float ny = (y + 0.5f) / sz;
                    bool inside = nx <= (1f - ny);
                    tex.SetPixel(x, y, inside ? Color.white : new Color(0f, 0f, 0f, 0f));
                }
            }
            tex.Apply();
            _arrowSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f));
            return _arrowSprite;
        }

        private static string GetCardinal(float yaw)
        {
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return dirs[Mathf.RoundToInt(yaw / 45f) % 8];
        }

        // ---------- CSS colour parsing (game-config uses #rrggbb and rgba(r,g,b,a)) ----------

        private static Color ParseColor(string value, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            string s = value.Trim().ToLowerInvariant();
            if (s.StartsWith("#"))
            {
                s = s.Substring(1);
                if (s.Length == 3) s = "" + s[0] + s[0] + s[1] + s[1] + s[2] + s[2];
                if (s.Length == 6) s += "ff";
                if (s.Length == 8 && int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hex))
                {
                    return new Color(((hex >> 24) & 0xFF) / 255f, ((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f);
                }
                return fallback;
            }
            if (s.StartsWith("rgba(") || s.StartsWith("rgb("))
            {
                int open = s.IndexOf('(');
                int close = s.IndexOf(')');
                if (open < 0 || close <= open) return fallback;
                string[] parts = s.Substring(open + 1, close - open - 1).Split(',');
                if (parts.Length < 3) return fallback;
                if (!TryParseChannel(parts[0], out float r) || !TryParseChannel(parts[1], out float g) || !TryParseChannel(parts[2], out float b)) return fallback;
                float a = 1f;
                if (parts.Length > 3 && !TryParseFloat(parts[3], out a)) return fallback;
                return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), Mathf.Clamp01(a));
            }
            return fallback;
        }

        private static bool TryParseChannel(string raw, out float value)
        {
            string t = raw.Trim();
            if (t.EndsWith("%"))
            {
                if (!TryParseFloat(t.TrimEnd('%'), out float pct)) { value = 0f; return false; }
                value = pct / 100f;
                return true;
            }
            if (!TryParseFloat(t, out float channel)) { value = 0f; return false; }
            value = channel / 255f;
            return true;
        }

        private static bool TryParseFloat(string raw, out float value)
        {
            return float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
