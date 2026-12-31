using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.Social
{
    public enum ChatChannel
    {
        Nearby,
        Group,
        Private
    }

    [Serializable]
    public struct ChatMessageEntry
    {
        public ChatChannel Channel;
        public string SenderName;
        public string Text;
        public string Timestamp;
    }

    /// <summary>
    /// Manages Nearby chat, Group chat, Private messaging, Friends list, and player moderation (mute/block/report).
    /// </summary>
    public class SocialChatManager : MonoBehaviour
    {
        private readonly List<ChatMessageEntry> _history = new List<ChatMessageEntry>();
        private readonly HashSet<string> _friends = new HashSet<string>();
        private readonly HashSet<string> _pendingRequests = new HashSet<string>();
        private readonly HashSet<string> _blockedUsers = new HashSet<string>();

        public IReadOnlyList<ChatMessageEntry> History => _history;
        public IReadOnlyCollection<string> Friends => _friends;
        public IReadOnlyCollection<string> PendingRequests => _pendingRequests;

        public event Action<ChatMessageEntry> OnMessageReceived;
        public event Action<string> OnSocialNotification;

        public void SendChatMessage(ChatChannel channel, string senderName, string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return;
            string clean = rawText.Trim();
            if (clean.Length > 200) clean = clean.Substring(0, 200);

            var entry = new ChatMessageEntry
            {
                Channel = channel,
                SenderName = senderName,
                Text = clean,
                Timestamp = DateTime.Now.ToString("HH:mm")
            };

            ReceiveMessage(entry);
        }

        public void ReceiveMessage(ChatMessageEntry entry)
        {
            if (_blockedUsers.Contains(entry.SenderName)) return;
            _history.Add(entry);
            if (_history.Count > 50) _history.RemoveAt(0);
            OnMessageReceived?.Invoke(entry);
        }

        public void SendFriendRequest(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName) || _friends.Contains(playerName)) return;
            _pendingRequests.Add(playerName);
            OnSocialNotification?.Invoke($"Friend request sent to {playerName}.");
        }

        public void AcceptFriendRequest(string playerName)
        {
            _pendingRequests.Remove(playerName);
            _friends.Add(playerName);
            OnSocialNotification?.Invoke($"{playerName} added to your Friends list.");
        }

        public void ReportPlayer(string playerName, string reason)
        {
            _blockedUsers.Add(playerName);
            OnSocialNotification?.Invoke($"Reported and blocked {playerName} ({reason}).");
        }
    }
}
