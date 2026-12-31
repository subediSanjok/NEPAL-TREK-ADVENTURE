using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable touch-friendly circular/rounded action button with optional PC keybind badge.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public class ActionButton : MonoBehaviour
    {
        private Text _label;
        public RectTransform Rect => (RectTransform)transform;

        public static ActionButton Create(string name, Transform parent, HimalayanUITheme theme, string label, string keyHint, Color bgColor, UnityAction onClick, float size = 68f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ab = go.AddComponent<ActionButton>();
            ab.Initialize(theme, label, keyHint, bgColor, onClick, size);
            return ab;
        }

        public void Initialize(HimalayanUITheme theme, string label, string keyHint, Color bgColor, UnityAction onClick, float size)
        {
            var img = GetComponent<Image>();
            img.sprite = theme.GetCircleSprite();
            img.color = bgColor;

            var shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = theme.dropShadow;
            shadow.effectDistance = new Vector2(0f, -3f);

            var btn = GetComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);

            Rect.sizeDelta = new Vector2(size, size);

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(transform, false);
            _label = txtGo.AddComponent<Text>();
            _label.text = string.IsNullOrEmpty(keyHint) ? label : $"{label}\n[{keyHint}]";
            _label.font = theme.GetFont();
            _label.fontSize = 12;
            _label.fontStyle = FontStyle.Bold;
            _label.color = theme.primaryText;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.rectTransform.anchorMin = Vector2.zero;
            _label.rectTransform.anchorMax = Vector2.one;
            _label.rectTransform.offsetMin = Vector2.zero;
            _label.rectTransform.offsetMax = Vector2.zero;
        }

        public void SetText(string text) { if (_label != null) _label.text = text; }
    }
}
