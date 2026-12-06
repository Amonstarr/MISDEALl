using System;
using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Runs the staggered AI card reveal (AI_Left -> AI_Top -> AI_Right, 0.35s apart),
    /// triggers CardEffectManager's 8-step resolution, and broadcasts results to UI and Audio.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField] private float aiRevealIntervalSeconds = 0.35f;
        [SerializeField] private float preResolvePauseSeconds = 0.30f;
        [SerializeField] private float roundResultDisplaySeconds = 2.0f;

        private CardManager cardManager;
        private Coroutine activeBattleRoutine;
        private bool continueConfirmed;

        public bool IsAwaitingContinue { get; private set; }

        public event Action<SeatId, IReadOnlyList<CardInstance>> OnSeatCardsCommitted;
        public event Action<SeatId, IReadOnlyList<CardInstance>> OnSeatCardsRevealed;
        public event Action<RoundResolutionResult> OnRoundResolved;
        public event Action OnAwaitingContinue;
        public event Action OnReadyForNextRound;

        public void Initialize(CardManager cards)
        {
            cardManager = cards;
        }

        public void StopActiveRoutine()
        {
            if (activeBattleRoutine != null)
            {
                StopCoroutine(activeBattleRoutine);
                activeBattleRoutine = null;
            }
            IsAwaitingContinue = false;
            continueConfirmed = false;
        }

        /// <summary>
        /// Called when the player clicks the Confirm button after comparing revealed cards.
        /// </summary>
        public void ConfirmContinueAfterCompare()
        {
            if (!IsAwaitingContinue)
            {
                return;
            }

            IsAwaitingContinue = false;
            continueConfirmed = true;
            AudioManager.Instance.PlayCardSelect();
        }

        public void ExecuteRound(
            IReadOnlyDictionary<SeatId, ParticipantState> participants,
            int currentRound,
            int roundsPerStage,
            Action<RoundResolutionResult> onComplete)
        {
            StopActiveRoutine();
            activeBattleRoutine = StartCoroutine(RunBattleSequence(participants, currentRound, roundsPerStage, onComplete));
        }

        private IEnumerator RunBattleSequence(
            IReadOnlyDictionary<SeatId, ParticipantState> participants,
            int currentRound,
            int roundsPerStage,
            Action<RoundResolutionResult> onComplete)
        {
            var playedBySeat = new Dictionary<SeatId, IReadOnlyList<CardInstance>>(4);

            // Commit all 4 seats' 3 selected cards to discard so they cannot be reused this stage.
            SeatId[] allSeats = { SeatId.Player, SeatId.AI_Left, SeatId.AI_Top, SeatId.AI_Right };
            for (int i = 0; i < allSeats.Length; i++)
            {
                SeatId seat = allSeats[i];
                List<CardInstance> committed = cardManager.CommitStagedCardsToDiscard(participants[seat]);
                playedBySeat[seat] = committed;
                OnSeatCardsCommitted?.Invoke(seat, committed);
            }

            // Player cards are already face-up. Reveal AI_Left -> AI_Top -> AI_Right 0.35s apart.
            SeatId[] revealOrder = { SeatId.AI_Left, SeatId.AI_Top, SeatId.AI_Right };
            for (int i = 0; i < revealOrder.Length; i++)
            {
                yield return new WaitForSeconds(aiRevealIntervalSeconds);
                SeatId aiSeat = revealOrder[i];
                AudioManager.Instance.PlayCardReveal();
                OnSeatCardsRevealed?.Invoke(aiSeat, playedBySeat[aiSeat]);
            }

            yield return new WaitForSeconds(preResolvePauseSeconds);

            // Execute deterministic 8-step resolution.
            RoundResolutionResult result = CardEffectManager.ResolveRound(
                playedBySeat,
                participants,
                currentRound,
                roundsPerStage);

            if (result.EffectLogs.Count > 0)
            {
                AudioManager.Instance.PlayCardEffect();
            }

            if (result.FinalWinner.HasValue && result.FinalWinner.Value == SeatId.Player)
            {
                AudioManager.Instance.PlayRoundWin();
            }
            else if (result.FinalWinner.HasValue)
            {
                AudioManager.Instance.PlayRoundLose();
            }

            OnRoundResolved?.Invoke(result);

            // Pause after card comparison until the player clicks Confirm to proceed.
            continueConfirmed = false;
            IsAwaitingContinue = true;
            OnAwaitingContinue?.Invoke();
            yield return new WaitUntil(() => continueConfirmed);

            IsAwaitingContinue = false;
            OnReadyForNextRound?.Invoke();
            activeBattleRoutine = null;
            onComplete?.Invoke(result);
        }
    }
}
