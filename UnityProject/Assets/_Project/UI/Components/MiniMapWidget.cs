using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable circular mini-map widget with terrain/trail texture, directional player arrow,
    /// quest marker, and live compass heading strip.
    /// </summary>
    public class MiniMapWidget : MonoBehaviour
    {
        private RawImage _mapImage;
        private RectTransform _playerArrow;
        private RectTransform _questMarker;
        private Text _compassText;
        private float _mapRadius = 74f;

        public RectTransform Rect => (RectTransform)transform;

        public static MiniMapWidget Create(string name, Transform parent, HimalayanUITheme theme, float diameter = 176f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter + 32f);
            var widget = go.AddComponent<MiniMapWidget>();
            widget.Build(theme, diameter);
            return widget;
        }

        private void Build(HimalayanUITheme theme, float diameter)
        {
            _mapRadius = (diameter - 16f) * 0.5f;

            // Outer Gold Compass Ring
            var ringGo = new GameObject("CompassRing");
            ringGo.transform.SetParent(transform, false);
            var ringImg = ringGo.AddComponent<Image>();
            ringImg.sprite = theme.GetCircleSprite();
            ringImg.color = theme.goldBorder;
            RectTransform rrt = ringImg.rectTransform;
            rrt.anchorMin = new Vector2(0.5f, 1f);
            rrt.anchorMax = new Vector2(0.5f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.anchoredPosition = Vector2.zero;
            rrt.sizeDelta = new Vector2(diameter, diameter);

            // Circular Mask Container
            var maskGo = new GameObject("CircleMask");
            maskGo.transform.SetParent(ringGo.transform, false);
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.sprite = theme.GetCircleSprite();
            maskImg.color = Color.white;
            var mask = maskGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            RectTransform mrt = maskImg.rectTransform;
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = new Vector2(5f, 5f);
            mrt.offsetMax = new Vector2(-5f, -5f);

            // Terrain Map Texture
            var mapGo = new GameObject("MapTexture");
            mapGo.transform.SetParent(maskGo.transform, false);
            _mapImage = mapGo.AddComponent<RawImage>();
            _mapImage.color = Color.white;
            RectTransform trt = _mapImage.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            // Quest Marker Pin
            var qGo = new GameObject("QuestPin");
            qGo.transform.SetParent(maskGo.transform, false);
            var qImg = qGo.AddComponent<Image>();
            qImg.sprite = theme.GetCircleSprite();
            qImg.color = theme.nepalRedAccent;
            _questMarker = qImg.rectTransform;
            _questMarker.sizeDelta = new Vector2(10f, 10f);

            // Player Directional Dot
            var pGo = new GameObject("PlayerArrow");
            pGo.transform.SetParent(maskGo.transform, false);
            var pImg = pGo.AddComponent<Image>();
            pImg.sprite = theme.GetCircleSprite();
            pImg.color = theme.primaryAccent;
            _playerArrow = pImg.rectTransform;
            _playerArrow.sizeDelta = new Vector2(12f, 12f);

            // Compass Readout Pill below ring
            var pill = GlassPanel.Create("CompassPill", transform, theme, useSecondaryForestTint: true, goldOutline: false);
            pill.Rect.anchorMin = new Vector2(0.5f, 0f);
            pill.Rect.anchorMax = new Vector2(0.5f, 0f);
            pill.Rect.pivot = new Vector2(0.5f, 0f);
            pill.Rect.anchoredPosition = Vector2.zero;
            pill.Rect.sizeDelta = new Vector2(126f, 26f);

            var cGo = new GameObject("CompassText");
            cGo.transform.SetParent(pill.transform, false);
            _compassText = cGo.AddComponent<Text>();
            _compassText.font = theme.GetFont();
            _compassText.fontSize = 13;
            _compassText.fontStyle = FontStyle.Bold;
            _compassText.color = theme.primaryAccent;
            _compassText.alignment = TextAnchor.MiddleCenter;
            _compassText.rectTransform.anchorMin = Vector2.zero;
            _compassText.rectTransform.anchorMax = Vector2.one;
            _compassText.rectTransform.offsetMin = Vector2.zero;
            _compassText.rectTransform.offsetMax = Vector2.zero;
        }

        public void SetMapTexture(Texture2D texture)
        {
            if (_mapImage != null) _mapImage.texture = texture;
        }

        public void UpdateMarkers(Vector2 playerNorm01, Vector2 questNorm01, float headingYaw)
        {
            if (_playerArrow != null)
            {
                _playerArrow.anchoredPosition = new Vector2((playerNorm01.x - 0.5f) * (_mapRadius * 2f), (playerNorm01.y - 0.5f) * (_mapRadius * 2f));
                _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -headingYaw);
            }

            if (_questMarker != null)
            {
                _questMarker.anchoredPosition = new Vector2((questNorm01.x - 0.5f) * (_mapRadius * 2f), (questNorm01.y - 0.5f) * (_mapRadius * 2f));
            }

            if (_compassText != null)
            {
                float yaw = (headingYaw % 360f + 360f) % 360f;
                string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
                _compassText.text = $"{dirs[Mathf.RoundToInt(yaw / 45f) % 8]}  {Mathf.RoundToInt(yaw):000}°";
            }
        }
    }
}
