using System;
using System.Collections.Generic;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Controllers;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Controls individual round progression (Rounds 1..3 within a Stage).
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        public const int RoundsPerStage = 3;

        public int CurrentRound { get; private set; }
        public RoundPhase CurrentPhase { get; private set; } = RoundPhase.Inactive;

        private CardManager cardManager;
        private BattleManager battleManager;
        private IReadOnlyDictionary<SeatId, ParticipantState> participants;
        private IReadOnlyDictionary<SeatId, AIController> aiControllers;
        private Action onStageRoundsFinished;

        public event Action<int, int> OnRoundStarted;
        public event Action<RoundPhase> OnPhaseChanged;

        public void Initialize(
            CardManager cards,
            BattleManager battle,
            IReadOnlyDictionary<SeatId, ParticipantState> participantMap,
            IReadOnlyDictionary<SeatId, AIController> aiMap)
        {
            cardManager = cards;
            battleManager = battle;
            participants = participantMap;
            aiControllers = aiMap;
        }

        public void BeginStageRounds(Action stageRoundsFinishedCallback)
        {
            onStageRoundsFinished = stageRoundsFinishedCallback;
            CurrentRound = 0;
            StartNextRound();
        }

        public void SetMatchEndedPhase()
        {
            SetPhase(RoundPhase.MatchEnded);
        }

        private void StartNextRound()
        {
            CurrentRound++;
            SetPhase(RoundPhase.PlayerSelection);

            // Have each of the 3 local AI seats select 3 cards secretly into their trays (face-down).
            foreach (var kvp in aiControllers)
            {
                SeatId seat = kvp.Key;
                AIController ai = kvp.Value;
                ParticipantState state = participants[seat];
                List<CardInstance> chosen = ai.ChooseThreeCards(state, participants, CurrentRound, RoundsPerStage);
                cardManager.StageCards(state, chosen);
            }

            OnRoundStarted?.Invoke(CurrentRound, RoundsPerStage);
        }

        /// <summary>
        /// Called by PlayerController once the human player has placed 3 cards and pressed Confirm.
        /// </summary>
        public void SubmitPlayerSelection()
        {
            if (CurrentPhase != RoundPhase.PlayerSelection)
            {
                return;
            }

            SetPhase(RoundPhase.Resolving);
            battleManager.ExecuteRound(
                participants,
                CurrentRound,
                RoundsPerStage,
                HandleBattleSequenceComplete);
        }

        private void HandleBattleSequenceComplete(RoundResolutionResult result)
        {
            SetPhase(RoundPhase.RoundComplete);

            if (CurrentRound >= RoundsPerStage)
            {
                SetPhase(RoundPhase.StageComplete);
                onStageRoundsFinished?.Invoke();
            }
            else
            {
                StartNextRound();
            }
        }

        private void SetPhase(RoundPhase phase)
        {
            CurrentPhase = phase;
            OnPhaseChanged?.Invoke(phase);
        }
    }
}
