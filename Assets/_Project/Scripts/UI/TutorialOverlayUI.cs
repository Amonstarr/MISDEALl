using System;
using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Standalone 5-step interactive visual tutorial overlay for BattleScene ("Quiet Greed").
    /// Pure UI layer: reads no/modifies zero gameplay rules, AI, Power math, or Stage/Round state.
    /// Attached to the always-active HelpTutorialButton ("?") and controls TutorialOverlayPanel.
    /// </summary>
    public class TutorialOverlayUI : MonoBehaviour
    {
        public const string SeenPrefKey = "ThePerfectLoser_TutorialSeen_v1";

        private const float CanvasHalfWidth = 960f;
        private const float CanvasHalfHeight = 540f;

        [Serializable]
        public class SlideDefinition
        {
            public string stepBadgeLabel;
            public string title;
            [TextArea(2, 5)] public string bodyText;
            public Vector2 dialogPosition;

            public Vector2 primarySpotlightCenter;
            public Vector2 primarySpotlightSize;
            public string primarySpotlightCaption;
            public bool primaryCaptionAbove;

            public bool showSecondarySpotlight;
            public Vector2 secondarySpotlightCenter;
            public Vector2 secondarySpotlightSize;
            public string secondarySpotlightCaption;
            public bool secondaryCaptionAbove;

            public bool previewTopRightFameHud;
        }

        [Header("Root & Trigger")]
        [SerializeField] private Button helpOpenButton;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private RectTransform dialogCardRect;
        [SerializeField] private RectTransform pandaMascotRect;

        [Header("4-Panel Cutout Dimmer")]
        [SerializeField] private RectTransform dimTopRect;
        [SerializeField] private RectTransform dimBottomRect;
        [SerializeField] private RectTransform dimLeftRect;
        [SerializeField] private RectTransform dimRightRect;

        [Header("Spotlight Frames")]
        [SerializeField] private RectTransform primarySpotlightRect;
        [SerializeField] private Image[] primarySpotlightBorders;
        [SerializeField] private RectTransform primaryTagRect;
        [SerializeField] private Text primaryTagText;

        [SerializeField] private GameObject secondarySpotlightRoot;
        [SerializeField] private RectTransform secondarySpotlightRect;
        [SerializeField] private Image[] secondarySpotlightBorders;
        [SerializeField] private RectTransform secondaryTagRect;
        [SerializeField] private Text secondaryTagText;

        [Header("Dialog Header & Body")]
        [SerializeField] private Text stepBadgeText;
        [SerializeField] private Text slideTitleText;
        [SerializeField] private Text slideBodyText;
        [SerializeField] private Button skipButton;

        [Header("Slide Visual Diagrams")]
        [SerializeField] private GameObject[] slideDiagramRoots;
        [SerializeField] private RectTransform doubleClickPulseBadge;

        [Header("Bottom Navigation")]
        [SerializeField] private Button prevButton;
        [SerializeField] private CanvasGroup prevButtonCanvasGroup;
        [SerializeField] private Button nextImageButton;
        [SerializeField] private Button startFinishButton;
        [SerializeField] private Image[] progressDotImages;
        [SerializeField] private Button[] progressDotButtons;

        [Header("Optional Scene Preview Target")]
        [SerializeField] private GameObject topRightFameHudObject;

        [Header("Slides Configuration")]
        [SerializeField] private SlideDefinition[] slides;

        private static readonly Color ActiveDotColor = new Color(0.95f, 0.75f, 0.20f, 1f);
        private static readonly Color InactiveDotColor = new Color(0.38f, 0.25f, 0.18f, 0.85f);
        private static readonly Color GoldSpotlightBase = new Color(1.0f, 0.83f, 0.28f, 1f);

        private int currentSlideIndex;
        private Vector2 animatedSpotCenter;
        private Vector2 animatedSpotSize;
        private Vector2 animatedDialogPos;
        private Vector2 pandaBaseAnchoredPos;
        private bool capturedPandaPos;

        private bool temporarilyRevealedFameHud;
        private bool fameHudPreviousActiveState;
        private Coroutine autoOpenRoutine;
        private GameManager subscribedGameManager;

        public void SetReferences(
            Button helpBtn,
            GameObject overlayGo,
            RectTransform dialogRt,
            RectTransform pandaRt,
            RectTransform dimTop,
            RectTransform dimBottom,
            RectTransform dimLeft,
            RectTransform dimRight,
            RectTransform priSpotRt,
            Image[] priBorders,
            RectTransform priTagRt,
            Text priTagTxt,
            GameObject secSpotRoot,
            RectTransform secSpotRt,
            Image[] secBorders,
            RectTransform secTagRt,
            Text secTagTxt,
            Text badgeTxt,
            Text titleTxt,
            Text bodyTxt,
            Button skipBtn,
            GameObject[] diagramRoots,
            RectTransform pulseBadgeRt,
            Button prevBtn,
            CanvasGroup prevCg,
            Button nextBtn,
            Button startBtn,
            Image[] dotImgs,
            Button[] dotBtns,
            GameObject topRightFameGo,
            SlideDefinition[] slideDefs)
        {
            helpOpenButton = helpBtn;
            overlayRoot = overlayGo;
            dialogCardRect = dialogRt;
            pandaMascotRect = pandaRt;
            dimTopRect = dimTop;
            dimBottomRect = dimBottom;
            dimLeftRect = dimLeft;
            dimRightRect = dimRight;
            primarySpotlightRect = priSpotRt;
            primarySpotlightBorders = priBorders;
            primaryTagRect = priTagRt;
            primaryTagText = priTagTxt;
            secondarySpotlightRoot = secSpotRoot;
            secondarySpotlightRect = secSpotRt;
            secondarySpotlightBorders = secBorders;
            secondaryTagRect = secTagRt;
            secondaryTagText = secTagTxt;
            stepBadgeText = badgeTxt;
            slideTitleText = titleTxt;
            slideBodyText = bodyTxt;
            skipButton = skipBtn;
            slideDiagramRoots = diagramRoots;
            doubleClickPulseBadge = pulseBadgeRt;
            prevButton = prevBtn;
            prevButtonCanvasGroup = prevCg;
            nextImageButton = nextBtn;
            startFinishButton = startBtn;
            progressDotImages = dotImgs;
            progressDotButtons = dotBtns;
            topRightFameHudObject = topRightFameGo;
            slides = slideDefs;
        }

        private void Awake()
        {
            if (pandaMascotRect != null && !capturedPandaPos)
            {
                pandaBaseAnchoredPos = pandaMascotRect.anchoredPosition;
                capturedPandaPos = true;
            }

            EnsureDefaultSlidesIfEmpty();
            WireButtons();

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            subscribedGameManager = FindFirstObjectByType<GameManager>();
            if (subscribedGameManager != null)
            {
                subscribedGameManager.OnStageFinishReady += HandleStageFinishOrMatchEnd;
                subscribedGameManager.OnMatchEnded += HandleMatchEndedClose;
            }
        }

        private void OnDisable()
        {
            if (subscribedGameManager != null)
            {
                subscribedGameManager.OnStageFinishReady -= HandleStageFinishOrMatchEnd;
                subscribedGameManager.OnMatchEnded -= HandleMatchEndedClose;
                subscribedGameManager = null;
            }

            RestoreFameHudPreviewIfNeeded();
        }

        private void Start()
        {
            if (PlayerPrefs.GetInt(SeenPrefKey, 0) == 0)
            {
                if (autoOpenRoutine != null)
                {
                    StopCoroutine(autoOpenRoutine);
                }
                autoOpenRoutine = StartCoroutine(AutoOpenAfterInitialDealRoutine());
            }
        }

        private IEnumerator AutoOpenAfterInitialDealRoutine()
        {
            // Wait a frame so GameManager/StageManager kick off Stage 1 card dealing.
            yield return null;

            GameManager gm = subscribedGameManager != null
                ? subscribedGameManager
                : FindFirstObjectByType<GameManager>();

            float safetyElapsed = 0f;
            if (gm != null && gm.StageManager != null)
            {
                while (gm.StageManager.IsDealing && safetyElapsed < 4.0f)
                {
                    safetyElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(0.15f);
            }
            else
            {
                yield return new WaitForSecondsRealtime(1.6f);
            }

            autoOpenRoutine = null;

            if (gm != null && gm.ActiveEnding != EndingType.None)
            {
                yield break;
            }

            OpenTutorial(0);
        }

        private void WireButtons()
        {
            if (helpOpenButton != null)
            {
                helpOpenButton.onClick.RemoveListener(HandleHelpButtonClicked);
                helpOpenButton.onClick.AddListener(HandleHelpButtonClicked);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
                skipButton.onClick.AddListener(HandleSkipClicked);
            }

            if (prevButton != null)
            {
                prevButton.onClick.RemoveListener(HandlePrevClicked);
                prevButton.onClick.AddListener(HandlePrevClicked);
            }

            if (nextImageButton != null)
            {
                nextImageButton.onClick.RemoveListener(HandleNextClicked);
                nextImageButton.onClick.AddListener(HandleNextClicked);
            }

            if (startFinishButton != null)
            {
                startFinishButton.onClick.RemoveListener(HandleFinishClicked);
                startFinishButton.onClick.AddListener(HandleFinishClicked);
            }

            if (progressDotButtons != null)
            {
                for (int i = 0; i < progressDotButtons.Length; i++)
                {
                    int capturedIdx = i;
                    if (progressDotButtons[i] != null)
                    {
                        progressDotButtons[i].onClick.RemoveAllListeners();
                        progressDotButtons[i].onClick.AddListener(() =>
                        {
                            AudioManager.Instance?.PlayCardSelect();
                            ShowSlide(capturedIdx, snapImmediate: false);
                        });
                    }
                }
            }
        }

        private void HandleHelpButtonClicked()
        {
            if (autoOpenRoutine != null)
            {
                StopCoroutine(autoOpenRoutine);
                autoOpenRoutine = null;
            }

            OpenTutorial(0);
        }

        private void HandleSkipClicked()
        {
            CloseTutorial(markSeen: true);
        }

        private void HandlePrevClicked()
        {
            if (currentSlideIndex > 0)
            {
                ShowSlide(currentSlideIndex - 1, snapImmediate: false);
            }
        }

        private void HandleNextClicked()
        {
            if (slides == null || slides.Length == 0)
            {
                CloseTutorial(markSeen: true);
                return;
            }

            if (currentSlideIndex < slides.Length - 1)
            {
                ShowSlide(currentSlideIndex + 1, snapImmediate: false);
            }
            else
            {
                CloseTutorial(markSeen: true);
            }
        }

        private void HandleFinishClicked()
        {
            CloseTutorial(markSeen: true);
        }

        private void HandleStageFinishOrMatchEnd(
            int stage,
            StageOutcome outcome,
            FameLevel fame,
            IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            if (overlayRoot != null && overlayRoot.activeSelf)
            {
                CloseTutorial(markSeen: true);
            }
        }

        private void HandleMatchEndedClose(EndingType ending, FameLevel fame, int winStreak, int roundWins)
        {
            if (overlayRoot != null && overlayRoot.activeSelf)
            {
                CloseTutorial(markSeen: true);
            }
        }

        public void OpenTutorial(int startSlide = 0)
        {
            if (overlayRoot == null)
            {
                return;
            }

            EnsureDefaultSlidesIfEmpty();
            overlayRoot.transform.SetAsLastSibling();
            overlayRoot.SetActive(true);
            ShowSlide(Mathf.Clamp(startSlide, 0, slides.Length - 1), snapImmediate: true);
        }

        public void CloseTutorial(bool markSeen)
        {
            RestoreFameHudPreviewIfNeeded();

            if (markSeen)
            {
                PlayerPrefs.SetInt(SeenPrefKey, 1);
                PlayerPrefs.Save();
            }

            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
        }

        private void ShowSlide(int index, bool snapImmediate)
        {
            if (slides == null || slides.Length == 0)
            {
                return;
            }

            currentSlideIndex = Mathf.Clamp(index, 0, slides.Length - 1);
            SlideDefinition slide = slides[currentSlideIndex];

            // Handle safe temporary preview of TopRightHUD_Fame on Step 5
            if (slide.previewTopRightFameHud)
            {
                EnableFameHudPreviewIfNeeded();
            }
            else
            {
                RestoreFameHudPreviewIfNeeded();
            }

            if (stepBadgeText != null)
            {
                stepBadgeText.text = slide.stepBadgeLabel;
            }

            if (slideTitleText != null)
            {
                slideTitleText.text = slide.title;
            }

            if (slideBodyText != null)
            {
                slideBodyText.text = slide.bodyText;
            }

            if (slideDiagramRoots != null)
            {
                for (int i = 0; i < slideDiagramRoots.Length; i++)
                {
                    if (slideDiagramRoots[i] != null)
                    {
                        slideDiagramRoots[i].SetActive(i == currentSlideIndex);
                    }
                }
            }

            bool isFirst = currentSlideIndex == 0;
            bool isLast = currentSlideIndex == slides.Length - 1;

            if (prevButton != null)
            {
                prevButton.interactable = !isFirst;
            }
            if (prevButtonCanvasGroup != null)
            {
                prevButtonCanvasGroup.alpha = isFirst ? 0.42f : 1.0f;
            }

            if (nextImageButton != null)
            {
                nextImageButton.gameObject.SetActive(!isLast);
            }
            if (startFinishButton != null)
            {
                startFinishButton.gameObject.SetActive(isLast);
            }

            if (progressDotImages != null)
            {
                for (int i = 0; i < progressDotImages.Length; i++)
                {
                    if (progressDotImages[i] == null) continue;
                    bool active = i == currentSlideIndex;
                    progressDotImages[i].color = active ? ActiveDotColor : InactiveDotColor;
                    progressDotImages[i].rectTransform.localScale = active ? Vector3.one * 1.32f : Vector3.one;
                }
            }

            // Secondary Spotlight (e.g. Confirm button on Slides 2 & 3)
            if (secondarySpotlightRoot != null)
            {
                secondarySpotlightRoot.SetActive(slide.showSecondarySpotlight);
            }
            if (slide.showSecondarySpotlight && secondarySpotlightRect != null)
            {
                secondarySpotlightRect.anchoredPosition = slide.secondarySpotlightCenter;
                secondarySpotlightRect.sizeDelta = slide.secondarySpotlightSize;

                if (secondaryTagText != null)
                {
                    secondaryTagText.text = slide.secondarySpotlightCaption;
                }
                if (secondaryTagRect != null)
                {
                    float yOff = slide.secondarySpotlightSize.y * 0.5f + 22f;
                    secondaryTagRect.anchoredPosition = new Vector2(0f, slide.secondaryCaptionAbove ? yOff : -yOff);
                }
            }

            if (primaryTagText != null)
            {
                primaryTagText.text = slide.primarySpotlightCaption;
            }

            if (snapImmediate)
            {
                animatedSpotCenter = slide.primarySpotlightCenter;
                animatedSpotSize = slide.primarySpotlightSize;
                animatedDialogPos = slide.dialogPosition;
                ApplySpotlightAndDialogPose(animatedSpotCenter, animatedSpotSize, animatedDialogPos, slide.primaryCaptionAbove);
            }
        }

        private void Update()
        {
            if (overlayRoot == null || !overlayRoot.activeSelf || slides == null || slides.Length == 0)
            {
                return;
            }

            HandleKeyboardShortcuts();

            SlideDefinition slide = slides[currentSlideIndex];
            float dt = Mathf.Clamp01(Time.unscaledDeltaTime * 13f);

            animatedSpotCenter = Vector2.Lerp(animatedSpotCenter, slide.primarySpotlightCenter, dt);
            animatedSpotSize = Vector2.Lerp(animatedSpotSize, slide.primarySpotlightSize, dt);
            animatedDialogPos = Vector2.Lerp(animatedDialogPos, slide.dialogPosition, dt);

            ApplySpotlightAndDialogPose(animatedSpotCenter, animatedSpotSize, animatedDialogPos, slide.primaryCaptionAbove);

            // Gentle animations (spotlight pulse, Panda guide bob, Step 1 double-click badge pulse)
            float t = Time.unscaledTime;
            float pulse01 = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
            Color pulsedGold = new Color(
                GoldSpotlightBase.r,
                GoldSpotlightBase.g,
                GoldSpotlightBase.b,
                Mathf.Lerp(0.68f, 1.0f, pulse01));

            float frameScale = Mathf.Lerp(0.992f, 1.018f, pulse01);
            if (primarySpotlightRect != null)
            {
                primarySpotlightRect.localScale = new Vector3(frameScale, frameScale, 1f);
            }
            TintBorders(primarySpotlightBorders, pulsedGold);

            if (secondarySpotlightRoot != null && secondarySpotlightRoot.activeSelf)
            {
                if (secondarySpotlightRect != null)
                {
                    secondarySpotlightRect.localScale = new Vector3(frameScale, frameScale, 1f);
                }
                TintBorders(secondarySpotlightBorders, pulsedGold);
            }

            if (pandaMascotRect != null && capturedPandaPos)
            {
                float bobY = Mathf.Sin(t * 2.8f) * 4.5f;
                pandaMascotRect.anchoredPosition = pandaBaseAnchoredPos + new Vector2(0f, bobY);
            }

            if (doubleClickPulseBadge != null && currentSlideIndex == 0)
            {
                float badgeScale = 1.0f + 0.055f * Mathf.Sin(t * 6.0f);
                doubleClickPulseBadge.localScale = new Vector3(badgeScale, badgeScale, 1f);
            }
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
            {
                AudioManager.Instance?.PlayCardSelect();
                CloseTutorial(markSeen: true);
            }
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                AudioManager.Instance?.PlayCardSelect();
                HandleNextClicked();
            }
            else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            {
                if (currentSlideIndex > 0)
                {
                    AudioManager.Instance?.PlayCardSelect();
                    HandlePrevClicked();
                }
            }
        }

        private void ApplySpotlightAndDialogPose(
            Vector2 spotCenter,
            Vector2 spotSize,
            Vector2 dialogPos,
            bool captionAbove)
        {
            if (dialogCardRect != null)
            {
                dialogCardRect.anchoredPosition = dialogPos;
            }

            if (primarySpotlightRect != null)
            {
                primarySpotlightRect.anchoredPosition = spotCenter;
                primarySpotlightRect.sizeDelta = spotSize;
            }

            if (primaryTagRect != null)
            {
                float yOff = spotSize.y * 0.5f + 22f;
                primaryTagRect.anchoredPosition = new Vector2(0f, captionAbove ? yOff : -yOff);
            }

            // Update 4-panel cutout dimmer around [left..right, bottom..top]
            float left = Mathf.Clamp(spotCenter.x - spotSize.x * 0.5f, -CanvasHalfWidth, CanvasHalfWidth);
            float right = Mathf.Clamp(spotCenter.x + spotSize.x * 0.5f, -CanvasHalfWidth, CanvasHalfWidth);
            float bottom = Mathf.Clamp(spotCenter.y - spotSize.y * 0.5f, -CanvasHalfHeight, CanvasHalfHeight);
            float top = Mathf.Clamp(spotCenter.y + spotSize.y * 0.5f, -CanvasHalfHeight, CanvasHalfHeight);

            SetRectBounds(dimTopRect, -CanvasHalfWidth, CanvasHalfWidth, top, CanvasHalfHeight);
            SetRectBounds(dimBottomRect, -CanvasHalfWidth, CanvasHalfWidth, -CanvasHalfHeight, bottom);
            SetRectBounds(dimLeftRect, -CanvasHalfWidth, left, bottom, top);
            SetRectBounds(dimRightRect, right, CanvasHalfWidth, bottom, top);
        }

        private static void SetRectBounds(RectTransform rt, float xMin, float xMax, float yMin, float yMax)
        {
            if (rt == null)
            {
                return;
            }

            float w = Mathf.Max(0f, xMax - xMin);
            float h = Mathf.Max(0f, yMax - yMin);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void TintBorders(Image[] borders, Color c)
        {
            if (borders == null)
            {
                return;
            }
            for (int i = 0; i < borders.Length; i++)
            {
                if (borders[i] != null)
                {
                    borders[i].color = c;
                }
            }
        }

        private void EnableFameHudPreviewIfNeeded()
        {
            if (topRightFameHudObject == null)
            {
                Transform canvasT = transform.parent;
                if (canvasT != null)
                {
                    Transform found = canvasT.Find("TopRightHUD_Fame");
                    if (found != null)
                    {
                        topRightFameHudObject = found.gameObject;
                    }
                }
            }

            if (topRightFameHudObject == null || temporarilyRevealedFameHud)
            {
                return;
            }

            fameHudPreviousActiveState = topRightFameHudObject.activeSelf;
            topRightFameHudObject.SetActive(true);
            temporarilyRevealedFameHud = true;
        }

        private void RestoreFameHudPreviewIfNeeded()
        {
            if (!temporarilyRevealedFameHud)
            {
                return;
            }

            if (topRightFameHudObject != null)
            {
                topRightFameHudObject.SetActive(fameHudPreviousActiveState);
            }
            temporarilyRevealedFameHud = false;
        }

        public static SlideDefinition[] CreateDefaultSlideDefinitions()
        {
            return new[]
            {
                new SlideDefinition
                {
                    stepBadgeLabel = "STEP 1/5",
                    title = "CEK INFO & EFEK KARTU",
                    bodyText =
                        "Arahkan kursor (Hover) ke kartu tanganmu untuk mengangkat kartu.\n" +
                        "Tekan <b>KLIK 2x CEPAT (Double-Click)</b> pada kartu terbuka mana pun di meja untuk membaca\n" +
                        "<b>Info Efek</b> lengkapnya, lalu klik di mana saja untuk menutup preview.",
                    dialogPosition = new Vector2(0f, 102f),
                    primarySpotlightCenter = new Vector2(0f, -445f),
                    primarySpotlightSize = new Vector2(856f, 188f),
                    primarySpotlightCaption = "TANGAN KARTU PLAYER (HOVER / KLIK 2x)",
                    primaryCaptionAbove = true,
                    showSecondarySpotlight = false
                },
                new SlideDefinition
                {
                    stepBadgeLabel = "STEP 2/5",
                    title = "PILIH 3 KARTU & CONFIRM",
                    bodyText =
                        "Kamu bermain sebagai <b>Panda</b> melawan 3 AI. Tiap awal Stage dibagikan <b>9 kartu</b>.\n" +
                        "<b>KLIK 1x</b> untuk memilih <b>3 kartu</b> ke wadah merahmu (klik kartu di wadah untuk batal).\n" +
                        "Kartu yang sudah dimainkan tidak bisa dipakai lagi di Stage yang sama. Setelah 3/3, klik <b>CONFIRM</b>!",
                    dialogPosition = new Vector2(0f, 206f),
                    primarySpotlightCenter = new Vector2(0f, -205f),
                    primarySpotlightSize = new Vector2(468f, 282f),
                    primarySpotlightCaption = "WADAH 3 KARTU & TOTAL POWER",
                    primaryCaptionAbove = false,
                    showSecondarySpotlight = true,
                    secondarySpotlightCenter = new Vector2(745f, -435f),
                    secondarySpotlightSize = new Vector2(354f, 104f),
                    secondarySpotlightCaption = "KUNCI 3/3 KARTU",
                    secondaryCaptionAbove = true
                },
                new SlideDefinition
                {
                    stepBadgeLabel = "STEP 3/5",
                    title = "ADU POWER, EFEK & COMPARE",
                    bodyText =
                        "Kartu 3 AI dibuka bergantian & efek kartu dihitung otomatis (Buff, Debuff, tabungan Fallen/Avenger\n" +
                        "ronde depan, hingga curi menang <b>Reversal</b>). <b>Final Power tertinggi</b> meraih <b>+1 Round Win</b> (Seri = Draw).\n" +
                        "Saat jeda <b>Compare</b>, periksa kartu lawan lalu klik <b>CONFIRM</b> di kanan bawah untuk lanjut!",
                    dialogPosition = new Vector2(0f, -234f),
                    primarySpotlightCenter = new Vector2(0f, 146f),
                    primarySpotlightSize = new Vector2(560f, 242f),
                    primarySpotlightCaption = "ARENA ADU POWER & EFEK KARTU",
                    primaryCaptionAbove = true,
                    showSecondarySpotlight = true,
                    secondarySpotlightCenter = new Vector2(745f, -435f),
                    secondarySpotlightSize = new Vector2(354f, 104f),
                    secondarySpotlightCaption = "KLIK CONFIRM USAI COMPARE",
                    secondaryCaptionAbove = true
                },
                new SlideDefinition
                {
                    stepBadgeLabel = "STEP 4/5",
                    title = "5 STAGE x 3 RONDE & FINISH",
                    bodyText =
                        "Pertandingan terdiri dari maksimal <b>5 Stage</b> (masing-masing <b>3 Ronde</b>).\n" +
                        "Di akhir Ronde 3, panel <b>FINISH</b> menampilkan podium peringkat (Panda = Merah) & perubahan <b>FAME</b>:\n" +
                        "<b>Stage Win</b> = Fame +1 & Win Streak +1  |  <b>Draw</b> = Reset Streak  |  <b>Stage Loss</b> = Fame -1 & Lose Streak +1.",
                    dialogPosition = new Vector2(0f, -22f),
                    primarySpotlightCenter = new Vector2(-765f, 455f),
                    primarySpotlightSize = new Vector2(356f, 140f),
                    primarySpotlightCaption = "INFO STAGE & ROUND WINS",
                    primaryCaptionAbove = false,
                    showSecondarySpotlight = false
                },
                new SlideDefinition
                {
                    stepBadgeLabel = "STEP 5/5",
                    title = "RAHASIA QUIET GREED (3 ENDING)",
                    bodyText =
                        "Jangan serakah menang terus, tapi jangan pula kalah beruntun!\n" +
                        "<b>Win Streak 3/3</b> = Ditangkap <b>INTERPOL</b>! (Saat muncul <b>INTERPOL WARNING</b> di 2/3, sengaja incar Draw/Loss).\n" +
                        "<b>Lose Streak 2/2</b> = Dihabisi <b>DEBT COLLECTOR</b>! Bertahan lulus <b>Stage 5</b> = <b>ESCAPED (VICTORY)!</b>",
                    dialogPosition = new Vector2(0f, -22f),
                    primarySpotlightCenter = new Vector2(740f, 444f),
                    primarySpotlightSize = new Vector2(404f, 166f),
                    primarySpotlightCaption = "STATUS FAME & WIN/LOSE STREAK",
                    primaryCaptionAbove = false,
                    showSecondarySpotlight = false,
                    previewTopRightFameHud = true
                }
            };
        }

        private void EnsureDefaultSlidesIfEmpty()
        {
            if (slides == null || slides.Length == 0)
            {
                slides = CreateDefaultSlideDefinitions();
            }
        }
    }
}
