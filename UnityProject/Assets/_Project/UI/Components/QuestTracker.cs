using NepalTrek.UI.Animations;
using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Top-center Quest Tracker displaying CURRENT ADVENTURE, active mission title,
    /// distance to destination, and subtle scale-punch animation when objectives update.
    /// </summary>
    public class QuestTracker : MonoBehaviour
    {
        private Text _titleText;
        private Text _detailText;
        private string _lastTitle;

        public RectTransform Rect => (RectTransform)transform;

        public static QuestTracker Create(string name, Transform parent, HimalayanUITheme theme)
        {
            var panel = GlassPanel.Create(name, parent, theme, useSecondaryForestTint: false, goldOutline: true);
            panel.Rect.sizeDelta = new Vector2(420f, 74f);
            var qt = panel.gameObject.AddComponent<QuestTracker>();
            qt.Build(theme);
            return qt;
        }

        private void Build(HimalayanUITheme theme)
        {
            var hdrGo = new GameObject("Header");
            hdrGo.transform.SetParent(transform, false);
            var hdr = hdrGo.AddComponent<Text>();
            hdr.text = "CURRENT ADVENTURE";
            hdr.font = theme.GetFont();
            hdr.fontSize = 11;
            hdr.fontStyle = FontStyle.Bold;
            hdr.color = theme.primaryAccent;
            hdr.alignment = TextAnchor.MiddleCenter;
            hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
            hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
            hdr.rectTransform.pivot = new Vector2(0.5f, 1f);
            hdr.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            hdr.rectTransform.sizeDelta = new Vector2(-20f, 16f);

            var titleGo = new GameObject("MissionTitle");
            titleGo.transform.SetParent(transform, false);
            _titleText = titleGo.AddComponent<Text>();
            _titleText.font = theme.GetFont();
            _titleText.fontSize = 18;
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.color = theme.primaryText;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            _titleText.rectTransform.sizeDelta = new Vector2(390f, 24f);

            var detGo = new GameObject("DistanceInfo");
            detGo.transform.SetParent(transform, false);
            _detailText = detGo.AddComponent<Text>();
            _detailText.font = theme.GetFont();
            _detailText.fontSize = 13;
            _detailText.color = theme.secondaryText;
            _detailText.alignment = TextAnchor.MiddleCenter;
            _detailText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _detailText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _detailText.rectTransform.pivot = new Vector2(0.5f, 0f);
            _detailText.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            _detailText.rectTransform.sizeDelta = new Vector2(-20f, 18f);
        }

        public void SetObjective(string missionTitle, float distanceMeters, float altitudeMeters)
        {
            if (_titleText != null) _titleText.text = missionTitle;
            if (_detailText != null)
            {
                string distStr = distanceMeters >= 1000f
                    ? $"{distanceMeters / 1000f:0.00} km"
                    : $"{Mathf.RoundToInt(distanceMeters)} m";
                _detailText.text = $"Distance: {distStr}   ·   Altitude: {Mathf.RoundToInt(altitudeMeters):N0} m";
            }

            if (_lastTitle != missionTitle && !string.IsNullOrEmpty(_lastTitle) && gameObject.activeInHierarchy)
            {
                StartCoroutine(UIAnimator.ScalePunch(transform, 1.06f, 0.22f));
            }
            _lastTitle = missionTitle;
        }
    }
}
