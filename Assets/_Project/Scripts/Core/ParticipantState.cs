using System;
using System.Collections.Generic;
using ThePerfectLoser.Cards;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Tracks all per-stage and per-match state for a single table seat.
    /// </summary>
    [Serializable]
    public class ParticipantState
    {
        public SeatId SeatId { get; }
        public string DisplayName { get; }
        public bool IsHuman { get; }

        public List<CardInstance> Hand { get; } = new List<CardInstance>(9);
        public List<CardInstance> StagedCards { get; } = new List<CardInstance>(3);
        public List<CardInstance> DiscardedCards { get; } = new List<CardInstance>(9);

        public int RoundWins { get; set; }
        public int TotalMatchRoundWins { get; set; }

        // Lose-to-win triggers queued for the NEXT round only within the current stage
        public int PendingFallenStacks { get; set; }
        public int PendingAvengerStacks { get; set; }

        public int LastFinalPower { get; set; }

        public ParticipantState(SeatId seatId, string displayName, bool isHuman)
        {
            SeatId = seatId;
            DisplayName = displayName;
            IsHuman = isHuman;
        }

        public void ResetForStage()
        {
            Hand.Clear();
            StagedCards.Clear();
            DiscardedCards.Clear();
            RoundWins = 0;
            PendingFallenStacks = 0;
            PendingAvengerStacks = 0;
            LastFinalPower = 0;
        }

        public void ResetForMatch()
        {
            ResetForStage();
            TotalMatchRoundWins = 0;
        }
    }
}
