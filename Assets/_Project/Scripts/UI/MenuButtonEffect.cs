using ThePerfectLoser.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Smooth hanging-sign hover and tactile click animation for Main Menu buttons (PLAY / EXIT)
    /// and optional gentle ambient sway for decorative hanging signs.
    /// </summary>
    public class MenuButtonEffect : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        [Header("Mode")]
        [SerializeField] private bool isInteractiveButton = true;
        [SerializeField] private bool enableIdleSway = true;

        [Header("Hover Motion")]
        [SerializeField] private Vector2 hoverOffset = new Vector2(10f, 3f);
        [SerializeField] private float hoverScale = 1.07f;
        [SerializeField] private float hoverTiltDegrees = -2.2f;
        [SerializeField] private float animSpeed = 14f;

        [Header("Press Motion")]
        [SerializeField] private Vector2 pressOffset = new Vector2(4f, -5f);
        [SerializeField] private float pressScale = 0.94f;

        [Header("Idle Sway")]
        [SerializeField] private float swayAmplitudeDegrees = 0.65f;
        [SerializeField] private float swayFrequency = 1.35f;
        [SerializeField] private float swayPhaseOffset;

        [Header("Tint")]
        [SerializeField] private Image targetImage;
        [SerializeField] private Color normalTint = Color.white;
        [SerializeField] private Color hoverTint = new Color(1.14f, 1.10f, 1.04f, 1f);
        [SerializeField] private Color pressTint = new Color(0.84f, 0.80f, 0.78f, 1f);

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPos;
        private float baseRotZ;
        private Vector3 baseScale = Vector3.one;
        private bool capturedBasePose;

        private bool isHovered;
        private bool isPressed;

        public void Configure(
            Image img,
            bool interactive,
            bool idleSway,
            float phaseOffset = 0f,
            float alphaHitThreshold = 0.1f)
        {
            targetImage = img;
            isInteractiveButton = interactive;
            enableIdleSway = idleSway;
            swayPhaseOffset = phaseOffset;

            if (targetImage != null && interactive && alphaHitThreshold > 0f)
            {
                try
                {
                    targetImage.alphaHitTestMinimumThreshold = alphaHitThreshold;
                }
                catch
                {
                    // Safe fallback if a swapped Day-2 texture does not have Read/Write enabled.
                }
            }
        }

        private void Awake()
        {
            CaptureBasePoseIfNeeded();
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }
        }

        private void OnEnable()
        {
            CaptureBasePoseIfNeeded();
            isHovered = false;
            isPressed = false;
            if (targetImage != null)
            {
                targetImage.color = normalTint;
            }
        }

        private void CaptureBasePoseIfNeeded()
        {
            if (capturedBasePose)
            {
                return;
            }

            rectTransform = transform as RectTransform;
            if (rectTransform != null)
            {
                baseAnchoredPos = rectTransform.anchoredPosition;
                baseRotZ = rectTransform.localEulerAngles.z;
                if (baseRotZ > 180f) baseRotZ -= 360f;
                baseScale = rectTransform.localScale;
                capturedBasePose = true;
            }
        }

        private void Update()
        {
            if (rectTransform == null)
            {
                return;
            }

            float swayAngle = enableIdleSway
                ? Mathf.Sin(Time.unscaledTime * swayFrequency + swayPhaseOffset) * swayAmplitudeDegrees
                : 0f;

            Vector2 targetPos = baseAnchoredPos;
            float targetRot = baseRotZ + swayAngle;
            Vector3 targetScale = baseScale;
            Color targetColor = normalTint;

            if (isInteractiveButton)
            {
                if (isPressed)
                {
                    targetPos = baseAnchoredPos + pressOffset;
                    targetRot = baseRotZ + hoverTiltDegrees * 0.5f;
                    targetScale = baseScale * pressScale;
                    targetColor = pressTint;
                }
                else if (isHovered)
                {
                    targetPos = baseAnchoredPos + hoverOffset;
                    targetRot = baseRotZ + hoverTiltDegrees;
                    targetScale = baseScale * hoverScale;
                    targetColor = hoverTint;
                }
            }

            float t = Mathf.Clamp01(Time.unscaledDeltaTime * animSpeed);
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, t);
            rectTransform.localRotation = Quaternion.Lerp(rectTransform.localRotation, Quaternion.Euler(0f, 0f, targetRot), t);
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScale, t);

            if (targetImage != null && isInteractiveButton)
            {
                targetImage.color = Color.Lerp(targetImage.color, targetColor, t);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!isInteractiveButton)
            {
                return;
            }

            isHovered = true;
            AudioManager.Instance.PlayCardHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!isInteractiveButton)
            {
                return;
            }

            isHovered = false;
            isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!isInteractiveButton || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isInteractiveButton || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            isPressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!isInteractiveButton || eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            AudioManager.Instance.PlayCardSelect();
        }
    }
}
