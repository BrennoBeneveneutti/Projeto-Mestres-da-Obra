using System;
using System.Collections;
using UnityEngine;
using MestreDaObra.Gameplay;

namespace MestreDaObra.Core
{
    /// <summary>
    /// Fluxo: Menu -> Preparacao -> Argamassa -> Tijolos -> Reboco -> Finalizacao -> (próxima fase).
    /// Gerencia vidas, progresso por etapa, níveis e reinício da fase.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Referências")]
        [SerializeField] private TimingBarController timingBar;
        [SerializeField] private ScoreManager scoreManager;

        [Header("Vidas")]
        [SerializeField] private int startingLives = 2;

        [Header("Acertos por etapa")]
        [SerializeField] private int mortarHits = 3;
        [SerializeField] private int plasterHits = 3;

        [Header("Progressão de fases")]
        [SerializeField] private int baseBricks = 8;
        [SerializeField] private int bricksPerLevel = 2;
        [SerializeField] private int maxBricks = 16;
        [Tooltip("A cada fase a barra já começa mais difícil, até este limite.")]
        [SerializeField] private int maxStartDifficultyStep = 3;

        [Header("Tempos (segundos)")]
        [SerializeField] private float preparationDuration = 3f;
        [SerializeField] private float stageTransitionDelay = 0.8f;
        [SerializeField] private float failRestartDelay = 1.2f;
        [SerializeField] private float resultInputLock = 1f;

        public GameState State { get; private set; } = GameState.Menu;
        public int Level { get; private set; } = 1;
        public int Lives { get; private set; }
        public int Progress { get; private set; }
        public int RequiredHits { get; private set; }
        public int Stars { get; private set; }
        public int Best => PlayerPrefs.GetInt(BestKey, 0);
        public int StartingLives => startingLives;
        public int BricksForLevel => Mathf.Min(baseBricks + (Level - 1) * bricksPerLevel, maxBricks);
        public int PhaseTotalHits => mortarHits + BricksForLevel + plasterHits;
        public bool IsTimingState =>
            State == GameState.Argamassa || State == GameState.Tijolos || State == GameState.Reboco;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnLivesChanged;
        public event Action<GameState, int, int> OnProgressChanged;
        public event Action<GameState, HitResult> OnStageHit;
        public event Action<int> OnBrickPlaced;
        public event Action OnPhaseFailed;
        public event Action<int> OnPhaseCompleted;

        private const string LevelKey = "mo_level";
        private const string BestKey = "mo_best";
        private int difficultyStep;
        private bool isTransitioning, resultLocked;
        private Coroutine routine;

        public void Bind(TimingBarController t, ScoreManager s) { timingBar = t; scoreManager = s; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Level = Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1));
        }

        private void OnEnable()  { if (timingBar != null) timingBar.OnTimingResolved += HandleTiming; }
        private void OnDisable() { if (timingBar != null) timingBar.OnTimingResolved -= HandleTiming; }
        private void Start() => SetState(GameState.Menu);

        // ============ API pública ============
        public void StartGame()
        {
            if (State != GameState.Menu) return;
            ResetPhase();
            SetState(GameState.Preparacao);
        }

        public void ConfirmPreparation()
        {
            if (State != GameState.Preparacao || isTransitioning) return;
            StopRoutine();
            SetState(GameState.Argamassa);
        }

        public void NextLevel()
        {
            if (State != GameState.Finalizacao || resultLocked) return;
            Level++;
            PlayerPrefs.SetInt(LevelKey, Level);
            ResetPhase();
            SetState(GameState.Preparacao);
        }

        public void ReturnToMenu() { StopRoutine(); SetState(GameState.Menu); }

        public void ShowCredits()
        {
            if (State == GameState.Menu) SetState(GameState.Creditos);
        }

        public void Retry()
        {
            if (State != GameState.GameOver) return;
            ResetPhase();
            SetState(GameState.Preparacao);
        }

        private void SaveBest()
        {
            if (scoreManager.Score > Best)
            {
                PlayerPrefs.SetInt(BestKey, scoreManager.Score);
                PlayerPrefs.Save();
            }
        }

        // ============ Máquina de estados ============
        private void SetState(GameState newState)
        {
            State = newState;
            isTransitioning = false;
            Progress = 0;

            switch (newState)
            {
                case GameState.Menu:
                case GameState.Creditos:
                case GameState.GameOver:
                    timingBar.SetActive(false);
                    RequiredHits = 0;
                    break;
                case GameState.Preparacao:
                    timingBar.SetActive(false);
                    RequiredHits = 0;
                    routine = StartCoroutine(PreparationRoutine());
                    break;
                case GameState.Argamassa:
                    BeginTimingStage(mortarHits);
                    break;
                case GameState.Tijolos:
                    BeginTimingStage(BricksForLevel);
                    break;
                case GameState.Reboco:
                    BeginTimingStage(plasterHits);
                    timingBar.SetMaxDifficulty();
                    break;
                case GameState.Finalizacao:
                    timingBar.SetActive(false);
                    RequiredHits = 0;
                    Stars = scoreManager.CalculateStars(PhaseTotalHits);
                    SaveBest();
                    resultLocked = true;
                    StartCoroutine(UnlockResult());
                    OnPhaseCompleted?.Invoke(Stars);
                    break;
            }

            OnStateChanged?.Invoke(newState);
            OnProgressChanged?.Invoke(newState, Progress, RequiredHits);
        }

        private void BeginTimingStage(int required)
        {
            RequiredHits = required;
            timingBar.SetActive(true);
            if (State != GameState.Reboco) timingBar.ApplyDifficulty(difficultyStep);
        }

        private void HandleTiming(TimingResult r)
        {
            if (!IsTimingState || isTransitioning) return;

            OnStageHit?.Invoke(State, r.Result);

            if (r.Result == HitResult.Miss)
            {
                Lives--;
                OnLivesChanged?.Invoke(Lives);
                if (Lives <= 0)
                {
                    isTransitioning = true;
                    timingBar.SetActive(false);
                    StopRoutine();
                    routine = StartCoroutine(FailRoutine());
                }
                return;
            }

            Progress++;
            if (State == GameState.Tijolos) OnBrickPlaced?.Invoke(Progress - 1);

            if (State != GameState.Reboco)
            {
                difficultyStep++;
                timingBar.ApplyDifficulty(difficultyStep);
            }

            OnProgressChanged?.Invoke(State, Progress, RequiredHits);

            if (Progress >= RequiredHits)
            {
                isTransitioning = true;
                StopRoutine();
                routine = StartCoroutine(AdvanceRoutine());
            }
        }

        private static GameState NextState(GameState s)
        {
            switch (s)
            {
                case GameState.Argamassa: return GameState.Tijolos;
                case GameState.Tijolos:   return GameState.Reboco;
                case GameState.Reboco:    return GameState.Finalizacao;
                default: return s;
            }
        }

        // ============ Corrotinas ============
        private IEnumerator PreparationRoutine()
        {
            yield return new WaitForSeconds(preparationDuration);
            SetState(GameState.Argamassa);
        }

        private IEnumerator AdvanceRoutine()
        {
            timingBar.SetActive(false);
            yield return new WaitForSeconds(stageTransitionDelay);
            SetState(NextState(State));
        }

        private IEnumerator FailRoutine()
        {
            OnPhaseFailed?.Invoke();
            yield return new WaitForSeconds(failRestartDelay);
            SaveBest();
            SetState(GameState.GameOver);
        }

        private IEnumerator UnlockResult()
        {
            yield return new WaitForSeconds(resultInputLock);
            resultLocked = false;
        }

        private void ResetPhase()
        {
            Lives = startingLives;
            difficultyStep = Mathf.Min(Level - 1, maxStartDifficultyStep);
            Stars = 0;
            scoreManager.ResetScore();
            timingBar.SetZoneJitter(Level >= 3 ? 0.15f : 0f);
            OnLivesChanged?.Invoke(Lives);
        }

        private void StopRoutine() { if (routine != null) { StopCoroutine(routine); routine = null; } }
    }
}
