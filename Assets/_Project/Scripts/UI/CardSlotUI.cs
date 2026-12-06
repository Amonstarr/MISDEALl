using System;
using ThePerfectLoser.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Represents one of the 3 card slots inside a seat's crimson tray.
    /// </summary>
    public class CardSlotUI : MonoBehaviour
    {
        [SerializeField] private Image slotBackground;
        [SerializeField] private RectTransform cardAnchor;
        [SerializeField] private Color emptyColor = new Color(0.16f, 0.03f, 0.04f, 0.92f);
        [SerializeField] private Color filledColor = new Color(0.28f, 0.06f, 0.07f, 0.96f);

        private CardVisual occupiedVisual;

        public RectTransform CardAnchor => cardAnchor != null ? cardAnchor : transform as RectTransform;
        public CardVisual OccupiedVisual => occupiedVisual;
        public bool IsOccupied => occupiedVisual != null;

        public void SetReferences(Image bg, RectTransform anchor)
        {
            slotBackground = bg;
            cardAnchor = anchor;
        }

        public void ClearSlot()
        {
            if (occupiedVisual != null)
            {
                Destroy(occupiedVisual.gameObject);
                occupiedVisual = null;
            }

            if (slotBackground != null)
            {
                slotBackground.color = emptyColor;
            }
        }

        public CardVisual SetCard(
            CardVisual cardPrefab,
            CardInstance card,
            bool faceUp,
            Color backTint,
            bool allowClickToReturn,
            Action<CardInstance> onClickCallback)
        {
            ClearSlot();

            if (cardPrefab == null || card == null)
            {
                return null;
            }

            CardVisual instance = Instantiate(cardPrefab, CardAnchor);
            RectTransform rt = instance.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.localRotation = Quaternion.identity;
                rt.localScale = new Vector3(0.81f, 0.81f, 1f);
            }

            instance.Bind(card, faceUp, backTint);

            var hover = instance.GetComponent<CardHoverHandler>();
            if (hover != null)
            {
                hover.ConfigureInteraction(
                    allowHover: false,
                    allowClick: allowClickToReturn,
                    anchoredPos: Vector2.zero,
                    rotationZ: 0f,
                    baseScale: new Vector3(0.81f, 0.81f, 1f),
                    clickAction: onClickCallback);
            }

            occupiedVisual = instance;
            if (slotBackground != null)
            {
                slotBackground.color = filledColor;
            }

            return instance;
        }

        public void RevealCard(int resolvedPower, CardData copiedCard)
        {
            if (occupiedVisual == null)
            {
                return;
            }

            occupiedVisual.Reveal(true);
            occupiedVisual.SetInteractiveRaycast(true);
            occupiedVisual.RefreshResolvedState(resolvedPower, copiedCard);
        }
    }
}
