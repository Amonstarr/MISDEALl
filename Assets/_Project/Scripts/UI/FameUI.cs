using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Top-right HUD displaying Fame Level, Win/Lose Streak badges, and the Interpol Warning highlight.
    /// </summary>
    public class FameUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Text fameLevelText;
        [SerializeField] private Text winStreakText;
        [SerializeField] private Text loseStreakText;
        [SerializeField] private GameObject interpolWarningBanner;
        [SerializeField] private Image interpolWarningBg;
        [SerializeField] private Text interpolWarningText;

        [Header("Palette")]
        [SerializeField] private Color lowFameColor = new Color(0.75f, 0.72f, 0.65f, 1f);
        [SerializeField] private Color mediumFameColor = new Color(0.79f, 0.64f, 0.16f, 1f);
        [SerializeField] private Color highFameColor = new Color(0.92f, 0.30f, 0.24f, 1f);

        private bool warningActive;

        public void SetReferences(
            Text fameTxt,
            Text winTxt,
            Text loseTxt,
            GameObject warningObj,
            Image warningBg,
            Text warningTxt)
        {
            fameLevelText = fameTxt;
            winStreakText = winTxt;
            loseStreakText = loseTxt;
            interpolWarningBanner = warningObj;
            interpolWarningBg = warningBg;
            interpolWarningText = warningTxt;
        }

        public void UpdateDisplay(FameLevel fame, int winStreak, int loseStreak, bool showInterpolWarning)
        {
            warningActive = showInterpolWarning;

            if (fameLevelText != null)
            {
                fameLevelText.text = $"FAME: {fame.ToString().ToUpperInvariant()}";
                fameLevelText.color = fame switch
                {
                    FameLevel.High => highFameColor,
                    FameLevel.Medium => mediumFameColor,
                    _ => lowFameColor
                };
            }

            if (winStreakText != null)
            {
                winStreakText.text = $"WIN STREAK: {winStreak}/{FameManager.InterpolTriggerWinStreak}";
            }

            if (loseStreakText != null)
            {
                loseStreakText.text = $"LOSE STREAK: {loseStreak}/{FameManager.DebtCollectorTriggerLoseStreak}";
            }

            if (interpolWarningBanner != null)
            {
                interpolWarningBanner.SetActive(showInterpolWarning);
            }

            if (interpolWarningText != null && showInterpolWarning)
            {
                interpolWarningText.text = "INTERPOL WARNING: 1 MORE WIN = ARREST!";
            }
        }

        private void Update()
        {
            if (!warningActive || interpolWarningBg == null)
            {
                return;
            }

            float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.5f));
            interpolWarningBg.color = new Color(0.72f, 0.12f, 0.14f, pulse);
        }
    }
}
