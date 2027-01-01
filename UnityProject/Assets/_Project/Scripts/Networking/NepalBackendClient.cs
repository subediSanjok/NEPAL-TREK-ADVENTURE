using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace NepalTrek.Networking
{
    [Serializable]
    public class BackendProfile
    {
        public int level = 1;
        public int xp = 0;
        public int npr_balance = 2500;
        public string last_location = "Kathmandu (Thamel)";
    }

    [Serializable]
    public class BackendUser
    {
        public string id;
        public string email;
        public string username;
    }

    [Serializable]
    public class BackendAuthResponse
    {
        public string token;
        public BackendUser user;
        public BackendProfile profile;
    }

    [Serializable]
    public class BackendRewardResponse
    {
        public BackendProfile profile;
        public int rewardXp;
        public int rewardNpr;
    }

    [Serializable]
    public class BackendErrorBody
    {
        public string code;
        public string message;
    }

    [Serializable]
    public class BackendErrorEnvelope
    {
        public BackendErrorBody error;
    }

    [Serializable]
    public class BackendTripStart
    {
        public string id;
        public string fromPlace;
        public string startedAt;
    }

    [Serializable]
    public class BackendTripResponse
    {
        public BackendTripStart trip;
    }

    [Serializable]
    public class BackendMeResponse
    {
        public BackendProfile profile;
    }

    // ----- Dynamic game config (GET /api/v1/game-config) -----

    [Serializable]
    public class UiThemeConfig
    {
        public string title;
        public string tagline;
        public string playLabel;
        public string accent;
        public string accentText;
        public string panel;
        public string panelBorder;
        public string text;
        public string textMuted;
        public string danger;
        public string success;
        public string fontFamily;
    }

    [Serializable]
    public class MissionConfig
    {
        public string id;
        public string title;
        public int rewardXp;
        public int rewardNpr;
        public float radius;
        public bool requiresMounted;
        public string client;
        /// <summary>Journey phase that unlocks this mission: 'vehicle', 'trek', 'arrival' or 'any'.</summary>
        public string phase;
    }

    [Serializable]
    public class VehicleConfig
    {
        public string id;
        public string label;
        public float maxSpeedKmh;
    }

    [Serializable]
    public class GameConfigCatalog
    {
        public UiThemeConfig ui;
        public MissionConfig[] missions;
        public VehicleConfig[] vehicles;
    }

    [Serializable]
    public class GameConfigEnvelope
    {
        public GameConfigCatalog catalog;
    }

    /// <summary>
    /// Client for the backend/ server (Node + PostgreSQL, the same API the web
    /// game uses). Handles sign up, sign in, token restore, profile reads, trip
    /// rewards and mission claims. Rewards are decided on the server, never here.
    ///
    /// Usage:
    ///   var backend = gameObject.AddComponent&lt;NepalBackendClient&gt;();
    ///   backend.SignIn("you@mail.com", "secret1", (ok, msg) =&gt; Debug.Log(msg));
    ///
    /// On a phone or a second PC, set baseUrl to your PC LAN address
    /// (for example http://192.168.1.20:4000) and start the backend with
    /// CORS_ALLOWED_ORIGINS that includes the game origin.
    /// </summary>
    public class NepalBackendClient : MonoBehaviour
    {
        [Header("Backend URL (backend/ server)")]
        [SerializeField] private string baseUrl = "http://127.0.0.1:4000";

        public BackendProfile Profile { get; private set; } = new BackendProfile();
        public BackendUser User { get; private set; }
        public string Token { get; private set; }
        public bool IsSignedIn => !string.IsNullOrEmpty(Token);

        /// <summary>Fires after a successful sign up, sign in or session restore.</summary>
        public event Action<BackendUser, BackendProfile> OnSignedIn;
        public event Action OnSignedOut;

        private const string TokenKey = "NTA_BackendToken";

        private void Awake()
        {
            // Restore the saved token so the player stays signed in between runs.
            Token = PlayerPrefs.GetString(TokenKey, string.Empty);
            if (IsSignedIn) StartCoroutine(RestoreSessionRoutine(null));
        }

        public void SignUp(string email, string password, string username, Action<bool, string> onComplete)
        {
            string body = "{\"email\":" + JsonString(email) + ",\"password\":" + JsonString(password) +
                          ",\"username\":" + JsonString(username ?? "") + "}";
            StartCoroutine(PostAuthRoutine("/api/v1/auth/signup", body, onComplete));
        }

        public void SignIn(string email, string password, Action<bool, string> onComplete)
        {
            string body = "{\"email\":" + JsonString(email) + ",\"password\":" + JsonString(password) + "}";
            StartCoroutine(PostAuthRoutine("/api/v1/auth/login", body, onComplete));
        }

        public void SignOut(Action<bool, string> onComplete = null)
        {
            if (!IsSignedIn)
            {
                onComplete?.Invoke(true, "Already signed out.");
                return;
            }
            StartCoroutine(LogoutRoutine(onComplete));
        }

        public void RestoreSession(Action<bool, string> onComplete)
        {
            StartCoroutine(RestoreSessionRoutine(onComplete));
        }

        public void RefreshProfile(Action<bool, string> onComplete)
        {
            StartCoroutine(GetMeRoutine(onComplete));
        }

        public void StartTrip(string fromPlace, Action<bool, string, string> onTripStarted)
        {
            string body = "{\"fromPlace\":" + JsonString(fromPlace) + "}";
            StartCoroutine(StartTripRoutine(body, onTripStarted));
        }

        public void CompleteTrip(string tripId, string toPlace, string vehicle, Action<bool, string, BackendRewardResponse> onComplete)
        {
            // client=unity: the server checks the road end (vehicles stop at Nayapul Trailhead).
            string body = "{\"toPlace\":" + JsonString(toPlace) + ",\"vehicle\":" + JsonString(vehicle) + ",\"client\":\"unity\"}";
            StartCoroutine(CompleteTripRoutine(tripId, body, onComplete));
        }

        public void ClaimMission(string missionId, float x, float z, bool mounted, Action<bool, string, BackendRewardResponse> onComplete)
        {
            string body = "{\"missionId\":" + JsonString(missionId) +
                          ",\"evidence\":{\"x\":" + N(x) + ",\"z\":" + N(z) + ",\"mounted\":" + (mounted ? "true" : "false") + "}}";
            StartCoroutine(ClaimMissionRoutine(body, onComplete));
        }

        /// <summary>Reads the dynamic game config (places, missions, rewards, UI theme) as raw JSON.</summary>
        public void FetchGameConfig(Action<bool, string> onComplete)
        {
            StartCoroutine(FetchConfigRoutine(onComplete));
        }

        /// <summary>
        /// Reads the dynamic game config as typed data. Passes client=unity so the
        /// server returns the missions built for the Unity game.
        /// </summary>
        public void FetchGameCatalog(Action<bool, string, GameConfigCatalog> onComplete)
        {
            StartCoroutine(FetchCatalogRoutine(onComplete));
        }

        // ---------- routines ----------

        private IEnumerator PostAuthRoutine(string path, string body, Action<bool, string> onComplete)
        {
            using (UnityWebRequest req = BuildPost(path, body, false))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req));
                    yield break;
                }
                BackendAuthResponse res = JsonUtility.FromJson<BackendAuthResponse>(req.downloadHandler.text);
                if (res == null || string.IsNullOrEmpty(res.token))
                {
                    onComplete?.Invoke(false, "Server did not return a login token.");
                    yield break;
                }
                Token = res.token;
                PlayerPrefs.SetString(TokenKey, Token);
                User = res.user;
                if (res.profile != null) Profile = res.profile;
                onComplete?.Invoke(true, "Signed in as " + (res.user != null ? res.user.username : "Trekker"));
                OnSignedIn?.Invoke(User, Profile);
            }
        }

        private IEnumerator LogoutRoutine(Action<bool, string> onComplete)
        {
            using (UnityWebRequest req = BuildPost("/api/v1/auth/logout", "{}", true))
            {
                yield return req.SendWebRequest();
            }
            Token = string.Empty;
            User = null;
            PlayerPrefs.DeleteKey(TokenKey);
            onComplete?.Invoke(true, "Signed out.");
            OnSignedOut?.Invoke();
        }

        private IEnumerator RestoreSessionRoutine(Action<bool, string> onComplete)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(baseUrl + "/api/v1/auth/session"))
            {
                req.SetRequestHeader("Authorization", "Bearer " + Token);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (req.responseCode == 401)
                    {
                        Token = string.Empty;
                        PlayerPrefs.DeleteKey(TokenKey);
                    }
                    onComplete?.Invoke(false, ReadError(req));
                    yield break;
                }
                BackendAuthResponse res = JsonUtility.FromJson<BackendAuthResponse>(req.downloadHandler.text);
                if (res != null)
                {
                    User = res.user;
                    if (res.profile != null) Profile = res.profile;
                }
                onComplete?.Invoke(true, "Session restored.");
                OnSignedIn?.Invoke(User, Profile);
            }
        }

        private IEnumerator GetMeRoutine(Action<bool, string> onComplete)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(baseUrl + "/api/v1/me"))
            {
                req.SetRequestHeader("Authorization", "Bearer " + Token);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req));
                    yield break;
                }
                BackendMeResponse res = JsonUtility.FromJson<BackendMeResponse>(req.downloadHandler.text);
                if (res != null && res.profile != null) Profile = res.profile;
                onComplete?.Invoke(true, "Profile loaded.");
            }
        }

        private IEnumerator StartTripRoutine(string body, Action<bool, string, string> onComplete)
        {
            using (UnityWebRequest req = BuildPost("/api/v1/trips/start", body, true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req), null);
                    yield break;
                }
                BackendTripResponse res = JsonUtility.FromJson<BackendTripResponse>(req.downloadHandler.text);
                string tripId = res != null && res.trip != null ? res.trip.id : null;
                onComplete?.Invoke(!string.IsNullOrEmpty(tripId), tripId != null ? "Trip started." : "No trip id.", tripId);
            }
        }

        private IEnumerator CompleteTripRoutine(string tripId, string body, Action<bool, string, BackendRewardResponse> onComplete)
        {
            using (UnityWebRequest req = BuildPost("/api/v1/trips/" + UnityWebRequest.EscapeURL(tripId) + "/complete", body, true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req), null);
                    yield break;
                }
                BackendRewardResponse res = JsonUtility.FromJson<BackendRewardResponse>(req.downloadHandler.text);
                if (res != null && res.profile != null) Profile = res.profile;
                onComplete?.Invoke(true, "Trip saved.", res);
            }
        }

        private IEnumerator ClaimMissionRoutine(string body, Action<bool, string, BackendRewardResponse> onComplete)
        {
            using (UnityWebRequest req = BuildPost("/api/v1/missions/claim", body, true))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req), null);
                    yield break;
                }
                BackendRewardResponse res = JsonUtility.FromJson<BackendRewardResponse>(req.downloadHandler.text);
                if (res != null && res.profile != null) Profile = res.profile;
                onComplete?.Invoke(true, "Mission reward saved.", res);
            }
        }

        private IEnumerator FetchConfigRoutine(Action<bool, string> onComplete)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(baseUrl + "/api/v1/game-config"))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req));
                    yield break;
                }
                onComplete?.Invoke(true, req.downloadHandler.text);
            }
        }

        private IEnumerator FetchCatalogRoutine(Action<bool, string, GameConfigCatalog> onComplete)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(baseUrl + "/api/v1/game-config?client=unity"))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    onComplete?.Invoke(false, ReadError(req), null);
                    yield break;
                }
                GameConfigEnvelope env = JsonUtility.FromJson<GameConfigEnvelope>(req.downloadHandler.text);
                GameConfigCatalog catalog = env != null ? env.catalog : null;
                onComplete?.Invoke(catalog != null, catalog != null ? "Game config loaded." : "Server config was empty.", catalog);
            }
        }

        // ---------- helpers ----------

        private UnityWebRequest BuildPost(string path, string json, bool authed)
        {
            var req = new UnityWebRequest(baseUrl.TrimEnd('/') + path, "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (authed && IsSignedIn) req.SetRequestHeader("Authorization", "Bearer " + Token);
            return req;
        }

        private static string ReadError(UnityWebRequest req)
        {
            string text = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            try
            {
                BackendErrorEnvelope env = JsonUtility.FromJson<BackendErrorEnvelope>(text);
                if (env != null && env.error != null && !string.IsNullOrEmpty(env.error.message)) return env.error.message;
            }
            catch
            {
                // Not a JSON error body.
            }
            return string.IsNullOrEmpty(text) ? "Server error (" + req.responseCode + "): is backend/ running?" : text;
        }

        private static string JsonString(string value)
        {
            if (value == null) return "\"\"";
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";
        }

        private static string N(float value)
        {
            return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
