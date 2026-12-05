using System;
using System.Collections.Generic;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Owns the 9 card definitions and handles per-stage dealing, staging, and discarding.
    /// </summary>
    public class CardManager : MonoBehaviour
    {
        public const int CardsPerStageHand = 9;
        public const int CardsPerRoundPlay = 3;

        [Header("Data-Driven Deck (9 Cards)")]
        [SerializeField] private List<CardData> cardDefinitions = new List<CardData>();

        public IReadOnlyList<CardData> CardDefinitions => cardDefinitions;

        public event Action<SeatId> OnHandUpdated;
        public event Action<SeatId> OnStagedCardsChanged;

        private void Awake()
        {
            EnsureCardDefinitions();
        }

        public void SetCardDefinitions(List<CardData> definitions)
        {
            cardDefinitions = definitions ?? new List<CardData>();
            EnsureCardDefinitions();
        }

        private void EnsureCardDefinitions()
        {
            if (cardDefinitions == null || cardDefinitions.Count < CardsPerStageHand)
            {
                cardDefinitions = CardData.CreateRuntimeDefaultDeck();
            }
        }

        /// <summary>
        /// Deals 1 copy of each of the 9 card types to all 4 seats at the start of a stage.
        /// </summary>
        public void DealStageHands(IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            EnsureCardDefinitions();
            if (participants == null)
            {
                return;
            }

            foreach (var kvp in participants)
            {
                ParticipantState participant = kvp.Value;
                participant.ResetForStage();

                for (int i = 0; i < cardDefinitions.Count; i++)
                {
                    CardData data = cardDefinitions[i];
                    if (data != null)
                    {
                        participant.Hand.Add(new CardInstance(data, participant.SeatId));
                    }
                }

                OnHandUpdated?.Invoke(participant.SeatId);
                OnStagedCardsChanged?.Invoke(participant.SeatId);
            }
        }

        /// <summary>
        /// Moves a card from hand into the participant's 3-slot tray if space remains.
        /// </summary>
        public bool TryStageCard(ParticipantState participant, CardInstance card)
        {
            if (participant == null || card == null)
            {
                return false;
            }
            if (participant.StagedCards.Count >= CardsPerRoundPlay)
            {
                return false;
            }
            if (!participant.Hand.Remove(card))
            {
                return false;
            }

            participant.StagedCards.Add(card);
            OnHandUpdated?.Invoke(participant.SeatId);
            OnStagedCardsChanged?.Invoke(participant.SeatId);
            return true;
        }

        /// <summary>
        /// Returns a staged card from the tray back into the participant's hand.
        /// </summary>
        public bool TryUnstageCard(ParticipantState participant, CardInstance card)
        {
            if (participant == null || card == null)
            {
                return false;
            }
            if (!participant.StagedCards.Remove(card))
            {
                return false;
            }

            participant.Hand.Add(card);
            OnHandUpdated?.Invoke(participant.SeatId);
            OnStagedCardsChanged?.Invoke(participant.SeatId);
            return true;
        }

        /// <summary>
        /// Stages a specific list of 3 cards (used by AIController).
        /// </summary>
        public bool StageCards(ParticipantState participant, IReadOnlyList<CardInstance> cards)
        {
            if (participant == null || cards == null || cards.Count != CardsPerRoundPlay)
            {
                return false;
            }

            // Return any previously staged cards before applying the new trio.
            while (participant.StagedCards.Count > 0)
            {
                CardInstance existing = participant.StagedCards[0];
                participant.StagedCards.RemoveAt(0);
                participant.Hand.Add(existing);
            }

            for (int i = 0; i < cards.Count; i++)
            {
                CardInstance card = cards[i];
                if (card == null || !participant.Hand.Remove(card))
                {
                    return false;
                }
                participant.StagedCards.Add(card);
            }

            OnHandUpdated?.Invoke(participant.SeatId);
            OnStagedCardsChanged?.Invoke(participant.SeatId);
            return true;
        }

        /// <summary>
        /// Locks the 3 played cards into the discard pile so they cannot be reused this stage.
        /// Returns a snapshot list of the 3 committed cards.
        /// </summary>
        public List<CardInstance> CommitStagedCardsToDiscard(ParticipantState participant)
        {
            var committed = new List<CardInstance>(CardsPerRoundPlay);
            if (participant == null)
            {
                return committed;
            }

            for (int i = 0; i < participant.StagedCards.Count; i++)
            {
                CardInstance card = participant.StagedCards[i];
                card.ResetRoundRuntimeState();
                committed.Add(card);
                participant.DiscardedCards.Add(card);
            }

            participant.StagedCards.Clear();
            OnStagedCardsChanged?.Invoke(participant.SeatId);
            return committed;
        }
    }
}
