using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Modular visual presenter for a card (face-up full details or face-down tinted seat back).
    /// Swap placeholder sprites/fonts in CardPrefab on Day 2 without touching logic.
    /// </summary>
    public class CardVisual : MonoBehaviour
    {
        [Header("Front / Back Roots")]
        [SerializeField] private GameObject faceUpRoot;
        [SerializeField] private GameObject faceDownRoot;

        [Header("Front Elements")]
        [SerializeField] private Image cardFrameImage;
        [SerializeField] private Image colorAccentBand;
        [SerializeField] private Image artworkImage;
        [SerializeField] private Image powerBadgeBg;
        [SerializeField] private Text cardNameText;
        [SerializeField] private Text powerText;
        [SerializeField] private Text descriptionText;

        [Header("Back Element")]
        [SerializeField] private Image cardBackImage;

        [Header("Noir Colors")]
        [SerializeField] private Color defaultFrontFrameColor = new Color(0.14f, 0.08f, 0.07f, 1f);
        [SerializeField] private Color copiedTintColor = new Color(0.79f, 0.64f, 0.16f, 1f);
        [SerializeField] private Color modifiedPowerColor = new Color(0.95f, 0.78f, 0.25f, 1f);
        [SerializeField] private Color normalPowerColor = Color.white;

        public CardInstance BoundCard { get; private set; }
        public bool IsFaceUp { get; private set; }

        public void SetReferences(
            GameObject frontRoot,
            GameObject backRoot,
            Image frameImg,
            Image accentBand,
            Image artImg,
            Image powBg,
            Text nameTxt,
            Text powTxt,
            Text descTxt,
            Image backImg)
        {
            faceUpRoot = frontRoot;
            faceDownRoot = backRoot;
            cardFrameImage = frameImg;
            colorAccentBand = accentBand;
            artworkImage = artImg;
            powerBadgeBg = powBg;
            cardNameText = nameTxt;
            powerText = powTxt;
            descriptionText = descTxt;
            cardBackImage = backImg;
        }

        public void Bind(CardInstance card, bool faceUp, Color backTintColor)
        {
            BoundCard = card;
            IsFaceUp = faceUp;

            if (cardBackImage != null)
            {
                cardBackImage.color = backTintColor;
            }

            if (faceUpRoot != null) faceUpRoot.SetActive(faceUp);
            if (faceDownRoot != null) faceDownRoot.SetActive(!faceUp);

            if (card == null || card.Data == null)
            {
                return;
            }

            CardData data = card.Data;
            if (cardFrameImage != null)
            {
                cardFrameImage.color = faceUp ? defaultFrontFrameColor : backTintColor;
            }
            if (colorAccentBand != null)
            {
                colorAccentBand.color = data.CardColor;
            }
            if (artworkImage != null)
            {
                artworkImage.sprite = data.Artwork;
                artworkImage.enabled = data.Artwork != null;
                artworkImage.color = Color.white;
            }
            if (cardNameText != null)
            {
                cardNameText.text = data.CardName;
            }
            if (powerText != null)
            {
                powerText.text = data.BasePower.ToString();
                powerText.color = normalPowerColor;
            }
            if (descriptionText != null)
            {
                descriptionText.text = data.Description;
            }
        }

        /// <summary>
        /// Refreshes displayed power/copy badge after round resolution (e.g. Saboteur reduction or Joker copy).
        /// </summary>
        public void RefreshResolvedState(int resolvedPower, CardData copiedCard)
        {
            if (BoundCard == null || BoundCard.Data == null)
            {
                return;
            }

            if (powerText != null)
            {
                powerText.text = resolvedPower.ToString();
                powerText.color = resolvedPower != BoundCard.Data.BasePower
                    ? modifiedPowerColor
                    : normalPowerColor;
            }

            if (copiedCard != null && descriptionText != null)
            {
                descriptionText.text = $"Copied: {copiedCard.CardName} ({copiedCard.BasePower})";
                if (colorAccentBand != null)
                {
                    colorAccentBand.color = copiedTintColor;
                }
            }
        }

        public void Reveal(bool faceUp)
        {
            IsFaceUp = faceUp;
            if (faceUpRoot != null) faceUpRoot.SetActive(faceUp);
            if (faceDownRoot != null) faceDownRoot.SetActive(!faceUp);
            if (cardFrameImage != null && faceUp)
            {
                cardFrameImage.color = defaultFrontFrameColor;
            }
        }

        public void SetInteractiveRaycast(bool enabled)
        {
            if (cardFrameImage != null)
            {
                cardFrameImage.raycastTarget = enabled;
            }
            if (cardBackImage != null)
            {
                cardBackImage.raycastTarget = enabled && !IsFaceUp;
            }
        }
    }
}
