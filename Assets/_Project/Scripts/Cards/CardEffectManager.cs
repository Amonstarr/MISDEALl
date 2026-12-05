using System;
using System.Collections.Generic;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Immutable summary returned by CardEffectManager after resolving all 8 deterministic steps.
    /// </summary>
    public sealed class RoundResolutionResult
    {
        public Dictionary<SeatId, int> InitialBasePower { get; } = new Dictionary<SeatId, int>();
        public Dictionary<SeatId, int> PostFlatPower { get; } = new Dictionary<SeatId, int>();
        public Dictionary<SeatId, float> PercentMultiplier { get; } = new Dictionary<SeatId, float>();
        public Dictionary<SeatId, int> FinalPower { get; } = new Dictionary<SeatId, int>();
        public Dictionary<SeatId, List<int>> FinalCardPowers { get; } = new Dictionary<SeatId, List<int>>();

        public SeatId? RawWinner { get; set; }
        public SeatId? FinalWinner { get; set; }
        public bool WasReversalSteal { get; set; }
        public List<string> EffectLogs { get; } = new List<string>();
    }

    /// <summary>
    /// Resolves a 4-seat round using the exact 8-step deterministic order to prevent loops or order bugs.
    /// </summary>
    public static class CardEffectManager
    {
        public const int FallenCarryOverBonus = 5;
        public const int BerserkerBonus = 3;
        public const int SaboteurPenalty = 3;
        public const int GamblerWinBonus = 6;
        public const int GamblerLossPenalty = -3;
        public const float GuardReductionStep = 0.20f;
        public const float MinMultiplierCap = 0.40f; // Max 60% reduction

        private static readonly SeatId[] SeatOrder =
        {
            SeatId.Player,
            SeatId.AI_Left,
            SeatId.AI_Top,
            SeatId.AI_Right
        };

        public static RoundResolutionResult ResolveRound(
            IReadOnlyDictionary<SeatId, IReadOnlyList<CardInstance>> playedBySeat,
            IReadOnlyDictionary<SeatId, ParticipantState> participants,
            int currentRound,
            int roundsPerStage = 3,
            System.Random rng = null)
        {
            rng ??= new System.Random();
            var result = new RoundResolutionResult();

            var originalEffects = new Dictionary<SeatId, CardEffectType[]>();
            var workingPowers = new Dictionary<SeatId, int[]>();
            var effectiveEffects = new Dictionary<SeatId, CardEffectType[]>();
            var carryOverFallenBonus = new Dictionary<SeatId, int>();
            var runningPower = new Dictionary<SeatId, int>();
            var pendingAvengerSnapshot = new Dictionary<SeatId, int>();

            // -----------------------------------------------------------------
            // STEP 1: Base Power
            // -----------------------------------------------------------------
            foreach (SeatId seat in SeatOrder)
            {
                IReadOnlyList<CardInstance> cards = playedBySeat[seat];
                int count = cards.Count;
                var origEff = new CardEffectType[count];
                var workPow = new int[count];
                var effEff = new CardEffectType[count];
                int baseSum = 0;

                for (int i = 0; i < count; i++)
                {
                    CardInstance c = cards[i];
                    c.ResetRoundRuntimeState();
                    origEff[i] = c.Data.EffectType;
                    workPow[i] = c.Data.BasePower;
                    effEff[i] = c.Data.EffectType;
                    baseSum += c.Data.BasePower;
                }

                originalEffects[seat] = origEff;
                workingPowers[seat] = workPow;
                effectiveEffects[seat] = effEff;
                result.InitialBasePower[seat] = baseSum;
            }

            // -----------------------------------------------------------------
            // STEP 2: Joker Copy (no recursive/extra copy if target is Joker)
            // -----------------------------------------------------------------
            foreach (SeatId seat in SeatOrder)
            {
                IReadOnlyList<CardInstance> cards = playedBySeat[seat];
                for (int i = 0; i < cards.Count; i++)
                {
                    if (originalEffects[seat][i] != CardEffectType.Joker)
                    {
                        continue;
                    }

                    var opponentCards = new List<CardInstance>(9);
                    foreach (SeatId opp in SeatOrder)
                    {
                        if (opp == seat)
                        {
                            continue;
                        }
                        IReadOnlyList<CardInstance> oppList = playedBySeat[opp];
                        for (int j = 0; j < oppList.Count; j++)
                        {
                            opponentCards.Add(oppList[j]);
                        }
                    }

                    if (opponentCards.Count == 0)
                    {
                        continue;
                    }

                    CardInstance picked = opponentCards[rng.Next(opponentCards.Count)];
                    CardInstance jokerCard = cards[i];

                    if (picked.Data.EffectType == CardEffectType.Joker)
                    {
                        // Prevent infinite loops: copying another Joker yields no extra copy.
                        workingPowers[seat][i] = jokerCard.Data.BasePower;
                        effectiveEffects[seat][i] = CardEffectType.None;
                        jokerCard.CopiedCard = picked.Data;
                        jokerCard.WorkingPower = workingPowers[seat][i];
                        jokerCard.EffectiveEffect = CardEffectType.None;

                        result.EffectLogs.Add($"{FormatSeatName(participants, seat)} Joker targeted another Joker (no extra copy).");
                    }
                    else
                    {
                        workingPowers[seat][i] = picked.Data.BasePower;
                        effectiveEffects[seat][i] = picked.Data.EffectType;
                        jokerCard.CopiedCard = picked.Data;
                        jokerCard.WorkingPower = picked.Data.BasePower;
                        jokerCard.EffectiveEffect = picked.Data.EffectType;

                        result.EffectLogs.Add($"{FormatSeatName(participants, seat)} Joker copied {picked.Data.CardName} ({picked.Data.BasePower}).");
                    }
                }
            }

            // -----------------------------------------------------------------
            // STEP 3: Carry-Over Flat Buffs (Pending Fallen from previous round)
            // -----------------------------------------------------------------
            foreach (SeatId seat in SeatOrder)
            {
                ParticipantState p = participants[seat];
                int stacks = p.PendingFallenStacks;
                p.PendingFallenStacks = 0;

                int bonus = stacks * FallenCarryOverBonus;
                carryOverFallenBonus[seat] = bonus;

                if (bonus > 0)
                {
                    result.EffectLogs.Add($"{FormatSeatName(participants, seat)} triggered Fallen (+{bonus} Power).");
                }
            }

            // -----------------------------------------------------------------
            // STEP 4: Current Flat Modifiers (Saboteur -> sum -> Berserker -> Gambler)
            // -----------------------------------------------------------------
            // 4a. Saboteur: reduce each opponent's single highest-power card by 3 (min 0)
            foreach (SeatId owner in SeatOrder)
            {
                CardEffectType[] effects = effectiveEffects[owner];
                for (int i = 0; i < effects.Length; i++)
                {
                    if (effects[i] != CardEffectType.Saboteur)
                    {
                        continue;
                    }

                    foreach (SeatId opp in SeatOrder)
                    {
                        if (opp == owner)
                        {
                            continue;
                        }

                        int[] oppPowers = workingPowers[opp];
                        int bestIdx = -1;
                        int bestPower = int.MinValue;
                        for (int slot = 0; slot < oppPowers.Length; slot++)
                        {
                            if (oppPowers[slot] > bestPower)
                            {
                                bestPower = oppPowers[slot];
                                bestIdx = slot;
                            }
                        }

                        if (bestIdx >= 0)
                        {
                            int before = oppPowers[bestIdx];
                            int after = Mathf.Max(0, before - SaboteurPenalty);
                            oppPowers[bestIdx] = after;
                        }
                    }

                    result.EffectLogs.Add($"{FormatSeatName(participants, owner)} triggered Saboteur (-3 to opponents' top card).");
                }
            }

            // Sum working card powers + carry-over Fallen bonus, and update CardInstance.WorkingPower
            foreach (SeatId seat in SeatOrder)
            {
                int sum = carryOverFallenBonus[seat];
                int[] powers = workingPowers[seat];
                IReadOnlyList<CardInstance> cards = playedBySeat[seat];
                var slotPowers = new List<int>(powers.Length);

                for (int i = 0; i < powers.Length; i++)
                {
                    sum += powers[i];
                    cards[i].WorkingPower = powers[i];
                    cards[i].EffectiveEffect = effectiveEffects[seat][i];
                    slotPowers.Add(powers[i]);
                }

                runningPower[seat] = sum;
                result.FinalCardPowers[seat] = slotPowers;
            }

            // 4b. Berserker: compare initial Base Power vs highest opponent Base Power
            foreach (SeatId owner in SeatOrder)
            {
                int highestOppBase = int.MinValue;
                foreach (SeatId opp in SeatOrder)
                {
                    if (opp == owner)
                    {
                        continue;
                    }
                    if (result.InitialBasePower[opp] > highestOppBase)
                    {
                        highestOppBase = result.InitialBasePower[opp];
                    }
                }

                CardEffectType[] effects = effectiveEffects[owner];
                for (int i = 0; i < effects.Length; i++)
                {
                    if (effects[i] != CardEffectType.Berserker)
                    {
                        continue;
                    }

                    if (result.InitialBasePower[owner] < highestOppBase)
                    {
                        runningPower[owner] += BerserkerBonus;
                        result.EffectLogs.Add($"{FormatSeatName(participants, owner)} triggered Berserker (+{BerserkerBonus} Power).");
                    }
                    else
                    {
                        result.EffectLogs.Add($"{FormatSeatName(participants, owner)} Berserker did not trigger (Base Power not lower).");
                    }
                }
            }

            // 4c. Gambler: 50/50 for +6 or -3 Power
            foreach (SeatId owner in SeatOrder)
            {
                CardEffectType[] effects = effectiveEffects[owner];
                for (int i = 0; i < effects.Length; i++)
                {
                    if (effects[i] != CardEffectType.Gambler)
                    {
                        continue;
                    }

                    bool heads = rng.Next(2) == 0;
                    int delta = heads ? GamblerWinBonus : GamblerLossPenalty;
                    runningPower[owner] += delta;
                    string deltaText = delta >= 0 ? $"+{delta}" : delta.ToString();
                    result.EffectLogs.Add($"{FormatSeatName(participants, owner)} Gambler rolled {deltaText} Power.");
                }
            }

            // Clamp post-flat power at minimum 0 before percentage multipliers
            foreach (SeatId seat in SeatOrder)
            {
                runningPower[seat] = Mathf.Max(0, runningPower[seat]);
                result.PostFlatPower[seat] = runningPower[seat];
            }

            // -----------------------------------------------------------------
            // STEP 5: Percentage Modifiers (Guard + Pending Avenger, capped at -60%)
            // -----------------------------------------------------------------
            foreach (SeatId seat in SeatOrder)
            {
                ParticipantState p = participants[seat];
                pendingAvengerSnapshot[seat] = p.PendingAvengerStacks;
                p.PendingAvengerStacks = 0;

                if (pendingAvengerSnapshot[seat] > 0)
                {
                    result.EffectLogs.Add($"{FormatSeatName(participants, seat)} triggered Avenger (-20% to opponents).");
                }

                int guardCount = CountEffect(effectiveEffects[seat], CardEffectType.Guard);
                if (guardCount > 0)
                {
                    result.EffectLogs.Add($"{FormatSeatName(participants, seat)} triggered Guard (-20% to opponents).");
                }
            }

            foreach (SeatId target in SeatOrder)
            {
                int reductionStacks = 0;
                foreach (SeatId opp in SeatOrder)
                {
                    if (opp == target)
                    {
                        continue;
                    }
                    reductionStacks += CountEffect(effectiveEffects[opp], CardEffectType.Guard);
                    reductionStacks += pendingAvengerSnapshot[opp];
                }

                float multiplier = reductionStacks > 0
                    ? Mathf.Max(MinMultiplierCap, Mathf.Pow(1f - GuardReductionStep, reductionStacks))
                    : 1f;

                int finalPow = Mathf.Max(0, Mathf.RoundToInt(runningPower[target] * multiplier));
                result.PercentMultiplier[target] = multiplier;
                result.FinalPower[target] = finalPow;
                participants[target].LastFinalPower = finalPow;
            }

            // -----------------------------------------------------------------
            // STEP 6: Raw Round Result (Strictly highest FinalPower, else Draw)
            // -----------------------------------------------------------------
            int bestFinal = int.MinValue;
            SeatId? rawWinner = null;
            bool tieForFirst = false;

            foreach (SeatId seat in SeatOrder)
            {
                int p = result.FinalPower[seat];
                if (p > bestFinal)
                {
                    bestFinal = p;
                    rawWinner = seat;
                    tieForFirst = false;
                }
                else if (p == bestFinal)
                {
                    tieForFirst = true;
                }
            }

            result.RawWinner = tieForFirst ? null : rawWinner;

            // -----------------------------------------------------------------
            // STEP 7: Reversal Check (non-winners only; lowest FinalPower breaks ties)
            // -----------------------------------------------------------------
            var reversalCandidates = new List<SeatId>();
            foreach (SeatId seat in SeatOrder)
            {
                if (result.RawWinner.HasValue && result.RawWinner.Value == seat)
                {
                    continue;
                }

                if (CountEffect(effectiveEffects[seat], CardEffectType.Reversal) > 0)
                {
                    reversalCandidates.Add(seat);
                }
            }

            if (reversalCandidates.Count == 0)
            {
                result.FinalWinner = result.RawWinner;
                result.WasReversalSteal = false;
            }
            else if (reversalCandidates.Count == 1)
            {
                SeatId thief = reversalCandidates[0];
                result.FinalWinner = thief;
                result.WasReversalSteal = true;
                result.EffectLogs.Add($"Reversal! {FormatSeatName(participants, thief)} flipped a loss into a Round Win!");
            }
            else
            {
                // Multiple non-winners played Reversal -> lowest FinalPower wins; tie -> Draw
                int lowestPow = int.MaxValue;
                SeatId? lowestSeat = null;
                bool tieForLowest = false;

                for (int i = 0; i < reversalCandidates.Count; i++)
                {
                    SeatId candidate = reversalCandidates[i];
                    int pow = result.FinalPower[candidate];
                    if (pow < lowestPow)
                    {
                        lowestPow = pow;
                        lowestSeat = candidate;
                        tieForLowest = false;
                    }
                    else if (pow == lowestPow)
                    {
                        tieForLowest = true;
                    }
                }

                result.FinalWinner = tieForLowest ? null : lowestSeat;
                result.WasReversalSteal = result.FinalWinner.HasValue;

                if (result.FinalWinner.HasValue)
                {
                    result.EffectLogs.Add($"Double Reversal! {FormatSeatName(participants, result.FinalWinner.Value)} had the lowest Power ({lowestPow}) and stole the Round!");
                }
                else
                {
                    result.EffectLogs.Add("Multiple Reversals tied at lowest Power! Round ends in a Draw.");
                }
            }

            if (result.FinalWinner.HasValue)
            {
                ParticipantState winnerState = participants[result.FinalWinner.Value];
                winnerState.RoundWins++;
                winnerState.TotalMatchRoundWins++;
            }

            // -----------------------------------------------------------------
            // STEP 8: Queue Lose-to-Win Triggers (Fallen & Avenger for next round only)
            // -----------------------------------------------------------------
            bool canCarryOverToNextRound = currentRound < roundsPerStage;
            foreach (SeatId seat in SeatOrder)
            {
                ParticipantState p = participants[seat];
                if (!canCarryOverToNextRound)
                {
                    p.PendingFallenStacks = 0;
                    p.PendingAvengerStacks = 0;
                    continue;
                }

                bool didWin = result.FinalWinner.HasValue && result.FinalWinner.Value == seat;
                if (didWin)
                {
                    continue;
                }

                int fallenCount = CountEffect(effectiveEffects[seat], CardEffectType.Fallen);
                int avengerCount = CountEffect(effectiveEffects[seat], CardEffectType.Avenger);

                if (fallenCount > 0)
                {
                    p.PendingFallenStacks += fallenCount;
                    result.EffectLogs.Add($"{FormatSeatName(participants, seat)} queued Fallen (+{fallenCount * FallenCarryOverBonus} next round).");
                }
                if (avengerCount > 0)
                {
                    p.PendingAvengerStacks += avengerCount;
                    result.EffectLogs.Add($"{FormatSeatName(participants, seat)} queued Avenger (-20% to opponents next round).");
                }
            }

            return result;
        }

        private static int CountEffect(CardEffectType[] effects, CardEffectType target)
        {
            int count = 0;
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i] == target)
                {
                    count++;
                }
            }
            return count;
        }

        private static string FormatSeatName(IReadOnlyDictionary<SeatId, ParticipantState> participants, SeatId seat)
        {
            if (participants != null && participants.TryGetValue(seat, out ParticipantState state) && !string.IsNullOrEmpty(state.DisplayName))
            {
                return state.DisplayName;
            }
            return seat.ToString();
        }
    }
}
