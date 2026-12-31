using NepalTrek.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NepalTrek.UI
{
    /// <summary>
    /// Mobile touch HUD providing a virtual movement joystick, right-screen camera look pad,
    /// and Jump/Sprint action buttons for Android and iOS builds.
    /// </summary>
    public class MobileTouchControlsUI : MonoBehaviour
    {
        private TrekInputReader _input;
        private GameObject _touchCanvas;

        public void Initialize(TrekInputReader input, bool forceShowOnDesktop = false)
        {
            _input = input;
            if (!Application.isMobilePlatform && !forceShowOnDesktop) return;
            BuildTouchHud();
        }

        private void BuildTouchHud()
        {
            _touchCanvas = new GameObject("MobileTouchHudCanvas");
            var canvas = _touchCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = _touchCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            _touchCanvas.AddComponent<GraphicRaycaster>();

            // Virtual Joystick Base (bottom-left)
            var joyGo = new GameObject("VirtualJoystick");
            joyGo.transform.SetParent(_touchCanvas.transform, false);
            var joyImg = joyGo.AddComponent<Image>();
            joyImg.color = new Color(1f, 1f, 1f, 0.22f);
            RectTransform joyRt = joyGo.GetComponent<RectTransform>();
            joyRt.anchorMin = new Vector2(0f, 0f);
            joyRt.anchorMax = new Vector2(0f, 0f);
            joyRt.pivot = new Vector2(0.5f, 0.5f);
            joyRt.anchoredPosition = new Vector2(210f, 210f);
            joyRt.sizeDelta = new Vector2(220f, 220f);

            var handleGo = new GameObject("JoystickHandle");
            handleGo.transform.SetParent(joyGo.transform, false);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.color = new Color(0.95f, 0.65f, 0.25f, 0.85f);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(90f, 90f);

            var joyHandler = joyGo.AddComponent<VirtualJoystickHandler>();
            joyHandler.Initialize(_input, joyRt, handleRt);

            // Action Buttons (bottom-right)
            CreateTouchButton(_touchCanvas.transform, "JUMP", new Vector2(-130f, 170f), new Color(0.86f, 0.34f, 0.18f, 0.85f),
                () => _input?.QueueVirtualJump());
            CreateHoldButton(_touchCanvas.transform, "SPRINT", new Vector2(-280f, 170f), new Color(0.22f, 0.56f, 0.34f, 0.85f),
                held => _input?.SetVirtualSprint(held));
        }

        private static void CreateTouchButton(Transform parent, string label, Vector2 anchoredPos, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("TouchBtn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(120f, 120f);

            AddLabel(go.transform, label);
        }

        private static void CreateHoldButton(Transform parent, string label, Vector2 anchoredPos, Color color, System.Action<bool> onHoldChanged)
        {
            var go = new GameObject("TouchHold_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(120f, 120f);

            var trigger = go.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onHoldChanged?.Invoke(true));
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onHoldChanged?.Invoke(false));
            trigger.triggers.Add(down);
            trigger.triggers.Add(up);

            AddLabel(go.transform, label);
        }

        private static void AddLabel(Transform parent, string text)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    public class VirtualJoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private TrekInputReader _input;
        private RectTransform _baseRect;
        private RectTransform _handleRect;

        public void Initialize(TrekInputReader input, RectTransform baseRect, RectTransform handleRect)
        {
            _input = input;
            _baseRect = baseRect;
            _handleRect = handleRect;
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (_baseRect == null || _handleRect == null || _input == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_baseRect, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
            {
                float radius = _baseRect.sizeDelta.x * 0.45f;
                Vector2 clamped = Vector2.ClampMagnitude(localPos, radius);
                _handleRect.anchoredPosition = clamped;
                _input.SetVirtualMove(clamped / radius);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_handleRect != null) _handleRect.anchoredPosition = Vector2.zero;
            if (_input != null) _input.SetVirtualMove(Vector2.zero);
        }
    }
}
