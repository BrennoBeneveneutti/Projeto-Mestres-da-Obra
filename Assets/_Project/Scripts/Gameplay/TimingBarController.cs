using System;
using UnityEngine;
using MestreDaObra.Core;

namespace MestreDaObra.Gameplay
{
    /// <summary>
    /// Barra de timing (UI). O indicador vai e volta horizontalmente.
    /// Posição normalizada: 0 = extremo esquerdo, 1 = extremo direito.
    /// Requer RectTransforms com anchors/pivots no centro (0.5, 0.5).
    /// </summary>
    public class TimingBarController : MonoBehaviour
    {
        [Header("Referências UI")]
        [SerializeField] private RectTransform barRect;
        [SerializeField] private RectTransform targetZoneRect;
        [SerializeField] private RectTransform perfectZoneRect; // opcional (faixa central visual)
        [SerializeField] private RectTransform indicatorRect;

        [Header("Zona Alvo")]
        [Range(0.1f, 0.9f)] [SerializeField] private float zoneCenter = 0.5f;
        [Tooltip("Fração do centro da zona considerada Perfeito (0.3 = 30%).")]
        [Range(0.05f, 0.9f)] [SerializeField] private float perfectRatio = 0.4f;

        [Header("Dificuldade (inicial -> máxima)")]
        [SerializeField] private int maxDifficultySteps = 16;
        [Tooltip("Velocidade em 'larguras de barra por segundo'.")]
        [SerializeField] private float startSpeed = 0.6f;
        [SerializeField] private float maxSpeed = 1.5f;
        [SerializeField] private float startBarWidth = 900f;
        [SerializeField] private float minBarWidth = 700f;
        [Range(0.05f, 0.9f)] [SerializeField] private float startZoneFraction = 0.36f;
        [Range(0.05f, 0.9f)] [SerializeField] private float minZoneFraction = 0.18f;

        [Header("Feedback")]
        [Tooltip("Tempo em que a barra congela após um toque (para mostrar o resultado).")]
        [SerializeField] private float lockoutAfterTap = 0.35f;

        /// <summary>Disparado a cada toque válido avaliado.</summary>
        public event Action<TimingResult> OnTimingResolved;

        public bool IsActive { get; private set; }
        public float NormalizedPosition => position;

        private float position = 0f;
        private int direction = 1;
        private float speed;
        private float barWidth;
        private float zoneFraction;
        private float lockoutTimer;

        /// <summary>Liga as referências de UI por código (usado pelo GameBootstrap).</summary>
        public void Bind(RectTransform bar, RectTransform zone, RectTransform perfect, RectTransform indicator)
        {
            barRect = bar; targetZoneRect = zone; perfectZoneRect = perfect; indicatorRect = indicator;
            ApplyDifficulty(0);
        }

        private float baseCenter, zoneJitter;

        /// <summary>Zona alvo muda de posição após cada toque (fases mais avançadas).</summary>
        public void SetZoneJitter(float j) { zoneJitter = j; zoneCenter = baseCenter; }

        private void Awake() { baseCenter = zoneCenter; ApplyDifficulty(0); }

        /// <summary>Liga/desliga a barra. Ao ligar, reinicia o indicador.</summary>
        public void SetActive(bool active)
        {
            IsActive = active;
            gameObject.SetActive(active);
            if (active)
            {
                position = 0f;
                zoneCenter = baseCenter;
                direction = 1;
                lockoutTimer = 0f;
                RefreshVisuals();
            }
        }

        /// <summary>Aplica a dificuldade pelo passo atual (0 = mais fácil).</summary>
        public void ApplyDifficulty(int step)
        {
            float t = Mathf.Clamp01(maxDifficultySteps <= 0 ? 1f : (float)step / maxDifficultySteps);
            SetDifficulty01(t);
        }

        /// <summary>Velocidade máxima (usado no Reboco).</summary>
        public void SetMaxDifficulty() => SetDifficulty01(1f);

        private void SetDifficulty01(float t)
        {
            speed = Mathf.Lerp(startSpeed, maxSpeed, t);
            barWidth = Mathf.Lerp(startBarWidth, minBarWidth, t);
            zoneFraction = Mathf.Lerp(startZoneFraction, minZoneFraction, t);
            RefreshVisuals();
        }

        private void Update()
        {
            if (!IsActive) return;

            if (lockoutTimer > 0f)
            {
                lockoutTimer -= Time.deltaTime;
                return;
            }

            position += direction * speed * Time.deltaTime;
            if (position >= 1f) { position = 1f; direction = -1; }
            else if (position <= 0f) { position = 0f; direction = 1; }

            UpdateIndicatorVisual();
        }

        /// <summary>Chamado pelo InputManager no Single Tap.</summary>
        public void RegisterTap()
        {
            if (!IsActive || lockoutTimer > 0f) return;

            TimingResult result = Evaluate();
            lockoutTimer = lockoutAfterTap;
            OnTimingResolved?.Invoke(result);
            if (zoneJitter > 0f)
            {
                zoneCenter = baseCenter + UnityEngine.Random.Range(-zoneJitter, zoneJitter);
                RefreshVisuals();
            }
        }

        private TimingResult Evaluate()
        {
            float dist = Mathf.Abs(position - zoneCenter);
            float halfZone = zoneFraction * 0.5f;
            float halfPerfect = halfZone * perfectRatio;

            if (dist <= halfPerfect)
                return new TimingResult(HitResult.Perfect, 1f - dist / halfPerfect);

            if (dist <= halfZone)
                return new TimingResult(HitResult.Good,
                    1f - (dist - halfPerfect) / (halfZone - halfPerfect));

            return new TimingResult(HitResult.Miss, 0f);
        }

        // ---------- Visual ----------
        private void RefreshVisuals()
        {
            if (barRect != null)
                barRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barWidth);

            if (targetZoneRect != null)
            {
                targetZoneRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, zoneFraction * barWidth);
                targetZoneRect.anchoredPosition = new Vector2((zoneCenter - 0.5f) * barWidth, targetZoneRect.anchoredPosition.y);
            }

            if (perfectZoneRect != null)
            {
                perfectZoneRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, zoneFraction * perfectRatio * barWidth);
                perfectZoneRect.anchoredPosition = new Vector2((zoneCenter - 0.5f) * barWidth, perfectZoneRect.anchoredPosition.y);
            }

            UpdateIndicatorVisual();
        }

        private void UpdateIndicatorVisual()
        {
            if (indicatorRect == null) return;
            indicatorRect.anchoredPosition = new Vector2((position - 0.5f) * barWidth, indicatorRect.anchoredPosition.y);
        }
    }
}
