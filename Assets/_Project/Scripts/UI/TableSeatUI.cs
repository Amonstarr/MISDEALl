using System;
using System.Collections.Generic;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Controls one of the 4 tabletop seats: fanned hand cards, 3-slot crimson tray, and Power Badge.
    /// Supports both horizontal (Player/AI_Top) and vertical (AI_Left/AI_Right) orientations.
    /// </summary>
    public class TableSeatUI : MonoBehaviour
    {
        [Header("Seat Configuration")]
        [SerializeField] private SeatId seatId;
        [SerializeField] private Color cardBackTint = new Color(0.36f, 0.06f, 0.08f, 1f);
        [SerializeField] private bool isVerticalLayout;

        [Header("Containers & Widgets")]
        [SerializeField] private RectTransform handContainer;
        [SerializeField] private RectTransform trayContainer;
        [SerializeField] private PowerBadgeUI powerBadge;
        [SerializeField] private List<CardSlotUI> traySlots = new List<CardSlotUI>(3);
        [SerializeField] private Text seatStatusText;

        private readonly List<CardVisual> handVisuals = new List<CardVisual>(9);

        public SeatId SeatId => seatId;
        public PowerBadgeUI PowerBadge => powerBadge;

        public void SetReferences(
            SeatId id,
            Color backTint,
            bool vertical,
            RectTransform handRoot,
            RectTransform trayRoot,
            PowerBadgeUI badge,
            List<CardSlotUI> slots,
            Text statusTxt)
        {
            seatId = id;
            cardBackTint = backTint;
            isVerticalLayout = vertical;
            handContainer = handRoot;
            trayContainer = trayRoot;
            powerBadge = badge;
            traySlots = slots ?? new List<CardSlotUI>(3);
            seatStatusText = statusTxt;
        }

        public void RefreshHand(
            IReadOnlyList<CardInstance> handCards,
            CardVisual cardPrefab,
            bool isInteractivePlayer,
            Action<CardInstance> onCardClicked)
        {
            ClearHandVisuals();
            if (handCards == null || cardPrefab == null || handContainer == null)
            {
                return;
            }

            int count = handCards.Count;
            bool isHumanSeat = seatId == SeatId.Player;
            float baseCardScale = isHumanSeat ? 0.94f : 0.78f;

            for (int i = 0; i < count; i++)
            {
                CardInstance card = handCards[i];
                CardVisual visual = Instantiate(cardPrefab, handContainer);
                visual.name = $"HandCard_{seatId}_{card.Data.CardId}";
                visual.Bind(card, isHumanSeat, cardBackTint);

                Vector2 anchoredPos;
                float rotZ;
                ComputeFannedPose(i, count, out anchoredPos, out rotZ);

                var hover = visual.GetComponent<CardHoverHandler>();
                if (hover != null)
                {
                    hover.ConfigureInteraction(
                        allowHover: isHumanSeat && isInteractivePlayer,
                        allowClick: isHumanSeat && isInteractivePlayer,
                        anchoredPos: anchoredPos,
                        rotationZ: rotZ,
                        baseScale: Vector3.one * baseCardScale,
                        clickAction: onCardClicked);
                    hover.SnapToRestingPose(anchoredPos, rotZ, Vector3.one * baseCardScale);
                }
                else
                {
                    RectTransform rt = visual.transform as RectTransform;
                    if (rt != null)
                    {
                        rt.anchoredPosition = anchoredPos;
                        rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
                        rt.localScale = Vector3.one * baseCardScale;
                    }
                }

                handVisuals.Add(visual);
            }
        }

        public void RefreshTray(
            IReadOnlyList<CardInstance> stagedCards,
            CardVisual cardPrefab,
            bool showFaceUp,
            bool allowClickToReturn,
            Action<CardInstance> onTrayCardClicked)
        {
            for (int i = 0; i < traySlots.Count; i++)
            {
                if (stagedCards != null && i < stagedCards.Count)
                {
                    traySlots[i].SetCard(
                        cardPrefab,
                        stagedCards[i],
                        showFaceUp,
                        cardBackTint,
                        allowClickToReturn,
                        onTrayCardClicked);
                }
                else
                {
                    traySlots[i].ClearSlot();
                }
            }
        }

        public void ClearTray()
        {
            for (int i = 0; i < traySlots.Count; i++)
            {
                traySlots[i].ClearSlot();
            }
        }

        public void RevealTrayCards(IReadOnlyList<CardInstance> committedCards)
        {
            for (int i = 0; i < traySlots.Count; i++)
            {
                if (committedCards != null && i < committedCards.Count)
                {
                    CardInstance c = committedCards[i];
                    traySlots[i].RevealCard(c.WorkingPower, c.CopiedCard);
                }
            }
        }

        public void RefreshResolvedCardPowers(IReadOnlyList<int> resolvedPowers, IReadOnlyList<CardInstance> committedCards)
        {
            for (int i = 0; i < traySlots.Count; i++)
            {
                if (resolvedPowers != null && i < resolvedPowers.Count && committedCards != null && i < committedCards.Count)
                {
                    traySlots[i].RevealCard(resolvedPowers[i], committedCards[i].CopiedCard);
                }
            }
        }

        public void UpdateSeatStatus(ParticipantState state)
        {
            if (seatStatusText == null || state == null)
            {
                return;
            }

            string buffSuffix = "";
            if (state.PendingFallenStacks > 0) buffSuffix += $" [+{state.PendingFallenStacks * 5}]";
            if (state.PendingAvengerStacks > 0) buffSuffix += " [-20% Opp]";

            seatStatusText.text = $"{state.DisplayName}: {state.RoundWins}W{buffSuffix}";
        }

        private void ClearHandVisuals()
        {
            for (int i = 0; i < handVisuals.Count; i++)
            {
                if (handVisuals[i] != null)
                {
                    Destroy(handVisuals[i].gameObject);
                }
            }
            handVisuals.Clear();
        }

        private void ComputeFannedPose(int index, int totalCount, out Vector2 pos, out float rotZ)
        {
            float normalized = totalCount <= 1 ? 0f : ((float)index / (totalCount - 1)) * 2f - 1f; // -1..+1

            if (seatId == SeatId.Player)
            {
                float spacing = Mathf.Min(92f, 760f / Mathf.Max(1, totalCount));
                float x = (index - (totalCount - 1) * 0.5f) * spacing;
                float y = -Mathf.Abs(normalized) * 18f;
                pos = new Vector2(x, y);
                rotZ = -normalized * 10f;
            }
            else if (seatId == SeatId.AI_Top)
            {
                float spacing = Mathf.Min(76f, 620f / Mathf.Max(1, totalCount));
                float x = (index - (totalCount - 1) * 0.5f) * spacing;
                float y = Mathf.Abs(normalized) * 14f;
                pos = new Vector2(x, y);
                rotZ = 180f + normalized * 12f;
            }
            else if (seatId == SeatId.AI_Left)
            {
                float spacing = Mathf.Min(68f, 520f / Mathf.Max(1, totalCount));
                float y = ((totalCount - 1) * 0.5f - index) * spacing;
                float x = -Mathf.Abs(normalized) * 14f;
                pos = new Vector2(x, y);
                rotZ = -90f - normalized * 11f;
            }
            else // AI_Right
            {
                float spacing = Mathf.Min(68f, 520f / Mathf.Max(1, totalCount));
                float y = ((totalCount - 1) * 0.5f - index) * spacing;
                float x = Mathf.Abs(normalized) * 14f;
                pos = new Vector2(x, y);
                rotZ = 90f + normalized * 11f;
            }
        }
    }
}
