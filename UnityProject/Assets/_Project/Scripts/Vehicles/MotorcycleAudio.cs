using UnityEngine;

namespace NepalTrek.Vehicles
{
    /// <summary>
    /// Procedural single-cylinder thumper motorcycle engine synthesizer using a looping AudioClip
    /// (compatible with Windows, Android, iOS, and WebGL without requiring external WAV files).
    /// </summary>
    public class MotorcycleAudio : MonoBehaviour
    {
        private AudioSource _source;
        private bool _running;

        public void Initialize()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = GenerateThumperLoopClip();
            _source.loop = true;
            _source.spatialBlend = 0.85f;
            _source.volume = 0f;
            _source.pitch = 0.75f;
            _source.Play();
        }

        public void SetEngineRunning(bool running)
        {
            _running = running;
        }

        public void UpdateEngine(float speedRatio01, float throttle01)
        {
            if (_source == null) return;
            float targetVol = _running ? Mathf.Lerp(0.16f, 0.42f, Mathf.Clamp01(throttle01 * 0.6f + speedRatio01 * 0.4f)) : 0f;
            float targetPitch = Mathf.Lerp(0.72f, 2.05f, Mathf.Clamp01(speedRatio01 * 0.75f + throttle01 * 0.35f));
            _source.volume = Mathf.Lerp(_source.volume, targetVol, Time.deltaTime * 6f);
            _source.pitch = Mathf.Lerp(_source.pitch, targetPitch, Time.deltaTime * 5f);
        }

        private static AudioClip GenerateThumperLoopClip()
        {
            const int sampleRate = 22050;
            const int length = sampleRate; // 1 second seamless loop
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float fundamental = Mathf.Sin(2f * Mathf.PI * 48f * t);
                float harmonic2 = Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.45f;
                float harmonic3 = Mathf.Sin(2f * Mathf.PI * 144f * t) * 0.2f;
                float pulse = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                data[i] = Mathf.Clamp((fundamental + harmonic2 + harmonic3) * pulse * 0.4f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("HimalayanThumperEngine", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
