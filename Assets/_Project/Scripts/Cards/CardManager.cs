using System;
using System.Collections.Generic;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Owns the card definitions and handles building/shuffling the 36-card stage deck,
    /// dealing randomized hands to all 4 seats, staging, and discarding.
    /// </summary>
    public class CardManager : MonoBehaviour
    {
        [Serializable]
        public struct DeckCardCount
        {
            public string cardId;
            public int count;

            public DeckCardCount(string id, int amount)
            {
                cardId = id;
                count = amount;
            }
        }

        public const int CardsPerStageHand = 9;
        public const int CardsPerRoundPlay = 3;
        public const int TotalStageDeckSize = 36;

        [Header("Data-Driven Deck (9 Card Types)")]
        [SerializeField] private List<CardData> cardDefinitions = new List<CardData>();

        [Header("Stage Deck Composition (36 Cards Total)")]
        [SerializeField] private List<DeckCardCount> deckComposition = new List<DeckCardCount>
        {
            new DeckCardCount("knight", 7),
            new DeckCardCount("berserker", 5),
            new DeckCardCount("guard", 6),
            new DeckCardCount("saboteur", 6),
            new DeckCardCount("fallen", 3),
            new DeckCardCount("avenger", 2),
            new DeckCardCount("joker", 2), // Trickster
            new DeckCardCount("gambler", 3),
            new DeckCardCount("reversal", 2)
        };

        public IReadOnlyList<CardData> CardDefinitions => cardDefinitions;
        public IReadOnlyList<DeckCardCount> DeckComposition => deckComposition;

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

            if (deckComposition == null || deckComposition.Count == 0)
            {
                deckComposition = CreateDefaultDeckComposition();
            }
        }

        private static List<DeckCardCount> CreateDefaultDeckComposition()
        {
            return new List<DeckCardCount>
            {
                new DeckCardCount("knight", 7),
                new DeckCardCount("berserker", 5),
                new DeckCardCount("guard", 6),
                new DeckCardCount("saboteur", 6),
                new DeckCardCount("fallen", 3),
                new DeckCardCount("avenger", 2),
                new DeckCardCount("joker", 2), // Trickster
                new DeckCardCount("gambler", 3),
                new DeckCardCount("reversal", 2)
            };
        }

        private CardData FindCardDefinition(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId) || cardDefinitions == null)
            {
                return null;
            }

            string normalized = cardId.Trim().ToLowerInvariant();
            for (int i = 0; i < cardDefinitions.Count; i++)
            {
                CardData data = cardDefinitions[i];
                if (data == null || string.IsNullOrWhiteSpace(data.CardId))
                {
                    continue;
                }

                string defId = data.CardId.Trim().ToLowerInvariant();
                if (defId == normalized)
                {
                    return data;
                }
            }

            // Allow "trickster" alias to resolve to the Joker effect card if needed.
            if (normalized == "trickster" || normalized == "joker")
            {
                for (int i = 0; i < cardDefinitions.Count; i++)
                {
                    CardData data = cardDefinitions[i];
                    if (data != null && data.EffectType == CardEffectType.Joker)
                    {
                        return data;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Builds and shuffles the 36-card stage deck using the configured composition.
        /// </summary>
        public List<CardData> BuildShuffledStageDeck(System.Random rng = null)
        {
            EnsureCardDefinitions();

            var deck = new List<CardData>(TotalStageDeckSize);
            for (int i = 0; i < deckComposition.Count; i++)
            {
                DeckCardCount entry = deckComposition[i];
                CardData card = FindCardDefinition(entry.cardId);
                if (card == null || entry.count <= 0)
                {
                    continue;
                }

                for (int c = 0; c < entry.count; c++)
                {
                    deck.Add(card);
                }
            }

            // Fisher-Yates shuffle so every player receives a randomized hand.
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = rng != null ? rng.Next(0, i + 1) : UnityEngine.Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }

            return deck;
        }

        /// <summary>
        /// Deals 9 randomized cards from the 36-card deck to each of the 4 seats at the start of a stage.
        /// </summary>
        public void DealStageHands(IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            DealStageHands(participants, null);
        }

        public void DealStageHands(IReadOnlyDictionary<SeatId, ParticipantState> participants, System.Random rng)
        {
            EnsureCardDefinitions();
            if (participants == null)
            {
                return;
            }

            var orderedSeats = new List<ParticipantState>(participants.Count);
            SeatId[] dealOrder = { SeatId.Player, SeatId.AI_Left, SeatId.AI_Top, SeatId.AI_Right };
            for (int i = 0; i < dealOrder.Length; i++)
            {
                if (participants.TryGetValue(dealOrder[i], out ParticipantState state) && state != null)
                {
                    state.ResetForStage();
                    orderedSeats.Add(state);
                }
            }

            foreach (var kvp in participants)
            {
                if (kvp.Value != null && !orderedSeats.Contains(kvp.Value))
                {
                    kvp.Value.ResetForStage();
                    orderedSeats.Add(kvp.Value);
                }
            }

            if (orderedSeats.Count == 0)
            {
                return;
            }

            List<CardData> shuffledDeck = BuildShuffledStageDeck(rng);
            int deckIndex = 0;

            for (int cardSlot = 0; cardSlot < CardsPerStageHand; cardSlot++)
            {
                for (int s = 0; s < orderedSeats.Count; s++)
                {
                    if (deckIndex >= shuffledDeck.Count)
                    {
                        break;
                    }

                    CardData data = shuffledDeck[deckIndex++];
                    if (data != null)
                    {
                        orderedSeats[s].Hand.Add(new CardInstance(data, orderedSeats[s].SeatId));
                    }
                }
            }

            for (int s = 0; s < orderedSeats.Count; s++)
            {
                SeatId seat = orderedSeats[s].SeatId;
                OnHandUpdated?.Invoke(seat);
                OnStagedCardsChanged?.Invoke(seat);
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
