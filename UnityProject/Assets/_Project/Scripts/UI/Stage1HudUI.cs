using NepalTrek.Character;
using NepalTrek.Core;
using NepalTrek.World;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI
{
    /// <summary>
    /// Stage 1 in-game HUD showing live altitude, gait (Walk/Run/Sprint), compass heading,
    /// trail controls, and an Escape pause menu.
    /// </summary>
    public class Stage1HudUI : MonoBehaviour
    {
        private TrekkerController _trekker;
        private HimalayanTerrainGenerator _terrain;
        private Transform _cameraTransform;

        private Text _altitudeText;
        private Text _gaitText;
        private Text _compassText;
        private GameObject _pauseOverlay;
        private bool _isPaused;

        public bool IsPaused => _isPaused;

        public void Initialize(TrekkerController trekker, HimalayanTerrainGenerator terrain, Transform cameraTransform)
        {
            _trekker = trekker;
            _terrain = terrain;
            _cameraTransform = cameraTransform;
            BuildHudCanvas();
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            if (_pauseOverlay != null) _pauseOverlay.SetActive(_isPaused);

            Cursor.lockState = _isPaused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = _isPaused;

            if (_trekker != null) _trekker.SetMovementLocked(_isPaused);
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
            RectTransform topBar = CreateBox("TopBar", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.72f));
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = new Vector2(0f, -18f);
            topBar.sizeDelta = new Vector2(620f, 56f);

            _altitudeText = CreateLabel("Altitude", topBar, "1,520 m", 26, FontStyle.Bold, new Color(0.98f, 0.76f, 0.34f),
                new Vector2(-200f, 0f), new Vector2(180f, 44f), TextAnchor.MiddleCenter);
            _compassText = CreateLabel("Compass", topBar, "N  000°", 22, FontStyle.Bold, Color.white,
                new Vector2(0f, 0f), new Vector2(160f, 44f), TextAnchor.MiddleCenter);
            CreateLabel("Region", topBar, "Pokhara -> Ghandruk", 18, FontStyle.Normal, new Color(0.78f, 0.86f, 0.94f),
                new Vector2(190f, 0f), new Vector2(220f, 44f), TextAnchor.MiddleCenter);

            // Bottom-left Gait & Controls
            RectTransform bottomLeft = CreateBox("StatusBox", canvasGo.transform, new Color(0.06f, 0.09f, 0.14f, 0.68f));
            bottomLeft.anchorMin = new Vector2(0f, 0f);
            bottomLeft.anchorMax = new Vector2(0f, 0f);
            bottomLeft.pivot = new Vector2(0f, 0f);
            bottomLeft.anchoredPosition = new Vector2(24f, 24f);
            bottomLeft.sizeDelta = new Vector2(460f, 88f);

            _gaitText = CreateLabel("Gait", bottomLeft, "Gait: Idle", 20, FontStyle.Bold, Color.white,
                new Vector2(0f, 18f), new Vector2(420f, 32f), TextAnchor.MiddleLeft);
            CreateLabel("Controls", bottomLeft, "WASD Move · Shift Sprint · Alt Walk · Space Jump · Mouse Look · Esc Pause",
                15, FontStyle.Normal, new Color(0.76f, 0.82f, 0.88f),
                new Vector2(0f, -18f), new Vector2(420f, 32f), TextAnchor.MiddleLeft);

            // Pause Overlay
            RectTransform pause = CreateBox("PauseOverlay", canvasGo.transform, new Color(0.04f, 0.06f, 0.10f, 0.84f));
            pause.anchorMin = Vector2.zero;
            pause.anchorMax = Vector2.one;
            pause.offsetMin = Vector2.zero;
            pause.offsetMax = Vector2.zero;
            _pauseOverlay = pause.gameObject;

            CreateLabel("PauseTitle", pause, "PAUSED — NEPAL TREK ADVENTURE", 38, FontStyle.Bold, new Color(0.96f, 0.72f, 0.34f),
                new Vector2(0f, 120f), new Vector2(700f, 60f), TextAnchor.MiddleCenter);

            CreateButton(pause, "RESUME TREK", new Vector2(0f, 20f), new Color(0.86f, 0.34f, 0.18f, 1f), TogglePause);
            CreateButton(pause, "MAIN MENU", new Vector2(0f, -55f), new Color(0.16f, 0.25f, 0.36f, 1f), () => SceneLoader.LoadMainMenu());
            CreateButton(pause, "QUIT", new Vector2(0f, -130f), new Color(0.28f, 0.16f, 0.18f, 1f), SceneLoader.QuitApplication);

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
            RectTransform rt = txt.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            return txt;
        }

        private static void CreateButton(Transform parent, string label, Vector2 pos, Color bg, UnityEngine.Events.UnityAction onClick)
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
            rt.sizeDelta = new Vector2(320f, 54f);

            CreateLabel("Text", go.transform, label, 22, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(320f, 54f), TextAnchor.MiddleCenter);
        }
    }
}
