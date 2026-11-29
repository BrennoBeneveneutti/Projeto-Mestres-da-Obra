namespace MestreDaObra.Core
{
    /// <summary>Estados (etapas) do fluxo de jogo.</summary>
    public enum GameState
    {
        Menu,
        Preparacao,
        Argamassa,
        Tijolos,
        Reboco,
        Finalizacao,
        GameOver,
        Creditos
    }

    /// <summary>Resultado de um toque na barra de timing.</summary>
    public enum HitResult
    {
        Perfect,
        Good,
        Miss
    }

    /// <summary>
    /// Resultado completo de um toque.
    /// Accuracy01: 1 = centro exato da faixa atingida, 0 = borda da faixa.
    /// </summary>
    public readonly struct TimingResult
    {
        public readonly HitResult Result;
        public readonly float Accuracy01;

        public TimingResult(HitResult result, float accuracy01)
        {
            Result = result;
            Accuracy01 = accuracy01;
        }
    }
}
