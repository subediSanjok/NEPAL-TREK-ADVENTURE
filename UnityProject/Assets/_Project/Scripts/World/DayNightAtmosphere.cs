using UnityEngine;

namespace NepalTrek.World
{
    /// <summary>
    /// Controls Himalayan sun angle, golden-hour lighting, and mountain atmospheric fog.
    /// </summary>
    public class DayNightAtmosphere : MonoBehaviour
    {
        [Header("Cycle Settings")]
        [SerializeField, Range(0f, 1f)] private float timeOfDay = 0.34f; // Crisp Himalayan morning
        [SerializeField] private float dayLengthSeconds = 900f;
        [SerializeField] private bool advanceTime = true;

        private Light _sunLight;
        private Camera _mainCamera;

        private readonly Color _daySky = new Color(0.50f, 0.74f, 0.96f);
        private readonly Color _dawnSky = new Color(0.95f, 0.62f, 0.38f);
        private readonly Color _nightSky = new Color(0.05f, 0.08f, 0.16f);

        public void Initialize(Light sunLight, Camera mainCamera)
        {
            _sunLight = sunLight;
            _mainCamera = mainCamera;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0022f;
            ApplyLighting();
        }

        private void Update()
        {
            if (advanceTime && dayLengthSeconds > 1f)
            {
                timeOfDay = (timeOfDay + Time.deltaTime / dayLengthSeconds) % 1f;
            }
            ApplyLighting();
        }

        private void ApplyLighting()
        {
            float sunAngle = (timeOfDay - 0.25f) * 360f;
            float daylight = Mathf.Clamp01(Mathf.Sin(timeOfDay * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.65f + 0.55f);
            float duskFactor = Mathf.Clamp01(1f - Mathf.Abs(daylight - 0.38f) * 3.8f);

            Color sky = Color.Lerp(_nightSky, _daySky, daylight);
            sky = Color.Lerp(sky, _dawnSky, duskFactor * 0.55f);

            RenderSettings.fogColor = sky;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.14f, 0.17f, 0.26f), new Color(0.55f, 0.60f, 0.68f), daylight);

            if (_mainCamera != null)
            {
                _mainCamera.clearFlags = CameraClearFlags.SolidColor;
                _mainCamera.backgroundColor = sky;
            }

            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(sunAngle, 38f, 0f);
                _sunLight.intensity = Mathf.Lerp(0.15f, 1.45f, daylight);
                _sunLight.color = Color.Lerp(new Color(1f, 0.78f, 0.56f), new Color(1f, 0.97f, 0.91f), daylight);
            }
        }
    }
}
