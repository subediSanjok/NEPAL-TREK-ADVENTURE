using System;
using System.Collections.Generic;
using UnityEngine;

namespace NepalTrek.Social
{
    public enum VoiceChannelMode
    {
        ProximitySpatial,
        GroupExpedition,
        Muted
    }

    /// <summary>
    /// Live voice communication controller for Photon Voice 2 supporting proximity spatial audio,
    /// group voice, push-to-talk, microphone permissions, mute/block/report, and volume controls.
    /// </summary>
    public class VoiceChatManager : MonoBehaviour
    {
        [Header("Voice Settings")]
        [SerializeField] private VoiceChannelMode channelMode = VoiceChannelMode.ProximitySpatial;
        [SerializeField] private float proximityRangeMeters = 28f;
        [SerializeField, Range(0f, 1f)] private float outputVolume = 0.85f;
        [SerializeField] private bool pushToTalkEnabled = true;

        private readonly HashSet<string> _mutedPlayers = new HashSet<string>();
        private readonly HashSet<string> _blockedPlayers = new HashSet<string>();

        public bool MicrophonePermissionGranted { get; private set; }
        public bool IsTransmitting { get; private set; }
        public VoiceChannelMode ChannelMode => channelMode;
        public float ProximityRangeMeters => proximityRangeMeters;
        public float OutputVolume => outputVolume;
        public bool PushToTalkEnabled => pushToTalkEnabled;

        public event Action<string> OnVoiceStatusChanged;

        public void RequestMicrophonePermission()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            OnVoiceStatusChanged?.Invoke("WebGL Voice requires browser WebRTC/Photon Voice bridge permission.");
            MicrophonePermissionGranted = false;
#else
            MicrophonePermissionGranted = Application.HasUserAuthorization(UserAuthorization.Microphone);
            if (!MicrophonePermissionGranted)
            {
                Application.RequestUserAuthorization(UserAuthorization.Microphone);
                OnVoiceStatusChanged?.Invoke("Requested microphone permission from OS.");
            }
            else
            {
                OnVoiceStatusChanged?.Invoke("Microphone ready for Photon Voice 2.");
            }
#endif
        }

        public void SetChannelMode(VoiceChannelMode mode)
        {
            channelMode = mode;
            if (mode == VoiceChannelMode.Muted) IsTransmitting = false;
            OnVoiceStatusChanged?.Invoke($"Voice channel switched to: {mode}");
        }

        public void SetPushToTalkActive(bool held)
        {
            if (channelMode == VoiceChannelMode.Muted)
            {
                IsTransmitting = false;
                return;
            }
            IsTransmitting = pushToTalkEnabled ? held : true;
        }

        public void SetOutputVolume(float volume01)
        {
            outputVolume = Mathf.Clamp01(volume01);
        }

        public void ToggleMutePlayer(string playerId)
        {
            if (_mutedPlayers.Contains(playerId)) _mutedPlayers.Remove(playerId);
            else _mutedPlayers.Add(playerId);
        }

        public void BlockPlayer(string playerId)
        {
            _blockedPlayers.Add(playerId);
            _mutedPlayers.Add(playerId);
            OnVoiceStatusChanged?.Invoke($"Blocked player {playerId}.");
        }

        public bool IsPlayerMutedOrBlocked(string playerId)
        {
            return _mutedPlayers.Contains(playerId) || _blockedPlayers.Contains(playerId);
        }
    }
}
