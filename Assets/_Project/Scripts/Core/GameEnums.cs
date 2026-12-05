namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Identifies the 4 seats around the offline tabletop.
    /// </summary>
    public enum SeatId
    {
        Player = 0,
        AI_Left = 1,
        AI_Top = 2,
        AI_Right = 3
    }

    /// <summary>
    /// Supported card effect types for the 9 base cards.
    /// </summary>
    public enum CardEffectType
    {
        None = 0,
        Berserker = 1,
        Guard = 2,
        Saboteur = 3,
        Fallen = 4,
        Avenger = 5,
        Joker = 6,
        Gambler = 7,
        Reversal = 8
    }

    /// <summary>
    /// Tracks the player's notoriety level across stages.
    /// </summary>
    public enum FameLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Outcome evaluated for the human player at the end of a 3-round stage.
    /// </summary>
    public enum StageOutcome
    {
        Win = 0,
        Draw = 1,
        Loss = 2
    }

    /// <summary>
    /// The 3 possible match endings in THE PERFECT LOSER.
    /// </summary>
    public enum EndingType
    {
        None = 0,
        Interpol = 1,
        DebtCollector = 2,
        Escaped = 3
    }

    /// <summary>
    /// Heuristic weighting profiles for the 3 local AI opponents.
    /// </summary>
    public enum AIPersonality
    {
        Aggressive = 0,
        Defensive = 1,
        Trickster = 2
    }

    /// <summary>
    /// High-level round & match flow states.
    /// </summary>
    public enum RoundPhase
    {
        Inactive = 0,
        PlayerSelection = 1,
        Resolving = 2,
        RoundComplete = 3,
        StageComplete = 4,
        MatchEnded = 5
    }
}
