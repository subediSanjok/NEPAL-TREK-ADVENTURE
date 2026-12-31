using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable player identity widget displaying avatar emblem, username, level badge,
    /// XP progress bar, and online/offline status.
    /// </summary>
    public class PlayerProfileWidget : MonoBehaviour
    {
        private Text _nameText;
        private Text _metaText;
        private Image _xpFill;
        private Image _statusDot;

        public RectTransform Rect => (RectTransform)transform;

        public static PlayerProfileWidget Create(string name, Transform parent, HimalayanUITheme theme, Vector2 size)
        {
            var panel = GlassPanel.Create(name, parent, theme, useSecondaryForestTint: false, goldOutline: true);
            panel.Rect.sizeDelta = size;
            var widget = panel.gameObject.AddComponent<PlayerProfileWidget>();
            widget.Build(theme);
            return widget;
        }

        private void Build(HimalayanUITheme theme)
        {
            // Circular Avatar Badge
            var avatarGo = new GameObject("AvatarBadge");
            avatarGo.transform.SetParent(transform, false);
            var avatarImg = avatarGo.AddComponent<Image>();
            avatarImg.sprite = theme.GetCircleSprite();
            avatarImg.color = theme.secondaryAccent;
            RectTransform art = avatarImg.rectTransform;
            art.anchorMin = new Vector2(0f, 0.5f);
            art.anchorMax = new Vector2(0f, 0.5f);
            art.pivot = new Vector2(0f, 0.5f);
            art.anchoredPosition = new Vector2(14f, 0f);
            art.sizeDelta = new Vector2(46f, 46f);

            var initGo = new GameObject("AvatarInitial");
            initGo.transform.SetParent(avatarGo.transform, false);
            var initTxt = initGo.AddComponent<Text>();
            initTxt.text = "NT";
            initTxt.font = theme.GetFont();
            initTxt.fontSize = 18;
            initTxt.fontStyle = FontStyle.Bold;
            initTxt.color = theme.primaryText;
            initTxt.alignment = TextAnchor.MiddleCenter;
            initTxt.rectTransform.anchorMin = Vector2.zero;
            initTxt.rectTransform.anchorMax = Vector2.one;
            initTxt.rectTransform.offsetMin = Vector2.zero;
            initTxt.rectTransform.offsetMax = Vector2.zero;

            // Online Status Dot
            var dotGo = new GameObject("OnlineDot");
            dotGo.transform.SetParent(avatarGo.transform, false);
            _statusDot = dotGo.AddComponent<Image>();
            _statusDot.sprite = theme.GetCircleSprite();
            _statusDot.color = theme.secondaryText;
            _statusDot.rectTransform.anchorMin = new Vector2(1f, 0f);
            _statusDot.rectTransform.anchorMax = new Vector2(1f, 0f);
            _statusDot.rectTransform.anchoredPosition = new Vector2(-4f, 4f);
            _statusDot.rectTransform.sizeDelta = new Vector2(12f, 12f);

            // Name & Level
            var nameGo = new GameObject("Username");
            nameGo.transform.SetParent(transform, false);
            _nameText = nameGo.AddComponent<Text>();
            _nameText.font = theme.GetFont();
            _nameText.fontSize = 17;
            _nameText.fontStyle = FontStyle.Bold;
            _nameText.color = theme.primaryText;
            _nameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _nameText.rectTransform.pivot = new Vector2(0f, 1f);
            _nameText.rectTransform.anchoredPosition = new Vector2(72f, -10f);
            _nameText.rectTransform.sizeDelta = new Vector2(-84f, 24f);

            var metaGo = new GameObject("MetaInfo");
            metaGo.transform.SetParent(transform, false);
            _metaText = metaGo.AddComponent<Text>();
            _metaText.font = theme.GetFont();
            _metaText.fontSize = 13;
            _metaText.color = theme.primaryAccent;
            _metaText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _metaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _metaText.rectTransform.pivot = new Vector2(0f, 1f);
            _metaText.rectTransform.anchoredPosition = new Vector2(72f, -34f);
            _metaText.rectTransform.sizeDelta = new Vector2(-84f, 20f);

            // XP Progress Bar
            var xpBg = new GameObject("XpTrack");
            xpBg.transform.SetParent(transform, false);
            var xpBgImg = xpBg.AddComponent<Image>();
            xpBgImg.color = new Color(1f, 1f, 1f, 0.14f);
            xpBgImg.rectTransform.anchorMin = new Vector2(0f, 0f);
            xpBgImg.rectTransform.anchorMax = new Vector2(1f, 0f);
            xpBgImg.rectTransform.pivot = new Vector2(0f, 0f);
            xpBgImg.rectTransform.anchoredPosition = new Vector2(72f, 10f);
            xpBgImg.rectTransform.sizeDelta = new Vector2(-86f, 5f);

            var xpFillGo = new GameObject("XpFill");
            xpFillGo.transform.SetParent(xpBg.transform, false);
            _xpFill = xpFillGo.AddComponent<Image>();
            _xpFill.color = theme.primaryAccent;
            _xpFill.type = Image.Type.Filled;
            _xpFill.fillMethod = Image.FillMethod.Horizontal;
            _xpFill.fillAmount = 0.15f;
            _xpFill.rectTransform.anchorMin = Vector2.zero;
            _xpFill.rectTransform.anchorMax = Vector2.one;
            _xpFill.rectTransform.offsetMin = Vector2.zero;
            _xpFill.rectTransform.offsetMax = Vector2.zero;
        }

        public void SetProfile(string username, int level, float xpProgress01, bool isOnline, string extraInfo = "")
        {
            if (_nameText != null) _nameText.text = username;
            if (_metaText != null)
            {
                string onlineStr = isOnline ? "Online" : "Offline";
                _metaText.text = string.IsNullOrEmpty(extraInfo)
                    ? $"LVL {level}  ·  {onlineStr}"
                    : $"LVL {level}  ·  {extraInfo}  ·  {onlineStr}";
            }
            if (_xpFill != null) _xpFill.fillAmount = Mathf.Clamp01(xpProgress01);
            if (_statusDot != null) _statusDot.color = isOnline ? new Color(0.32f, 0.88f, 0.44f) : new Color(0.65f, 0.68f, 0.66f);
        }
    }
}
