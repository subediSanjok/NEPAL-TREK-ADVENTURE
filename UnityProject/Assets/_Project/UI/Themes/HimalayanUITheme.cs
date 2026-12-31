using UnityEngine;

namespace NepalTrek.UI.Themes
{
    /// <summary>
    /// Master AAA visual identity for Nepal Trek Adventure.
    /// Shared across Main Menu, Gameplay HUD, and all future screens.
    /// </summary>
    [CreateAssetMenu(fileName = "HimalayanUITheme", menuName = "Nepal Trek/UI/Himalayan UI Theme", order = 0)]
    public class HimalayanUITheme : ScriptableObject
    {
        [Header("Exact Brand Color Palette")]
        public Color primaryBackground = new Color32(0x10, 0x17, 0x13, 0xDC);   // Deep charcoal #101713 (translucent glass)
        public Color secondaryBackground = new Color32(0x17, 0x24, 0x1F, 0xE6); // Dark forest #17241F
        public Color primaryAccent = new Color32(0xE5, 0xB4, 0x4B, 0xFF);       // Himalayan gold #E5B44B
        public Color secondaryAccent = new Color32(0x55, 0x7B, 0x5C, 0xFF);     // Forest green #557B5C
        public Color nepalRedAccent = new Color32(0xB5, 0x2C, 0x36, 0xFF);      // Deep red #B52C36
        public Color primaryText = new Color32(0xFF, 0xFF, 0xFF, 0xFF);         // White #FFFFFF
        public Color secondaryText = new Color32(0xB8, 0xC0, 0xBC, 0xFF);       // Muted gray #B8C0BC

        [Header("Borders, Shadows & Vitals")]
        public Color borderLight = new Color(1f, 1f, 1f, 0.14f);
        public Color goldBorder = new Color(0.90f, 0.71f, 0.29f, 0.55f);
        public Color dropShadow = new Color(0f, 0f, 0f, 0.62f);
        public Color healthBar = new Color32(0xB5, 0x2C, 0x36, 0xFF);
        public Color staminaBar = new Color32(0x55, 0x9E, 0x60, 0xFF);
        public Color hydrationBar = new Color32(0x3D, 0x9B, 0xD6, 0xFF);
        public Color energyBar = new Color32(0xE5, 0xB4, 0x4B, 0xFF);

        [Header("Typography & Spacing")]
        public int cornerRadiusPx = 12;
        public float panelPadding = 16f;
        public float itemSpacing = 10f;
        public float transitionDuration = 0.18f;

        private Sprite _roundedSprite;
        private Sprite _circleSprite;

        public static HimalayanUITheme CreateDefault() => CreateInstance<HimalayanUITheme>();

        public Sprite GetRoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;
            _roundedSprite = GenerateRoundedRect(64, 64, cornerRadiusPx);
            return _roundedSprite;
        }

        public Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            _circleSprite = GenerateCircle(128);
            return _circleSprite;
        }

        public Font GetFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        private static Sprite GenerateRoundedRect(int w, int h, int radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            int r = Mathf.Clamp(radius, 2, Mathf.Min(w, h) / 2 - 1);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x < r ? (r - x) : (x >= w - r ? (x - (w - r - 1)) : 0f);
                    float dy = y < r ? (r - y) : (y >= h - r ? (y - (h - r - 1)) : 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= r ? 1f : Mathf.Clamp01(1f - (d - r))));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite GenerateCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = size * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 1f)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
