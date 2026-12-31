using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NepalTrek.UI.DesignSystem
{
    /// <summary>
    /// Reusable UI component factory creating consistently styled dark translucent panels,
    /// rounded buttons with shadows, gold headers, vital stat bars, and hotbar slots.
    /// </summary>
    public static class AdventureUIFactory
    {
        public static RectTransform CreateResponsiveCanvas(string name, int sortOrder = 0)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform safeRt = safeGo.AddComponent<RectTransform>();
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();
            return safeRt;
        }

        public static RectTransform CreateGlassPanel(string name, Transform parent, AdventureUITheme theme, Color? overrideColor = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.sprite = theme.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = overrideColor ?? theme.panelDarkGlass;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = theme.panelBorderSubtle;
            outline.effectDistance = new Vector2(1f, -1f);

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = theme.shadowColor;
            shadow.effectDistance = new Vector2(0f, -4f);

            return go.GetComponent<RectTransform>();
        }

        public static Text CreateLabel(string name, Transform parent, AdventureUITheme theme, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(1f, -1f);

            return txt;
        }

        public static Button CreateRoundedButton(string name, Transform parent, AdventureUITheme theme, string label, Color bgColor, UnityAction onClick, Vector2 size, int fontSize = 20)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.sprite = theme.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = theme.shadowColor;
            shadow.effectDistance = new Vector2(0f, -3f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            Text txt = CreateLabel("Label", go.transform, theme, label, fontSize, FontStyle.Bold, theme.textPrimary, TextAnchor.MiddleCenter);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 0f);
            trt.offsetMax = new Vector2(-12f, 0f);

            return btn;
        }

        public static Image CreateStatBar(string name, Transform parent, AdventureUITheme theme, string label, Color fillColor, Vector2 anchoredPos, float width = 260f)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(0f, 1f);
            rowRt.pivot = new Vector2(0f, 1f);
            rowRt.anchoredPosition = anchoredPos;
            rowRt.sizeDelta = new Vector2(width + 100f, 22f);

            Text lbl = CreateLabel("Lbl", row.transform, theme, label, 15, FontStyle.Bold, theme.textSecondary, TextAnchor.MiddleLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;
            lbl.rectTransform.sizeDelta = new Vector2(92f, 0f);

            var bgGo = new GameObject("Track");
            bgGo.transform.SetParent(row.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = theme.GetRoundedSprite();
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(1f, 1f, 1f, 0.12f);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(0f, 0.5f);
            bgRt.pivot = new Vector2(0f, 0.5f);
            bgRt.anchoredPosition = new Vector2(96f, 0f);
            bgRt.sizeDelta = new Vector2(width, 13f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = theme.GetRoundedSprite();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            fillImg.color = fillColor;
            RectTransform fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            return fillImg;
        }
    }
}
