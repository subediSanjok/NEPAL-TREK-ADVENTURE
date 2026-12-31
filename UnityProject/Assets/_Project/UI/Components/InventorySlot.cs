using NepalTrek.UI.Animations;
using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Reusable quick-inventory slot showing hotkey index, item label, quantity badge,
    /// and Himalayan gold selection highlight.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public class InventorySlot : MonoBehaviour
    {
        private HimalayanUITheme _theme;
        private Outline _outline;
        private Text _nameText;
        private Text _qtyText;

        public RectTransform Rect => (RectTransform)transform;

        public static InventorySlot Create(string name, Transform parent, HimalayanUITheme theme, int slotNumber, string itemLabel, UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var slot = go.AddComponent<InventorySlot>();
            slot.Initialize(theme, slotNumber, itemLabel, onClick);
            return slot;
        }

        public void Initialize(HimalayanUITheme theme, int slotNumber, string itemLabel, UnityAction onClick)
        {
            _theme = theme;
            var img = GetComponent<Image>();
            img.sprite = theme.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = theme.secondaryBackground;

            _outline = gameObject.AddComponent<Outline>();
            _outline.effectColor = theme.borderLight;
            _outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                if (gameObject.activeInHierarchy) StartCoroutine(UIAnimator.ScalePunch(transform, 1.08f, 0.14f));
                onClick?.Invoke();
            });

            Rect.sizeDelta = new Vector2(88f, 68f);

            // Slot number top-left
            var numGo = new GameObject("KeyNum");
            numGo.transform.SetParent(transform, false);
            var numTxt = numGo.AddComponent<Text>();
            numTxt.text = slotNumber.ToString();
            numTxt.font = theme.GetFont();
            numTxt.fontSize = 11;
            numTxt.fontStyle = FontStyle.Bold;
            numTxt.color = theme.primaryAccent;
            numTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            numTxt.rectTransform.anchorMax = new Vector2(0f, 1f);
            numTxt.rectTransform.pivot = new Vector2(0f, 1f);
            numTxt.rectTransform.anchoredPosition = new Vector2(6f, -4f);
            numTxt.rectTransform.sizeDelta = new Vector2(20f, 16f);

            // Item name center
            var lblGo = new GameObject("ItemName");
            lblGo.transform.SetParent(transform, false);
            _nameText = lblGo.AddComponent<Text>();
            _nameText.text = itemLabel;
            _nameText.font = theme.GetFont();
            _nameText.fontSize = 13;
            _nameText.fontStyle = FontStyle.Bold;
            _nameText.color = theme.primaryText;
            _nameText.alignment = TextAnchor.MiddleCenter;
            _nameText.rectTransform.anchorMin = Vector2.zero;
            _nameText.rectTransform.anchorMax = Vector2.one;
            _nameText.rectTransform.offsetMin = new Vector2(4f, 14f);
            _nameText.rectTransform.offsetMax = new Vector2(-4f, -12f);

            // Quantity bottom-right
            var qtyGo = new GameObject("Qty");
            qtyGo.transform.SetParent(transform, false);
            _qtyText = qtyGo.AddComponent<Text>();
            _qtyText.font = theme.GetFont();
            _qtyText.fontSize = 12;
            _qtyText.fontStyle = FontStyle.Bold;
            _qtyText.color = theme.secondaryText;
            _qtyText.alignment = TextAnchor.LowerRight;
            _qtyText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _qtyText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _qtyText.rectTransform.pivot = new Vector2(1f, 0f);
            _qtyText.rectTransform.anchoredPosition = new Vector2(-6f, 4f);
            _qtyText.rectTransform.sizeDelta = new Vector2(44f, 18f);
        }

        public void SetQuantity(int qty, bool selected = false)
        {
            if (_qtyText != null) _qtyText.text = qty >= 0 ? $"x{qty}" : "";
            if (_outline != null && _theme != null)
                _outline.effectColor = selected ? _theme.primaryAccent : _theme.borderLight;
        }
    }
}
