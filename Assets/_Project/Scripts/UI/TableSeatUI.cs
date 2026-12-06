using System;
using System.Collections;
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
        private readonly List<Coroutine> activeDealCoroutines = new List<Coroutine>(9);
        private Vector2 dealStartLocalPos;

        public SeatId SeatId => seatId;
        public PowerBadgeUI PowerBadge => powerBadge;
        public int HandVisualCount => handVisuals.Count;

        private void Awake()
        {
            ApplyCleanLayout();
        }

        /// <summary>
        /// Ensures tray, status label, and hand containers have clean non-overlapping spacing on 1920x1080.
        /// </summary>
        public void ApplyCleanLayout()
        {
            if (trayContainer == null || handContainer == null)
            {
                return;
            }

            if (seatId == SeatId.Player)
            {
                trayContainer.anchoredPosition = new Vector2(0f, -210f);
                handContainer.anchoredPosition = new Vector2(0f, -445f);
                if (seatStatusText != null)
                {
                    seatStatusText.rectTransform.anchoredPosition = new Vector2(0f, -108f);
                    seatStatusText.rectTransform.localRotation = Quaternion.identity;
                }
            }
            else if (seatId == SeatId.AI_Top)
            {
                trayContainer.anchoredPosition = new Vector2(0f, 230f);
                handContainer.anchoredPosition = new Vector2(0f, 445f);
                if (seatStatusText != null)
                {
                    seatStatusText.rectTransform.anchoredPosition = new Vector2(0f, 108f);
                    seatStatusText.rectTransform.localRotation = Quaternion.identity;
                }
            }
            else if (seatId == SeatId.AI_Left)
            {
                trayContainer.anchoredPosition = new Vector2(-540f, 0f);
                handContainer.anchoredPosition = new Vector2(-845f, 0f);
                if (seatStatusText != null)
                {
                    seatStatusText.rectTransform.anchoredPosition = new Vector2(0f, -112f);
                    seatStatusText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
            else if (seatId == SeatId.AI_Right)
            {
                trayContainer.anchoredPosition = new Vector2(540f, 0f);
                handContainer.anchoredPosition = new Vector2(845f, 0f);
                if (seatStatusText != null)
                {
                    seatStatusText.rectTransform.anchoredPosition = new Vector2(0f, -112f);
                    seatStatusText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                }
            }

            // Align the 3 tray slots to the cardbox artwork's 3 slot frames.
            for (int i = 0; i < traySlots.Count; i++)
            {
                if (traySlots[i] != null)
                {
                    RectTransform slotRt = traySlots[i].transform as RectTransform;
                    if (slotRt != null)
                    {
                        slotRt.anchoredPosition = new Vector2((i - 1) * 128f, -5f);
                    }
                }
            }
        }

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
            if (handCards == null || cardPrefab == null || handContainer == null)
            {
                ClearHandVisuals();
                return;
            }

            int count = handCards.Count;
            bool isHumanSeat = seatId == SeatId.Player;
            float baseCardScale = isHumanSeat ? 0.94f : 0.78f;

            // Reuse existing visuals when the hand hasn't changed (e.g. right after deal animation finishes).
            if (MatchesExistingHand(handCards))
            {
                for (int i = 0; i < count; i++)
                {
                    CardVisual visual = handVisuals[i];
                    if (visual == null) continue;

                    ComputeFannedPose(i, count, out Vector2 anchoredPos, out float rotZ);
                    var hover = visual.GetComponent<CardHoverHandler>();
                    if (hover != null)
                    {
                        hover.SetDealAnimating(false);
                        hover.ConfigureInteraction(
                            allowHover: isHumanSeat && isInteractivePlayer,
                            allowClick: isHumanSeat && isInteractivePlayer,
                            anchoredPos: anchoredPos,
                            rotationZ: rotZ,
                            baseScale: Vector3.one * baseCardScale,
                            clickAction: onCardClicked);
                    }
                }
                return;
            }

            ClearHandVisuals();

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

        /// <summary>
        /// Spawns all hand cards at the center deck origin (hidden) ready to be dealt one by one.
        /// </summary>
        public void PrepareHandForDeal(
            IReadOnlyList<CardInstance> handCards,
            CardVisual cardPrefab,
            Vector3 deckOriginWorldPos)
        {
            ClearHandVisuals();
            if (handCards == null || cardPrefab == null || handContainer == null)
            {
                return;
            }

            Vector3 localOrigin = handContainer.InverseTransformPoint(deckOriginWorldPos);
            dealStartLocalPos = new Vector2(localOrigin.x, localOrigin.y);

            bool isHumanSeat = seatId == SeatId.Player;
            float baseCardScale = isHumanSeat ? 0.94f : 0.78f;

            for (int i = 0; i < handCards.Count; i++)
            {
                CardInstance card = handCards[i];
                CardVisual visual = Instantiate(cardPrefab, handContainer);
                visual.name = $"HandCard_{seatId}_{card.Data.CardId}";
                visual.Bind(card, isHumanSeat, cardBackTint);

                ComputeFannedPose(i, handCards.Count, out Vector2 targetPos, out float targetRotZ);

                var hover = visual.GetComponent<CardHoverHandler>();
                if (hover != null)
                {
                    hover.SetDealAnimating(true);
                    hover.ConfigureInteraction(
                        allowHover: false,
                        allowClick: false,
                        anchoredPos: targetPos,
                        rotationZ: targetRotZ,
                        baseScale: Vector3.one * baseCardScale,
                        clickAction: null);
                }

                RectTransform rt = visual.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchoredPosition = dealStartLocalPos;
                    rt.localRotation = Quaternion.identity;
                    rt.localScale = Vector3.one * 0.35f;
                }

                visual.gameObject.SetActive(false);
                handVisuals.Add(visual);
            }
        }

        /// <summary>
        /// Launches the flight animation for a single card from the center deck to its fanned hand slot.
        /// </summary>
        public void PlayDealCard(int index, float flightDuration)
        {
            if (index < 0 || index >= handVisuals.Count || handVisuals[index] == null)
            {
                return;
            }

            Coroutine routine = StartCoroutine(AnimateDealCardRoutine(index, flightDuration));
            activeDealCoroutines.Add(routine);
        }

        private IEnumerator AnimateDealCardRoutine(int index, float flightDuration)
        {
            CardVisual visual = handVisuals[index];
            if (visual == null)
            {
                yield break;
            }

            visual.gameObject.SetActive(true);

            bool isHumanSeat = seatId == SeatId.Player;
            float baseCardScale = isHumanSeat ? 0.94f : 0.78f;
            Vector3 targetScale = Vector3.one * baseCardScale;
            Vector3 startScale = Vector3.one * 0.35f;

            ComputeFannedPose(index, handVisuals.Count, out Vector2 targetPos, out float targetRotZ);
            Quaternion startRot = Quaternion.identity;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetRotZ);

            RectTransform rt = visual.transform as RectTransform;
            float duration = Mathf.Max(0.05f, flightDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (visual == null || rt == null)
                {
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - rawT, 3f);

                rt.anchoredPosition = Vector2.LerpUnclamped(dealStartLocalPos, targetPos, easeOut);
                rt.localRotation = Quaternion.SlerpUnclamped(startRot, targetRot, easeOut);
                rt.localScale = Vector3.LerpUnclamped(startScale, targetScale, easeOut);
                yield return null;
            }

            if (rt != null)
            {
                rt.anchoredPosition = targetPos;
                rt.localRotation = targetRot;
                rt.localScale = targetScale;
            }

            var hover = visual.GetComponent<CardHoverHandler>();
            if (hover != null)
            {
                hover.SetDealAnimating(false);
                hover.SnapToRestingPose(targetPos, targetRotZ, targetScale);
            }
        }

        private bool MatchesExistingHand(IReadOnlyList<CardInstance> handCards)
        {
            if (handCards == null || handVisuals.Count != handCards.Count)
            {
                return false;
            }

            for (int i = 0; i < handCards.Count; i++)
            {
                if (handVisuals[i] == null || handVisuals[i].BoundCard != handCards[i])
                {
                    return false;
                }
            }

            return true;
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

            if (seatId != SeatId.Player)
            {
                seatStatusText.gameObject.SetActive(false);
                return;
            }

            seatStatusText.gameObject.SetActive(true);
            string buffSuffix = "";
            if (state.PendingFallenStacks > 0) buffSuffix += $" [+{state.PendingFallenStacks * 5}]";
            if (state.PendingAvengerStacks > 0) buffSuffix += " [-20% Opp]";

            seatStatusText.text = $"{state.DisplayName}: {state.RoundWins}W{buffSuffix}";
        }

        private void ClearHandVisuals()
        {
            for (int i = 0; i < activeDealCoroutines.Count; i++)
            {
                if (activeDealCoroutines[i] != null)
                {
                    StopCoroutine(activeDealCoroutines[i]);
                }
            }
            activeDealCoroutines.Clear();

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
