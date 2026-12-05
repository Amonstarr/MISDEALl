using System;
using UnityEngine;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Tracks Fame Level and Win/Lose streaks separately for the Human Player,
    /// triggers the Interpol Warning at WinStreak == 2, and evaluates the 3 Endings.
    /// </summary>
    public class FameManager : MonoBehaviour
    {
        public const int InterpolTriggerWinStreak = 3;
        public const int InterpolWarningWinStreak = 2;
        public const int DebtCollectorTriggerLoseStreak = 2;

        [Header("Initial Settings")]
        [SerializeField] private FameLevel startingFame = FameLevel.Low;

        public FameLevel CurrentFame { get; private set; }
        public int WinStreak { get; private set; }
        public int LoseStreak { get; private set; }
        public bool IsInterpolWarningActive => WinStreak == InterpolWarningWinStreak;

        public event Action<FameLevel, int, int, bool> OnFameStateChanged;

        public void ResetForNewMatch()
        {
            CurrentFame = startingFame;
            WinStreak = 0;
            LoseStreak = 0;
            EmitState();
        }

        /// <summary>
        /// Updates Fame and Streaks after a Stage completes and returns any triggered EndingType.
        /// </summary>
        public EndingType ProcessStageResult(StageOutcome outcome, int completedStage, int totalStages)
        {
            switch (outcome)
            {
                case StageOutcome.Win:
                    CurrentFame = (FameLevel)Mathf.Clamp((int)CurrentFame + 1, (int)FameLevel.Low, (int)FameLevel.High);
                    WinStreak++;
                    LoseStreak = 0;
                    break;

                case StageOutcome.Loss:
                    CurrentFame = (FameLevel)Mathf.Clamp((int)CurrentFame - 1, (int)FameLevel.Low, (int)FameLevel.High);
                    LoseStreak++;
                    WinStreak = 0;
                    break;

                case StageOutcome.Draw:
                    // Fame unchanged; both streaks reset on Draw.
                    WinStreak = 0;
                    LoseStreak = 0;
                    break;
            }

            EmitState();

            // 1. Interpol Ending (Game Over): immediate when WinStreak >= 3
            if (WinStreak >= InterpolTriggerWinStreak)
            {
                return EndingType.Interpol;
            }

            // 2. Debt Collector Ending (Game Over): immediate when LoseStreak >= 2
            if (LoseStreak >= DebtCollectorTriggerLoseStreak)
            {
                return EndingType.DebtCollector;
            }

            // 3. Escaped Ending (Victory): survived all 5 Stages without Game Over
            if (completedStage >= totalStages)
            {
                return EndingType.Escaped;
            }

            return EndingType.None;
        }

        private void EmitState()
        {
            OnFameStateChanged?.Invoke(CurrentFame, WinStreak, LoseStreak, IsInterpolWarningActive);
        }
    }
}
