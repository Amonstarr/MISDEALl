using System;
using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Controllers;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Controls individual round progression (Rounds 1..3 within a Stage).
    /// Turn-based placement: Player confirms first, then each AI places cards 1 by 1.
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        public const int RoundsPerStage = 3;

        [Header("Turn-Based AI Placement")]
        [SerializeField] private float aiPlacementIntervalSeconds = 0.35f;
        [SerializeField] private float postPlacementPauseSeconds = 0.25f;

        public int CurrentRound { get; private set; }
        public RoundPhase CurrentPhase { get; private set; } = RoundPhase.Inactive;

        private CardManager cardManager;
        private BattleManager battleManager;
        private IReadOnlyDictionary<SeatId, ParticipantState> participants;
        private IReadOnlyDictionary<SeatId, AIController> aiControllers;
        private Action onStageRoundsFinished;
        private Coroutine aiTurnRoutine;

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

        public void StopActiveRoutine()
        {
            if (aiTurnRoutine != null)
            {
                StopCoroutine(aiTurnRoutine);
                aiTurnRoutine = null;
            }
        }

        public void BeginStageRounds(Action stageRoundsFinishedCallback)
        {
            StopActiveRoutine();
            onStageRoundsFinished = stageRoundsFinishedCallback;
            CurrentRound = 0;
            StartNextRound();
        }

        public void SetMatchEndedPhase()
        {
            StopActiveRoutine();
            SetPhase(RoundPhase.MatchEnded);
        }

        private void StartNextRound()
        {
            CurrentRound++;
            SetPhase(RoundPhase.PlayerSelection);
            OnRoundStarted?.Invoke(CurrentRound, RoundsPerStage);
        }

        /// <summary>
        /// Called by PlayerController once the human player has placed 3 cards and pressed Confirm.
        /// Each AI then takes its turn placing 3 cards one by one before BattleManager resolves.
        /// </summary>
        public void SubmitPlayerSelection()
        {
            if (CurrentPhase != RoundPhase.PlayerSelection)
            {
                return;
            }

            SetPhase(RoundPhase.Resolving);
            StopActiveRoutine();
            aiTurnRoutine = StartCoroutine(RunAITurnsThenBattleRoutine());
        }

        private IEnumerator RunAITurnsThenBattleRoutine()
        {
            SeatId[] aiOrder = { SeatId.AI_Left, SeatId.AI_Top, SeatId.AI_Right };
            for (int i = 0; i < aiOrder.Length; i++)
            {
                SeatId seat = aiOrder[i];
                if (aiControllers != null &&
                    aiControllers.TryGetValue(seat, out AIController ai) &&
                    participants != null &&
                    participants.TryGetValue(seat, out ParticipantState state))
                {
                    if (aiPlacementIntervalSeconds > 0f)
                    {
                        yield return new WaitForSeconds(aiPlacementIntervalSeconds);
                    }

                    List<CardInstance> chosen = ai.ChooseThreeCards(state, participants, CurrentRound, RoundsPerStage);
                    cardManager.StageCards(state, chosen);
                    AudioManager.Instance?.PlayCardSelect();
                }
            }

            if (postPlacementPauseSeconds > 0f)
            {
                yield return new WaitForSeconds(postPlacementPauseSeconds);
            }

            aiTurnRoutine = null;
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
