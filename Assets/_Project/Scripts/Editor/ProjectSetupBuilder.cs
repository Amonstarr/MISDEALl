using System.Collections.Generic;
using System.IO;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Controllers;
using ThePerfectLoser.Core;
using ThePerfectLoser.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Automatically (on first compile) or via Tools/ThePerfectLoser/Build Full Template
    /// generates placeholder art, 9 CardData assets, DefaultAudioLibrary, 3 Prefabs,
    /// MainMenu.unity, BattleScene.unity, and updates EditorBuildSettings.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetupBuilder
    {
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";
        private const string BattleScenePath = ScenesFolder + "/BattleScene.unity";
        private const string CardPrefabPath = PrefabsFolder + "/CardPrefab.prefab";
        private const string CardSlotPrefabPath = PrefabsFolder + "/CardSlotPrefab.prefab";
        private const string TableSeatPrefabPath = PrefabsFolder + "/TableSeatPrefab.prefab";

        // Noir / Dark Fantasy Palette
        private static readonly Color WoodTableColor = new Color(0.169f, 0.106f, 0.071f, 1f);        // #2B1B12
        private static readonly Color CrimsonTrayColor = new Color(0.361f, 0.059f, 0.078f, 1f);      // #5C0F14
        private static readonly Color MutedGoldColor = new Color(0.788f, 0.635f, 0.153f, 1f);        // #C9A227
        private static readonly Color TopBlueBackColor = new Color(0.231f, 0.357f, 0.471f, 1f);      // #3B5B78
        private static readonly Color LeftOrangeBackColor = new Color(0.784f, 0.392f, 0.157f, 1f);   // #C86428
        private static readonly Color RightGreenBackColor = new Color(0.369f, 0.659f, 0.369f, 1f);   // #5EA85E
        private static readonly Color PanelDarkColor = new Color(0.08f, 0.05f, 0.04f, 0.90f);
        private static readonly Color CreamTextColor = new Color(0.94f, 0.90f, 0.82f, 1f);

        static ProjectSetupBuilder()
        {
            EditorApplication.delayCall += RunAutoBootstrapIfNeeded;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.delayCall += RunAutoBootstrapIfNeeded;
                }
            };
        }

        private static void RunAutoBootstrapIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            bool missingAssets =
                !File.Exists(Path.GetFullPath(CardPrefabPath)) ||
                !File.Exists(Path.GetFullPath(MainMenuScenePath)) ||
                !File.Exists(Path.GetFullPath(BattleScenePath));

            if (missingAssets)
            {
                BuildFullTemplate(openBattleSceneWhenDone: true);
            }
        }

        [MenuItem("Tools/ThePerfectLoser/Build Full Template")]
        public static void BuildFullTemplateMenu()
        {
            BuildFullTemplate(openBattleSceneWhenDone: true);
        }

        public static void BuildFullTemplateBatch()
        {
            BuildFullTemplate(openBattleSceneWhenDone: false);
        }

        public static void BuildFullTemplate(bool openBattleSceneWhenDone)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ThePerfectLoser] Stop Play Mode first — template build will run automatically upon returning to Edit Mode.");
                return;
            }

            Directory.CreateDirectory(Path.GetFullPath(PrefabsFolder));
            Directory.CreateDirectory(Path.GetFullPath(ScenesFolder));

            Dictionary<string, Sprite> sprites = PlaceholderArtGenerator.GenerateAllPlaceholders();
            List<CardData> cards = CardAssetGenerator.GenerateAllCards(sprites);
            AudioLibrary audioLib = CardAssetGenerator.GenerateDefaultAudioLibrary();

            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject cardPrefabGo = BuildCardPrefab(sprites, defaultFont);
            GameObject cardSlotPrefabGo = BuildCardSlotPrefab(sprites);
            GameObject tableSeatPrefabGo = BuildTableSeatPrefab(sprites, cardSlotPrefabGo, defaultFont);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            cardPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            tableSeatPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(TableSeatPrefabPath);
            CardVisual cardPrefab = cardPrefabGo != null ? cardPrefabGo.GetComponent<CardVisual>() : null;
            if (cardPrefab == null || tableSeatPrefabGo == null)
            {
                throw new System.InvalidOperationException("Failed to load generated CardPrefab or TableSeatPrefab from AssetDatabase.");
            }

            BuildMainMenuScene(sprites, audioLib, defaultFont);
            BuildBattleScene(sprites, cards, audioLib, cardPrefab, tableSeatPrefabGo, defaultFont);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(BattleScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LogicVerificationRunner.RunAllChecks();

            if (openBattleSceneWhenDone)
            {
                EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[ThePerfectLoser] Full Day-1 template built and verified successfully!");
        }

        // =====================================================================
        // PREFAB BUILDERS
        // =====================================================================

        private static GameObject BuildCardPrefab(Dictionary<string, Sprite> sprites, Font font)
        {
            var root = new GameObject("CardPrefab", typeof(RectTransform));
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(128f, 182f);

            // RestingHitbox stays on CardPrefab root to prevent bottom-edge hover oscillation.
            var restingHitbox = root.AddComponent<Image>();
            restingHitbox.color = new Color(0f, 0f, 0f, 0f);
            restingHitbox.raycastTarget = false;

            var hoverHandler = root.AddComponent<CardHoverHandler>();
            var cardVisual = root.AddComponent<CardVisual>();

            // VisualRoot holds BOTH Canvas (for overrideSorting) AND GraphicRaycaster (for clicks/hover exit).
            var visualRoot = new GameObject("VisualRoot", typeof(RectTransform));
            visualRoot.transform.SetParent(root.transform, false);
            var visualRt = visualRoot.GetComponent<RectTransform>();
            StretchFull(visualRt);
            visualRt.pivot = new Vector2(0.5f, 0.5f);

            var localCanvas = visualRoot.AddComponent<Canvas>();
            localCanvas.overrideSorting = false;
            localCanvas.sortingOrder = 0;

            var localRaycaster = visualRoot.AddComponent<GraphicRaycaster>();

            // Card Frame (raycastTarget = true so pointer enter/exit/click hit the lifted card cleanly)
            var frameGo = new GameObject("CardFrame", typeof(RectTransform));
            frameGo.transform.SetParent(visualRoot.transform, false);
            StretchFull(frameGo.GetComponent<RectTransform>());
            var frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = sprites["CardFrontFrame"];
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.14f, 0.08f, 0.07f, 1f);
            frameImg.raycastTarget = true;

            // FaceUpRoot
            var faceUpRoot = new GameObject("FaceUpRoot", typeof(RectTransform));
            faceUpRoot.transform.SetParent(visualRoot.transform, false);
            StretchFull(faceUpRoot.GetComponent<RectTransform>());

            var accentBand = CreateUIImage("AccentBand", faceUpRoot.transform, new Vector2(0f, 70f), new Vector2(114f, 24f), MutedGoldColor, false);
            var artworkImg = CreateUIImage("Artwork", faceUpRoot.transform, new Vector2(0f, 22f), new Vector2(72f, 64f), Color.white, false);

            var powerBg = CreateUIImage("PowerBadge", faceUpRoot.transform, new Vector2(40f, 69f), new Vector2(32f, 28f), CrimsonTrayColor, false);
            powerBg.sprite = sprites["PowerBadgeTab"];
            powerBg.type = Image.Type.Sliced;

            var powerText = CreateUIText("PowerText", powerBg.transform, Vector2.zero, new Vector2(30f, 26f), font, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            var nameText = CreateUIText("NameText", faceUpRoot.transform, new Vector2(-14f, 70f), new Vector2(82f, 22f), font, 12, FontStyle.Bold, CreamTextColor, TextAnchor.MiddleLeft);
            var descText = CreateUIText("DescText", faceUpRoot.transform, new Vector2(0f, -48f), new Vector2(108f, 68f), font, 10, FontStyle.Normal, CreamTextColor, TextAnchor.UpperCenter);

            // FaceDownRoot
            var faceDownRoot = new GameObject("FaceDownRoot", typeof(RectTransform));
            faceDownRoot.transform.SetParent(visualRoot.transform, false);
            StretchFull(faceDownRoot.GetComponent<RectTransform>());

            var backImg = CreateUIImage("CardBack", faceDownRoot.transform, Vector2.zero, new Vector2(128f, 182f), TopBlueBackColor, false);
            StretchFull(backImg.rectTransform);
            backImg.sprite = sprites["CardBackGeneric"];
            backImg.type = Image.Type.Sliced;
            faceDownRoot.SetActive(false);

            cardVisual.SetReferences(faceUpRoot, faceDownRoot, frameImg, accentBand, artworkImg, powerBg, nameText, powerText, descText, backImg);
            hoverHandler.SetReferences(visualRt, localCanvas, localRaycaster, restingHitbox, cardVisual);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            Object.DestroyImmediate(root);
            if (saved == null || saved.GetComponent<CardVisual>() == null)
            {
                throw new System.InvalidOperationException("CardPrefab root is missing CardVisual component.");
            }
            return saved;
        }

        private static GameObject BuildCardSlotPrefab(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("CardSlotPrefab", typeof(RectTransform));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(108f, 146f);

            var bg = root.AddComponent<Image>();
            bg.sprite = sprites["CardSlotFrame"];
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.16f, 0.03f, 0.04f, 0.92f);
            bg.raycastTarget = false;

            var anchorGo = new GameObject("CardAnchor", typeof(RectTransform));
            anchorGo.transform.SetParent(root.transform, false);
            var anchorRt = anchorGo.GetComponent<RectTransform>();
            StretchFull(anchorRt);

            var slotUI = root.AddComponent<CardSlotUI>();
            slotUI.SetReferences(bg, anchorRt);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, CardSlotPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildTableSeatPrefab(
            Dictionary<string, Sprite> sprites,
            GameObject slotPrefabGo,
            Font font)
        {
            var root = new GameObject("TableSeatPrefab", typeof(RectTransform));
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(600f, 360f);

            var seatUI = root.AddComponent<TableSeatUI>();

            // Tray Container (holds CrimsonTray image + 3 CardSlotPrefabs + PowerBadge)
            var trayGo = new GameObject("TrayPanel", typeof(RectTransform));
            trayGo.transform.SetParent(root.transform, false);
            var trayRt = trayGo.GetComponent<RectTransform>();
            trayRt.sizeDelta = new Vector2(390f, 174f);

            var trayImg = trayGo.AddComponent<Image>();
            trayImg.sprite = sprites["CrimsonTray"];
            trayImg.type = Image.Type.Sliced;
            trayImg.color = Color.white;
            trayImg.raycastTarget = false;

            var slots = new List<CardSlotUI>(3);
            for (int i = 0; i < 3; i++)
            {
                var slotGo = PrefabUtility.InstantiatePrefab(slotPrefabGo, trayGo.transform) as GameObject;
                if (slotGo == null)
                {
                    slotGo = Object.Instantiate(slotPrefabGo, trayGo.transform);
                }
                slotGo.name = $"Slot_{i}";
                var slot = slotGo.GetComponent<CardSlotUI>();
                var slotRt = slotGo.GetComponent<RectTransform>();
                slotRt.anchoredPosition = new Vector2((i - 1) * 118f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(slotGo);
                PrefabUtility.RecordPrefabInstancePropertyModifications(slot);
                PrefabUtility.RecordPrefabInstancePropertyModifications(slotRt);
                slots.Add(slot);
            }

            // Protruding Power Badge facing center
            var badgeGo = new GameObject("PowerBadge", typeof(RectTransform));
            badgeGo.transform.SetParent(trayGo.transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchoredPosition = new Vector2(0f, 107f);
            badgeRt.sizeDelta = new Vector2(110f, 48f);

            var badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.sprite = sprites["PowerBadgeTab"];
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = CrimsonTrayColor;
            badgeImg.raycastTarget = false;

            var badgeText = CreateUIText("PowerValueText", badgeGo.transform, Vector2.zero, new Vector2(100f, 40f), font, 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            var powerBadge = badgeGo.AddComponent<PowerBadgeUI>();
            powerBadge.SetReferences(badgeImg, badgeText);

            // Hand Container
            var handGo = new GameObject("HandContainer", typeof(RectTransform));
            handGo.transform.SetParent(root.transform, false);
            var handRt = handGo.GetComponent<RectTransform>();
            handRt.anchoredPosition = new Vector2(0f, -190f);
            handRt.sizeDelta = new Vector2(820f, 200f);

            // Compact seat label
            var statusTxt = CreateUIText("SeatStatusText", trayGo.transform, new Vector2(0f, -104f), new Vector2(320f, 26f), font, 16, FontStyle.Bold, CreamTextColor, TextAnchor.MiddleCenter);

            seatUI.SetReferences(SeatId.Player, CrimsonTrayColor, false, handRt, trayRt, powerBadge, slots, statusTxt);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, TableSeatPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        // =====================================================================
        // SCENE BUILDERS
        // =====================================================================

        private static void BuildMainMenuScene(Dictionary<string, Sprite> sprites, AudioLibrary audioLib, Font font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera("Main Camera", WoodTableColor);
            CreateInputSystemEventSystem();

            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();
            audioMgr.SetLibrary(audioLib);

            var canvas = CreateFullScreenCanvas("MainMenuCanvas");

            // Wood background
            var bg = CreateUIImage("WoodTableBg", canvas.transform, Vector2.zero, Vector2.zero, Color.white, false);
            StretchFull(bg.rectTransform);
            bg.sprite = sprites["WoodTableBg"];

            // Dark Noir Vignette Card
            var centerCard = CreateUIImage("MenuPanel", canvas.transform, Vector2.zero, new Vector2(760f, 560f), PanelDarkColor, false);
            centerCard.sprite = sprites["CrimsonTray"];
            centerCard.type = Image.Type.Sliced;

            CreateUIText("TitleText", centerCard.transform, new Vector2(0f, 185f), new Vector2(700f, 80f), font, 56, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleCenter, "THE PERFECT LOSER");
            CreateUIText("SubtitleText", centerCard.transform, new Vector2(0f, 120f), new Vector2(680f, 40f), font, 20, FontStyle.Italic, CreamTextColor, TextAnchor.MiddleCenter, "4-Seat Strategic Card Battler  •  1 Player vs 3 Local AIs");

            Button startBtn = CreateNoirButton("StartGameButton", centerCard.transform, new Vector2(0f, 18f), new Vector2(340f, 68f), sprites["PowerBadgeTab"], CrimsonTrayColor, font, "START MATCH", 24);
            Button rulesBtn = CreateNoirButton("RulesButton", centerCard.transform, new Vector2(0f, -68f), new Vector2(340f, 58f), sprites["CardSlotFrame"], new Color(0.22f, 0.14f, 0.12f, 1f), font, "HOW TO PLAY / RULES", 20);
            Button quitBtn = CreateNoirButton("QuitButton", centerCard.transform, new Vector2(0f, -146f), new Vector2(340f, 54f), sprites["CardSlotFrame"], new Color(0.16f, 0.10f, 0.09f, 1f), font, "QUIT", 20);

            CreateUIText("FooterHint", centerCard.transform, new Vector2(0f, -225f), new Vector2(680f, 40f), font, 15, FontStyle.Normal, new Color(0.8f, 0.75f, 0.65f, 0.85f), TextAnchor.MiddleCenter,
                "Survive 5 Stages (3 Rounds each). Avoid 3 Win Streak (Interpol) & 2 Lose Streak (Debt Collector).");

            // Rules Overlay Panel
            var rulesPanel = CreateUIImage("RulesPanel", canvas.transform, Vector2.zero, new Vector2(1080f, 760f), new Color(0.06f, 0.04f, 0.03f, 0.96f), true);
            rulesPanel.sprite = sprites["CardFrontFrame"];
            rulesPanel.type = Image.Type.Sliced;

            CreateUIText("RulesTitle", rulesPanel.transform, new Vector2(0f, 315f), new Vector2(960f, 60f), font, 34, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleCenter, "RULES & 9-CARD ROSTER");
            string rulesBody =
                "MATCH FLOW: 5 Stages total, 3 Rounds per Stage. Each Stage, all 4 seats receive the same 9 cards.\n" +
                "Each Round, play 3 cards (no reuse within a Stage). Highest Final Power wins the Round (+1 RoundWin).\n" +
                "WIN STREAK 3 = INTERPOL ARREST (GAME OVER)  |  LOSE STREAK 2 = DEBT COLLECTOR (GAME OVER)\n" +
                "Complete all 5 Stages without triggering either Game Over to achieve the ESCAPED VICTORY!\n\n" +
                "1. Knight (8): Pure power.\n" +
                "2. Berserker (6): +3 Power if your Base Power is lower than the highest opponent Base Power.\n" +
                "3. Guard (5): Reduces all 3 opponents' total Power by 20%.\n" +
                "4. Saboteur (4): Reduces each opponent's single highest-Power played card by 3 (min 0).\n" +
                "5. Fallen (2): If you do not win this round, gain +5 Power next round.\n" +
                "6. Avenger (3): If you do not win this round, reduce all 3 opponents' Power by 20% next round.\n" +
                "7. Joker (4): Copies 1 random opponent card played this round (no chain copy on Joker).\n" +
                "8. Gambler (3): 50% chance +6 Power, 50% chance -3 Power.\n" +
                "9. Reversal (3): If you lose by Power, flips loss into a Round Win (lowest Power wins ties).";

            CreateUIText("RulesBody", rulesPanel.transform, new Vector2(0f, 10f), new Vector2(980f, 520f), font, 18, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleLeft, rulesBody);
            Button closeRulesBtn = CreateNoirButton("CloseRulesButton", rulesPanel.transform, new Vector2(0f, -310f), new Vector2(260f, 56f), sprites["PowerBadgeTab"], CrimsonTrayColor, font, "CLOSE", 22);
            rulesPanel.gameObject.SetActive(false);

            var menuUI = canvas.gameObject.AddComponent<MainMenuUI>();
            menuUI.SetReferences(startBtn, rulesBtn, closeRulesBtn, quitBtn, rulesPanel.gameObject);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void BuildBattleScene(
            Dictionary<string, Sprite> sprites,
            List<CardData> cards,
            AudioLibrary audioLib,
            CardVisual cardPrefab,
            GameObject tableSeatPrefabGo,
            Font font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera("Main Camera", WoodTableColor);
            CreateInputSystemEventSystem();

            // Root AudioManager so DontDestroyOnLoad never logs a non-root warning
            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();
            audioMgr.SetLibrary(audioLib);
            EditorUtility.SetDirty(audioMgr);

            // Core Managers Root
            var systemsRoot = new GameObject("GameSystems");

            var gm = systemsRoot.AddComponent<GameManager>();
            var cardMgr = CreateChildComponent<CardManager>("CardManager", systemsRoot.transform);
            cardMgr.SetCardDefinitions(cards);
            var stageMgr = CreateChildComponent<StageManager>("StageManager", systemsRoot.transform);
            var roundMgr = CreateChildComponent<RoundManager>("RoundManager", systemsRoot.transform);
            var battleMgr = CreateChildComponent<BattleManager>("BattleManager", systemsRoot.transform);
            var fameMgr = CreateChildComponent<FameManager>("FameManager", systemsRoot.transform);
            var playerCtrl = CreateChildComponent<PlayerController>("PlayerController", systemsRoot.transform);

            var aiLeft = CreateChildComponent<AIController>("AI_Left", systemsRoot.transform);
            aiLeft.Configure(SeatId.AI_Left, AIPersonality.Aggressive);
            var aiTop = CreateChildComponent<AIController>("AI_Top", systemsRoot.transform);
            aiTop.Configure(SeatId.AI_Top, AIPersonality.Defensive);
            var aiRight = CreateChildComponent<AIController>("AI_Right", systemsRoot.transform);
            aiRight.Configure(SeatId.AI_Right, AIPersonality.Trickster);

            // Wire GameManager serialized fields via SerializedObject
            var gmSo = new SerializedObject(gm);
            gmSo.FindProperty("cardManager").objectReferenceValue = cardMgr;
            gmSo.FindProperty("stageManager").objectReferenceValue = stageMgr;
            gmSo.FindProperty("roundManager").objectReferenceValue = roundMgr;
            gmSo.FindProperty("battleManager").objectReferenceValue = battleMgr;
            gmSo.FindProperty("fameManager").objectReferenceValue = fameMgr;
            gmSo.FindProperty("playerController").objectReferenceValue = playerCtrl;
            gmSo.FindProperty("aiLeftController").objectReferenceValue = aiLeft;
            gmSo.FindProperty("aiTopController").objectReferenceValue = aiTop;
            gmSo.FindProperty("aiRightController").objectReferenceValue = aiRight;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // 1920x1080 Tabletop Canvas
            Canvas canvas = CreateFullScreenCanvas("TableCanvas");

            var woodBg = CreateUIImage("WoodTableBackground", canvas.transform, Vector2.zero, Vector2.zero, Color.white, false);
            StretchFull(woodBg.rectTransform);
            woodBg.sprite = sprites["WoodTableBg"];

            // 4 Table Seats matching reference layout
            TableSeatUI seatPlayer = ConfigureSeatInstance(
                tableSeatPrefabGo, canvas.transform, "Seat_Player",
                SeatId.Player, CrimsonTrayColor, false,
                trayPos: new Vector2(0f, -210f), trayRotZ: 0f,
                badgeLocalPos: new Vector2(0f, 107f), badgeLocalRotZ: 0f,
                handLocalPos: new Vector2(0f, -235f),
                statusLocalPos: new Vector2(0f, -108f), statusLocalRotZ: 0f);

            TableSeatUI seatTop = ConfigureSeatInstance(
                tableSeatPrefabGo, canvas.transform, "Seat_AI_Top",
                SeatId.AI_Top, TopBlueBackColor, false,
                trayPos: new Vector2(0f, 230f), trayRotZ: 0f,
                badgeLocalPos: new Vector2(0f, -107f), badgeLocalRotZ: 0f,
                handLocalPos: new Vector2(0f, 215f),
                statusLocalPos: new Vector2(0f, 108f), statusLocalRotZ: 0f);

            TableSeatUI seatLeft = ConfigureSeatInstance(
                tableSeatPrefabGo, canvas.transform, "Seat_AI_Left",
                SeatId.AI_Left, LeftOrangeBackColor, true,
                trayPos: new Vector2(-540f, 0f), trayRotZ: -90f,
                badgeLocalPos: new Vector2(0f, 107f), badgeLocalRotZ: 90f,
                handLocalPos: new Vector2(-305f, 0f),
                statusLocalPos: new Vector2(0f, -112f), statusLocalRotZ: 90f);

            TableSeatUI seatRight = ConfigureSeatInstance(
                tableSeatPrefabGo, canvas.transform, "Seat_AI_Right",
                SeatId.AI_Right, RightGreenBackColor, true,
                trayPos: new Vector2(540f, 0f), trayRotZ: 90f,
                badgeLocalPos: new Vector2(0f, 107f), badgeLocalRotZ: -90f,
                handLocalPos: new Vector2(305f, 0f),
                statusLocalPos: new Vector2(0f, -112f), statusLocalRotZ: -90f);

            // Top-Left Corner HUD
            var topLeftPanel = CreateUIImage("TopLeftHUD", canvas.transform, new Vector2(-760f, 450f), new Vector2(340f, 130f), PanelDarkColor, false);
            topLeftPanel.sprite = sprites["CardSlotFrame"];
            topLeftPanel.type = Image.Type.Sliced;
            var stageTxt = CreateUIText("StageText", topLeftPanel.transform, new Vector2(0f, 36f), new Vector2(300f, 32f), font, 24, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleLeft, "STAGE 1/5");
            var roundTxt = CreateUIText("RoundText", topLeftPanel.transform, new Vector2(0f, 2f), new Vector2(300f, 28f), font, 20, FontStyle.Bold, CreamTextColor, TextAnchor.MiddleLeft, "ROUND 1/3");
            var winsTxt = CreateUIText("PlayerRoundWinsText", topLeftPanel.transform, new Vector2(0f, -34f), new Vector2(300f, 26f), font, 17, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleLeft, "YOUR ROUND WINS: 0");

            // Top-Right Corner HUD (FameUI)
            var topRightPanel = CreateUIImage("TopRightHUD_Fame", canvas.transform, new Vector2(735f, 442f), new Vector2(390f, 146f), PanelDarkColor, false);
            topRightPanel.sprite = sprites["CardSlotFrame"];
            topRightPanel.type = Image.Type.Sliced;
            var fameTxt = CreateUIText("FameLevelText", topRightPanel.transform, new Vector2(0f, 44f), new Vector2(350f, 30f), font, 22, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleRight, "FAME: LOW");
            var winStreakTxt = CreateUIText("WinStreakText", topRightPanel.transform, new Vector2(0f, 12f), new Vector2(350f, 26f), font, 17, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleRight, "WIN STREAK: 0/3");
            var loseStreakTxt = CreateUIText("LoseStreakText", topRightPanel.transform, new Vector2(0f, -16f), new Vector2(350f, 26f), font, 17, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleRight, "LOSE STREAK: 0/2");
            var warningObj = CreateUIImage("InterpolWarningBanner", topRightPanel.transform, new Vector2(0f, -50f), new Vector2(360f, 30f), new Color(0.72f, 0.12f, 0.14f, 0.9f), false);
            var warningTxt = CreateUIText("InterpolWarningText", warningObj.transform, Vector2.zero, new Vector2(350f, 26f), font, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, "INTERPOL WARNING: 1 MORE WIN = ARREST!");
            warningObj.gameObject.SetActive(false);

            var fameUI = topRightPanel.gameObject.AddComponent<FameUI>();
            fameUI.SetReferences(fameTxt, winStreakTxt, loseStreakTxt, warningObj.gameObject, warningObj, warningTxt);

            // Center Overlay (Banner + Compact Battle Log Toast)
            var centerOverlay = new GameObject("CenterOverlay", typeof(RectTransform));
            centerOverlay.transform.SetParent(canvas.transform, false);
            centerOverlay.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 210f);

            var bannerBg = CreateUIImage("ResultBanner", centerOverlay.transform, new Vector2(0f, 52f), new Vector2(640f, 54f), new Color(0.08f, 0.03f, 0.03f, 0.92f), false);
            bannerBg.sprite = sprites["PowerBadgeTab"];
            bannerBg.type = Image.Type.Sliced;
            var bannerTxt = CreateUIText("ResultBannerText", bannerBg.transform, Vector2.zero, new Vector2(610f, 44f), font, 22, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleCenter, "");
            bannerBg.gameObject.SetActive(false);

            var logBg = CreateUIImage("BattleLogBox", centerOverlay.transform, new Vector2(0f, -34f), new Vector2(640f, 108f), new Color(0.06f, 0.04f, 0.03f, 0.78f), false);
            var logTxt = CreateUIText("BattleLogText", logBg.transform, Vector2.zero, new Vector2(610f, 94f), font, 16, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleCenter, "Select 3 cards from your hand.");

            // Bottom-Right Confirm Button
            Button confirmBtn = CreateNoirButton("ConfirmPlayButton", canvas.transform, new Vector2(745f, -430f), new Vector2(340f, 72f), sprites["PowerBadgeTab"], CrimsonTrayColor, font, "SELECT CARDS (0/3)", 20);
            Text confirmLbl = confirmBtn.GetComponentInChildren<Text>();
            confirmBtn.interactable = false;

            // Ending Screen Overlay
            var endingRoot = CreateUIImage("EndingScreenPanel", canvas.transform, Vector2.zero, Vector2.zero, new Color(0.03f, 0.02f, 0.02f, 0.92f), true);
            StretchFull(endingRoot.rectTransform);
            var endingCard = CreateUIImage("EndingCard", endingRoot.transform, Vector2.zero, new Vector2(840f, 520f), PanelDarkColor, true);
            endingCard.sprite = sprites["CardFrontFrame"];
            endingCard.type = Image.Type.Sliced;

            var endTitle = CreateUIText("EndingTitleText", endingCard.transform, new Vector2(0f, 175f), new Vector2(780f, 68f), font, 40, FontStyle.Bold, MutedGoldColor, TextAnchor.MiddleCenter, "");
            var endSub = CreateUIText("EndingSubtitleText", endingCard.transform, new Vector2(0f, 118f), new Vector2(760f, 36f), font, 20, FontStyle.Bold, CreamTextColor, TextAnchor.MiddleCenter, "");
            var endSummary = CreateUIText("EndingSummaryText", endingCard.transform, new Vector2(0f, -10f), new Vector2(740f, 180f), font, 20, FontStyle.Normal, CreamTextColor, TextAnchor.MiddleCenter, "");
            Button replayBtn = CreateNoirButton("PlayAgainButton", endingCard.transform, new Vector2(-175f, -175f), new Vector2(280f, 60f), sprites["PowerBadgeTab"], CrimsonTrayColor, font, "PLAY AGAIN", 22);
            Button menuBtn = CreateNoirButton("MainMenuButton", endingCard.transform, new Vector2(175f, -175f), new Vector2(280f, 60f), sprites["CardSlotFrame"], new Color(0.22f, 0.14f, 0.12f, 1f), font, "MAIN MENU", 22);

            var endingUI = endingRoot.gameObject.AddComponent<EndingScreenUI>();
            endingUI.SetReferences(endingRoot.gameObject, endingCard, endTitle, endSub, endSummary, replayBtn, menuBtn);
            endingRoot.gameObject.SetActive(false);

            // Wire UIManager
            var uiMgr = canvas.gameObject.AddComponent<UIManager>();
            uiMgr.SetReferences(
                gm, cardPrefab,
                seatPlayer, seatLeft, seatTop, seatRight,
                stageTxt, roundTxt, winsTxt,
                fameUI,
                bannerBg.gameObject, bannerTxt, logTxt,
                confirmBtn, confirmLbl,
                endingUI);

            EditorSceneManager.SaveScene(scene, BattleScenePath);
        }

        private static TableSeatUI ConfigureSeatInstance(
            GameObject prefabGo,
            Transform parent,
            string instanceName,
            SeatId seatId,
            Color backTint,
            bool isVertical,
            Vector2 trayPos,
            float trayRotZ,
            Vector2 badgeLocalPos,
            float badgeLocalRotZ,
            Vector2 handLocalPos,
            Vector2 statusLocalPos,
            float statusLocalRotZ)
        {
            var seatGo = PrefabUtility.InstantiatePrefab(prefabGo, parent) as GameObject;
            if (seatGo == null)
            {
                seatGo = Object.Instantiate(prefabGo, parent);
            }
            seatGo.name = instanceName;
            var seat = seatGo.GetComponent<TableSeatUI>();

            var rootRt = seatGo.GetComponent<RectTransform>();
            rootRt.anchoredPosition = Vector2.zero;

            Transform tray = seatGo.transform.Find("TrayPanel");
            Transform hand = seatGo.transform.Find("HandContainer");
            Transform badge = tray.Find("PowerBadge");
            Transform status = tray.Find("SeatStatusText");

            var trayRt = tray.GetComponent<RectTransform>();
            trayRt.anchoredPosition = trayPos;
            trayRt.localRotation = Quaternion.Euler(0f, 0f, trayRotZ);

            var badgeRt = badge.GetComponent<RectTransform>();
            badgeRt.anchoredPosition = badgeLocalPos;
            badgeRt.localRotation = Quaternion.Euler(0f, 0f, badgeLocalRotZ);

            var handRt = hand.GetComponent<RectTransform>();
            handRt.anchoredPosition = trayPos + handLocalPos;
            handRt.localRotation = Quaternion.identity;

            var statusRt = status.GetComponent<RectTransform>();
            statusRt.anchoredPosition = statusLocalPos;
            statusRt.localRotation = Quaternion.Euler(0f, 0f, statusLocalRotZ);

            var foundSlots = tray.GetComponentsInChildren<CardSlotUI>(true);
            var slots = new List<CardSlotUI>(foundSlots);

            seat.SetReferences(
                seatId,
                backTint,
                isVertical,
                handRt,
                trayRt,
                badge.GetComponent<PowerBadgeUI>(),
                slots,
                status.GetComponent<Text>());

            var seatSo = new SerializedObject(seat);
            seatSo.FindProperty("seatId").enumValueIndex = (int)seatId;
            seatSo.FindProperty("cardBackTint").colorValue = backTint;
            seatSo.FindProperty("isVerticalLayout").boolValue = isVertical;
            seatSo.FindProperty("handContainer").objectReferenceValue = handRt;
            seatSo.FindProperty("trayContainer").objectReferenceValue = trayRt;
            seatSo.FindProperty("powerBadge").objectReferenceValue = badge.GetComponent<PowerBadgeUI>();
            seatSo.FindProperty("seatStatusText").objectReferenceValue = status.GetComponent<Text>();
            SerializedProperty slotsProp = seatSo.FindProperty("traySlots");
            slotsProp.arraySize = slots.Count;
            for (int i = 0; i < slots.Count; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.RecordPrefabInstancePropertyModifications(seatGo);
            PrefabUtility.RecordPrefabInstancePropertyModifications(seat);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rootRt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trayRt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(badgeRt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(handRt);
            PrefabUtility.RecordPrefabInstancePropertyModifications(statusRt);
            EditorUtility.SetDirty(seat);
            return seat;
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private static void CreateCamera(string name, Color bgColor)
        {
            var camGo = new GameObject(name);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
        }

        private static void CreateInputSystemEventSystem()
        {
            var esGo = new GameObject("EventSystem");
            // Keep inactive while adding InputSystemUIInputModule so OnEnable() never invokes
            // AssignDefaultActions() with transient in-memory DefaultInputActions assets.
            esGo.SetActive(false);

            esGo.AddComponent<EventSystem>();
            var module = esGo.AddComponent<InputSystemUIInputModule>();

            const string inputActionsPath = "Assets/InputSystem_Actions.inputactions";
            var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputActionsPath);
            if (actionsAsset != null)
            {
                module.actionsAsset = actionsAsset;
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(inputActionsPath);
                module.point = FindUIActionReference(subAssets, "Point");
                module.leftClick = FindUIActionReference(subAssets, "Click", "LeftClick");
                module.rightClick = FindUIActionReference(subAssets, "RightClick");
                module.middleClick = FindUIActionReference(subAssets, "MiddleClick");
                module.scrollWheel = FindUIActionReference(subAssets, "ScrollWheel");
                module.move = FindUIActionReference(subAssets, "Navigate", "Move");
                module.submit = FindUIActionReference(subAssets, "Submit");
                module.cancel = FindUIActionReference(subAssets, "Cancel");
                module.trackedDevicePosition = FindUIActionReference(subAssets, "TrackedDevicePosition");
                module.trackedDeviceOrientation = FindUIActionReference(subAssets, "TrackedDeviceOrientation");
            }

            esGo.SetActive(true);
            EditorUtility.SetDirty(module);
        }

        private static InputActionReference FindUIActionReference(Object[] subAssets, params string[] actionNames)
        {
            if (subAssets == null)
            {
                return null;
            }

            for (int n = 0; n < actionNames.Length; n++)
            {
                string targetName = actionNames[n];
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is InputActionReference actionRef &&
                        actionRef.action != null &&
                        actionRef.action.actionMap != null &&
                        string.Equals(actionRef.action.actionMap.name, "UI", System.StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(actionRef.action.name, targetName, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return actionRef;
                    }
                }
            }

            return null;
        }

        private static Canvas CreateFullScreenCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static T CreateChildComponent<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static Image CreateUIImage(string name, Transform parent, Vector2 pos, Vector2 size, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static Text CreateUIText(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            string initialText = "")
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
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            txt.text = initialText;
            return txt;
        }

        private static Button CreateNoirButton(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            Sprite bgSprite,
            Color bgColor,
            Font font,
            string label,
            int fontSize)
        {
            var img = CreateUIImage(name, parent, pos, size, bgColor, true);
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;

            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.12f, 0.96f, 1f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
            colors.disabledColor = new Color(0.45f, 0.42f, 0.40f, 0.75f);
            btn.colors = colors;

            CreateUIText("Label", img.transform, Vector2.zero, size - new Vector2(16f, 8f), font, fontSize, FontStyle.Bold, CreamTextColor, TextAnchor.MiddleCenter, label);
            return btn;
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
