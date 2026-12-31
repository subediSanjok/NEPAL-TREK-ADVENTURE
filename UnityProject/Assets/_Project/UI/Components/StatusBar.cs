using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable compact horizontal animated status bar (Health, Stamina, Hydration, Energy, Fuel, XP).
    /// </summary>
    public class StatusBar : MonoBehaviour
    {
        private Image _fill;
        private Text _valueText;
        private float _targetFill = 1f;

        public RectTransform Rect => (RectTransform)transform;

        public static StatusBar Create(string name, Transform parent, HimalayanUITheme theme, string label, Color barColor, float width = 220f, bool showNumericValue = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bar = go.AddComponent<StatusBar>();
            bar.Initialize(theme, label, barColor, width, showNumericValue);
            return bar;
        }

        public void Initialize(HimalayanUITheme theme, string label, Color barColor, float width, bool showNumericValue)
        {
            RectTransform rt = gameObject.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width + 92f, 20f);

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(transform, false);
            var lbl = lblGo.AddComponent<Text>();
            lbl.text = label;
            lbl.font = theme.GetFont();
            lbl.fontSize = 13;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = theme.secondaryText;
            lbl.alignment = TextAnchor.MiddleLeft;
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;
            lbl.rectTransform.sizeDelta = new Vector2(86f, 0f);

            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(transform, false);
            var trackImg = trackGo.AddComponent<Image>();
            trackImg.sprite = theme.GetRoundedSprite();
            trackImg.type = Image.Type.Sliced;
            trackImg.color = new Color(1f, 1f, 1f, 0.12f);
            RectTransform trt = trackImg.rectTransform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(0f, 0.5f);
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition = new Vector2(90f, 0f);
            trt.sizeDelta = new Vector2(width, 11f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            _fill = fillGo.AddComponent<Image>();
            _fill.sprite = theme.GetRoundedSprite();
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillAmount = 1f;
            _fill.color = barColor;
            RectTransform frt = _fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            if (showNumericValue)
            {
                var valGo = new GameObject("Value");
                valGo.transform.SetParent(trackGo.transform, false);
                _valueText = valGo.AddComponent<Text>();
                _valueText.font = theme.GetFont();
                _valueText.fontSize = 11;
                _valueText.color = theme.primaryText;
                _valueText.alignment = TextAnchor.MiddleRight;
                _valueText.rectTransform.anchorMin = Vector2.zero;
                _valueText.rectTransform.anchorMax = Vector2.one;
                _valueText.rectTransform.offsetMin = Vector2.zero;
                _valueText.rectTransform.offsetMax = new Vector2(-4f, 0f);
            }
        }

        public void SetValue(float normalized01, string optionalText = null)
        {
            _targetFill = Mathf.Clamp01(normalized01);
            if (_valueText != null && optionalText != null) _valueText.text = optionalText;
        }

        private void Update()
        {
            if (_fill != null)
                _fill.fillAmount = Mathf.Lerp(_fill.fillAmount, _targetFill, Time.unscaledDeltaTime * 10f);
        }
    }
}
