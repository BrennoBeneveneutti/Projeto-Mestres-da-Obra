using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MestreDaObra.Core;

namespace MestreDaObra.Gameplay
{
    /// <summary>
    /// Constrói a parede visualmente: argamassa sobe, tijolos caem, reboco cobre.
    /// Fica no mesmo GameObject da área da parede (RectTransform com anchors no centro).
    /// </summary>
    public class WallBuilder : MonoBehaviour
    {
        private const int Columns = 4;
        private const float Gap = 6f, Pad = 10f;

        private GameManager gm;
        private RectTransform area, bricksRoot, crackRoot;
        private Image mortar, plaster;
        private float W, H, bw, bh, usableW;
        private int rows;
        private float mortarH, targetMortarH, plasterA, targetPlasterA;
        private HitResult lastHit;
        private Vector2 basePos;

        public void Bind(GameManager g)
        {
            gm = g;
            area = (RectTransform)transform;
            W = area.sizeDelta.x; H = area.sizeDelta.y;
            basePos = area.anchoredPosition;

            mortar = UIFactory.Img(transform, "Mortar", new Color(.62f, .60f, .55f), Vector2.zero,
                                   new Vector2(W, 0), null, UIFactory.Bottom, UIFactory.Bottom);
            bricksRoot = UIFactory.Rect(transform, "Bricks", Vector2.zero, new Vector2(W, H));
            crackRoot = UIFactory.Rect(transform, "Cracks", Vector2.zero, new Vector2(W, H));
            plaster = UIFactory.Img(transform, "Plaster", new Color(.92f, .87f, .76f, 0f), Vector2.zero, new Vector2(W, H));

            gm.OnStateChanged += OnState;
            gm.OnProgressChanged += OnProgress;
            gm.OnStageHit += OnHit;
            gm.OnBrickPlaced += OnBrick;
        }

        private void OnDestroy()
        {
            if (gm == null) return;
            gm.OnStateChanged -= OnState;
            gm.OnProgressChanged -= OnProgress;
            gm.OnStageHit -= OnHit;
            gm.OnBrickPlaced -= OnBrick;
        }

        private void Update()
        {
            mortarH = Mathf.MoveTowards(mortarH, targetMortarH, H * 2f * Time.deltaTime);
            mortar.rectTransform.sizeDelta = new Vector2(W, mortarH);
            plasterA = Mathf.MoveTowards(plasterA, targetPlasterA, 1.5f * Time.deltaTime);
            var c = plaster.color; c.a = plasterA; plaster.color = c;
        }

        private void OnState(GameState s)
        {
            if (s == GameState.Menu || s == GameState.Preparacao) ResetWall();
            else if (s == GameState.Tijolos) SetupSlots(gm.RequiredHits);
        }

        private void OnProgress(GameState s, int cur, int total)
        {
            if (total <= 0) return;
            if (s == GameState.Argamassa) targetMortarH = H * cur / total;
            else if (s == GameState.Reboco) targetPlasterA = 0.92f * cur / total;
        }

        private void OnHit(GameState s, HitResult r)
        {
            lastHit = r;
            if (r == HitResult.Miss)
            {
                StartCoroutine(Shake());
                AddCrack();   // redução de qualidade da parede
            }
        }

        private void OnBrick(int index) => PlaceBrick(index, lastHit);

        // ---------- layout ----------
        private void ResetWall()
        {
            StopAllCoroutines();
            area.anchoredPosition = basePos;
            foreach (Transform t in bricksRoot) Destroy(t.gameObject);
            foreach (Transform t in crackRoot) Destroy(t.gameObject);
            mortarH = targetMortarH = 0f;
            plasterA = targetPlasterA = 0f;
        }

        private void SetupSlots(int total)
        {
            rows = Mathf.CeilToInt(total / (float)Columns);
            usableW = W - 2 * Pad;
            bw = (usableW - (Columns - 1) * Gap) / (Columns + 0.5f);
            bh = Mathf.Min(100f, (H - 2 * Pad - (rows - 1) * Gap) / rows);
            for (int i = 0; i < total; i++)
                UIFactory.Img(bricksRoot, "Ghost" + i, new Color(1, 1, 1, .12f), SlotPos(i), new Vector2(bw, bh));
        }

        private Vector2 SlotPos(int i)
        {
            int r = i / Columns, c = i % Columns;
            float x = -usableW / 2f + bw / 2f + c * (bw + Gap) + (r % 2 == 1 ? bw / 2f : 0f);
            float y = -H / 2f + Pad + bh / 2f + r * (bh + Gap);
            return new Vector2(x, y);
        }

        private void PlaceBrick(int index, HitResult result)
        {
            Vector2 pos = SlotPos(index);
            float v = Random.Range(0f, .08f);
            var outer = UIFactory.Img(bricksRoot, "Brick" + index, new Color(.45f, .15f, .1f), pos, new Vector2(bw, bh));
            UIFactory.Img(outer.transform, "Face", new Color(.78f + v, .30f + v, .20f), Vector2.zero, new Vector2(bw - 8, bh - 8));
            UIFactory.Img(outer.transform, "Shine", new Color(1, 1, 1, .25f), new Vector2(0, (bh - 8) / 2f - 3f), new Vector2(bw - 8, 5));

            float offX = 0f, rot = 0f;
            if (result == HitResult.Good) { offX = Random.Range(-10f, 10f); rot = Random.Range(-2.5f, 2.5f); }
            StartCoroutine(Drop(outer.rectTransform, pos + new Vector2(offX, 0), rot, result == HitResult.Perfect));
        }

        private IEnumerator Drop(RectTransform rt, Vector2 target, float rot, bool glow)
        {
            Vector2 start = target + Vector2.up * 140f;
            float t = 0f;
            while (t < 0.18f)
            {
                if (rt == null) yield break;
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.18f);
                rt.anchoredPosition = Vector2.Lerp(start, target, k * k);
                yield return null;
            }
            if (rt == null) yield break;
            rt.anchoredPosition = target;
            rt.localEulerAngles = new Vector3(0, 0, rot);
            Fx.Burst(this, bricksRoot, target + Vector2.down * bh * .5f, glow ? Fx.Gold : Fx.Dust, glow ? 14 : 7, 260f, .6f, 12f);
            if (glow) StartCoroutine(Glow(target));
        }

        private IEnumerator Glow(Vector2 pos)
        {
            var g = UIFactory.Img(bricksRoot, "Glow", new Color(1f, .9f, .3f, .9f), pos, new Vector2(bw, bh));
            float t = 0f;
            while (t < 0.45f && g != null)
            {
                t += Time.deltaTime;
                float k = t / 0.45f;
                g.rectTransform.sizeDelta = new Vector2(bw, bh) * (1f + 0.35f * k);
                var c = g.color; c.a = 0.9f * (1f - k); g.color = c;
                yield return null;
            }
            if (g != null) Destroy(g.gameObject);
        }

        private void AddCrack()
        {
            Vector2 p = new Vector2(Random.Range(-W * .4f, W * .4f), Random.Range(-H * .3f, H * .3f));
            Color c = new Color(.15f, .1f, .08f, .9f);
            float[] ang = { 15f, -20f, 18f };
            for (int i = 0; i < 3; i++)
            {
                var seg = UIFactory.Img(crackRoot, "Crack", c, p, new Vector2(5, 40));
                seg.rectTransform.localEulerAngles = new Vector3(0, 0, ang[i]);
                float rad = ang[i] * Mathf.Deg2Rad;
                p += new Vector2(-Mathf.Sin(rad) * 36f, -Mathf.Cos(rad) * 36f);
            }
        }

        private IEnumerator Shake()
        {
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                float k = 1f - t / 0.3f;
                area.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * 16f * k, 0);
                yield return null;
            }
            area.anchoredPosition = basePos;
        }
    }
}
