using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Procedural Web/PC/Mobile audio synthesizer using AudioClip.Create (zero external wav/mp3 needed):
    /// engine hum, dual-tone HRTC air horn, rain loop, cannon boom, and crash bonk.
    /// </summary>
    public class SimpleAudioFeedback : MonoBehaviour
    {
        private AudioSource _engineSrc;
        private AudioSource _sfxSrc;
        private AudioSource _rainSrc;
        private AudioClip _hornClip;
        private AudioClip _bonkClip;
        private AudioClip _boomClip;

        private void Awake()
        {
            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.loop = true;
            _engineSrc.volume = 0.12f;
            _engineSrc.clip = BuildToneClip("EngineHum", 0.5f, (t) =>
                Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 116f * t) * 0.25f);
            _engineSrc.Play();

            _rainSrc = gameObject.AddComponent<AudioSource>();
            _rainSrc.loop = true;
            _rainSrc.volume = 0f;
            _rainSrc.clip = BuildNoiseClip("RainLoop", 1.2f);
            _rainSrc.Play();

            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.volume = 0.5f;

            _hornClip = BuildToneClip("HRTCHorn", 0.55f, (t) =>
            {
                float env = t < 0.23f ? 1f : (t < 0.29f ? 0.15f : 1f);
                return (Mathf.Sin(2f * Mathf.PI * 262f * t) + Mathf.Sin(2f * Mathf.PI * 330f * t)) * 0.3f * env;
            });

            _bonkClip = BuildToneClip("CrashBonk", 0.28f, (t) =>
            {
                float freq = Mathf.Lerp(390f, 125f, t / 0.28f);
                float env = Mathf.Clamp01(1f - t / 0.28f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f * env;
            });

            _boomClip = BuildToneClip("CannonBoom", 0.45f, (t) =>
            {
                float env = Mathf.Exp(-t * 8f);
                float freq = Mathf.Lerp(130f, 38f, t / 0.45f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * 0.85f * env;
            });
        }

        public void UpdateEngine(float normSpeed, float throttle, bool inTunnel)
        {
            if (_engineSrc == null) return;
            _engineSrc.pitch = Mathf.Lerp(0.75f, 2.05f, normSpeed) + throttle * 0.18f;
            _engineSrc.volume = (0.10f + normSpeed * 0.10f) * (inTunnel ? 1.4f : 1.0f);
        }

        public void SetRainActive(bool active)
        {
            if (_rainSrc != null) _rainSrc.volume = active ? 0.20f : 0f;
        }

        public void PlayHorn() => _sfxSrc?.PlayOneShot(_hornClip);
        public void PlayCrashBonk() => _sfxSrc?.PlayOneShot(_bonkClip);
        public void PlayCannonBoom() => _sfxSrc?.PlayOneShot(_boomClip);

        private static AudioClip BuildToneClip(string name, float durationSec, System.Func<float, float> sampleFn)
        {
            int sr = 22050;
            int count = Mathf.CeilToInt(sr * durationSec);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
                data[i] = Mathf.Clamp(sampleFn((float)i / sr), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNoiseClip(string name, float durationSec)
        {
            int sr = 22050;
            int count = Mathf.CeilToInt(sr * durationSec);
            float[] data = new float[count];
            var rng = new System.Random(77);
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.85f + w * 0.15f; // soft lowpass rain sound
                data[i] = prev * 1.4f;
            }
            var clip = AudioClip.Create(name, count, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
