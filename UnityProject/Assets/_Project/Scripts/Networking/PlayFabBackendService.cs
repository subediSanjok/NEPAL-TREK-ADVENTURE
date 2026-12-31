using System;
using UnityEngine;

namespace NepalTrek.Networking
{
    [Serializable]
    public class PlayerProfileData
    {
        public string PlayerId = "local_trekker";
        public string DisplayName = "Himalayan Trekker";
        public int Level = 1;
        public int Xp = 0;
        public int CurrencyNpr = 2500;
    }

    /// <summary>
    /// Modular backend contract supporting PlayFab initially and future PostgreSQL REST/gRPC migration.
    /// </summary>
    public interface IBackendService
    {
        bool IsAuthenticated { get; }
        PlayerProfileData CurrentProfile { get; }
        void SignIn(string customId, Action<bool, string> onComplete);
        void SaveProfile(PlayerProfileData profile, Action<bool> onComplete);
    }

    /// <summary>
    /// PlayFab backend adapter (never hardcodes API keys; reads Title ID from PlayFabSharedSettings).
    /// </summary>
    public class PlayFabBackendService : MonoBehaviour, IBackendService
    {
        public bool IsAuthenticated { get; private set; }
        public PlayerProfileData CurrentProfile { get; private set; } = new PlayerProfileData();

        public void SignIn(string customId, Action<bool, string> onComplete)
        {
#if PLAYFAB_SDK
            var request = new PlayFab.ClientModels.LoginWithCustomIDRequest
            {
                CustomId = string.IsNullOrWhiteSpace(customId) ? SystemInfo.deviceUniqueIdentifier : customId,
                CreateAccount = true
            };
            PlayFab.PlayFabClientAPI.LoginWithCustomID(request,
                result =>
                {
                    IsAuthenticated = true;
                    CurrentProfile.PlayerId = result.PlayFabId;
                    onComplete?.Invoke(true, $"Signed in to PlayFab ({result.PlayFabId}).");
                },
                error =>
                {
                    IsAuthenticated = false;
                    onComplete?.Invoke(false, $"PlayFab login failed: {error.ErrorMessage}");
                });
#else
            IsAuthenticated = false;
            CurrentProfile.PlayerId = "offline_" + SystemInfo.deviceUniqueIdentifier.Substring(0, Mathf.Min(8, SystemInfo.deviceUniqueIdentifier.Length));
            onComplete?.Invoke(false, "PlayFab SDK not installed — using local profile storage. See docs/SDK_SETUP_GUIDE.md.");
#endif
        }

        public void SaveProfile(PlayerProfileData profile, Action<bool> onComplete)
        {
            if (profile == null)
            {
                onComplete?.Invoke(false);
                return;
            }
            CurrentProfile = profile;
            PlayerPrefs.SetString("NTA_LocalProfileJson", JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
            onComplete?.Invoke(true);
        }
    }
}
