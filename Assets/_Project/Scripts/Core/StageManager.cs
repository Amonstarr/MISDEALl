using System;
using System.Collections.Generic;
using ThePerfectLoser.Cards;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Manages the 5 Stages of a match, deals 9 cards per stage, and evaluates Stage Win/Draw/Loss.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        public const int TotalStages = 5;

        public int CurrentStage { get; private set; }

        private CardManager cardManager;
        private RoundManager roundManager;
        private IReadOnlyDictionary<SeatId, ParticipantState> participants;
        private Action<StageOutcome, int> onStageEvaluated;

        public event Action<int, int> OnStageStarted;
        public event Action<int, StageOutcome> OnStageCompleted;

        public void Initialize(
            CardManager cards,
            RoundManager rounds,
            IReadOnlyDictionary<SeatId, ParticipantState> participantMap)
        {
            cardManager = cards;
            roundManager = rounds;
            participants = participantMap;
        }

        public void BeginMatchStages(Action<StageOutcome, int> stageEvaluatedCallback)
        {
            onStageEvaluated = stageEvaluatedCallback;
            CurrentStage = 0;
            StartNextStage();
        }

        public void StartNextStage()
        {
            CurrentStage++;
            cardManager.DealStageHands(participants);
            OnStageStarted?.Invoke(CurrentStage, TotalStages);
            roundManager.BeginStageRounds(HandleStageRoundsCompleted);
        }

        private void HandleStageRoundsCompleted()
        {
            StageOutcome outcome = EvaluatePlayerStageOutcome(participants);
            OnStageCompleted?.Invoke(CurrentStage, outcome);
            onStageEvaluated?.Invoke(outcome, CurrentStage);
        }

        /// <summary>
        /// Evaluates Stage outcome for the Human Player after 3 Rounds:
        /// - Win: Player has strictly the highest RoundWins among all 4 seats.
        /// - Draw: Player is tied for highest RoundWins with 1+ AI.
        /// - Loss: At least one AI has strictly more RoundWins than Player.
        /// </summary>
        public static StageOutcome EvaluatePlayerStageOutcome(IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            int playerWins = participants[SeatId.Player].RoundWins;
            int highestAiWins = int.MinValue;

            foreach (var kvp in participants)
            {
                if (kvp.Key == SeatId.Player)
                {
                    continue;
                }
                if (kvp.Value.RoundWins > highestAiWins)
                {
                    highestAiWins = kvp.Value.RoundWins;
                }
            }

            if (playerWins > highestAiWins)
            {
                return StageOutcome.Win;
            }
            if (playerWins == highestAiWins)
            {
                return StageOutcome.Draw;
            }
            return StageOutcome.Loss;
        }
    }
}
