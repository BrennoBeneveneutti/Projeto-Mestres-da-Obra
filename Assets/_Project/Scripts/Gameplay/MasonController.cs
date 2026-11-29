using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MestreDaObra.Core;

namespace MestreDaObra.Gameplay
{
    /// <summary>Pedreiro (UI procedural). Anima a ferramenta a cada toque e troca de ferramenta por etapa.</summary>
    public class MasonController : MonoBehaviour
    {
        private const float RestAngle = -15f;

        private GameManager gm;
        private RectTransform root, arm;
        private Image tool, handle;
        private Vector2 basePos;
        private Coroutine swing;

        private Image P(string n, Color c, Vector2 pos, Vector2 size, Sprite s = null)
            => UIFactory.Img(root, n, c, pos, size, s, UIFactory.Bottom, UIFactory.Bottom);

        public void Bind(GameManager g)
        {
            gm = g;
            root = (RectTransform)transform;
            basePos = root.anchoredPosition;

            var skin = new Color(.95f, .75f, .6f);
            var yellow = new Color(1f, .85f, .1f);
            var pants = new Color(.15f, .2f, .45f);

            P("LegL", pants, new Vector2(-24, 0), new Vector2(40, 100));
            P("LegR", pants, new Vector2(24, 0), new Vector2(40, 100));
            P("BootL", new Color(.23f, .14f, .06f), new Vector2(-26, 0), new Vector2(50, 18));
            P("BootR", new Color(.23f, .14f, .06f), new Vector2(26, 0), new Vector2(50, 18));
            P("Body", new Color(1f, .55f, .1f), new Vector2(0, 85), new Vector2(110, 125));
            P("Belt", new Color(.35f, .22f, .07f), new Vector2(0, 100), new Vector2(110, 14));
            P("Stripe", new Color(1f, .9f, .3f), new Vector2(0, 150), new Vector2(110, 14));
            P("Head", skin, new Vector2(0, 185), new Vector2(70, 70), UIFactory.Circle);
            P("Eye", new Color(.1f, .1f, .1f), new Vector2(14, 218), new Vector2(9, 9), UIFactory.Circle);
            P("Mustache", new Color(.35f, .2f, .08f), new Vector2(8, 198), new Vector2(30, 8));
            P("Helmet", yellow, new Vector2(0, 240), new Vector2(66, 66), UIFactory.Circle);
            P("Brim", yellow, new Vector2(0, 243), new Vector2(94, 12));
            P("HelmetShine", new Color(1, 1, 1, .5f), new Vector2(-14, 280), new Vector2(14, 14), UIFactory.Circle);

            var armImg = UIFactory.Img(root, "Arm", new Color(.85f, .42f, .05f), new Vector2(32, 190),
                                       new Vector2(26, 100), null, UIFactory.Bottom, new Vector2(.5f, 1f));
            arm = armImg.rectTransform;
            arm.localEulerAngles = new Vector3(0, 0, RestAngle);

            UIFactory.Img(arm, "Hand", skin, Vector2.zero, new Vector2(30, 30), UIFactory.Circle, UIFactory.Bottom);
            handle = UIFactory.Img(arm, "Handle", new Color(.4f, .25f, .1f), new Vector2(0, 0), new Vector2(14, 34), null, UIFactory.Bottom);
            tool = UIFactory.Img(arm, "Tool", Color.gray, new Vector2(30, 6), new Vector2(70, 46), null, UIFactory.Bottom);

            gm.OnStateChanged += OnState;
            gm.OnStageHit += OnHit;
            SetTool(GameState.Menu);
        }

        private void OnDestroy()
        {
            if (gm == null) return;
            gm.OnStateChanged -= OnState;
            gm.OnStageHit -= OnHit;
        }

        private void Update()
        {
            root.anchoredPosition = basePos + new Vector2(0, Mathf.Sin(Time.time * 3f) * 3f);
        }

        private void OnState(GameState s) => SetTool(s);

        private void SetTool(GameState s)
        {
            bool show = s == GameState.Argamassa || s == GameState.Tijolos || s == GameState.Reboco;
            tool.gameObject.SetActive(show);
            handle.gameObject.SetActive(show);
            if (!show) return;

            if (s == GameState.Argamassa)       // colher de pedreiro
            { tool.color = new Color(.72f, .72f, .78f); tool.rectTransform.sizeDelta = new Vector2(64, 44); }
            else if (s == GameState.Tijolos)    // tijolo na mão
            { tool.color = new Color(.8f, .28f, .2f); tool.rectTransform.sizeDelta = new Vector2(72, 40); }
            else                                // desempenadeira
            { tool.color = new Color(.85f, .7f, .45f); tool.rectTransform.sizeDelta = new Vector2(110, 24); }
        }

        private void OnHit(GameState s, HitResult r)
        {
            if (swing != null) StopCoroutine(swing);
            swing = StartCoroutine(r == HitResult.Miss ? Stumble() : Swing());
        }

        private IEnumerator Swing()
        {
            float t = 0f, dur = 0.28f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                arm.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(RestAngle, 85f, k));
                yield return null;
            }
            arm.localEulerAngles = new Vector3(0, 0, RestAngle);
        }

        private IEnumerator Stumble()
        {
            float t = 0f, dur = 0.4f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = 1f - t / dur;
                root.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 40f) * 8f * k);
                yield return null;
            }
            root.localEulerAngles = Vector3.zero;
        }
    }
}
