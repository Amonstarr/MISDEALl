using System;
using ThePerfectLoser.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Handles smooth hover lift (+50px Y, 0 deg rotation, 1.25x scale),
    /// Canvas overrideSorting + GraphicRaycaster so clicks/exits stay reliable,
    /// and click-to-select/unselect for Player cards.
    /// </summary>
    public class CardHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("Hover Animation")]
        [SerializeField] private float hoverLiftY = 50f;
        [SerializeField] private float hoverScale = 1.25f;
        [SerializeField] private float animSpeed = 14f;
        [SerializeField] private int hoverSortingOrder = 200;

        [Header("References")]
        [SerializeField] private RectTransform visualRoot;
        [SerializeField] private Canvas visualCanvas;
        [SerializeField] private GraphicRaycaster visualRaycaster;
        [SerializeField] private Image restingHitboxImage;

        public static event Action<CardInstance> OnCardDoubleClicked;

        private const float DoubleClickThreshold = 0.24f;

        private bool hoverEnabled;
        private bool clickEnabled;
        private bool isHovered;
        private bool isDealAnimating;
        private float pendingSingleClickTime = -1f;

        private Vector2 restAnchoredPos;
        private float restRotationZ;
        private Vector3 restScale = Vector3.one;

        private Action<CardInstance> onClickCallback;
        private CardVisual cardVisual;

        public void SetReferences(
            RectTransform visualRect,
            Canvas canvas,
            GraphicRaycaster raycaster,
            Image restingHitbox,
            CardVisual visual)
        {
            visualRoot = visualRect;
            visualCanvas = canvas;
            visualRaycaster = raycaster;
            restingHitboxImage = restingHitbox;
            cardVisual = visual;
        }

        private void Awake()
        {
            if (cardVisual == null)
            {
                cardVisual = GetComponentInChildren<CardVisual>(true);
            }
            EnsureSortingRaycaster();
        }

        private void EnsureSortingRaycaster()
        {
            if (visualRoot != null)
            {
                if (visualCanvas == null)
                {
                    visualCanvas = visualRoot.GetComponent<Canvas>();
                    if (visualCanvas == null)
                    {
                        visualCanvas = visualRoot.gameObject.AddComponent<Canvas>();
                    }
                }

                // Ensure GraphicRaycaster exists on the same GameObject as the nested Canvas
                // so clicks and hover exits continue to register while overrideSorting is active.
                if (visualRaycaster == null)
                {
                    visualRaycaster = visualRoot.GetComponent<GraphicRaycaster>();
                    if (visualRaycaster == null)
                    {
                        visualRaycaster = visualRoot.gameObject.AddComponent<GraphicRaycaster>();
                    }
                }
            }

            if (restingHitboxImage != null)
            {
                restingHitboxImage.raycastTarget = false;
            }
        }

        public void ConfigureInteraction(
            bool allowHover,
            bool allowClick,
            Vector2 anchoredPos,
            float rotationZ,
            Vector3 baseScale,
            Action<CardInstance> clickAction)
        {
            EnsureSortingRaycaster();

            hoverEnabled = allowHover;
            clickEnabled = allowClick;
            restAnchoredPos = anchoredPos;
            restRotationZ = rotationZ;
            restScale = baseScale;
            onClickCallback = clickAction;

            if (cardVisual != null)
            {
                cardVisual.SetInteractiveRaycast(allowHover || allowClick || cardVisual.IsFaceUp);
            }

            if (!allowHover && isHovered)
            {
                ForceExitHoverImmediate();
            }
            else if (!isHovered)
            {
                ApplyRestingVisualImmediate();
            }
        }

        public void SetDealAnimating(bool animating)
        {
            isDealAnimating = animating;
            if (animating && isHovered)
            {
                ForceExitHoverImmediate();
            }
        }

        public void SnapToRestingPose(Vector2 anchoredPos, float rotationZ, Vector3 baseScale)
        {
            restAnchoredPos = anchoredPos;
            restRotationZ = rotationZ;
            restScale = baseScale;
            ForceExitHoverImmediate();
        }

        private void OnDisable()
        {
            pendingSingleClickTime = -1f;
        }

        private void Update()
        {
            if (pendingSingleClickTime >= 0f && Time.unscaledTime - pendingSingleClickTime > DoubleClickThreshold)
            {
                pendingSingleClickTime = -1f;
                if (clickEnabled && cardVisual != null && cardVisual.BoundCard != null)
                {
                    ExitHover();
                    onClickCallback?.Invoke(cardVisual.BoundCard);
                }
            }

            if (visualRoot == null || isDealAnimating)
            {
                return;
            }

            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null && !isHovered)
            {
                rootRect.anchoredPosition = Vector2.Lerp(rootRect.anchoredPosition, restAnchoredPos, Time.unscaledDeltaTime * animSpeed);
                rootRect.localRotation = Quaternion.Lerp(rootRect.localRotation, Quaternion.Euler(0f, 0f, restRotationZ), Time.unscaledDeltaTime * animSpeed);
                rootRect.localScale = Vector3.Lerp(rootRect.localScale, restScale, Time.unscaledDeltaTime * animSpeed);
            }

            Vector2 liftLocal = Vector2.zero;
            if (isHovered)
            {
                float scaleY = Mathf.Max(0.01f, restScale.y);
                Vector3 unrotatedUp = Quaternion.Euler(0f, 0f, -restRotationZ) * new Vector3(0f, hoverLiftY / scaleY, 0f);
                liftLocal = new Vector2(unrotatedUp.x, unrotatedUp.y);
            }

            Quaternion targetVisualRot = isHovered ? Quaternion.Euler(0f, 0f, -restRotationZ) : Quaternion.identity;
            Vector3 targetVisualScale = isHovered ? Vector3.one * hoverScale : Vector3.one;

            float t = Mathf.Clamp01(Time.unscaledDeltaTime * animSpeed);
            visualRoot.anchoredPosition = Vector2.Lerp(visualRoot.anchoredPosition, liftLocal, t);
            visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, targetVisualRot, t);
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetVisualScale, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!hoverEnabled || isHovered)
            {
                return;
            }

            isHovered = true;

            // Snap root to resting pose so visualRoot handles the clean lift & 0-deg straightening.
            ApplyRootPoseImmediate();

            if (visualCanvas != null)
            {
                visualCanvas.overrideSorting = true;
                visualCanvas.sortingOrder = hoverSortingOrder;
            }
            if (restingHitboxImage != null)
            {
                restingHitboxImage.raycastTarget = true;
            }

            AudioManager.Instance.PlayCardHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!isHovered)
            {
                return;
            }

            ExitHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (cardVisual == null || cardVisual.BoundCard == null || !cardVisual.IsFaceUp)
            {
                return;
            }

            bool isDoubleClick = (pendingSingleClickTime >= 0f && Time.unscaledTime - pendingSingleClickTime <= DoubleClickThreshold)
                                 || eventData.clickCount >= 2;

            if (isDoubleClick)
            {
                pendingSingleClickTime = -1f;
                ExitHover();
                OnCardDoubleClicked?.Invoke(cardVisual.BoundCard);
                return;
            }

            pendingSingleClickTime = Time.unscaledTime;
        }

        private void ExitHover()
        {
            isHovered = false;
            if (visualCanvas != null)
            {
                visualCanvas.overrideSorting = false;
                visualCanvas.sortingOrder = 0;
            }
            if (restingHitboxImage != null)
            {
                restingHitboxImage.raycastTarget = false;
            }
        }

        public void ForceExitHoverImmediate()
        {
            ExitHover();
            ApplyRestingVisualImmediate();
        }

        private void ApplyRootPoseImmediate()
        {
            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchoredPosition = restAnchoredPos;
                rootRect.localRotation = Quaternion.Euler(0f, 0f, restRotationZ);
                rootRect.localScale = restScale;
            }
        }

        private void ApplyRestingVisualImmediate()
        {
            ApplyRootPoseImmediate();
            if (visualRoot != null)
            {
                visualRoot.anchoredPosition = Vector2.zero;
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = Vector3.one;
            }
        }
    }
}
