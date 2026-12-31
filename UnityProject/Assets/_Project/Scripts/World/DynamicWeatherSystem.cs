using System;
using UnityEngine;

namespace NepalTrek.World
{
    public enum WeatherState
    {
        Clear,
        MountainFog,
        MonsoonRain,
        AlpineSnow,
        Thunderstorm
    }

    /// <summary>
    /// Dynamic Himalayan weather system controlling fog, rain/snow particle systems, wind, and thunder flashes.
    /// </summary>
    public class DynamicWeatherSystem : MonoBehaviour
    {
        [SerializeField] private WeatherState currentWeather = WeatherState.Clear;
        [SerializeField] private float autoChangeIntervalSeconds = 240f;

        private Transform _followTarget;
        private Light _sunLight;
        private ParticleSystem _rainParticles;
        private ParticleSystem _snowParticles;
        private float _changeTimer;
        private float _lightningTimer;

        public WeatherState CurrentWeather => currentWeather;
        public event Action<WeatherState> OnWeatherChanged;

        public void Initialize(Transform followTarget, Light sunLight)
        {
            _followTarget = followTarget;
            _sunLight = sunLight;
            _rainParticles = CreateWeatherParticles("MonsoonRain", new Color(0.75f, 0.85f, 0.96f, 0.65f), 0.08f, 18f, 450);
            _snowParticles = CreateWeatherParticles("AlpineSnow", new Color(1f, 1f, 1f, 0.85f), 0.16f, 2.8f, 260);
            SetWeather(currentWeather);
        }

        public void CycleWeather()
        {
            int next = ((int)currentWeather + 1) % Enum.GetValues(typeof(WeatherState)).Length;
            SetWeather((WeatherState)next);
        }

        public void SetWeather(WeatherState state)
        {
            currentWeather = state;
            _changeTimer = 0f;

            if (_rainParticles != null)
            {
                if (state == WeatherState.MonsoonRain || state == WeatherState.Thunderstorm) _rainParticles.Play();
                else _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_snowParticles != null)
            {
                if (state == WeatherState.AlpineSnow) _snowParticles.Play();
                else _snowParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            switch (state)
            {
                case WeatherState.Clear: RenderSettings.fogDensity = 0.0020f; break;
                case WeatherState.MountainFog: RenderSettings.fogDensity = 0.0110f; break;
                case WeatherState.MonsoonRain: RenderSettings.fogDensity = 0.0065f; break;
                case WeatherState.AlpineSnow: RenderSettings.fogDensity = 0.0055f; break;
                case WeatherState.Thunderstorm: RenderSettings.fogDensity = 0.0095f; break;
            }

            OnWeatherChanged?.Invoke(state);
        }

        private void Update()
        {
            if (_followTarget != null)
            {
                Vector3 anchor = _followTarget.position + Vector3.up * 22f;
                if (_rainParticles != null) _rainParticles.transform.position = anchor;
                if (_snowParticles != null) _snowParticles.transform.position = anchor;
            }

            _changeTimer += Time.deltaTime;
            if (_changeTimer >= autoChangeIntervalSeconds)
            {
                CycleWeather();
            }

            if (currentWeather == WeatherState.Thunderstorm && _sunLight != null)
            {
                _lightningTimer -= Time.deltaTime;
                if (_lightningTimer <= 0f)
                {
                    _sunLight.intensity = 3.2f;
                    _lightningTimer = UnityEngine.Random.Range(6f, 14f);
                }
                else
                {
                    _sunLight.intensity = Mathf.Lerp(_sunLight.intensity, 0.55f, Time.deltaTime * 8f);
                }
            }
        }

        private ParticleSystem CreateWeatherParticles(string name, Color color, float size, float fallSpeed, float rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.6f;
            main.startSpeed = fallSpeed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1000;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 1f, 45f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (s != null) renderer.sharedMaterial = new Material(s) { color = color };

            ps.Stop();
            return ps;
        }
    }
}
