using NepalTrek.UI.Animations;
using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable dark translucent mountain-glass panel with subtle border, drop shadow,
    /// and smooth CanvasGroup fade-in / fade-out transitions.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(CanvasGroup))]
    public class GlassPanel : MonoBehaviour
    {
        private Image _background;
        private CanvasGroup _group;
        private Coroutine _fadeRoutine;

        public RectTransform Rect => (RectTransform)transform;

        public static GlassPanel Create(string name, Transform parent, HimalayanUITheme theme, bool useSecondaryForestTint = false, bool goldOutline = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var panel = go.AddComponent<GlassPanel>();
            panel.Initialize(theme, useSecondaryForestTint, goldOutline);
            return panel;
        }

        public void Initialize(HimalayanUITheme theme, bool useSecondaryForestTint = false, bool goldOutline = false)
        {
            _background = GetComponent<Image>();
            _background.sprite = theme.GetRoundedSprite();
            _background.type = Image.Type.Sliced;
            _background.color = useSecondaryForestTint ? theme.secondaryBackground : theme.primaryBackground;

            var outline = gameObject.GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
            outline.effectColor = goldOutline ? theme.goldBorder : theme.borderLight;
            outline.effectDistance = new Vector2(1f, -1f);

            var shadow = gameObject.GetComponent<Shadow>() ?? gameObject.AddComponent<Shadow>();
            shadow.effectColor = theme.dropShadow;
            shadow.effectDistance = new Vector2(0f, -4f);

            _group = GetComponent<CanvasGroup>();
            _group.alpha = 1f;
        }

        public void SetVisible(bool visible, float duration = 0.18f)
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (!gameObject.activeInHierarchy && visible) gameObject.SetActive(true);
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);

            if (!gameObject.activeInHierarchy)
            {
                _group.alpha = visible ? 1f : 0f;
                return;
            }

            _fadeRoutine = StartCoroutine(UIAnimator.FadeCanvasGroup(_group, _group.alpha, visible ? 1f : 0f, duration, !visible));
        }
    }
}
