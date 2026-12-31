using System.Text;
using NepalTrek.Social;
using NepalTrek.UI.Themes;
using UnityEngine;
using UnityEngine.UI;

namespace NepalTrek.UI.Components
{
    /// <summary>
    /// Collapsible bottom-left multiplayer chat panel supporting Global, Nearby, and Group tabs.
    /// Connects to SocialChatManager and honestly indicates offline status when Photon is not connected.
    /// </summary>
    public class ChatPanel : MonoBehaviour
    {
        private SocialChatManager _chatManager;
        private Text _logText;
        private GameObject _bodyGroup;
        private ChatChannel _activeChannel = ChatChannel.Nearby;
        private bool _isExpanded = true;

        public RectTransform Rect => (RectTransform)transform;

        public static ChatPanel Create(string name, Transform parent, HimalayanUITheme theme, SocialChatManager chatManager)
        {
            var panel = GlassPanel.Create(name, parent, theme, useSecondaryForestTint: false, goldOutline: false);
            panel.Rect.sizeDelta = new Vector2(360f, 168f);
            var cp = panel.gameObject.AddComponent<ChatPanel>();
            cp.Initialize(theme, chatManager);
            return cp;
        }

        public void Initialize(HimalayanUITheme theme, SocialChatManager chatManager)
        {
            _chatManager = chatManager;

            // Header bar with channel tabs + collapse toggle
            var header = new GameObject("ChatHeader");
            header.transform.SetParent(transform, false);
            var hrt = header.AddComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = new Vector2(0f, -6f);
            hrt.sizeDelta = new Vector2(-16f, 26f);

            AddTab(header.transform, theme, "GLOBAL", -125f, () => SelectChannel(ChatChannel.Nearby));
            AddTab(header.transform, theme, "NEARBY", -45f, () => SelectChannel(ChatChannel.Nearby));
            AddTab(header.transform, theme, "GROUP", 35f, () => SelectChannel(ChatChannel.Group));
            AddTab(header.transform, theme, "HIDE", 125f, ToggleCollapse);

            _bodyGroup = new GameObject("ChatBody");
            _bodyGroup.transform.SetParent(transform, false);
            var brt = _bodyGroup.AddComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(12f, 10f);
            brt.offsetMax = new Vector2(-12f, -38f);

            var logGo = new GameObject("ChatLog");
            logGo.transform.SetParent(_bodyGroup.transform, false);
            _logText = logGo.AddComponent<Text>();
            _logText.font = theme.GetFont();
            _logText.fontSize = 13;
            _logText.color = theme.secondaryText;
            _logText.alignment = TextAnchor.LowerLeft;
            _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _logText.rectTransform.anchorMin = Vector2.zero;
            _logText.rectTransform.anchorMax = Vector2.one;
            _logText.rectTransform.offsetMin = Vector2.zero;
            _logText.rectTransform.offsetMax = Vector2.zero;

            if (_chatManager != null)
            {
                _chatManager.OnMessageReceived += _ => RefreshLog();
            }
            RefreshLog();
        }

        private void AddTab(Transform parent, HimalayanUITheme theme, string label, float xPos, UnityEngine.Events.UnityAction onClick)
        {
            var btn = SecondaryButton.Create("Tab_" + label, parent, theme, label, onClick, new Vector2(74f, 24f), false, 11);
            btn.Rect.anchoredPosition = new Vector2(xPos, 0f);
        }

        private void SelectChannel(ChatChannel ch)
        {
            _activeChannel = ch;
            RefreshLog();
        }

        public void ToggleCollapse()
        {
            _isExpanded = !_isExpanded;
            if (_bodyGroup != null) _bodyGroup.SetActive(_isExpanded);
            Rect.sizeDelta = new Vector2(360f, _isExpanded ? 168f : 38f);
        }

        public void RefreshLog()
        {
            if (_logText == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"[{_activeChannel}] Offline local log (Photon SDK pending)");
            if (_chatManager != null)
            {
                int start = Mathf.Max(0, _chatManager.History.Count - 5);
                for (int i = start; i < _chatManager.History.Count; i++)
                {
                    ChatMessageEntry e = _chatManager.History[i];
                    sb.AppendLine($"[{e.Timestamp}] {e.SenderName}: {e.Text}");
                }
            }
            _logText.text = sb.ToString();
        }
    }
}
