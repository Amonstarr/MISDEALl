using System;
using System.Collections.Generic;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Controllers;
using ThePerfectLoser.Core;
using UnityEditor;
using UnityEngine;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Deterministic verification suite covering all 9 cards, 8-step effect resolution,
    /// Joker anti-loop, Reversal tiebreak, Fame/Streaks, and all 3 Endings.
    /// </summary>
    public static class LogicVerificationRunner
    {
        [MenuItem("Tools/ThePerfectLoser/Run Deterministic Verification")]
        public static void RunFromMenu()
        {
            RunAllChecks();
            Debug.Log("[ThePerfectLoser] ALL DETERMINISTIC LOGIC CHECKS PASSED.");
        }

        public static void RunAllChecks()
        {
            List<CardData> deck = CardData.CreateRuntimeDefaultDeck();
            try
            {
                var byId = new Dictionary<string, CardData>();
                foreach (var c in deck)
                {
                    byId[c.CardId] = c;
                }

                VerifyKnightAndRawDraw(byId);
                VerifyBerserkerAndSaboteur(byId);
                VerifyGuardAndMax60PercentCap(byId);
                VerifyJokerCopyingJokerNoLoop(byId);
                VerifyReversalLowestPowerTiebreak(byId);
                VerifyFallenAndAvengerCarryOverAndStageReset(byId);
                VerifyGamblerBounds(byId);
                VerifyFameStreaksAndAllThreeEndings();
                VerifyDeckCompositionAndRandomDeal(deck);
                VerifyFullAiSimulationMatches(deck);
            }
            finally
            {
                for (int i = 0; i < deck.Count; i++)
                {
                    if (deck[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(deck[i]);
                    }
                }
            }
        }

        private static Dictionary<SeatId, ParticipantState> CreateParticipants()
        {
            return new Dictionary<SeatId, ParticipantState>
            {
                [SeatId.Player] = new ParticipantState(SeatId.Player, "You", true),
                [SeatId.AI_Left] = new ParticipantState(SeatId.AI_Left, "AI_Left", false),
                [SeatId.AI_Top] = new ParticipantState(SeatId.AI_Top, "AI_Top", false),
                [SeatId.AI_Right] = new ParticipantState(SeatId.AI_Right, "AI_Right", false)
            };
        }

        private static List<CardInstance> MakeTrio(SeatId seat, CardData a, CardData b, CardData c)
        {
            return new List<CardInstance>
            {
                new CardInstance(a, seat),
                new CardInstance(b, seat),
                new CardInstance(c, seat)
            };
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException($"Verification failed: {message}");
            }
        }

        private static void VerifyKnightAndRawDraw(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["knight"], d["fallen"], d["fallen"]),   // 8+2+2 = 12
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["knight"], d["fallen"], d["fallen"]), // 12
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),   // 6
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"]) // 6
            };

            var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(42));
            Assert(res.RawWinner == null, "Tied top score must produce RawWinner == null");
            Assert(res.FinalWinner == null, "Tied top score without Reversal must produce FinalWinner == null");
            Assert(p[SeatId.Player].RoundWins == 0 && p[SeatId.AI_Left].RoundWins == 0, "No seat gains RoundWin on Draw");
        }

        private static void VerifyBerserkerAndSaboteur(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            // Player: Knight(8) + Berserker(6) + Fallen(2) = 16 base
            // AI_Left: Knight(8) + Knight(8) + Saboteur(4) = 20 base (highest opp base = 20)
            // AI_Top: Fallen(2) + Fallen(2) + Fallen(2) = 6
            // AI_Right: Fallen(2) + Fallen(2) + Fallen(2) = 6
            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["knight"], d["berserker"], d["fallen"]),
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["knight"], d["knight"], d["saboteur"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"])
            };

            var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(1));
            // Saboteur hits Player's Knight (8 -> 5): 5+6+2 = 13, then Berserker triggers (+3 because 16 < 20) => 16
            Assert(res.FinalPower[SeatId.Player] == 16, $"Expected Player FinalPower 16, got {res.FinalPower[SeatId.Player]}");
            Assert(res.FinalPower[SeatId.AI_Left] == 20, $"Expected AI_Left FinalPower 20, got {res.FinalPower[SeatId.AI_Left]}");
            Assert(res.FinalWinner == SeatId.AI_Left, "AI_Left should win 20 vs 16");
        }

        private static void VerifyGuardAndMax60PercentCap(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            // AI_Left, AI_Top, AI_Right each play 2 Guards = 6 opponent Guard stacks targeting Player!
            // Multiplicative 0.8^6 = 0.262144, capped at 0.40f (max 60% reduction).
            // Player plays Knight(8)+Knight(8)+Knight(8) = 24 -> 24 * 0.40 = 9.6 -> RoundToInt = 10
            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["knight"], d["knight"], d["knight"]),
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["guard"], d["guard"], d["fallen"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["guard"], d["guard"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["guard"], d["guard"], d["fallen"])
            };

            var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(7));
            Assert(Mathf.Approximately(res.PercentMultiplier[SeatId.Player], 0.40f),
                $"Expected 0.40 multiplier cap, got {res.PercentMultiplier[SeatId.Player]}");
            Assert(res.FinalPower[SeatId.Player] == 10,
                $"Expected capped FinalPower 10, got {res.FinalPower[SeatId.Player]}");
        }

        private static void VerifyJokerCopyingJokerNoLoop(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            // All opponents play ONLY Jokers; Player's Joker MUST pick a Joker and treat as no extra copy without hanging.
            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["joker"], d["knight"], d["knight"]),
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["joker"], d["joker"], d["joker"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["joker"], d["joker"], d["joker"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["joker"], d["joker"], d["joker"])
            };

            var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(99));
            Assert(res.FinalPower[SeatId.Player] == 20, "Player 4 + 8 + 8 = 20 when Joker copies Joker");
            Assert(res.FinalWinner == SeatId.Player, "Player wins 20 vs 12");
        }

        private static void VerifyReversalLowestPowerTiebreak(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            // AI_Right has raw highest power (24).
            // Player (9) and AI_Left (10) both lose and both play Reversal -> Player (lowest FinalPower = 9) must steal!
            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["reversal"], d["gambler"], d["gambler"]), // wait use fallen(2)+avenger(3) -> 3+2+3=8
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["reversal"], d["guard"], d["fallen"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["knight"], d["knight"], d["knight"])
            };
            // Replace Player with deterministic Fallen(2)+Avenger(3)+Reversal(3) = 8; AI_Left has Reversal(3)+Avenger(3)+Avenger(3) = 9 (no Guard so Player stays 8)
            played[SeatId.Player] = MakeTrio(SeatId.Player, d["reversal"], d["fallen"], d["avenger"]);
            played[SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["reversal"], d["avenger"], d["avenger"]);

            var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(5));
            Assert(res.RawWinner == SeatId.AI_Right, "AI_Right should be raw power winner (24)");
            Assert(res.FinalWinner == SeatId.Player, $"Lowest-power Reversal (Player=8 vs AI_Left=9) must win, got {res.FinalWinner}");
            Assert(res.WasReversalSteal, "WasReversalSteal should be true");
        }

        private static void VerifyFallenAndAvengerCarryOverAndStageReset(Dictionary<string, CardData> d)
        {
            var p = CreateParticipants();
            // Round 1: Player plays Fallen + Avenger and loses -> queues 1 Fallen (+5) & 1 Avenger (-20% to opps) for Round 2
            var r1 = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["fallen"], d["avenger"], d["fallen"]), // 2 Fallen + 1 Avenger = 7
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["knight"], d["knight"], d["knight"]), // 24
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"])
            };
            CardEffectManager.ResolveRound(r1, p, 1, 3, new System.Random(10));
            Assert(p[SeatId.Player].PendingFallenStacks == 2, "Player should queue 2 Fallen stacks");
            Assert(p[SeatId.Player].PendingAvengerStacks == 1, "Player should queue 1 Avenger stack");

            // Round 2: Player plays Knight(8)+Knight(8)+Knight(8) = 24 + 10 (2x Fallen) = 34; AI_Left plays 20 * 0.8 = 16
            var r2 = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["knight"], d["knight"], d["knight"]),
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["knight"], d["knight"], d["saboteur"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"])
            };
            // Saboteur hits 1 Player Knight 8->5, so 5+8+8+10 = 31
            var res2 = CardEffectManager.ResolveRound(r2, p, 2, 3, new System.Random(11));
            Assert(res2.FinalPower[SeatId.Player] == 31, $"Expected Player 31 in R2, got {res2.FinalPower[SeatId.Player]}");
            Assert(res2.FinalPower[SeatId.AI_Left] == 16, $"Expected AI_Left 16 (-20% Avenger) in R2, got {res2.FinalPower[SeatId.AI_Left]}");
            Assert(p[SeatId.Player].PendingFallenStacks == 0 && p[SeatId.Player].PendingAvengerStacks == 0,
                "Carry-over stacks must clear after consumption");

            // Round 3: Losing with Fallen/Avenger in Round 3 must NOT carry over past Stage end
            var r3 = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
            {
                [SeatId.Player] = MakeTrio(SeatId.Player, d["fallen"], d["avenger"], d["knight"]),
                [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["knight"], d["knight"], d["knight"]),
                [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"])
            };
            CardEffectManager.ResolveRound(r3, p, 3, 3, new System.Random(12));
            Assert(p[SeatId.Player].PendingFallenStacks == 0 && p[SeatId.Player].PendingAvengerStacks == 0,
                "Round 3 must clear all pending carry-overs");
        }

        private static void VerifyGamblerBounds(Dictionary<string, CardData> d)
        {
            bool sawWin = false;
            bool sawLoss = false;
            for (int seed = 0; seed < 30; seed++)
            {
                var p = CreateParticipants();
                var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>
                {
                    [SeatId.Player] = MakeTrio(SeatId.Player, d["gambler"], d["fallen"], d["fallen"]), // base 7 -> +6=13 or -3=4
                    [SeatId.AI_Left] = MakeTrio(SeatId.AI_Left, d["fallen"], d["fallen"], d["fallen"]),
                    [SeatId.AI_Top] = MakeTrio(SeatId.AI_Top, d["fallen"], d["fallen"], d["fallen"]),
                    [SeatId.AI_Right] = MakeTrio(SeatId.AI_Right, d["fallen"], d["fallen"], d["fallen"])
                };
                var res = CardEffectManager.ResolveRound(played, p, 1, 3, new System.Random(seed));
                int fp = res.FinalPower[SeatId.Player];
                Assert(fp == 13 || fp == 4, $"Gambler produced unexpected power {fp}");
                if (fp == 13) sawWin = true;
                if (fp == 4) sawLoss = true;
            }
            Assert(sawWin && sawLoss, "Gambler must produce both +6 and -3 outcomes across seeds");
        }

        private static void VerifyFameStreaksAndAllThreeEndings()
        {
            var go = new GameObject("TempFameTest");
            try
            {
                var fm = go.AddComponent<FameManager>();

                // 1. Interpol Ending at 3 WinStreak (Warning at 2)
                fm.ResetForNewMatch();
                Assert(fm.ProcessStageResult(StageOutcome.Win, 1, 5) == EndingType.None, "Win 1 -> None");
                Assert(!fm.IsInterpolWarningActive && fm.CurrentFame == FameLevel.Medium, "Fame should rise to Medium");
                Assert(fm.ProcessStageResult(StageOutcome.Win, 2, 5) == EndingType.None, "Win 2 -> None");
                Assert(fm.IsInterpolWarningActive && fm.CurrentFame == FameLevel.High, "Interpol warning at WinStreak 2");
                Assert(fm.ProcessStageResult(StageOutcome.Win, 3, 5) == EndingType.Interpol, "Win 3 -> Interpol Ending");

                // 2. Debt Collector Ending at 2 LoseStreak (with Draw resetting streak)
                fm.ResetForNewMatch();
                Assert(fm.ProcessStageResult(StageOutcome.Win, 1, 5) == EndingType.None, "Win 1 -> None");
                Assert(fm.ProcessStageResult(StageOutcome.Draw, 2, 5) == EndingType.None, "Draw resets streaks");
                Assert(fm.WinStreak == 0 && fm.LoseStreak == 0 && fm.CurrentFame == FameLevel.Medium, "Draw preserves Fame, resets streaks");
                Assert(fm.ProcessStageResult(StageOutcome.Loss, 3, 5) == EndingType.None, "Loss 1 -> None");
                Assert(fm.ProcessStageResult(StageOutcome.Loss, 4, 5) == EndingType.DebtCollector, "Loss 2 -> DebtCollector Ending");

                // 3. Escaped Ending after Stage 5
                fm.ResetForNewMatch();
                Assert(fm.ProcessStageResult(StageOutcome.Win, 1, 5) == EndingType.None, "S1 Win");
                Assert(fm.ProcessStageResult(StageOutcome.Loss, 2, 5) == EndingType.None, "S2 Loss");
                Assert(fm.ProcessStageResult(StageOutcome.Win, 3, 5) == EndingType.None, "S3 Win");
                Assert(fm.ProcessStageResult(StageOutcome.Draw, 4, 5) == EndingType.None, "S4 Draw");
                Assert(fm.ProcessStageResult(StageOutcome.Win, 5, 5) == EndingType.Escaped, "S5 Win -> Escaped Victory");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void VerifyFullAiSimulationMatches(List<CardData> deck)
        {
            var go = new GameObject("TempSimTest");
            try
            {
                var fm = go.AddComponent<FameManager>();
                var aiPlayerSim = go.AddComponent<AIController>();
                var aiLeft = go.AddComponent<AIController>();
                var aiTop = go.AddComponent<AIController>();
                var aiRight = go.AddComponent<AIController>();

                aiPlayerSim.Configure(SeatId.Player, AIPersonality.Trickster, 101);
                aiLeft.Configure(SeatId.AI_Left, AIPersonality.Aggressive, 102);
                aiTop.Configure(SeatId.AI_Top, AIPersonality.Defensive, 103);
                aiRight.Configure(SeatId.AI_Right, AIPersonality.Trickster, 104);

                var ais = new Dictionary<SeatId, AIController>
                {
                    [SeatId.Player] = aiPlayerSim,
                    [SeatId.AI_Left] = aiLeft,
                    [SeatId.AI_Top] = aiTop,
                    [SeatId.AI_Right] = aiRight
                };

                var rng = new System.Random(2026);
                for (int match = 0; match < 25; match++)
                {
                    var participants = CreateParticipants();
                    fm.ResetForNewMatch();
                    EndingType ending = EndingType.None;

                    for (int stage = 1; stage <= StageManager.TotalStages && ending == EndingType.None; stage++)
                    {
                        foreach (var kvp in participants)
                        {
                            kvp.Value.ResetForStage();
                            foreach (var card in deck)
                            {
                                kvp.Value.Hand.Add(new CardInstance(card, kvp.Key));
                            }
                        }

                        for (int round = 1; round <= RoundManager.RoundsPerStage; round++)
                        {
                            var played = new Dictionary<SeatId, IReadOnlyList<CardInstance>>(4);
                            foreach (var kvp in participants)
                            {
                                var chosen = ais[kvp.Key].ChooseThreeCards(kvp.Value, participants, round, 3);
                                Assert(chosen.Count == 3, "AI must pick exactly 3 cards");
                                foreach (var c in chosen)
                                {
                                    Assert(kvp.Value.Hand.Remove(c), "Chosen card must come from hand");
                                    kvp.Value.DiscardedCards.Add(c);
                                }
                                played[kvp.Key] = chosen;
                            }

                            CardEffectManager.ResolveRound(played, participants, round, 3, rng);
                        }

                        foreach (var kvp in participants)
                        {
                            Assert(kvp.Value.Hand.Count == 0 && kvp.Value.DiscardedCards.Count == 9,
                                "All 9 cards must be used across 3 rounds");
                        }

                        StageOutcome outcome = StageManager.EvaluatePlayerStageOutcome(participants);
                        ending = fm.ProcessStageResult(outcome, stage, StageManager.TotalStages);
                    }

                    Assert(ending != EndingType.None, "Every simulated match must reach one of the 3 endings");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void VerifyDeckCompositionAndRandomDeal(List<CardData> definitions)
        {
            var go = new GameObject("DeckVerificationTemp");
            try
            {
                var cm = go.AddComponent<CardManager>();
                cm.SetCardDefinitions(definitions);

                var p1 = CreateParticipants();
                cm.DealStageHands(p1, new System.Random(100));

                var counts = new Dictionary<string, int>();
                int totalDealt = 0;
                foreach (var kvp in p1)
                {
                    Assert(kvp.Value.Hand.Count == CardManager.CardsPerStageHand,
                        $"Seat {kvp.Key} must receive 9 cards");
                    foreach (var card in kvp.Value.Hand)
                    {
                        totalDealt++;
                        string id = card.Data.CardId;
                        counts[id] = counts.TryGetValue(id, out int c) ? c + 1 : 1;
                    }
                }

                Assert(totalDealt == 36, "Total dealt cards across 4 seats must be 36");
                Assert(counts["knight"] == 7, "Knight count must be 7");
                Assert(counts["berserker"] == 5, "Berserker count must be 5");
                Assert(counts["guard"] == 6, "Guard count must be 6");
                Assert(counts["saboteur"] == 6, "Saboteur count must be 6");
                Assert(counts["fallen"] == 3, "Fallen count must be 3");
                Assert(counts["avenger"] == 2, "Avenger count must be 2");
                Assert(counts["joker"] == 2, "Trickster/Joker count must be 2");
                Assert(counts["gambler"] == 3, "Gambler count must be 3");
                Assert(counts["reversal"] == 2, "Reversal count must be 2");

                var p2 = CreateParticipants();
                cm.DealStageHands(p2, new System.Random(202));

                bool anyDifference = false;
                for (int i = 0; i < CardManager.CardsPerStageHand; i++)
                {
                    if (p1[SeatId.Player].Hand[i].Data.CardId != p2[SeatId.Player].Hand[i].Data.CardId)
                    {
                        anyDifference = true;
                        break;
                    }
                }
                Assert(anyDifference, "Player hand must be randomized across deals");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
