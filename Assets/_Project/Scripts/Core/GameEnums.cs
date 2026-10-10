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
        Shopping, // loja aberta, jogo pausado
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

    public enum BuffType
    {
        StableCart,    // carroca menos derrapante
        BiggerQueue,   // +2 lugares na fila
        BiggerWaiting, // +2 lugares na espera
        PermanentStun, // tonto so acorda quando pego
        ExtraMaxLife,  // +1 vida maxima
        DoubleCart,    // duas pessoas na carroca
        ExaminerSpeed, // Examinador corre mais rapido
        CartRunOver    // carroca atropela
    }
}