using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MestreDaObra.Core
{
    /// <summary>Partículas simples em UI (faíscas, poeira, confete).</summary>
    public static class Fx
    {
        public static readonly Color[] Gold = { new Color(1f, .9f, .3f), Color.white };
        public static readonly Color[] Dust = { new Color(.85f, .8f, .7f), new Color(.7f, .65f, .55f) };
        public static readonly Color[] Gray = { new Color(.55f, .55f, .55f), new Color(.35f, .35f, .35f) };
        public static readonly Color[] Confetti =
            { new Color(1f, .85f, .2f), new Color(1f, .35f, .35f), new Color(.35f, .8f, 1f), new Color(.5f, 1f, .5f) };

        private class Particle { public RectTransform rt; public Image img; public Vector2 v; }

        public static void Burst(MonoBehaviour runner, Transform parent, Vector2 pos, Color[] cols,
                                 int count, float speed, float life = 0.7f, float size = 14f, float gravity = 900f)
        {
            var list = new List<Particle>();
            for (int i = 0; i < count; i++)
            {
                var img = UIFactory.Img(parent, "fx", cols[i % cols.Length], pos, Vector2.one * Random.Range(size * .6f, size));
                list.Add(new Particle
                {
                    rt = img.rectTransform, img = img,
                    v = new Vector2(Random.Range(-speed, speed), Random.Range(0f, speed))
                });
            }
            runner.StartCoroutine(Run(list, life, gravity));
        }

        private static IEnumerator Run(List<Particle> ps, float life, float gravity)
        {
            float t = 0f;
            while (t < life)
            {
                t += Time.deltaTime;
                foreach (var p in ps)
                {
                    if (p.rt == null) continue;
                    p.v.y -= gravity * Time.deltaTime;
                    p.rt.anchoredPosition += p.v * Time.deltaTime;
                    var c = p.img.color; c.a = 1f - t / life; p.img.color = c;
                }
                yield return null;
            }
            foreach (var p in ps) if (p.rt != null) Object.Destroy(p.rt.gameObject);
        }
    }
}
