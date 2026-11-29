using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MestreDaObra.Audio;
using MestreDaObra.Core;
using MestreDaObra.Gameplay;

namespace MestreDaObra.UI
{
    /// <summary>HUD + telas: Título, Créditos, Preparação, Game Over e Resultado.</summary>
    public class HUDController : MonoBehaviour
    {
        private GameManager gm;
        private ScoreManager score;
        private GameObject hudGroup, menuPanel, creditsPanel, preparePanel, failBanner, gameOverPanel, resultPanel;
        private Text stageText, scoreText, comboText, progressText, hintText;
        private Text menuLevel, menuBest, soundLabel, resultScore, resultInfo, goScore, goBest;
        private Image[] lives, brims, stars;
        private Image flash;
        private RectTransform logo, scoreRt;
        private RectTransform[] prepIcons = new RectTransform[3];
        private float prepStart, punch;
        private readonly List<Text> pulsing = new List<Text>();

        private static readonly Color Gold = new Color(1f, .85f, .2f);
        private static readonly Color Green = new Color(.18f, .66f, .31f);
        private static readonly Color Blue = new Color(.18f, .5f, .82f);
        private static readonly Color Orange = new Color(.85f, .54f, .12f);

        public void Bind(GameManager g, ScoreManager s)
        {
            gm = g; score = s;
            BuildHud();
            flash = UIFactory.Stretch(transform, "Flash").gameObject.AddComponent<Image>();
            flash.sprite = UIFactory.White; flash.color = new Color(1, 0, 0, 0); flash.raycastTarget = false;
            BuildMenu(); BuildCredits(); BuildPrepare(); BuildFailBanner(); BuildGameOver(); BuildResult();

            gm.OnStateChanged += OnState;
            gm.OnLivesChanged += OnLives;
            gm.OnProgressChanged += OnProgress;
            gm.OnPhaseFailed += OnFail;
            gm.OnPhaseCompleted += OnComplete;
            score.OnScoreChanged += OnScore;
            score.OnComboChanged += OnCombo;
            score.OnPointsAwarded += OnPoints;
            OnState(GameState.Menu);
        }

        private void OnDestroy()
        {
            if (gm == null) return;
            gm.OnStateChanged -= OnState;
            gm.OnLivesChanged -= OnLives;
            gm.OnProgressChanged -= OnProgress;
            gm.OnPhaseFailed -= OnFail;
            gm.OnPhaseCompleted -= OnComplete;
            score.OnScoreChanged -= OnScore;
            score.OnComboChanged -= OnCombo;
            score.OnPointsAwarded -= OnPoints;
        }

        // ================= construção =================
        private GameObject Panel(string name, Color c)
        {
            var rt = UIFactory.Stretch(transform, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UIFactory.White; img.color = c; img.raycastTarget = false;
            return rt.gameObject;
        }

        private Text L(Transform p, string text, int size, Color c, float y, float w = 1000f, float h = 110f)
            => UIFactory.Label(p, "T", text, size, c, new Vector2(0, y), new Vector2(w, h));

        private void BuildHud()
        {
            hudGroup = UIFactory.Stretch(transform, "HudGroup").gameObject;
            hudGroup.AddComponent<SafeArea>();
            var h = hudGroup.transform;

            UIFactory.Img(h, "TopBar", new Color(.04f, .07f, .14f, .82f), new Vector2(0, -112), new Vector2(1060, 224), null, UIFactory.Top);
            stageText = UIFactory.Label(h, "Stage", "", 40, new Color(.8f, .91f, 1f), new Vector2(0, -50), new Vector2(1000, 60), UIFactory.Top);
            scoreText = UIFactory.Label(h, "Score", "0", 104, Gold, new Vector2(0, -135), new Vector2(700, 120), UIFactory.Top);
            scoreRt = scoreText.rectTransform;
            comboText = UIFactory.Label(h, "Combo", "", 36, new Color(1f, .6f, .2f), new Vector2(0, -205), new Vector2(1000, 50), UIFactory.Top);
            UIFactory.Label(h, "ScoreLbl", "PONTOS", 28, new Color(.8f, .91f, 1f), new Vector2(-330, -135), new Vector2(240, 50), UIFactory.Top);

            lives = new Image[gm.StartingLives]; brims = new Image[gm.StartingLives];
            for (int i = 0; i < lives.Length; i++)
            {
                lives[i] = UIFactory.Img(h, "Life" + i, Gold, new Vector2(-70 - i * 100, -135), new Vector2(70, 70), UIFactory.Circle, UIFactory.TopRight);
                brims[i] = UIFactory.Img(lives[i].transform, "Brim", Gold, new Vector2(0, -30), new Vector2(92, 14));
            }

            progressText = UIFactory.Label(h, "Progress", "", 46, Color.white, new Vector2(0, 440), new Vector2(900, 60));
            hintText = UIFactory.Label(h, "Hint", "TOQUE NA TELA!", 52, Color.white, new Vector2(0, -850), new Vector2(1000, 80));
            pulsing.Add(hintText);
        }

        private void BuildMenu()
        {
            menuPanel = Panel("Menu", new Color(0f, 0f, 0f, .4f));
            var m = menuPanel.transform;
            logo = UIFactory.Rect(m, "Logo", Vector2.zero, new Vector2(10, 10));
            UIFactory.Img(logo, "Plaque", new Color(.64f, .23f, .13f), new Vector2(0, 340), new Vector2(940, 480));
            UIFactory.Img(logo, "Inner", new Color(.77f, .31f, .18f), new Vector2(0, 340), new Vector2(916, 456));
            for (int r = 0; r < 8; r++)
            {
                UIFactory.Img(logo, "Line", new Color(0, 0, 0, .18f), new Vector2(0, 130 + r * 57), new Vector2(916, 5));
                for (int c = 0; c < 6; c++)
                    UIFactory.Img(logo, "Joint", new Color(0, 0, 0, .18f), new Vector2(-380 + c * 152 + (r % 2 == 1 ? 76 : 0), 130 + r * 57 + 28), new Vector2(5, 57));
            }
            UIFactory.Label(logo, "Title1", "MESTRE", 190, Gold, new Vector2(0, 440), new Vector2(920, 200));
            UIFactory.Label(logo, "Title2", "DA OBRA", 190, Color.white, new Vector2(0, 245), new Vector2(920, 200));

            UIFactory.MakeButton(m, "Play", "JOGAR", new Vector2(0, -80), new Vector2(620, 170), Green, gm.StartGame, 80);
            UIFactory.MakeButton(m, "Credits", "CRÉDITOS", new Vector2(0, -290), new Vector2(620, 130), Blue, gm.ShowCredits, 56);
            var snd = UIFactory.MakeButton(m, "Sound", "", new Vector2(0, -450), new Vector2(620, 130), Orange, ToggleSound, 46);
            soundLabel = snd.GetComponentInChildren<Text>();
            menuLevel = L(m, "", 44, Color.white, -620);
            menuBest = L(m, "", 38, new Color(.8f, .9f, 1f), -690);
            RefreshSoundLabel();
        }

        private void BuildCredits()
        {
            creditsPanel = Panel("Credits", new Color(0f, 0f, 0f, .65f));
            var c = creditsPanel.transform;
            UIFactory.Img(c, "Card", new Color(.06f, .08f, .14f, .95f), Vector2.zero, new Vector2(960, 1560));
            L(c, "CRÉDITOS", 88, Gold, 650);

            string[] txt = {
                "Game design e programação", "Brenno, Braian, Bruno",
                "Arte, animações e interface", "Criadas por código (sem imagens externas)",
                "Música e efeitos sonoros", "Gerados por código (AudioClip procedural)",
                "Obrigado por jogar!" };
            int[] kind = { 1, 2, 1, 0, 1, 0, 3 };
            for (int i = 0; i < txt.Length; i++)
            {
                int size = kind[i] == 1 ? 46 : kind[i] == 2 ? 56 : kind[i] == 3 ? 60 : 38;
                Color col = kind[i] == 1 ? new Color(.56f, .82f, 1f) : kind[i] == 2 || kind[i] == 3 ? Gold : Color.white;
                L(c, txt[i], size, col, 420 - i * 135, 900, 90);
            }
            UIFactory.MakeButton(c, "Back", "VOLTAR", new Vector2(0, -690), new Vector2(520, 120), Blue, gm.ReturnToMenu, 52);
        }

        private void BuildPrepare()
        {
            preparePanel = new GameObject("Prepare", typeof(RectTransform));
            preparePanel.transform.SetParent(transform, false);
            var p = preparePanel.transform;
            UIFactory.Img(p, "Band", new Color(0, 0, 0, .68f), new Vector2(0, 340), new Vector2(1000, 640));
            var title = L(p, "", 70, Gold, 570); title.name = "PrepTitle";
            L(p, "Preparando os materiais...", 44, Color.white, 470);
            string[] names = { "Tijolos", "Massa", "Ferramentas" };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 320f;
                var g = UIFactory.Rect(p, "Icon" + i, new Vector2(x, 330), new Vector2(10, 10));
                prepIcons[i] = g;
                if (i == 0)
                {
                    UIFactory.Img(g, "B1", new Color(.8f, .28f, .2f), new Vector2(-18, -22), new Vector2(90, 44));
                    UIFactory.Img(g, "B2", new Color(.75f, .25f, .18f), new Vector2(18, 24), new Vector2(90, 44));
                }
                else if (i == 1)
                {
                    UIFactory.Img(g, "Bucket", new Color(.48f, .5f, .55f), new Vector2(0, -8), new Vector2(90, 90));
                    UIFactory.Img(g, "Mortar", new Color(.66f, .64f, .58f), new Vector2(0, 40), new Vector2(90, 26));
                }
                else
                {
                    UIFactory.Img(g, "Blade", new Color(.78f, .78f, .84f), new Vector2(16, 0), new Vector2(80, 54));
                    UIFactory.Img(g, "Handle", new Color(.4f, .25f, .1f), new Vector2(-48, 0), new Vector2(44, 18));
                }
                UIFactory.Label(p, "Name" + i, names[i], 34, Color.white, new Vector2(x, 210), new Vector2(300, 50));
            }
            pulsing.Add(L(p, "toque para pular", 34, new Color(1, 1, 1, .7f), 110, 900, 50));
        }

        private void BuildFailBanner()
        {
            failBanner = Panel("FailBanner", new Color(.5f, 0f, 0f, .65f));
            L(failBanner.transform, "A OBRA DESABOU!", 100, Color.white, 40, 1000, 200);
        }

        private void BuildGameOver()
        {
            gameOverPanel = Panel("GameOver", new Color(.43f, 0f, 0f, .82f));
            var g = gameOverPanel.transform;
            L(g, "GAME OVER", 150, Color.white, 440, 1000, 200);
            L(g, "A obra desabou!", 60, new Color(1f, .85f, .85f), 310);
            goScore = L(g, "", 90, Gold, 150);
            goBest = L(g, "", 50, Color.white, 50);
            UIFactory.MakeButton(g, "Retry", "TENTAR DE NOVO", new Vector2(0, -200), new Vector2(720, 150), Green, gm.Retry, 56);
            UIFactory.MakeButton(g, "Menu", "MENU", new Vector2(0, -390), new Vector2(720, 130), Blue, gm.ReturnToMenu, 52);
        }

        private void BuildResult()
        {
            resultPanel = Panel("Result", new Color(0f, 0f, 0f, .72f));
            var r = resultPanel.transform;
            L(r, "OBRA CONCLUÍDA!", 100, Gold, 560, 1040, 130);
            stars = new Image[3];
            for (int i = 0; i < 3; i++)
                stars[i] = UIFactory.Img(r, "Star" + i, Color.gray, new Vector2((i - 1) * 230, 320), new Vector2(200, 200), UIFactory.Star);
            resultScore = L(r, "", 90, Color.white, 110);
            resultInfo = L(r, "", 42, new Color(.85f, .9f, 1f), 10);
            UIFactory.MakeButton(r, "Next", "PRÓXIMA FASE", new Vector2(0, -230), new Vector2(760, 150), Green, gm.NextLevel, 58);
            UIFactory.MakeButton(r, "Menu", "MENU", new Vector2(0, -420), new Vector2(760, 130), Blue, gm.ReturnToMenu, 52);
        }

        // ================= atualização =================
        private void Update()
        {
            float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var t in pulsing)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var c = t.color; c.a = a; t.color = c;
            }

            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 3.5f);
            if (scoreRt != null) scoreRt.localScale = Vector3.one * (1f + punch * 0.25f);

            if (menuPanel.activeSelf)
                logo.anchoredPosition = new Vector2(0, Mathf.Sin(Time.time * 2f) * 10f);

            if (preparePanel.activeSelf)
            {
                float t = Time.time - prepStart;
                for (int i = 0; i < 3; i++)
                    prepIcons[i].localScale = Vector3.one * Mathf.Clamp01((t - i * 0.8f) / 0.25f);
            }

            if (resultPanel.activeSelf && Random.value < 0.3f)
                Fx.Burst(this, transform, new Vector2(Random.Range(-520f, 520f), 980f), Fx.Confetti, 2, 120f, 2.6f, 18f, 500f);
        }

        // ================= handlers =================
        private void ToggleSound() { MusicPlayer.Toggle(); RefreshSoundLabel(); }
        private void RefreshSoundLabel() => soundLabel.text = "SOM: " + (MusicPlayer.On ? "LIGADO" : "DESLIGADO");

        private static string StageName(GameState s)
        {
            switch (s)
            {
                case GameState.Preparacao:  return "1/5  Preparação";
                case GameState.Argamassa:   return "2/5  Argamassa";
                case GameState.Tijolos:     return "3/5  Tijolos";
                case GameState.Reboco:      return "4/5  Reboco (velocidade máxima)";
                case GameState.Finalizacao: return "5/5  Finalização";
                default: return "";
            }
        }

        private void OnState(GameState s)
        {
            bool playing = s == GameState.Preparacao || gm.IsTimingState;
            menuPanel.SetActive(s == GameState.Menu);
            creditsPanel.SetActive(s == GameState.Creditos);
            hudGroup.SetActive(playing || s == GameState.Finalizacao);
            preparePanel.SetActive(s == GameState.Preparacao);
            resultPanel.SetActive(s == GameState.Finalizacao);
            gameOverPanel.SetActive(s == GameState.GameOver);
            failBanner.SetActive(false);

            stageText.text = StageName(s);
            hintText.gameObject.SetActive(gm.IsTimingState);
            progressText.gameObject.SetActive(gm.IsTimingState);

            if (s == GameState.Menu)
            {
                menuLevel.text = "Fase " + gm.Level;
                menuBest.text = gm.Best > 0 ? "Recorde: " + gm.Best : "";
                RefreshSoundLabel();
            }
            else if (s == GameState.Preparacao)
            {
                prepStart = Time.time;
                preparePanel.transform.Find("PrepTitle").GetComponent<Text>().text = "FASE " + gm.Level;
            }
            else if (s == GameState.GameOver)
            {
                goScore.text = "Pontos: " + score.Score;
                goBest.text = "Recorde: " + gm.Best;
            }
        }

        private void OnProgress(GameState s, int cur, int total)
        {
            if (total <= 0) return;
            string n = s == GameState.Argamassa ? "Massa" : s == GameState.Tijolos ? "Tijolos" : "Reboco";
            progressText.text = n + "  " + cur + "/" + total;
        }

        private void OnLives(int l)
        {
            for (int i = 0; i < lives.Length; i++)
            {
                Color c = i < l ? Gold : new Color(.25f, .25f, .25f, .85f);
                lives[i].color = c; brims[i].color = c;
            }
        }

        private void OnScore(int s) { scoreText.text = s.ToString(); punch = 1f; }

        private void OnCombo(int combo, float mult)
            => comboText.text = combo >= 2 ? "COMBO x" + combo + "   (bônus x" + mult.ToString("0.0") + ")" : "";

        private void OnPoints(HitResult r, int delta)
        {
            string d = delta >= 0 ? "+" + delta : delta.ToString();
            string txt; Color c;
            switch (r)
            {
                case HitResult.Perfect:
                    txt = "PERFEITO! " + d; c = Gold;
                    Fx.Burst(this, transform, new Vector2(0, -720), Fx.Gold, 18, 520f, .7f, 16f);
                    break;
                case HitResult.Good:
                    txt = "BOM " + d; c = new Color(.5f, 1f, .5f); break;
                default:
                    txt = "ERROU " + d; c = new Color(1f, .35f, .35f);
                    StartCoroutine(Flash());
                    break;
            }
            StartCoroutine(Popup(txt, c));
        }

        private void OnFail() => failBanner.SetActive(true);

        private void OnComplete(int starCount)
        {
            resultScore.text = "Pontos: " + score.Score;
            resultInfo.text = "Melhor combo: " + score.BestCombo + "     Recorde: " + gm.Best;
            StartCoroutine(RevealStars(starCount));
        }

        // ================= animações =================
        private IEnumerator Popup(string text, Color color)
        {
            var t = UIFactory.Label(transform, "Popup", text, 70, color, new Vector2(0, -580), new Vector2(950, 100));
            float d = 0.9f, e = 0f;
            Vector2 start = t.rectTransform.anchoredPosition;
            while (e < d)
            {
                e += Time.deltaTime;
                float k = e / d;
                t.rectTransform.anchoredPosition = start + Vector2.up * (150f * k);
                var c = t.color; c.a = 1f - k * k; t.color = c;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        private IEnumerator Flash()
        {
            float e = 0f;
            while (e < 0.3f)
            {
                e += Time.deltaTime;
                flash.color = new Color(1, 0, 0, 0.4f * (1f - e / 0.3f));
                yield return null;
            }
            flash.color = new Color(1, 0, 0, 0);
        }

        private IEnumerator RevealStars(int count)
        {
            foreach (var s in stars) { s.color = new Color(.3f, .3f, .3f); s.transform.localScale = Vector3.one; }
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(0.35f);
                stars[i].color = Gold;
                float e = 0f;
                while (e < 0.25f)
                {
                    e += Time.deltaTime;
                    stars[i].transform.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(e / 0.25f * Mathf.PI));
                    yield return null;
                }
                stars[i].transform.localScale = Vector3.one;
            }
        }
    }
}