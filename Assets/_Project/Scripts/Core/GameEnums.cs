namespace Plague.Core
{
    public enum PlayerRole
    {
        Examiner,
        Carrier
    }

    public enum GameState
    {
        Lobby,
        Preparing,
        Running,
        GameOver
    }

    public enum SymptomType
    {
        Bubo,
        Fever,
        DarkBlood
    }

    public enum TagState
    {
        Unassessed,
        Cleared,
        Quarantined
    }

    // Onde o paciente esta no fluxo do jogo
    public enum PatientState
    {
        Queued,  // na fila
        Waiting, // examinado, esperando a carroca
        Carried, // na carroca
        Dropped, // largado no chao, esperando a carroca
        Leaving, // entregue, indo embora
        Fleeing  // correndo pra uma zona sorteada
    }

    public enum ZoneType
    {
        Quarantine,
        City
    }
}