using UnityEngine;

namespace NepalTrek.UI.DesignSystem
{
    /// <summary>
    /// Centralized visual token palette for Nepal Trek Adventure's UI Design System.
    /// Dark mountain-glass panels, clean white typography, and warm Himalayan gold highlights.
    /// </summary>
    [CreateAssetMenu(fileName = "AdventureUITheme", menuName = "Nepal Trek/UI/Adventure UI Theme", order = 1)]
    public class AdventureUITheme : ScriptableObject
    {
        [Header("Surface & Glass Colors")]
        public Color panelDarkGlass = new Color(0.055f, 0.082f, 0.125f, 0.84f);
        public Color panelHeaderGlass = new Color(0.08f, 0.12f, 0.18f, 0.92f);
        public Color panelBorderSubtle = new Color(1f, 1f, 1f, 0.14f);
        public Color shadowColor = new Color(0f, 0f, 0f, 0.55f);

        [Header("Himalayan Accent Colors")]
        public Color goldHighlight = new Color(0.95f, 0.72f, 0.24f, 1f);
        public Color warmAmberAction = new Color(0.86f, 0.38f, 0.18f, 1f);
        public Color buttonSlate = new Color(0.12f, 0.18f, 0.27f, 0.92f);
        public Color buttonHover = new Color(0.18f, 0.26f, 0.38f, 0.96f);
        public Color buttonDanger = new Color(0.45f, 0.16f, 0.16f, 0.92f);

        [Header("Vital & Status Colors")]
        public Color healthColor = new Color(0.88f, 0.28f, 0.26f, 1f);
        public Color staminaColor = new Color(0.36f, 0.82f, 0.44f, 1f);
        public Color hydrationColor = new Color(0.28f, 0.70f, 0.96f, 1f);
        public Color energyColor = new Color(0.96f, 0.66f, 0.22f, 1f);

        [Header("Typography")]
        public Color textPrimary = new Color(0.97f, 0.97f, 0.96f, 1f);
        public Color textSecondary = new Color(0.75f, 0.81f, 0.88f, 1f);
        public Color textGold = new Color(0.98f, 0.80f, 0.36f, 1f);

        [Header("Layout & Spacing")]
        public float panelPadding = 18f;
        public float elementSpacing = 10f;
        public int cornerRadiusPx = 14;

        private Sprite _roundedSprite;

        public Sprite GetRoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;
            _roundedSprite = CreateRoundedRectSprite(64, 64, cornerRadiusPx);
            return _roundedSprite;
        }

        public static AdventureUITheme CreateRuntimeDefault()
        {
            return CreateInstance<AdventureUITheme>();
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "UI_RoundedRect",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            int r = Mathf.Clamp(radius, 2, Mathf.Min(width, height) / 2 - 1);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = x < r ? (r - x) : (x >= width - r ? (x - (width - r - 1)) : 0f);
                    float dy = y < r ? (r - y) : (y >= height - r ? (y - (height - r - 1)) : 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = dist <= r ? 1f : Mathf.Clamp01(1f - (dist - r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            var border = new Vector4(r, r, r, r);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
