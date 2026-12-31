using UnityEngine;

namespace NepalTrek.Core
{
    /// <summary>
    /// Persistent game state manager holding user settings and active session data.
    /// Designed to expand cleanly with PlayFab profile and Photon Fusion session state in Stage 4.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Player Preferences")]
        [SerializeField] private string playerDisplayName = "Himalayan Trekker";
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private int qualityPresetIndex = 2;

        public string PlayerDisplayName
        {
            get => playerDisplayName;
            set
            {
                playerDisplayName = string.IsNullOrWhiteSpace(value) ? "Himalayan Trekker" : value.Trim();
                PlayerPrefs.SetString("NTA_PlayerName", playerDisplayName);
            }
        }

        public float MouseSensitivity
        {
            get => mouseSensitivity;
            set
            {
                mouseSensitivity = Mathf.Clamp(value, 0.05f, 1.0f);
                PlayerPrefs.SetFloat("NTA_MouseSens", mouseSensitivity);
            }
        }

        public int QualityPresetIndex
        {
            get => qualityPresetIndex;
            set
            {
                qualityPresetIndex = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
                QualitySettings.SetQualityLevel(qualityPresetIndex, true);
                PlayerPrefs.SetInt("NTA_Quality", qualityPresetIndex);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadPreferences();
        }

        private void LoadPreferences()
        {
            playerDisplayName = PlayerPrefs.GetString("NTA_PlayerName", playerDisplayName);
            mouseSensitivity = PlayerPrefs.GetFloat("NTA_MouseSens", mouseSensitivity);
            qualityPresetIndex = PlayerPrefs.GetInt("NTA_Quality", QualitySettings.GetQualityLevel());
        }

        public static GameManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("GameManager");
            return go.AddComponent<GameManager>();
        }
    }
}
