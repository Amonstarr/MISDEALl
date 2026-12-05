using System;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Controllers
{
    /// <summary>
    /// Handles human player card selection, tray toggling, live power preview, and round confirm.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        private CardManager cardManager;
        private RoundManager roundManager;
        private ParticipantState playerState;

        public bool CanInteract =>
            roundManager != null &&
            roundManager.CurrentPhase == RoundPhase.PlayerSelection &&
            playerState != null;

        public bool IsSelectionComplete =>
            playerState != null &&
            playerState.StagedCards.Count == CardManager.CardsPerRoundPlay;

        public event Action<bool> OnSelectionReadyChanged;
        public event Action<int> OnPlayerPreviewPowerChanged;

        public void Initialize(CardManager cards, RoundManager rounds, ParticipantState player)
        {
            cardManager = cards;
            roundManager = rounds;
            playerState = player;
            NotifyPreviewState();
        }

        /// <summary>
        /// Called when a card in the player's hand or tray is clicked.
        /// </summary>
        public bool HandleCardClicked(CardInstance card)
        {
            if (!CanInteract || card == null || card.Owner != SeatId.Player)
            {
                return false;
            }

            bool changed;
            if (playerState.StagedCards.Contains(card))
            {
                changed = cardManager.TryUnstageCard(playerState, card);
            }
            else
            {
                changed = cardManager.TryStageCard(playerState, card);
            }

            if (changed)
            {
                AudioManager.Instance.PlayCardSelect();
                NotifyPreviewState();
            }

            return changed;
        }

        /// <summary>
        /// Invoked by the Confirm / Play 3 Cards HUD button.
        /// </summary>
        public void ConfirmPlayThreeCards()
        {
            if (!CanInteract || !IsSelectionComplete)
            {
                return;
            }

            AudioManager.Instance.PlayCardSelect();
            roundManager.SubmitPlayerSelection();
        }

        public void NotifyPreviewState()
        {
            if (playerState == null)
            {
                OnSelectionReadyChanged?.Invoke(false);
                OnPlayerPreviewPowerChanged?.Invoke(0);
                return;
            }

            int previewPower = playerState.PendingFallenStacks * CardEffectManager.FallenCarryOverBonus;
            for (int i = 0; i < playerState.StagedCards.Count; i++)
            {
                previewPower += playerState.StagedCards[i].Data.BasePower;
            }

            OnSelectionReadyChanged?.Invoke(CanInteract && IsSelectionComplete);
            OnPlayerPreviewPowerChanged?.Invoke(previewPower);
        }
    }
}
