using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable dark-forest secondary navigation button with subtle gold hover outline and scale animation.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public class SecondaryButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private HimalayanUITheme _theme;
        private Outline _outline;
        private Vector3 _targetScale = Vector3.one;
        private Text _labelText;

        public Button Button { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static SecondaryButton Create(string name, Transform parent, HimalayanUITheme theme, string label, UnityAction onClick, Vector2 size, bool dangerRed = false, int fontSize = 17)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sb = go.AddComponent<SecondaryButton>();
            sb.Initialize(theme, label, onClick, size, dangerRed, fontSize);
            return sb;
        }

        public void Initialize(HimalayanUITheme theme, string label, UnityAction onClick, Vector2 size, bool dangerRed = false, int fontSize = 17)
        {
            _theme = theme;
            var img = GetComponent<Image>();
            img.sprite = theme.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = dangerRed ? theme.nepalRedAccent : theme.secondaryBackground;

            _outline = gameObject.AddComponent<Outline>();
            _outline.effectColor = theme.borderLight;
            _outline.effectDistance = new Vector2(1f, -1f);

            var shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = theme.dropShadow;
            shadow.effectDistance = new Vector2(0f, -2f);

            Button = GetComponent<Button>();
            Button.targetGraphic = img;
            if (onClick != null) Button.onClick.AddListener(onClick);

            Rect.sizeDelta = size;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(transform, false);
            _labelText = lblGo.AddComponent<Text>();
            _labelText.text = label;
            _labelText.font = theme.GetFont();
            _labelText.fontSize = fontSize;
            _labelText.fontStyle = FontStyle.Bold;
            _labelText.color = theme.primaryText;
            _labelText.alignment = TextAnchor.MiddleLeft;

            RectTransform trt = _labelText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 0f);
            trt.offsetMax = new Vector2(-14f, 0f);
        }

        public void SetLabel(string text) { if (_labelText != null) _labelText.text = text; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _targetScale = new Vector3(1.02f, 1.02f, 1f);
            if (_outline != null && _theme != null) _outline.effectColor = _theme.primaryAccent;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = Vector3.one;
            if (_outline != null && _theme != null) _outline.effectColor = _theme.borderLight;
        }

        public void OnPointerDown(PointerEventData eventData) => _targetScale = new Vector3(0.98f, 0.98f, 1f);
        public void OnPointerUp(PointerEventData eventData) => _targetScale = new Vector3(1.01f, 1.01f, 1f);

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 14f);
        }
    }
}
