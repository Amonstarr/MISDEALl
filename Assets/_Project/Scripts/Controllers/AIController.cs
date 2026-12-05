using System.Collections.Generic;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Controllers
{
    /// <summary>
    /// Lightweight heuristic AI for one non-human table seat (zero ML, zero networking).
    /// Evaluates 3-card combinations from remaining hand based on RoundWins lead/deficit,
    /// round index, and seat personality.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        [SerializeField] private SeatId seatId = SeatId.AI_Left;
        [SerializeField] private AIPersonality personality = AIPersonality.Aggressive;

        private System.Random rng;

        public SeatId SeatId => seatId;
        public AIPersonality Personality => personality;

        public void Configure(SeatId assignedSeat, AIPersonality assignedPersonality, int? seed = null)
        {
            seatId = assignedSeat;
            personality = assignedPersonality;
            rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        private void Awake()
        {
            rng ??= new System.Random();
        }

        /// <summary>
        /// Picks 3 cards from the AI's remaining hand for the current round.
        /// </summary>
        public List<CardInstance> ChooseThreeCards(
            ParticipantState selfState,
            IReadOnlyDictionary<SeatId, ParticipantState> allParticipants,
            int currentRound,
            int roundsPerStage = 3)
        {
            var hand = selfState.Hand;
            if (hand.Count <= CardManager.CardsPerRoundPlay)
            {
                return new List<CardInstance>(hand);
            }

            int highestOtherWins = 0;
            foreach (var kvp in allParticipants)
            {
                if (kvp.Key == selfState.SeatId)
                {
                    continue;
                }
                if (kvp.Value.RoundWins > highestOtherWins)
                {
                    highestOtherWins = kvp.Value.RoundWins;
                }
            }

            int winDelta = selfState.RoundWins - highestOtherWins;
            bool isLeading = winDelta > 0;
            bool isBehind = winDelta < 0;
            bool isFinalRound = currentRound >= roundsPerStage;

            // Evaluate all C(n, 3) combinations (at most 84 when n=9).
            float bestScore = float.NegativeInfinity;
            int bestA = 0, bestB = 1, bestC = 2;

            for (int a = 0; a < hand.Count - 2; a++)
            {
                for (int b = a + 1; b < hand.Count - 1; b++)
                {
                    for (int c = b + 1; c < hand.Count; c++)
                    {
                        float score = ScoreCombination(
                            hand[a], hand[b], hand[c],
                            selfState, isLeading, isBehind, isFinalRound);

                        // Small jitter so identical ties vary naturally across games.
                        score += (float)(rng.NextDouble() * 0.65);

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestA = a;
                            bestB = b;
                            bestC = c;
                        }
                    }
                }
            }

            return new List<CardInstance>(3) { hand[bestA], hand[bestB], hand[bestC] };
        }

        private float ScoreCombination(
            CardInstance c1,
            CardInstance c2,
            CardInstance c3,
            ParticipantState selfState,
            bool isLeading,
            bool isBehind,
            bool isFinalRound)
        {
            float score = 0f;
            CardInstance[] trio = { c1, c2, c3 };

            bool hasKnight = false;
            bool hasReversal = false;
            bool hasFallen = false;
            bool hasAvenger = false;
            int totalBasePower = 0;

            for (int i = 0; i < 3; i++)
            {
                CardData d = trio[i].Data;
                totalBasePower += d.BasePower;
                score += ScoreSingleCard(d, selfState, isLeading, isBehind, isFinalRound);

                switch (d.EffectType)
                {
                    case CardEffectType.None:
                        hasKnight = true;
                        break;
                    case CardEffectType.Reversal:
                        hasReversal = true;
                        break;
                    case CardEffectType.Fallen:
                        hasFallen = true;
                        break;
                    case CardEffectType.Avenger:
                        hasAvenger = true;
                        break;
                }
            }

            // Combo synergies & anti-synergies
            if (hasReversal && hasKnight)
            {
                // Reversal wants a low-power dump hand, not Knight's 8 base power.
                score -= 5.5f;
            }

            if (hasReversal && totalBasePower <= 10)
            {
                // Deliberate low-power steal setup.
                score += personality == AIPersonality.Trickster ? 5.5f : 3.0f;
            }

            if (!isFinalRound && hasFallen && hasAvenger && isBehind)
            {
                // Strong lose-to-win setup when throwing a round early.
                score += 4.0f;
            }

            if (selfState.PendingFallenStacks > 0 || selfState.PendingAvengerStacks > 0)
            {
                // Capitalize on carry-over buffs with higher base power.
                score += totalBasePower * 0.35f;
                if (hasReversal)
                {
                    score -= 3.5f;
                }
            }

            return score;
        }

        private float ScoreSingleCard(
            CardData card,
            ParticipantState selfState,
            bool isLeading,
            bool isBehind,
            bool isFinalRound)
        {
            float s = card.BasePower;

            switch (card.EffectType)
            {
                case CardEffectType.None: // Knight (8)
                    s += isLeading ? 2.8f : (isFinalRound ? 2.2f : 0.8f);
                    if (personality == AIPersonality.Aggressive) s += 2.2f;
                    break;

                case CardEffectType.Berserker: // 6 + conditional 3
                    s += isBehind ? 2.5f : 1.0f;
                    if (personality == AIPersonality.Aggressive) s += 2.0f;
                    break;

                case CardEffectType.Guard: // 5 + -20% all opponents
                    s += isLeading ? 4.2f : 2.6f;
                    if (personality == AIPersonality.Defensive) s += 2.4f;
                    if (personality == AIPersonality.Aggressive) s += 1.2f;
                    break;

                case CardEffectType.Saboteur: // 4 + -3 top card per opponent
                    s += 2.8f;
                    if (personality == AIPersonality.Defensive) s += 1.8f;
                    if (personality == AIPersonality.Aggressive) s += 1.5f;
                    break;

                case CardEffectType.Fallen: // 2 + next round +5 on loss
                    if (isFinalRound)
                    {
                        s -= 4.5f; // Next round does not exist in Round 3.
                    }
                    else
                    {
                        s += isBehind ? 3.8f : 1.8f;
                        if (personality == AIPersonality.Defensive) s += 1.5f;
                    }
                    break;

                case CardEffectType.Avenger: // 3 + next round -20% on loss
                    if (isFinalRound)
                    {
                        s -= 4.0f;
                    }
                    else
                    {
                        s += isBehind ? 3.5f : 1.6f;
                        if (personality == AIPersonality.Defensive) s += 1.8f;
                    }
                    break;

                case CardEffectType.Joker: // 4 + random opponent card copy
                    s += 2.4f;
                    if (personality == AIPersonality.Trickster) s += 2.8f;
                    break;

                case CardEffectType.Gambler: // 3 + 50% (+6/-3)
                    s += isBehind ? 2.4f : 0.6f;
                    if (personality == AIPersonality.Trickster) s += 2.2f;
                    break;

                case CardEffectType.Reversal: // 3 + steal win on loss
                    s += isBehind ? 4.2f : (isLeading ? 0.5f : 2.2f);
                    if (personality == AIPersonality.Trickster) s += 3.2f;
                    break;
            }

            return s;
        }
    }
}
