using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable Himalayan Gold primary CTA button with smooth hover scale & press feedback.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public class PrimaryButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 _targetScale = Vector3.one;
        private Text _labelText;

        public Button Button { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static PrimaryButton Create(string name, Transform parent, HimalayanUITheme theme, string label, UnityAction onClick, Vector2 size, int fontSize = 19)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var pb = go.AddComponent<PrimaryButton>();
            pb.Initialize(theme, label, onClick, size, fontSize);
            return pb;
        }

        public void Initialize(HimalayanUITheme theme, string label, UnityAction onClick, Vector2 size, int fontSize = 19)
        {
            var img = GetComponent<Image>();
            img.sprite = theme.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = theme.primaryAccent; // Himalayan gold #E5B44B

            var shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = theme.dropShadow;
            shadow.effectDistance = new Vector2(0f, -3f);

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
            _labelText.color = new Color32(0x10, 0x17, 0x13, 0xFF); // Deep charcoal text on gold for AAA contrast
            _labelText.alignment = TextAnchor.MiddleCenter;

            RectTransform trt = _labelText.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 0f);
            trt.offsetMax = new Vector2(-14f, 0f);
        }

        public void SetLabel(string text) { if (_labelText != null) _labelText.text = text; }

        public void OnPointerEnter(PointerEventData eventData) => _targetScale = new Vector3(1.03f, 1.03f, 1f);
        public void OnPointerExit(PointerEventData eventData) => _targetScale = Vector3.one;
        public void OnPointerDown(PointerEventData eventData) => _targetScale = new Vector3(0.97f, 0.97f, 1f);
        public void OnPointerUp(PointerEventData eventData) => _targetScale = new Vector3(1.02f, 1.02f, 1f);

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 14f);
        }
    }
}
