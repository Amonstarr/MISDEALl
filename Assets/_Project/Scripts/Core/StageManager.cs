using System;
using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Cards;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Manages the 5 Stages of a match, deals 9 randomized cards per stage, and evaluates Stage Win/Draw/Loss.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        public const int TotalStages = 5;

        [Header("Dealing Timing")]
        [SerializeField] private float dealAnimationSeconds = 1.45f;

        public int CurrentStage { get; private set; }
        public bool IsDealing { get; private set; }
        public float DealAnimationSeconds => dealAnimationSeconds;

        private CardManager cardManager;
        private RoundManager roundManager;
        private IReadOnlyDictionary<SeatId, ParticipantState> participants;
        private Action<StageOutcome, int> onStageEvaluated;
        private Coroutine dealRoutine;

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

        public void StopActiveRoutine()
        {
            if (dealRoutine != null)
            {
                StopCoroutine(dealRoutine);
                dealRoutine = null;
            }
            IsDealing = false;
        }

        public void BeginMatchStages(Action<StageOutcome, int> stageEvaluatedCallback)
        {
            StopActiveRoutine();
            onStageEvaluated = stageEvaluatedCallback;
            CurrentStage = 0;
            StartNextStage();
        }

        public void StartNextStage()
        {
            StopActiveRoutine();
            CurrentStage++;
            IsDealing = true;
            cardManager.DealStageHands(participants);
            OnStageStarted?.Invoke(CurrentStage, TotalStages);
            dealRoutine = StartCoroutine(BeginRoundsAfterDealRoutine());
        }

        private IEnumerator BeginRoundsAfterDealRoutine()
        {
            if (dealAnimationSeconds > 0f)
            {
                yield return new WaitForSeconds(dealAnimationSeconds);
            }

            IsDealing = false;
            dealRoutine = null;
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
