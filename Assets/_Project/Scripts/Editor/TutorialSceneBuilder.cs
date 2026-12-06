using System.IO;
using ThePerfectLoser.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Non-destructively constructs HelpTutorialButton ("?") and TutorialOverlayPanel (5 interactive slides
    /// with spotlight cutout mask, Panda guide, and sprite-based visual diagrams) inside BattleScene.unity.
    /// Zero gameplay managers, prefabs, or card assets are modified.
    /// </summary>
    [InitializeOnLoad]
    public static class TutorialSceneBuilder
    {
        private const string BattleScenePath = "Assets/_Project/Scenes/BattleScene.unity";
        private const string FontPath = "Assets/_Project/Fonts/Pixelta.ttf";
        private const string UiBoxPath = "Assets/_Project/Art/UI/UiPanelBox.png";
        private const string StageFinishFolder = "Assets/_Project/Art/StageFinish";
        private const string CardArtFolder = "Assets/_Project/Art/card";
        private const string RedCardboxPath = "Assets/_Project/Art/cardbox/redcardbox.png";
        private const string BuiltPrefKey = "ThePerfectLoser_TutorialOverlay_v1";

        private static readonly Color EspressoText = new Color(0.15f, 0.08f, 0.05f, 1f);
        private static readonly Color CreamLightText = new Color(0.97f, 0.94f, 0.87f, 1f);
        private static readonly Color GoldHighlightText = new Color(1.00f, 0.84f, 0.32f, 1f);
        private static readonly Color DarkOutline = new Color(0.06f, 0.03f, 0.02f, 1f);
        private static readonly Color DimBackdropColor = new Color(0.01f, 0.01f, 0.02f, 0.72f);
        private static readonly Color GoldBorderColor = new Color(1.00f, 0.83f, 0.28f, 1f);

        static TutorialSceneBuilder()
        {
            EditorApplication.delayCall += AutoBuildOnce;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.delayCall += AutoBuildOnce;
                }
            };
        }

        private static void AutoBuildOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            if (EditorPrefs.GetBool(BuiltPrefKey, false))
            {
                return;
            }

            if (!File.Exists(Path.GetFullPath(BattleScenePath)))
            {
                return;
            }

            BuildTutorialOverlay();
            EditorPrefs.SetBool(BuiltPrefKey, true);
        }

        [MenuItem("Tools/ThePerfectLoser/Build Tutorial Overlay")]
        public static void BuildTutorialOverlayMenu()
        {
            BuildTutorialOverlay();
            EditorPrefs.SetBool(BuiltPrefKey, true);
        }

        [MenuItem("Tools/ThePerfectLoser/Reset First-Time Tutorial Flag")]
        public static void ResetFirstTimeTutorialFlag()
        {
            PlayerPrefs.DeleteKey(TutorialOverlayUI.SeenPrefKey);
            PlayerPrefs.Save();
            Debug.Log("[TutorialBuilder] Reset First-Time Tutorial Flag! Tutorial will auto-open on next BattleScene entry.");
        }

        public static void BuildTutorialOverlay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[TutorialBuilder] Please exit Play Mode first to build Tutorial Overlay.");
                return;
            }

            AssetDatabase.Refresh();

            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            Sprite uiBox = LoadSprite(UiBoxPath);
            Sprite parchmentBg = LoadSprite($"{StageFinishFolder}/panel_parchment_bg.jpg");
            Sprite nextNormal = LoadSprite($"{StageFinishFolder}/btn_next_normal.png");
            Sprite nextPressed = LoadSprite($"{StageFinishFolder}/btn_next_pressed.png");

            Sprite charPanda = LoadSprite($"{StageFinishFolder}/char_panda.png");
            Sprite charShark = LoadSprite($"{StageFinishFolder}/char_avenger_shark.png");
            Sprite charDino = LoadSprite($"{StageFinishFolder}/char_berserker_dino.png");
            Sprite charKnight = LoadSprite($"{StageFinishFolder}/char_knight_bear.png");

            Sprite barRed = LoadSprite($"{StageFinishFolder}/bar_red.png");
            Sprite barBlue = LoadSprite($"{StageFinishFolder}/bar_blue.png");
            Sprite barPurple = LoadSprite($"{StageFinishFolder}/bar_purple.png");
            Sprite barGreen = LoadSprite($"{StageFinishFolder}/bar_green.png");
            Sprite fameBarMed = LoadSprite($"{StageFinishFolder}/fame_bar_medium.png");

            Sprite cardGuard = LoadSprite($"{CardArtFolder}/Guard.png");
            Sprite cardGuardInfo = LoadSprite($"{CardArtFolder}/Guard Info.png");
            Sprite cardKnight = LoadSprite($"{CardArtFolder}/Knight.png");
            Sprite cardSaboteur = LoadSprite($"{CardArtFolder}/Saboteur.png");
            Sprite cardBerserker = LoadSprite($"{CardArtFolder}/Berserker.png");
            Sprite cardTrickster = LoadSprite($"{CardArtFolder}/Tricktser.png");
            Sprite cardReversal = LoadSprite($"{CardArtFolder}/Reversal.png");
            Sprite redCardbox = LoadSprite(RedCardboxPath);

            Scene activeBefore = SceneManager.GetActiveScene();
            string previousScenePath = activeBefore.path;
            if (activeBefore.isDirty && !string.IsNullOrEmpty(previousScenePath))
            {
                EditorSceneManager.SaveScene(activeBefore);
            }

            bool switchedScene = previousScenePath != BattleScenePath;
            Scene battleScene = switchedScene
                ? EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single)
                : activeBefore;

            GameObject canvasGo = GameObject.Find("TableCanvas");
            if (canvasGo == null)
            {
                Debug.LogError("[TutorialBuilder] TableCanvas not found in BattleScene.unity.");
                return;
            }

            // Clean up any previous build so rebuilding is idempotent
            DestroyChildIfExists(canvasGo.transform, "HelpTutorialButton");
            DestroyChildIfExists(canvasGo.transform, "TutorialOverlayPanel");

            // 1. Build persistent "?" HelpTutorialButton at (-890, 355) below TopLeftHUD
            GameObject helpBtnGo = CreateSlicedButton(
                "HelpTutorialButton",
                canvasGo.transform,
                uiBox,
                new Vector2(-890f, 355f),
                new Vector2(64f, 64f),
                "?",
                font,
                30,
                EspressoText,
                out Button helpBtn,
                out _);

            // Place HelpTutorialButton right after ConfirmPlayButton so StageFinishPanel & EndingScreenPanel stay above it
            Transform confirmT = canvasGo.transform.Find("ConfirmPlayButton");
            if (confirmT != null)
            {
                helpBtnGo.transform.SetSiblingIndex(confirmT.GetSiblingIndex() + 1);
            }

            // 2. Build full-screen TutorialOverlayPanel (starts inactive, rises to front on Open)
            var overlayGo = new GameObject("TutorialOverlayPanel", typeof(RectTransform));
            overlayGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(overlayGo.GetComponent<RectTransform>());
            overlayGo.transform.SetAsLastSibling();

            // Invisible full-screen raycast shield so table cards cannot be clicked accidentally during tutorial
            var blockerGo = new GameObject("RaycastBlocker", typeof(RectTransform));
            blockerGo.transform.SetParent(overlayGo.transform, false);
            StretchFull(blockerGo.GetComponent<RectTransform>());
            var blockerImg = blockerGo.AddComponent<Image>();
            blockerImg.color = new Color(0f, 0f, 0f, 0f);
            blockerImg.raycastTarget = true;

            // 4-panel cutout dimmer leaving the active spotlight window bright and crisp
            RectTransform dimTop = CreateSolidPanel("DimTop", overlayGo.transform, DimBackdropColor);
            RectTransform dimBottom = CreateSolidPanel("DimBottom", overlayGo.transform, DimBackdropColor);
            RectTransform dimLeft = CreateSolidPanel("DimLeft", overlayGo.transform, DimBackdropColor);
            RectTransform dimRight = CreateSolidPanel("DimRight", overlayGo.transform, DimBackdropColor);

            // Primary & Secondary pulsing gold spotlight frames
            BuildSpotlightFrame(
                "PrimarySpotlightFrame",
                overlayGo.transform,
                uiBox,
                font,
                new Vector2(0f, -445f),
                new Vector2(856f, 188f),
                out RectTransform priSpotRt,
                out Image[] priBorders,
                out RectTransform priTagRt,
                out Text priTagTxt);

            BuildSpotlightFrame(
                "SecondarySpotlightFrame",
                overlayGo.transform,
                uiBox,
                font,
                new Vector2(745f, -435f),
                new Vector2(354f, 104f),
                out RectTransform secSpotRt,
                out Image[] secBorders,
                out RectTransform secTagRt,
                out Text secTagTxt);
            secSpotRt.gameObject.SetActive(false);

            // 3. Main Parchment Tutorial Dialog Card (960 x 500)
            var dialogShadowGo = new GameObject("TutorialDialogCard", typeof(RectTransform));
            dialogShadowGo.transform.SetParent(overlayGo.transform, false);
            var dialogRt = dialogShadowGo.GetComponent<RectTransform>();
            dialogRt.anchoredPosition = new Vector2(0f, 102f);
            dialogRt.sizeDelta = new Vector2(968f, 508f);
            var outerBorderImg = dialogShadowGo.AddComponent<Image>();
            outerBorderImg.color = new Color(0.14f, 0.08f, 0.05f, 0.98f);
            outerBorderImg.raycastTarget = true;

            var goldRimGo = new GameObject("GoldRim", typeof(RectTransform));
            goldRimGo.transform.SetParent(dialogShadowGo.transform, false);
            var goldRimRt = goldRimGo.GetComponent<RectTransform>();
            goldRimRt.anchoredPosition = Vector2.zero;
            goldRimRt.sizeDelta = new Vector2(960f, 500f);
            var goldRimImg = goldRimGo.AddComponent<Image>();
            goldRimImg.color = new Color(0.82f, 0.65f, 0.26f, 1f);
            goldRimImg.raycastTarget = false;

            var parchmentGo = new GameObject("ParchmentBody", typeof(RectTransform));
            parchmentGo.transform.SetParent(dialogShadowGo.transform, false);
            var parchmentRt = parchmentGo.GetComponent<RectTransform>();
            parchmentRt.anchoredPosition = Vector2.zero;
            parchmentRt.sizeDelta = new Vector2(948f, 488f);
            var parchmentImg = parchmentGo.AddComponent<Image>();
            parchmentImg.sprite = parchmentBg;
            parchmentImg.color = Color.white;
            parchmentImg.preserveAspect = false;
            parchmentImg.raycastTarget = false;

            // Header Row: Panda Mascot + Step Badge + Title + SKIP Button
            GameObject pandaGo = CreateSpriteImage(
                "PandaGuideMascot",
                parchmentGo.transform,
                charPanda,
                new Vector2(-412f, 194f),
                new Vector2(88f, 88f),
                preserveAspect: true);
            RectTransform pandaRt = pandaGo.GetComponent<RectTransform>();

            GameObject stepBadgeGo = CreateSlicedPanel(
                "StepBadge",
                parchmentGo.transform,
                uiBox,
                new Vector2(-292f, 196f),
                new Vector2(132f, 44f));
            Text stepBadgeTxt = CreateLabel(
                "StepBadgeText",
                stepBadgeGo.transform,
                Vector2.zero,
                new Vector2(120f, 38f),
                "STEP 1/5",
                font,
                18,
                FontStyle.Bold,
                EspressoText,
                TextAnchor.MiddleCenter,
                addOutline: false);

            Text slideTitleTxt = CreateLabel(
                "SlideTitleText",
                parchmentGo.transform,
                new Vector2(28f, 196f),
                new Vector2(490f, 50f),
                "CEK INFO & EFEK KARTU",
                font,
                25,
                FontStyle.Bold,
                EspressoText,
                TextAnchor.MiddleCenter,
                addOutline: false);

            CreateSlicedButton(
                "SkipTutorialButton",
                parchmentGo.transform,
                uiBox,
                new Vector2(398f, 196f),
                new Vector2(124f, 46f),
                "SKIP",
                font,
                18,
                EspressoText,
                out Button skipBtn,
                out _);

            // Visual Diagram Showcase Box (884 x 194 at Y = +46)
            var diagramFrameGo = new GameObject("VisualDiagramBox", typeof(RectTransform));
            diagramFrameGo.transform.SetParent(parchmentGo.transform, false);
            var diagramFrameRt = diagramFrameGo.GetComponent<RectTransform>();
            diagramFrameRt.anchoredPosition = new Vector2(0f, 46f);
            diagramFrameRt.sizeDelta = new Vector2(888f, 198f);
            var diagramTrimImg = diagramFrameGo.AddComponent<Image>();
            diagramTrimImg.color = new Color(0.76f, 0.58f, 0.22f, 0.95f);
            diagramTrimImg.raycastTarget = false;

            var diagramInnerGo = new GameObject("DiagramInnerBg", typeof(RectTransform));
            diagramInnerGo.transform.SetParent(diagramFrameGo.transform, false);
            var diagramInnerRt = diagramInnerGo.GetComponent<RectTransform>();
            diagramInnerRt.anchoredPosition = Vector2.zero;
            diagramInnerRt.sizeDelta = new Vector2(880f, 190f);
            var diagramInnerImg = diagramInnerGo.AddComponent<Image>();
            diagramInnerImg.color = new Color(0.14f, 0.08f, 0.05f, 0.94f);
            diagramInnerImg.raycastTarget = false;

            // Build the 5 custom visual diagram slides
            var diagramRoots = new GameObject[5];
            diagramRoots[0] = BuildDiagramStep1(
                diagramInnerGo.transform,
                font,
                uiBox,
                cardGuard,
                cardGuardInfo,
                out RectTransform doubleClickPulseRt);
            diagramRoots[1] = BuildDiagramStep2(
                diagramInnerGo.transform,
                font,
                uiBox,
                cardKnight,
                cardGuard,
                cardSaboteur,
                redCardbox);
            diagramRoots[2] = BuildDiagramStep3(
                diagramInnerGo.transform,
                font,
                cardBerserker,
                cardSaboteur,
                cardTrickster,
                cardReversal);
            diagramRoots[3] = BuildDiagramStep4(
                diagramInnerGo.transform,
                font,
                charPanda,
                charKnight,
                charShark,
                charDino,
                barRed,
                barBlue,
                barPurple,
                barGreen,
                fameBarMed);
            diagramRoots[4] = BuildDiagramStep5(
                diagramInnerGo.transform,
                font,
                charPanda);

            for (int i = 0; i < diagramRoots.Length; i++)
            {
                diagramRoots[i].SetActive(i == 0);
            }

            // Body Explanation Text (Y = -114, Size 880 x 108)
            Text slideBodyTxt = CreateLabel(
                "SlideBodyText",
                parchmentGo.transform,
                new Vector2(0f, -114f),
                new Vector2(884f, 110f),
                "",
                font,
                18,
                FontStyle.Normal,
                EspressoText,
                TextAnchor.MiddleCenter,
                addOutline: false);
            slideBodyTxt.supportRichText = true;
            slideBodyTxt.lineSpacing = 1.18f;

            // Bottom Navigation Row (Y = -206)
            GameObject prevGo = CreateSlicedButton(
                "PrevSlideButton",
                parchmentGo.transform,
                uiBox,
                new Vector2(-356f, -206f),
                new Vector2(174f, 56f),
                "< PREV",
                font,
                20,
                EspressoText,
                out Button prevBtn,
                out _);
            CanvasGroup prevCg = prevGo.AddComponent<CanvasGroup>();

            // 5 clickable progress indicator dots
            var dotsContainer = new GameObject("ProgressDots", typeof(RectTransform));
            dotsContainer.transform.SetParent(parchmentGo.transform, false);
            var dotsRt = dotsContainer.GetComponent<RectTransform>();
            dotsRt.anchoredPosition = new Vector2(0f, -206f);
            dotsRt.sizeDelta = new Vector2(220f, 36f);

            var dotImages = new Image[5];
            var dotButtons = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                var dotGo = new GameObject($"Dot_{i + 1}", typeof(RectTransform));
                dotGo.transform.SetParent(dotsContainer.transform, false);
                var dotRt = dotGo.GetComponent<RectTransform>();
                dotRt.anchoredPosition = new Vector2((i - 2) * 34f, 0f);
                dotRt.sizeDelta = new Vector2(18f, 18f);

                var dotImg = dotGo.AddComponent<Image>();
                dotImg.color = i == 0 ? GoldBorderColor : new Color(0.38f, 0.25f, 0.18f, 0.85f);
                dotImg.raycastTarget = true;

                var dotOutline = dotGo.AddComponent<Outline>();
                dotOutline.effectColor = DarkOutline;
                dotOutline.effectDistance = new Vector2(1.5f, -1.5f);

                var dotBtn = dotGo.AddComponent<Button>();
                dotBtn.transition = Selectable.Transition.None;

                dotImages[i] = dotImg;
                dotButtons[i] = dotBtn;
            }

            // NEXT Sprite Button (Slides 1..4) using btn_next_normal.png / btn_next_pressed.png
            var nextGo = CreateSpriteImage(
                "NextSlideButton",
                parchmentGo.transform,
                nextNormal,
                new Vector2(356f, -206f),
                new Vector2(178f, 64f),
                preserveAspect: true);
            var nextImg = nextGo.GetComponent<Image>();
            nextImg.raycastTarget = true;
            var nextBtn = nextGo.AddComponent<Button>();
            if (nextNormal != null && nextPressed != null)
            {
                nextBtn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = nextBtn.spriteState;
                ss.highlightedSprite = nextPressed;
                ss.pressedSprite = nextPressed;
                ss.selectedSprite = nextPressed;
                nextBtn.spriteState = ss;
            }
            var nextFx = nextGo.AddComponent<MenuButtonEffect>();
            nextFx.Configure(nextImg, interactive: true, idleSway: false, phaseOffset: 0f, alphaHitThreshold: 0f);

            // START! Button (Slide 5) at exact same position using UiPanelBox.png
            GameObject startGo = CreateSlicedButton(
                "StartFinishButton",
                parchmentGo.transform,
                uiBox,
                new Vector2(356f, -206f),
                new Vector2(178f, 58f),
                "START!",
                font,
                22,
                EspressoText,
                out Button startBtn,
                out _);
            startGo.SetActive(false);

            // Locate TopRightHUD_Fame for safe Slide 5 preview
            Transform topRightHudT = canvasGo.transform.Find("TopRightHUD_Fame");
            GameObject topRightHudGo = topRightHudT != null ? topRightHudT.gameObject : null;

            // Attach TutorialOverlayUI to always-active HelpTutorialButton
            var tutorialUI = helpBtnGo.AddComponent<TutorialOverlayUI>();
            TutorialOverlayUI.SlideDefinition[] slideDefs = TutorialOverlayUI.CreateDefaultSlideDefinitions();
            tutorialUI.SetReferences(
                helpBtn,
                overlayGo,
                dialogRt,
                pandaRt,
                dimTop,
                dimBottom,
                dimLeft,
                dimRight,
                priSpotRt,
                priBorders,
                priTagRt,
                priTagTxt,
                secSpotRt.gameObject,
                secSpotRt,
                secBorders,
                secTagRt,
                secTagTxt,
                stepBadgeTxt,
                slideTitleTxt,
                slideBodyTxt,
                skipBtn,
                diagramRoots,
                doubleClickPulseRt,
                prevBtn,
                prevCg,
                nextBtn,
                startBtn,
                dotImages,
                dotButtons,
                topRightHudGo,
                slideDefs);

            // Populate initial text in Scene view for clean inspection, then keep overlay inactive
            slideBodyTxt.text = slideDefs[0].bodyText;
            overlayGo.SetActive(false);

            EditorUtility.SetDirty(tutorialUI);
            EditorSceneManager.MarkSceneDirty(battleScene);
            EditorSceneManager.SaveScene(battleScene);
            AssetDatabase.SaveAssets();

            if (switchedScene && !string.IsNullOrEmpty(previousScenePath) && File.Exists(Path.GetFullPath(previousScenePath)))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[TutorialBuilder] Built HelpTutorialButton ('?') & 5-Step TutorialOverlayPanel in BattleScene.unity (0 gameplay changes)!");
        }

        private static GameObject BuildDiagramStep1(
            Transform parent,
            Font font,
            Sprite uiBox,
            Sprite guardCard,
            Sprite guardInfo,
            out RectTransform pulseBadgeRt)
        {
            GameObject root = CreateDiagramContainer("SlideDiagram_0_DoubleClick", parent);

            // Left: Normal Card
            CreateSpriteImage("NormalCardImg", root.transform, guardCard, new Vector2(-238f, 10f), new Vector2(106f, 148f), true);
            CreateLabel("NormalCardLbl", root.transform, new Vector2(-238f, -76f), new Vector2(210f, 24f),
                "1. KARTU DI MEJA", font, 15, FontStyle.Bold, CreamLightText, TextAnchor.MiddleCenter, true);

            // Center: Pulsing "2x CLICK!" Action Badge
            GameObject badgeGo = CreateSlicedPanel("DoubleClickBadge", root.transform, uiBox, new Vector2(0f, 8f), new Vector2(224f, 74f));
            pulseBadgeRt = badgeGo.GetComponent<RectTransform>();
            CreateLabel("BadgeTitle", badgeGo.transform, new Vector2(0f, 12f), new Vector2(206f, 28f),
                "KLIK 2x CEPAT ->", font, 19, FontStyle.Bold, EspressoText, TextAnchor.MiddleCenter, false);
            CreateLabel("BadgeSub", badgeGo.transform, new Vector2(0f, -14f), new Vector2(206f, 24f),
                "(DOUBLE-CLICK)", font, 15, FontStyle.Bold, new Color(0.55f, 0.14f, 0.10f, 1f), TextAnchor.MiddleCenter, false);

            // Right: Full Info Card
            CreateSpriteImage("InfoCardImg", root.transform, guardInfo, new Vector2(238f, 10f), new Vector2(106f, 148f), true);
            CreateLabel("InfoCardLbl", root.transform, new Vector2(238f, -76f), new Vector2(230f, 24f),
                "2. DETAIL EFEK KARTU", font, 15, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            return root;
        }

        private static GameObject BuildDiagramStep2(
            Transform parent,
            Font font,
            Sprite uiBox,
            Sprite knightCard,
            Sprite guardCard,
            Sprite saboteurCard,
            Sprite redCardbox)
        {
            GameObject root = CreateDiagramContainer("SlideDiagram_1_SelectAndConfirm", parent);

            // Left: 3 Fanned Hand Cards
            GameObject c1 = CreateSpriteImage("MiniHand_0", root.transform, knightCard, new Vector2(-326f, 10f), new Vector2(76f, 110f), true);
            c1.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            CreateSpriteImage("MiniHand_1", root.transform, guardCard, new Vector2(-268f, 14f), new Vector2(76f, 110f), true);
            GameObject c3 = CreateSpriteImage("MiniHand_2", root.transform, saboteurCard, new Vector2(-210f, 10f), new Vector2(76f, 110f), true);
            c3.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);

            CreateLabel("HandCap", root.transform, new Vector2(-268f, -74f), new Vector2(220f, 24f),
                "KLIK 1x (DARI 9 KARTU)", font, 14, FontStyle.Bold, CreamLightText, TextAnchor.MiddleCenter, true);

            CreateLabel("Arrow1", root.transform, new Vector2(-132f, 10f), new Vector2(60f, 40f),
                "->", font, 28, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            // Center: Upright Red Cardbox (rotated +90 deg so Power badge tab points UP) + 3 slotted mini cards
            GameObject boxGo = CreateSpriteImage("MiniRedCardbox", root.transform, redCardbox, new Vector2(18f, 12f), new Vector2(124f, 214f), false);
            boxGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            CreateSpriteImage("SlotCard_0", root.transform, knightCard, new Vector2(-46f, 4f), new Vector2(58f, 84f), true);
            CreateSpriteImage("SlotCard_1", root.transform, guardCard, new Vector2(18f, 4f), new Vector2(58f, 84f), true);
            CreateSpriteImage("SlotCard_2", root.transform, saboteurCard, new Vector2(82f, 4f), new Vector2(58f, 84f), true);

            CreateLabel("TrayCap", root.transform, new Vector2(18f, -74f), new Vector2(230f, 24f),
                "ISI PENUH 3/3 SLOT", font, 14, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            CreateLabel("Arrow2", root.transform, new Vector2(162f, 10f), new Vector2(60f, 40f),
                "->", font, 28, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            // Right: CONFIRM Button preview
            GameObject confirmPreview = CreateSlicedPanel("ConfirmPreviewBox", root.transform, uiBox, new Vector2(304f, 12f), new Vector2(190f, 64f));
            CreateLabel("ConfirmPreviewTxt", confirmPreview.transform, Vector2.zero, new Vector2(176f, 50f),
                "CONFIRM", font, 22, FontStyle.Bold, EspressoText, TextAnchor.MiddleCenter, false);
            CreateLabel("ConfirmCap", root.transform, new Vector2(304f, -74f), new Vector2(220f, 24f),
                "MAINKAN KE RONDE!", font, 14, FontStyle.Bold, CreamLightText, TextAnchor.MiddleCenter, true);

            return root;
        }

        private static GameObject BuildDiagramStep3(
            Transform parent,
            Font font,
            Sprite berserker,
            Sprite saboteur,
            Sprite trickster,
            Sprite reversal)
        {
            GameObject root = CreateDiagramContainer("SlideDiagram_2_EffectsAndCompare", parent);

            Sprite[] cards = { berserker, saboteur, trickster, reversal };
            string[] tags =
            {
                "+3 SAAT TERTINGGAL",
                "-3 KARTU MAX LAWAN",
                "COPY KARTU LAWAN",
                "BALIKKAN MENANG!"
            };
            Color[] tagColors =
            {
                CreamLightText,
                CreamLightText,
                CreamLightText,
                GoldHighlightText
            };
            float[] xs = { -306f, -102f, 102f, 306f };

            for (int i = 0; i < 4; i++)
            {
                CreateSpriteImage($"TacticCard_{i}", root.transform, cards[i], new Vector2(xs[i], 14f), new Vector2(92f, 130f), true);
                CreateLabel($"TacticTag_{i}", root.transform, new Vector2(xs[i], -72f), new Vector2(198f, 24f),
                    tags[i], font, 14, FontStyle.Bold, tagColors[i], TextAnchor.MiddleCenter, true);
            }

            return root;
        }

        private static GameObject BuildDiagramStep4(
            Transform parent,
            Font font,
            Sprite panda,
            Sprite knight,
            Sprite shark,
            Sprite dino,
            Sprite barRed,
            Sprite barBlue,
            Sprite barPurple,
            Sprite barGreen,
            Sprite fameBarMed)
        {
            GameObject root = CreateDiagramContainer("SlideDiagram_3_StageFinishPodium", parent);

            // Left: Mini 4-Animal Podium
            Sprite[] mascots = { panda, knight, shark, dino };
            Sprite[] bars = { barRed, barBlue, barPurple, barGreen };
            string[] ranks = { "1st", "2nd", "3rd", "4th" };
            float[] barHeights = { 84f, 64f, 48f, 34f };
            float[] xs = { -365f, -290f, -215f, -140f };

            for (int i = 0; i < 4; i++)
            {
                float baseBottomY = -74f;
                var barGo = new GameObject($"MiniBar_{i}", typeof(RectTransform));
                barGo.transform.SetParent(root.transform, false);
                var barRt = barGo.GetComponent<RectTransform>();
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = new Vector2(xs[i], baseBottomY);
                barRt.sizeDelta = new Vector2(62f, barHeights[i]);
                var barImg = barGo.AddComponent<Image>();
                barImg.sprite = bars[i];
                barImg.type = Image.Type.Sliced;
                barImg.raycastTarget = false;

                CreateLabel($"MiniRank_{i}", barGo.transform, new Vector2(0f, 14f), new Vector2(58f, 22f),
                    ranks[i], font, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, true)
                    .rectTransform.pivot = new Vector2(0.5f, 0.5f);

                GameObject charGo = CreateSpriteImage($"MiniChar_{i}", root.transform, mascots[i],
                    new Vector2(xs[i], baseBottomY + barHeights[i] + 26f), new Vector2(52f, 52f), true);
                charGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }

            CreateLabel("ArrowMid", root.transform, new Vector2(-62f, 0f), new Vector2(54f, 40f),
                "->", font, 28, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            // Right: Fame Slidebar + Stage Win/Draw/Loss summary
            CreateSpriteImage("MiniFameBar", root.transform, fameBarMed, new Vector2(188f, 42f), new Vector2(360f, 62f), true);

            CreateLabel("StageRuleWin", root.transform, new Vector2(188f, -14f), new Vector2(440f, 24f),
                "STAGE WIN  : FAME +1  &  WIN STREAK +1", font, 14, FontStyle.Bold, new Color(0.55f, 0.95f, 0.58f, 1f), TextAnchor.MiddleCenter, true);
            CreateLabel("StageRuleDraw", root.transform, new Vector2(188f, -40f), new Vector2(440f, 24f),
                "STAGE DRAW : FAME TETAP  &  RESET STREAK", font, 14, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);
            CreateLabel("StageRuleLoss", root.transform, new Vector2(188f, -66f), new Vector2(440f, 24f),
                "STAGE LOSS : FAME -1  &  LOSE STREAK +1", font, 14, FontStyle.Bold, new Color(1.0f, 0.52f, 0.48f, 1f), TextAnchor.MiddleCenter, true);

            return root;
        }

        private static GameObject BuildDiagramStep5(
            Transform parent,
            Font font,
            Sprite panda)
        {
            GameObject root = CreateDiagramContainer("SlideDiagram_4_ThreeEndings", parent);

            BuildEndingBadgeCard(
                root.transform,
                font,
                new Vector2(-286f, 0f),
                new Color(0.18f, 0.24f, 0.48f, 1f),
                new Color(0.55f, 0.72f, 1.0f, 1f),
                "WIN STREAK 3/3",
                "Terlalu Tenar!\nDitangkap INTERPOL",
                "GAME OVER",
                new Color(1.0f, 0.44f, 0.42f, 1f),
                null);

            BuildEndingBadgeCard(
                root.transform,
                font,
                new Vector2(0f, 0f),
                new Color(0.14f, 0.36f, 0.20f, 1f),
                GoldBorderColor,
                "SELESAI STAGE 5",
                "Streak Terjaga!\nBerhasil ESCAPED",
                "VICTORY!",
                GoldHighlightText,
                panda);

            BuildEndingBadgeCard(
                root.transform,
                font,
                new Vector2(286f, 0f),
                new Color(0.42f, 0.12f, 0.12f, 1f),
                new Color(0.92f, 0.36f, 0.32f, 1f),
                "LOSE STREAK 2/2",
                "Bangkrut Beruntun!\nDEBT COLLECTOR",
                "GAME OVER",
                new Color(1.0f, 0.44f, 0.42f, 1f),
                null);

            return root;
        }

        private static void BuildEndingBadgeCard(
            Transform parent,
            Font font,
            Vector2 pos,
            Color fillCol,
            Color trimCol,
            string header,
            string desc,
            string footer,
            Color footerCol,
            Sprite optionalIcon)
        {
            var borderGo = new GameObject($"EndingBadge_{header}", typeof(RectTransform));
            borderGo.transform.SetParent(parent, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchoredPosition = pos;
            borderRt.sizeDelta = new Vector2(266f, 162f);
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = trimCol;
            borderImg.raycastTarget = false;

            var innerGo = new GameObject("Inner", typeof(RectTransform));
            innerGo.transform.SetParent(borderGo.transform, false);
            var innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchoredPosition = Vector2.zero;
            innerRt.sizeDelta = new Vector2(258f, 154f);
            var innerImg = innerGo.AddComponent<Image>();
            innerImg.color = fillCol;
            innerImg.raycastTarget = false;

            if (optionalIcon != null)
            {
                CreateSpriteImage("Icon", innerGo.transform, optionalIcon, new Vector2(96f, 46f), new Vector2(44f, 44f), true);
            }

            CreateLabel("Header", innerGo.transform, new Vector2(optionalIcon != null ? -16f : 0f, 50f), new Vector2(236f, 26f),
                header, font, 16, FontStyle.Bold, GoldHighlightText, TextAnchor.MiddleCenter, true);

            CreateLabel("Desc", innerGo.transform, new Vector2(0f, 2f), new Vector2(240f, 56f),
                desc, font, 15, FontStyle.Normal, CreamLightText, TextAnchor.MiddleCenter, true);

            CreateLabel("Footer", innerGo.transform, new Vector2(0f, -52f), new Vector2(236f, 26f),
                footer, font, 18, FontStyle.Bold, footerCol, TextAnchor.MiddleCenter, true);
        }

        private static void BuildSpotlightFrame(
            string name,
            Transform parent,
            Sprite uiBox,
            Font font,
            Vector2 pos,
            Vector2 size,
            out RectTransform frameRt,
            out Image[] borderImages,
            out RectTransform tagRt,
            out Text tagTxt)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            frameRt = go.GetComponent<RectTransform>();
            frameRt.anchoredPosition = pos;
            frameRt.sizeDelta = size;

            const float thickness = 5f;
            borderImages = new Image[4];
            borderImages[0] = CreateEdgeBar("BorderTop", frameRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, thickness));
            borderImages[1] = CreateEdgeBar("BorderBottom", frameRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, thickness));
            borderImages[2] = CreateEdgeBar("BorderLeft", frameRt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(thickness, 0f));
            borderImages[3] = CreateEdgeBar("BorderRight", frameRt, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(thickness, 0f));

            GameObject tagGo = CreateSlicedPanel("SpotlightCaptionTag", frameRt, uiBox, new Vector2(0f, size.y * 0.5f + 22f), new Vector2(316f, 34f));
            tagRt = tagGo.GetComponent<RectTransform>();
            tagTxt = CreateLabel("CaptionText", tagGo.transform, Vector2.zero, new Vector2(300f, 28f),
                "SOROTAN MEJA", font, 14, FontStyle.Bold, EspressoText, TextAnchor.MiddleCenter, false);
        }

        private static Image CreateEdgeBar(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = GoldBorderColor;
            img.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = DarkOutline;
            outline.effectDistance = new Vector2(2f, -2f);
            return img;
        }

        private static GameObject CreateDiagramContainer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private static RectTransform CreateSolidPanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static GameObject CreateSlicedPanel(string name, Transform parent, Sprite uiBox, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            if (uiBox != null)
            {
                img.sprite = uiBox;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.92f, 0.85f, 0.68f, 1f);
            }
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateSlicedButton(
            string name,
            Transform parent,
            Sprite uiBox,
            Vector2 pos,
            Vector2 size,
            string label,
            Font font,
            int fontSize,
            Color textColor,
            out Button button,
            out Text labelText)
        {
            GameObject go = CreateSlicedPanel(name, parent, uiBox, pos, size);
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;

            button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var fx = go.AddComponent<MenuButtonEffect>();
            fx.Configure(img, interactive: true, idleSway: false, phaseOffset: 0f, alphaHitThreshold: 0f);

            labelText = CreateLabel(
                "Label",
                go.transform,
                Vector2.zero,
                size - new Vector2(12f, 8f),
                label,
                font,
                fontSize,
                FontStyle.Bold,
                textColor,
                TextAnchor.MiddleCenter,
                addOutline: false);

            return go;
        }

        private static GameObject CreateSpriteImage(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 pos,
            Vector2 size,
            bool preserveAspect)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            return go;
        }

        private static Text CreateLabel(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            string content,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor anchor,
            bool addOutline)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            txt.text = content;

            if (addOutline)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = DarkOutline;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            return txt;
        }

        private static Sprite LoadSprite(string assetPath)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sp == null && File.Exists(Path.GetFullPath(assetPath)))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }
            return sp;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
