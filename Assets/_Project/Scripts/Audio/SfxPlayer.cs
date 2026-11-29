using System.Collections.Generic;
using UnityEngine;
using MestreDaObra.Core;
using MestreDaObra.Gameplay;

namespace MestreDaObra.Audio
{
    /// <summary>Efeitos sonoros gerados proceduralmente (sem arquivos de áudio).</summary>
    public class SfxPlayer : MonoBehaviour
    {
        private AudioSource src;
        private AudioClip perfect, good, miss, done, fail, thud, squelch;
        private GameManager gm;
        private ScoreManager score;

        public void Bind(GameManager g, ScoreManager s)
        {
            gm = g; score = s;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;

            perfect = Clip("perfect", Note(880, 880, .07f), Note(1320, 1320, .15f));
            good    = Clip("good", Note(620, 700, .13f));
            miss    = Clip("miss", Note(200, 80, .3f, true));
            done    = Clip("done", Note(523, 523, .12f), Note(659, 659, .12f), Note(784, 784, .12f), Note(1046, 1046, .3f));
            fail    = Clip("fail", Note(300, 70, .7f, true));
            thud    = Clip("thud", Note(150, 55, .14f, true));
            squelch = Clip("squelch", Note(320, 140, .18f));

            score.OnPointsAwarded += OnPoints;
            gm.OnStageHit += OnStage;
            gm.OnPhaseCompleted += OnDone;
            gm.OnPhaseFailed += OnFail;
        }

        private void OnDestroy()
        {
            if (gm == null) return;
            score.OnPointsAwarded -= OnPoints;
            gm.OnStageHit -= OnStage;
            gm.OnPhaseCompleted -= OnDone;
            gm.OnPhaseFailed -= OnFail;
        }

        private void OnPoints(HitResult r, int d)
        {
            src.PlayOneShot(r == HitResult.Perfect ? perfect : r == HitResult.Good ? good : miss);
#if UNITY_ANDROID || UNITY_IOS
            if (r == HitResult.Miss) Handheld.Vibrate();
#endif
        }
        private void OnDone(int stars) => src.PlayOneShot(done);
        private void OnFail() => src.PlayOneShot(fail);

        private void OnStage(GameState s, HitResult r)
        {
            if (r == HitResult.Miss) return;
            src.PlayOneShot(s == GameState.Tijolos ? thud : squelch, 0.8f);
        }

        private static float[] Note(float f0, float f1, float dur, bool square = false)
        {
            const int rate = 44100;
            int n = (int)(rate * dur);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                ph += 2.0 * Mathf.PI * Mathf.Lerp(f0, f1, t) / rate;
                float w = Mathf.Sin((float)ph);
                if (square) w = Mathf.Sign(w) * 0.6f;
                float env = Mathf.Min(1f, i / (rate * 0.005f)) * (1f - t);
                d[i] = w * env * 0.35f;
            }
            return d;
        }

        private static AudioClip Clip(string name, params float[][] parts)
        {
            var all = new List<float>();
            foreach (var p in parts) all.AddRange(p);
            var c = AudioClip.Create(name, all.Count, 1, 44100, false);
            c.SetData(all.ToArray(), 0);
            return c;
        }
    }
}
