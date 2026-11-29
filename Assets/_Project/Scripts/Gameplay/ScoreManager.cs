using System;
using UnityEngine;
using MestreDaObra.Core;

namespace MestreDaObra.Gameplay
{
    /// <summary>Calcula pontuação, combo e estrelas. Escuta a TimingBar diretamente.</summary>
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private TimingBarController timingBar;

        [Header("Acerto Perfeito (varia com a precisão no centro)")]
        [SerializeField] private int perfectMinPoints = 20;
        [SerializeField] private int perfectMaxPoints = 100;

        [Header("Acerto Bom (varia com a precisão na borda)")]
        [SerializeField] private int goodMinPoints = 15;
        [SerializeField] private int goodMaxPoints = 50;

        [Header("Erro")]
        [Tooltip("Valor positivo = pontos perdidos (0 a 10).")]
        [SerializeField] private int missPenalty = 10;

        [Header("Combo")]
        [Tooltip("Bônus por nível de combo (0.1 = +10% por acerto perfeito seguido).")]
        [SerializeField] private float comboBonusPerStack = 0.1f;
        [SerializeField] private float maxComboMultiplier = 3f;
        [Tooltip("Acerto Bom mantém o combo (sem aumentar). Se falso, zera.")]
        [SerializeField] private bool goodKeepsCombo = true;

        [Header("Estrelas (média de pontos por acerto da fase)")]
        [SerializeField] private int twoStarPointsPerHit = 35;
        [SerializeField] private int threeStarPointsPerHit = 70;

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public float ComboMultiplier =>
            Mathf.Min(1f + Combo * comboBonusPerStack, maxComboMultiplier);

        public event Action<int> OnScoreChanged;               // pontuação total
        public event Action<int, float> OnComboChanged;        // combo, multiplicador
        public event Action<HitResult, int> OnPointsAwarded;   // resultado, delta (para popups)

        public void Bind(TimingBarController bar) { timingBar = bar; }

        private void OnEnable()  { if (timingBar != null) timingBar.OnTimingResolved += HandleTiming; }
        private void OnDisable() { if (timingBar != null) timingBar.OnTimingResolved -= HandleTiming; }

        private void HandleTiming(TimingResult r)
        {
            int delta;

            switch (r.Result)
            {
                case HitResult.Perfect:
                    delta = Mathf.RoundToInt(
                        Mathf.Lerp(perfectMinPoints, perfectMaxPoints, r.Accuracy01) * ComboMultiplier);
                    Combo++;
                    BestCombo = Mathf.Max(BestCombo, Combo);
                    break;

                case HitResult.Good:
                    delta = Mathf.RoundToInt(
                        Mathf.Lerp(goodMinPoints, goodMaxPoints, r.Accuracy01));
                    if (!goodKeepsCombo) Combo = 0;
                    break;

                default: // Miss
                    delta = -Mathf.Abs(missPenalty);
                    Combo = 0;
                    break;
            }

            Score = Mathf.Max(0, Score + delta);

            OnPointsAwarded?.Invoke(r.Result, delta);
            OnScoreChanged?.Invoke(Score);
            OnComboChanged?.Invoke(Combo, ComboMultiplier);
        }

        /// <summary>1 a 3 estrelas conforme a pontuação final.</summary>
        public int CalculateStars(int totalHits)
        {
            if (Score >= threeStarPointsPerHit * totalHits) return 3;
            if (Score >= twoStarPointsPerHit * totalHits) return 2;
            return 1; // concluir a obra garante ao menos 1 estrela
        }

        public void ResetScore()
        {
            Score = 0;
            Combo = 0;
            BestCombo = 0;
            OnScoreChanged?.Invoke(Score);
            OnComboChanged?.Invoke(Combo, ComboMultiplier);
        }
    }
}
