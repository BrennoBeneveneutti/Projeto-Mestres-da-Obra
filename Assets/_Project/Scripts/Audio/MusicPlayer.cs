using UnityEngine;

namespace MestreDaObra.Audio
{
    /// <summary>Música em loop gerada por código (baixo, melodia, bumbo e chimbal). Sem arquivos de áudio.</summary>
    public class MusicPlayer : MonoBehaviour
    {
        private const string Key = "mo_mus";
        private const int Rate = 44100;
        public static bool On { get; private set; } = true;

        public void Bind()
        {
            On = PlayerPrefs.GetInt(Key, 1) == 1;
            AudioListener.volume = On ? 1f : 0f;

            var src = gameObject.AddComponent<AudioSource>();
            src.clip = Build();
            src.loop = true;
            src.volume = 0.45f;
            src.playOnAwake = true;
        }

        public static void Toggle()
        {
            On = !On;
            PlayerPrefs.SetInt(Key, On ? 1 : 0);
            AudioListener.volume = On ? 1f : 0f;
        }

        private static float Freq(int semis) => 261.63f * Mathf.Pow(2f, semis / 12f);

        private static AudioClip Build()
        {
            float eighth = 60f / 104f / 2f;
            const int steps = 32;
            int total = (int)(Rate * eighth * steps);
            var d = new float[total];
            int[] chord = { 0, -3, -5, -7 };
            int[] mel = { 12, 99, 16, 99, 19, 99, 16, 12, 99, 99, 16, 99, 12, 99, 9, 99,
                          14, 99, 17, 99, 21, 99, 17, 14, 99, 99, 19, 99, 16, 99, 12, 99 };
            var rnd = new System.Random(7);

            for (int i = 0; i < steps; i++)
            {
                int s0 = (int)(i * eighth * Rate);
                int ch = chord[(i >> 3) & 3];
                if (i % 4 == 0) AddTone(d, s0, Freq(ch - 12), eighth * 3f, false, 0.3f);
                if (i % 8 == 0) AddKick(d, s0);
                if (mel[i] != 99) AddTone(d, s0, Freq(mel[i]), eighth * 1.6f, true, 0.05f);
                if (i % 2 == 1) AddHat(d, s0, rnd);
            }
            for (int i = 0; i < total; i++) d[i] = Mathf.Clamp(d[i], -0.95f, 0.95f);

            var clip = AudioClip.Create("music", total, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        private static void AddTone(float[] d, int start, float f, float dur, bool square, float vol)
        {
            int n = (int)(dur * Rate);
            for (int k = 0; k < n && start + k < d.Length; k++)
            {
                float t = k / (float)Rate;
                float ph = (f * t) % 1f;
                float w = square ? (ph < 0.5f ? 1f : -1f) : 4f * Mathf.Abs(ph - 0.5f) - 1f;
                d[start + k] += w * (1f - k / (float)n) * vol;
            }
        }

        private static void AddKick(float[] d, int start)
        {
            int n = (int)(0.12f * Rate);
            float ph = 0f;
            for (int k = 0; k < n && start + k < d.Length; k++)
            {
                float t = k / (float)n;
                ph += 2f * Mathf.PI * Mathf.Lerp(120f, 40f, t) / Rate;
                d[start + k] += Mathf.Sin(ph) * (1f - t) * 0.35f;
            }
        }

        private static void AddHat(float[] d, int start, System.Random r)
        {
            int n = (int)(0.04f * Rate);
            for (int k = 0; k < n && start + k < d.Length; k++)
                d[start + k] += ((float)r.NextDouble() * 2f - 1f) * (1f - k / (float)n) * 0.07f;
        }
    }
}
