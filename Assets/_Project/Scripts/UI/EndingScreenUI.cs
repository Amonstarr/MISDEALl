using System;
using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Full-screen Noir ending overlay presenting Interpol, Debt Collector, or Escaped endings.
    /// </summary>
    public class EndingScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image accentBorderImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Ending Colors")]
        [SerializeField] private Color interpolColor = new Color(0.24f, 0.42f, 0.65f, 1f);
        [SerializeField] private Color debtCollectorColor = new Color(0.65f, 0.14f, 0.16f, 1f);
        [SerializeField] private Color escapedColor = new Color(0.79f, 0.64f, 0.16f, 1f);

        public void SetReferences(
            GameObject root,
            Image border,
            Text title,
            Text subtitle,
            Text summary,
            Button replayBtn,
            Button menuBtn)
        {
            panelRoot = root;
            accentBorderImage = border;
            titleText = title;
            subtitleText = subtitle;
            summaryText = summary;
            playAgainButton = replayBtn;
            mainMenuButton = menuBtn;
        }

        public void BindButtons(Action onReplay, Action onMainMenu)
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(() => onReplay?.Invoke());
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(() => onMainMenu?.Invoke());
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void Show(EndingType ending, FameLevel finalFame, int winStreak, int totalRoundWins)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            string title;
            string subtitle;
            string body;
            Color accent;

            switch (ending)
            {
                case EndingType.Interpol:
                    title = "CAPTURED BY INTERPOL";
                    subtitle = "GAME OVER — TOO FAMOUS TO HIDE";
                    body = "Your 3-stage winning streak blew your cover.\nInterpol agents surrounded the table before you could vanish.";
                    accent = interpolColor;
                    break;

                case EndingType.DebtCollector:
                    title = "CLAIMED BY THE DEBT COLLECTOR";
                    subtitle = "GAME OVER — BANKRUPT AT THE TABLE";
                    body = "Two consecutive stage losses left your pockets empty.\nThe syndicate's enforcer collected what you owed.";
                    accent = debtCollectorColor;
                    break;

                default:
                    title = "THE PERFECT LOSER ESCAPED";
                    subtitle = "VICTORY — CLEAN GETAWAY";
                    body = "You navigated all 5 high-stakes stages without triggering Interpol or the Debt Collector.\nYou slip into the rain untouched.";
                    accent = escapedColor;
                    break;
            }

            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = accent;
            }
            if (subtitleText != null)
            {
                subtitleText.text = subtitle;
            }
            if (summaryText != null)
            {
                summaryText.text = $"{body}\n\nFinal Fame: {finalFame}   |   Final Win Streak: {winStreak}   |   Total Rounds Won: {totalRoundWins}";
            }
            if (accentBorderImage != null)
            {
                accentBorderImage.color = accent;
            }
        }
    }
}
