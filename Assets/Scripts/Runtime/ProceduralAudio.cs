using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Procedurally synthesised sound effects (no audio files in the project).</summary>
    public static class AudioBank
    {
        public const int SampleRate = 44100;

        private static AudioClip _engine, _skid, _wind, _crowd, _impact, _beepLow, _beepHigh, _click;

        public static AudioClip Engine { get { if (_engine == null) _engine = BuildEngine(); return _engine; } }
        public static AudioClip Skid { get { if (_skid == null) _skid = BuildSkid(); return _skid; } }
        public static AudioClip Wind { get { if (_wind == null) _wind = BuildWind(); return _wind; } }
        public static AudioClip Crowd { get { if (_crowd == null) _crowd = BuildCrowd(); return _crowd; } }
        public static AudioClip Impact { get { if (_impact == null) _impact = BuildImpact(); return _impact; } }
        public static AudioClip BeepLow { get { if (_beepLow == null) _beepLow = BuildBeep(660f, 0.16f); return _beepLow; } }
        public static AudioClip BeepHigh { get { if (_beepHigh == null) _beepHigh = BuildBeep(1320f, 0.32f); return _beepHigh; } }
        public static AudioClip Click { get { if (_click == null) _click = BuildClick(); return _click; } }

        public static void Preload()
        {
            AudioClip a = Engine; a = Skid; a = Wind; a = Crowd; a = Impact; a = BeepLow; a = BeepHigh; a = Click;
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < data.Length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
        }

        private static AudioClip BuildEngine()
        {
            const float seconds = 1f;
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            var rng = new System.Random(99);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float phase = (t * 70f) % 1f;
                float saw = phase * 2f - 1f;
                float s = saw * 0.45f;
                s += Mathf.Sin(2f * Mathf.PI * t * 140f) * 0.22f;
                s += Mathf.Sin(2f * Mathf.PI * t * 210f) * 0.12f;
                s += Mathf.Sin(2f * Mathf.PI * t * 560f) * 0.05f;
                s += Mathf.Sin(2f * Mathf.PI * t * 8f) * 0.10f;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.03f;
                data[i] = Mathf.Clamp(s + grit, -1f, 1f);
            }
            Normalize(data, 0.55f);
            return Make("EngineLoop", data);
        }

        private static AudioClip BuildSkid()
        {
            const float seconds = 1f;
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            var rng = new System.Random(412);
            float[] freq = new float[48];
            float[] phase = new float[48];
            float[] amp = new float[48];
            for (int k = 0; k < freq.Length; k++)
            {
                freq[k] = 300f + k * 47f + (float)rng.NextDouble() * 30f;
                freq[k] = Mathf.Round(freq[k]);
                phase[k] = (float)rng.NextDouble() * Mathf.PI * 2f;
                amp[k] = 0.5f + 0.5f * Mathf.Sin(k * 1.7f);
            }
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                for (int k = 0; k < freq.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * t * freq[k] + phase[k]) * amp[k];
                s *= 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t * 13f);
                data[i] = s;
            }
            Normalize(data, 0.5f);
            return Make("SkidLoop", data);
        }

        private static AudioClip BuildWind()
        {
            const float seconds = 2f;
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            var rng = new System.Random(5150);
            float[] freq = new float[26];
            float[] phase = new float[26];
            float[] amp = new float[26];
            for (int k = 0; k < freq.Length; k++)
            {
                freq[k] = Mathf.Round(1f + k * 3.1f + (float)rng.NextDouble() * 1.7f);
                phase[k] = (float)rng.NextDouble() * Mathf.PI * 2f;
                amp[k] = 1f / (1f + k * 0.35f);
            }
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                for (int k = 0; k < freq.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * t * freq[k] + phase[k]) * amp[k];
                s *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t * 0.5f);
                data[i] = s;
            }
            Normalize(data, 0.4f);
            return Make("WindLoop", data);
        }

        private static AudioClip BuildCrowd()
        {
            const float seconds = 2f;
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            var rng = new System.Random(881);
            float[] freq = new float[30];
            float[] phase = new float[30];
            float[] amp = new float[30];
            for (int k = 0; k < freq.Length; k++)
            {
                freq[k] = Mathf.Round(80f + k * 61f + (float)rng.NextDouble() * 20f);
                phase[k] = (float)rng.NextDouble() * Mathf.PI * 2f;
                amp[k] = 1f / (1f + k * 0.2f);
            }
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                for (int k = 0; k < freq.Length; k++)
                {
                    float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t * (0.5f + k * 0.03f) + phase[k]);
                    s += Mathf.Sin(2f * Mathf.PI * t * freq[k] + phase[k]) * amp[k] * swell;
                }
                data[i] = s;
            }
            Normalize(data, 0.32f);
            return Make("CrowdLoop", data);
        }

        private static AudioClip BuildImpact()
        {
            const float seconds = 0.5f;
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            var rng = new System.Random(2024);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 10f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 5f);
                data[i] = noise * env * 0.8f + thump * 0.6f;
            }
            Normalize(data, 0.9f);
            return Make("Impact", data);
        }

        private static AudioClip BuildBeep(float hz, float seconds)
        {
            int len = (int)(SampleRate * seconds);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((seconds - t) / 0.08f);
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * env * 0.6f;
            }
            return Make("Beep", data);
        }

        private static AudioClip BuildClick()
        {
            int len = (int)(SampleRate * 0.05f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 60f) * 0.5f;
            }
            return Make("Click", data);
        }
    }
}
