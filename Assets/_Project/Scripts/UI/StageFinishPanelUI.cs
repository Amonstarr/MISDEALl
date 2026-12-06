using System;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// End-of-stage FINISH popup showing 4 ranked animal podiums (bar color follows each animal),
    /// the 3-state Fame Slidebar with Panda indicator, and the NEXT button.
    /// </summary>
    public class StageFinishPanelUI : MonoBehaviour
    {
        [Serializable]
        public class PodiumSlot
        {
            public RectTransform barRect;
            public Image barImage;
            public RectTransform characterRect;
            public Image characterImage;
            public Text rankText;
        }

        [Header("Root & Controls")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button nextButton;

        [Header("4 Ranked Podium Columns (Left=1st -> Right=4th)")]
        [SerializeField] private PodiumSlot[] podiumSlots = new PodiumSlot[4];

        [Header("Fame Slidebar")]
        [SerializeField] private Image fameBarImage;
        [SerializeField] private Sprite fameLowSprite;
        [SerializeField] private Sprite fameMediumSprite;
        [SerializeField] private Sprite fameHighSprite;

        [Header("Character Sprites (Opsi A — Match Table Cardboxes)")]
        [SerializeField] private Sprite playerPandaSprite;
        [SerializeField] private Sprite aiLeftSharkSprite;
        [SerializeField] private Sprite aiTopDinoSprite;
        [SerializeField] private Sprite aiRightKnightSprite;

        [Header("Podium Bar Sprites (Color Follows Animal)")]
        [SerializeField] private Sprite redBarSprite;
        [SerializeField] private Sprite purpleBarSprite;
        [SerializeField] private Sprite greenBarSprite;
        [SerializeField] private Sprite blueBarSprite;

        [Header("Animation")]
        [SerializeField] private float barRiseSpeed = 8f;
        [SerializeField] private float characterYOffset = 8f;

        private readonly float[] targetBarHeights = new float[4];
        private readonly float[] currentBarHeights = new float[4];
        private bool isShowing;
        private Action onNextCallback;

        public void SetReferences(
            GameObject root,
            Button nextBtn,
            PodiumSlot[] slots,
            Image fameImg,
            Sprite fameLow,
            Sprite fameMed,
            Sprite fameHigh,
            Sprite pandaSpr,
            Sprite sharkSpr,
            Sprite dinoSpr,
            Sprite knightSpr,
            Sprite redBar,
            Sprite purpleBar,
            Sprite greenBar,
            Sprite blueBar)
        {
            panelRoot = root;
            nextButton = nextBtn;
            podiumSlots = slots;
            fameBarImage = fameImg;
            fameLowSprite = fameLow;
            fameMediumSprite = fameMed;
            fameHighSprite = fameHigh;
            playerPandaSprite = pandaSpr;
            aiLeftSharkSprite = sharkSpr;
            aiTopDinoSprite = dinoSpr;
            aiRightKnightSprite = knightSpr;
            redBarSprite = redBar;
            purpleBarSprite = purpleBar;
            greenBarSprite = greenBar;
            blueBarSprite = blueBar;
        }

        public void BindNextButton(Action onNext)
        {
            onNextCallback = onNext;
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(HandleNextClicked);
            }
        }

        public void Hide()
        {
            isShowing = false;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void Show(IReadOnlyDictionary<SeatId, ParticipantState> participants, FameLevel currentFame)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (participants != null)
            {
                var ordered = new List<ParticipantState>(participants.Values);
                ordered.Sort((a, b) =>
                {
                    int winCmp = b.RoundWins.CompareTo(a.RoundWins);
                    if (winCmp != 0)
                    {
                        return winCmp;
                    }
                    // On ties, show Player (Panda) first, then seat order.
                    return ((int)a.SeatId).CompareTo((int)b.SeatId);
                });

                int currentRank = 1;
                for (int i = 0; i < ordered.Count && i < podiumSlots.Length; i++)
                {
                    if (i > 0 && ordered[i].RoundWins < ordered[i - 1].RoundWins)
                    {
                        currentRank = i + 1;
                    }

                    ParticipantState state = ordered[i];
                    PodiumSlot slot = podiumSlots[i];
                    if (slot == null)
                    {
                        continue;
                    }

                    GetCharacterAndBarSprites(state.SeatId, out Sprite charSpr, out Sprite barSpr);

                    if (slot.characterImage != null && charSpr != null)
                    {
                        slot.characterImage.sprite = charSpr;
                    }
                    if (slot.barImage != null && barSpr != null)
                    {
                        slot.barImage.sprite = barSpr;
                    }
                    if (slot.rankText != null)
                    {
                        slot.rankText.text = FormatOrdinal(currentRank);
                    }

                    float height = GetHeightForRank(currentRank);
                    targetBarHeights[i] = height;
                    currentBarHeights[i] = 28f;
                    ApplyBarHeight(slot, currentBarHeights[i]);
                }
            }

            ApplyFameBar(currentFame);
            isShowing = true;
        }

        private void Update()
        {
            if (!isShowing || podiumSlots == null)
            {
                return;
            }

            float t = Mathf.Clamp01(Time.unscaledDeltaTime * barRiseSpeed);
            for (int i = 0; i < podiumSlots.Length && i < 4; i++)
            {
                PodiumSlot slot = podiumSlots[i];
                if (slot == null)
                {
                    continue;
                }

                currentBarHeights[i] = Mathf.Lerp(currentBarHeights[i], targetBarHeights[i], t);
                ApplyBarHeight(slot, currentBarHeights[i]);
            }
        }

        private void ApplyBarHeight(PodiumSlot slot, float height)
        {
            if (slot.barRect != null)
            {
                Vector2 sz = slot.barRect.sizeDelta;
                sz.y = height;
                slot.barRect.sizeDelta = sz;
            }

            if (slot.characterRect != null)
            {
                Vector2 pos = slot.characterRect.anchoredPosition;
                pos.y = height + characterYOffset;
                slot.characterRect.anchoredPosition = pos;
            }
        }

        private void ApplyFameBar(FameLevel fame)
        {
            if (fameBarImage == null)
            {
                return;
            }

            Sprite target = fame switch
            {
                FameLevel.High => fameHighSprite,
                FameLevel.Medium => fameMediumSprite,
                _ => fameLowSprite
            };

            if (target != null)
            {
                fameBarImage.sprite = target;
            }
        }

        private void GetCharacterAndBarSprites(SeatId seat, out Sprite characterSprite, out Sprite barSprite)
        {
            switch (seat)
            {
                case SeatId.Player:
                    characterSprite = playerPandaSprite;
                    barSprite = redBarSprite;
                    break;
                case SeatId.AI_Left:
                    characterSprite = aiLeftSharkSprite;
                    barSprite = purpleBarSprite;
                    break;
                case SeatId.AI_Top:
                    characterSprite = aiTopDinoSprite;
                    barSprite = greenBarSprite;
                    break;
                default: // SeatId.AI_Right
                    characterSprite = aiRightKnightSprite;
                    barSprite = blueBarSprite;
                    break;
            }
        }

        private static float GetHeightForRank(int rank)
        {
            return rank switch
            {
                1 => 300f,
                2 => 225f,
                3 => 160f,
                _ => 105f
            };
        }

        private static string FormatOrdinal(int rank)
        {
            return rank switch
            {
                1 => "1st",
                2 => "2nd",
                3 => "3rd",
                _ => "4th"
            };
        }

        private void HandleNextClicked()
        {
            AudioManager.Instance.PlayCardSelect();
            Hide();
            onNextCallback?.Invoke();
        }
    }
}
