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
}