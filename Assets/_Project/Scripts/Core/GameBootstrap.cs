using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using MestreDaObra.Audio;
using MestreDaObra.Gameplay;
using MestreDaObra.Inputs;
using MestreDaObra.UI;

namespace MestreDaObra.Core
{
    /// <summary>
    /// Monta o jogo inteiro (câmera, canvas, cenário, barra, parede, pedreiro, HUD, áudio e managers)
    /// automaticamente ao dar Play em QUALQUER cena. Se a cena já tiver um GameManager, não faz nada.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
#else
            if (Object.FindObjectOfType<GameManager>() != null) return;
#endif
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.autorotateToPortraitUpsideDown = false;
            QualitySettings.vSyncCount = 0;
            Input.multiTouchEnabled = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            EnsureCamera();
            EnsureEventSystem();
            Transform canvas = CreateCanvas();

            BuildBackground(canvas);

            // --- Parede ---
            var wallRt = UIFactory.Rect(canvas, "Wall", new Vector2(0, 170), new Vector2(800, 420));
            var wallBg = wallRt.gameObject.AddComponent<Image>();
            wallBg.sprite = UIFactory.White; wallBg.color = new Color(.85f, .85f, .8f, .25f); wallBg.raycastTarget = false;
            var wall = wallRt.gameObject.AddComponent<WallBuilder>();

            // --- Pedreiro ---
            var masonRt = UIFactory.Rect(canvas, "Mason", new Vector2(-300, -430), new Vector2(140, 260),
                                         UIFactory.Center, UIFactory.Bottom);
            var mason = masonRt.gameObject.AddComponent<MasonController>();

            // --- Barra de timing ---
            var barBg = UIFactory.Img(canvas, "TimingBar", new Color(.13f, .14f, .2f), new Vector2(0, -720), new Vector2(900, 110));
            var outline = barBg.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.white; outline.effectDistance = new Vector2(4, -4);
            var zone = UIFactory.Img(barBg.transform, "TargetZone", new Color(.2f, .75f, .35f), Vector2.zero, new Vector2(250, 90));
            var perfect = UIFactory.Img(barBg.transform, "PerfectZone", new Color(1f, .85f, .2f), Vector2.zero, new Vector2(75, 90));
            var ind = UIFactory.Img(barBg.transform, "Indicator", Color.white, Vector2.zero, new Vector2(18, 150));
            var bar = barBg.gameObject.AddComponent<TimingBarController>();
            bar.Bind(barBg.rectTransform, zone.rectTransform, perfect.rectTransform, ind.rectTransform);

            // --- Managers (criados inativos para injetar referências antes do Awake/OnEnable) ---
            var game = new GameObject("Game");
            game.SetActive(false);
            var score = game.AddComponent<ScoreManager>(); score.Bind(bar);
            var gm = game.AddComponent<GameManager>();     gm.Bind(bar, score);
            var input = game.AddComponent<InputManager>(); input.Bind(gm, bar);
            var sfx = game.AddComponent<SfxPlayer>();      sfx.Bind(gm, score);
            var music = game.AddComponent<MusicPlayer>(); music.Bind();
            game.SetActive(true);

            wall.Bind(gm);
            mason.Bind(gm);

            // --- HUD por último (fica por cima) ---
            var hudRt = UIFactory.Stretch(canvas, "HUD");
            hudRt.gameObject.AddComponent<HUDController>().Bind(gm, score);
        }

        private static void EnsureCamera()
        {
            Camera existing = Camera.main;
            if (existing != null)
            {
                if (existing.GetComponent<AudioListener>() == null) existing.gameObject.AddComponent<AudioListener>();
                return;
            }
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.53f, .81f, .92f);
            cam.orthographic = true;
            go.AddComponent<AudioListener>();
        }

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
#else
            if (Object.FindObjectOfType<EventSystem>() != null) return;
#endif
#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        private static Transform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080, 1920);
            s.matchWidthOrHeight = 0.5f;
            return go.transform;
        }

        private static void BuildBackground(Transform canvas)
        {
            // céu
            var sky = UIFactory.Stretch(canvas, "Sky").gameObject.AddComponent<Image>();
            sky.sprite = UIFactory.VerticalGradient(new Color(.36f, .72f, .96f), new Color(.84f, .95f, 1f)); sky.color = Color.white; sky.raycastTarget = false;

            // sol (raios girando)
            var sun = UIFactory.Rect(canvas, "Sun", new Vector2(380, 780), new Vector2(160, 160));
            var rays = UIFactory.Rect(sun, "Rays", Vector2.zero, new Vector2(160, 160));
            for (int i = 0; i < 6; i++)
            {
                var ray = UIFactory.Img(rays, "Ray", new Color(1f, .96f, .6f, .35f), Vector2.zero, new Vector2(18, 340));
                ray.rectTransform.localEulerAngles = new Vector3(0, 0, i * 30f);
            }
            UIFactory.Img(sun, "Disc", new Color(1f, .95f, .5f), Vector2.zero, new Vector2(150, 150), UIFactory.Circle);
            rays.gameObject.AddComponent<Spin>().speed = 6f;

            // nuvens (andam devagar)
            for (int i = 0; i < 4; i++)
            {
                var cloud = UIFactory.Rect(canvas, "Cloud" + i, new Vector2(-500 + i * 330, 700 - i * 75), new Vector2(260, 90));
                UIFactory.Img(cloud, "A", new Color(1, 1, 1, .9f), Vector2.zero, new Vector2(260, 90), UIFactory.Circle);
                UIFactory.Img(cloud, "B", new Color(1, 1, 1, .9f), new Vector2(70, 30), new Vector2(170, 90), UIFactory.Circle);
                cloud.gameObject.AddComponent<CloudDrift>().speed = 12f + i * 6f;
            }

            // skyline distante e árvores
            float[] hs = { 120, 190, 90, 240, 140, 200, 110, 170, 220, 100 };
            for (int i = 0; i < hs.Length; i++)
                UIFactory.Img(canvas, "Bld" + i, new Color(.61f, .72f, .83f), new Vector2(-520 + i * 116, -40 + hs[i] / 2f), new Vector2(96, hs[i]));
            foreach (float tx in new[] { -500f, 500f })
            {
                UIFactory.Img(canvas, "Trunk", new Color(.42f, .27f, .13f), new Vector2(tx, 20), new Vector2(22, 120));
                UIFactory.Img(canvas, "Leaves", new Color(.25f, .6f, .22f), new Vector2(tx, 130), new Vector2(150, 150), UIFactory.Circle);
                UIFactory.Img(canvas, "Leaves2", new Color(.34f, .72f, .3f), new Vector2(tx - 20, 150), new Vector2(100, 100), UIFactory.Circle);
            }

            // chão: da base da tela até 40px abaixo do centro
            var ground = UIFactory.Stretch(canvas, "Ground");
            ground.anchorMax = new Vector2(1f, 0.5f);
            ground.offsetMax = new Vector2(0, -40);
            var gi = ground.gameObject.AddComponent<Image>();
            gi.sprite = UIFactory.VerticalGradient(new Color(.48f, .33f, .2f), new Color(.31f, .21f, .11f)); gi.color = Color.white; gi.raycastTarget = false;

            var grass = UIFactory.Img(ground, "Grass", new Color(.3f, .65f, .25f), Vector2.zero, new Vector2(0, 40),
                                      null, new Vector2(.5f, 1f), new Vector2(.5f, 1f));
            grass.rectTransform.anchorMin = new Vector2(0, 1);
            grass.rectTransform.anchorMax = new Vector2(1, 1);
            grass.rectTransform.sizeDelta = new Vector2(0, 40);

            // fundação e andaime
            UIFactory.Img(canvas, "Foundation", new Color(.5f, .5f, .52f), new Vector2(0, -58), new Vector2(860, 36));
            var wood = new Color(.45f, .3f, .15f);
            UIFactory.Img(canvas, "PostL", wood, new Vector2(-418, 190), new Vector2(18, 470));
            UIFactory.Img(canvas, "PostR", wood, new Vector2(418, 190), new Vector2(18, 470));
        }
    }
}
