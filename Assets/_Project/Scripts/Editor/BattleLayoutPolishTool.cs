using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Non-destructive Editor layout & style updater for BattleScene:
    /// - Imports UiPanelBox.png (9-slice) and Pixelta.ttf
    /// - Applies Pixelta.ttf across all UI Texts in BattleScene & Prefabs
    /// - Updates 4-seat spacing, centered ROUND display, wood background, and cream-gold UI panels
    ///   matching the reference tabletop mockup without altering gameplay managers or CardInfoPreview.
    /// </summary>
    [InitializeOnLoad]
    public static class BattleLayoutPolishTool
    {
        private const string FontPath = "Assets/_Project/Fonts/Pixelta.ttf";
        private const string UiBoxPath = "Assets/_Project/Art/UI/UiPanelBox.png";
        private const string WoodBgPath = "Assets/_Project/Art/background/papan kayu poles .png";
        private const string BattleScenePath = "Assets/_Project/Scenes/BattleScene.unity";
        private const string CardPrefabPath = "Assets/_Project/Prefabs/CardPrefab.prefab";
        private const string TableSeatPrefabPath = "Assets/_Project/Prefabs/TableSeatPrefab.prefab";
        private const string AppliedPrefKey = "ThePerfectLoser_BattleLayoutPolish_v5";

        private static readonly Color EspressoTextColor = new Color(0.15f, 0.08f, 0.05f, 1f);
        private static readonly Color DeepOutlineColor = new Color(0.08f, 0.04f, 0.03f, 1f);

        static BattleLayoutPolishTool()
        {
            EditorApplication.delayCall += AutoApplyOnce;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.delayCall += AutoApplyOnce;
                }
            };
        }

        private static void AutoApplyOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            if (EditorPrefs.GetBool(AppliedPrefKey, false))
            {
                return;
            }

            if (!File.Exists(Path.GetFullPath(FontPath)) || !File.Exists(Path.GetFullPath(UiBoxPath)))
            {
                return;
            }

            ApplyLayoutAndFont();
            EditorPrefs.SetBool(AppliedPrefKey, true);
        }

        [MenuItem("Tools/ThePerfectLoser/Apply Pixelta Font & Reference Battle Layout")]
        public static void ApplyLayoutAndFontMenu()
        {
            ApplyLayoutAndFont();
            EditorPrefs.SetBool(AppliedPrefKey, true);
        }

        public static void ApplyLayoutAndFont()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BattleLayoutPolish] Exit Play Mode first to apply layout & font.");
                return;
            }

            AssetDatabase.Refresh();

            Sprite uiBoxSprite = ImportUiBoxSprite();
            Sprite woodBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WoodBgPath);
            Font pixeltaFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            if (pixeltaFont == null)
            {
                Debug.LogWarning($"[BattleLayoutPolish] Font not yet loaded at {FontPath}. Re-run from Tools menu after import.");
                return;
            }

            ApplyFontToPrefab(CardPrefabPath, pixeltaFont);
            ApplyFontToPrefab(TableSeatPrefabPath, pixeltaFont);

            // Save any unsaved open scene before switching to BattleScene
            Scene previousScene = SceneManager.GetActiveScene();
            string previousScenePath = previousScene.path;
            if (previousScene.isDirty && !string.IsNullOrEmpty(previousScenePath))
            {
                EditorSceneManager.SaveScene(previousScene);
            }

            Scene battleScene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
            GameObject canvasGo = GameObject.Find("TableCanvas");
            if (canvasGo == null)
            {
                Debug.LogError("[BattleLayoutPolish] TableCanvas not found in BattleScene.");
                return;
            }

            // 1. Apply Pixelta.ttf to every Text in BattleScene (including inactive overlays)
            foreach (Text txt in canvasGo.GetComponentsInChildren<Text>(true))
            {
                txt.font = pixeltaFont;
                EditorUtility.SetDirty(txt);
            }

            // 2. Ensure WoodTableBackground uses papan kayu poles
            Transform woodBgT = canvasGo.transform.Find("WoodTableBackground");
            if (woodBgT != null && woodBgSprite != null)
            {
                Image woodImg = woodBgT.GetComponent<Image>();
                if (woodImg != null)
                {
                    woodImg.sprite = woodBgSprite;
                    woodImg.color = Color.white;
                    EditorUtility.SetDirty(woodImg);
                }
            }

            // 3. Refine 4-Seat Tabletop Layout & center 3 cards vertically inside CardboxArt body
            AdjustSeat(canvasGo.transform, "Seat_Player",
                trayPos: new Vector2(0f, -240f),
                handPos: new Vector2(0f, -490f),
                badgeLocalPos: new Vector2(0f, 103f),
                statusLocalPos: new Vector2(0f, -168f),
                slotOffsetY: -45f);

            AdjustSeat(canvasGo.transform, "Seat_AI_Top",
                trayPos: new Vector2(0f, 240f),
                handPos: new Vector2(0f, 490f),
                badgeLocalPos: new Vector2(0f, -103f),
                statusLocalPos: new Vector2(0f, 168f),
                slotOffsetY: 45f);

            AdjustSeat(canvasGo.transform, "Seat_AI_Left",
                trayPos: new Vector2(-620f, 0f),
                handPos: new Vector2(-895f, 0f),
                badgeLocalPos: new Vector2(0f, 103f),
                statusLocalPos: new Vector2(0f, -168f),
                slotOffsetY: -45f);

            AdjustSeat(canvasGo.transform, "Seat_AI_Right",
                trayPos: new Vector2(620f, 0f),
                handPos: new Vector2(895f, 0f),
                badgeLocalPos: new Vector2(0f, 103f),
                statusLocalPos: new Vector2(0f, -168f),
                slotOffsetY: -45f);

            // 4. Style Top-Left HUD with UiPanelBox.png & move RoundText to Center Arena ("ROUND 2" style)
            Transform topLeft = canvasGo.transform.Find("TopLeftHUD");
            Transform centerOverlay = canvasGo.transform.Find("CenterOverlay");
            if (topLeft != null)
            {
                ApplyUiBoxImage(topLeft, uiBoxSprite, new Vector2(-765f, 455f), new Vector2(330f, 118f));

                Transform stageT = topLeft.Find("StageText");
                if (stageT != null)
                {
                    var rt = stageT.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, 20f);
                    rt.sizeDelta = new Vector2(276f, 34f);
                    StyleText(stageT.GetComponent<Text>(), 24, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
                }

                Transform winsT = topLeft.Find("PlayerRoundWinsText");
                if (winsT != null)
                {
                    var rt = winsT.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, -20f);
                    rt.sizeDelta = new Vector2(276f, 30f);
                    StyleText(winsT.GetComponent<Text>(), 18, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
                }

                // Move RoundText into CenterOverlay for prominent center "ROUND X" look
                Transform roundT = topLeft.Find("RoundText");
                if (roundT == null && centerOverlay != null)
                {
                    roundT = centerOverlay.Find("RoundText");
                }
                if (roundT != null && centerOverlay != null)
                {
                    roundT.SetParent(centerOverlay, false);
                    var rt = roundT.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, 42f);
                    rt.sizeDelta = new Vector2(540f, 92f);
                    StyleText(roundT.GetComponent<Text>(), 58, Color.white, TextAnchor.MiddleCenter, addOutline: true);
                }
            }

            // 5. Style CenterOverlay ResultBanner & BattleLogBox cleanly below ROUND display
            if (centerOverlay != null)
            {
                Transform bannerT = centerOverlay.Find("ResultBanner");
                if (bannerT != null)
                {
                    ApplyUiBoxImage(bannerT, uiBoxSprite, new Vector2(0f, -34f), new Vector2(610f, 58f));
                    Text bannerTxt = bannerT.GetComponentInChildren<Text>(true);
                    StyleText(bannerTxt, 22, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
                }

                Transform logT = centerOverlay.Find("BattleLogBox");
                if (logT != null)
                {
                    var rt = logT.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, -104f);
                    rt.sizeDelta = new Vector2(620f, 78f);
                    Text logTxt = logT.GetComponentInChildren<Text>(true);
                    StyleText(logTxt, 16, new Color(0.96f, 0.93f, 0.86f, 1f), TextAnchor.MiddleCenter, addOutline: true);
                }
            }

            // 6. Style Top-Right HUD (FameUI) with UiPanelBox.png
            Transform topRight = canvasGo.transform.Find("TopRightHUD_Fame");
            if (topRight != null)
            {
                ApplyUiBoxImage(topRight, uiBoxSprite, new Vector2(740f, 444f), new Vector2(380f, 144f));

                StyleChildText(topRight, "FameLevelText", new Vector2(0f, 38f), new Vector2(320f, 30f), 22, EspressoTextColor, TextAnchor.MiddleCenter);
                StyleChildText(topRight, "WinStreakText", new Vector2(0f, 8f), new Vector2(320f, 24f), 17, EspressoTextColor, TextAnchor.MiddleCenter);
                StyleChildText(topRight, "LoseStreakText", new Vector2(0f, -18f), new Vector2(320f, 24f), 17, EspressoTextColor, TextAnchor.MiddleCenter);
            }

            // 7. Style Bottom-Right Confirm Button with UiPanelBox.png
            Transform confirmT = canvasGo.transform.Find("ConfirmPlayButton");
            if (confirmT != null)
            {
                ApplyUiBoxImage(confirmT, uiBoxSprite, new Vector2(745f, -435f), new Vector2(330f, 82f));
                Text confirmTxt = confirmT.GetComponentInChildren<Text>(true);
                StyleText(confirmTxt, 20, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
            }

            // 8. Style EndingScreenPanel card & buttons with UiPanelBox.png
            Transform endingPanel = canvasGo.transform.Find("EndingScreenPanel");
            if (endingPanel != null)
            {
                Transform endingCard = endingPanel.Find("EndingCard");
                if (endingCard != null)
                {
                    ApplyUiBoxImage(endingCard, uiBoxSprite, Vector2.zero, new Vector2(840f, 520f));
                    StyleChildText(endingCard, "EndingSubtitleText", new Vector2(0f, 118f), new Vector2(740f, 36f), 20, EspressoTextColor, TextAnchor.MiddleCenter);
                    StyleChildText(endingCard, "EndingSummaryText", new Vector2(0f, -10f), new Vector2(720f, 180f), 20, EspressoTextColor, TextAnchor.MiddleCenter);

                    Transform replayBtn = endingCard.Find("PlayAgainButton");
                    if (replayBtn != null)
                    {
                        ApplyUiBoxImage(replayBtn, uiBoxSprite, new Vector2(-175f, -175f), new Vector2(280f, 64f));
                        StyleText(replayBtn.GetComponentInChildren<Text>(true), 22, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
                    }

                    Transform menuBtn = endingCard.Find("MainMenuButton");
                    if (menuBtn != null)
                    {
                        ApplyUiBoxImage(menuBtn, uiBoxSprite, new Vector2(175f, -175f), new Vector2(280f, 64f));
                        StyleText(menuBtn.GetComponentInChildren<Text>(true), 22, EspressoTextColor, TextAnchor.MiddleCenter, addOutline: false);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(battleScene);
            EditorSceneManager.SaveScene(battleScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BattleLayoutPolish] Applied Pixelta.ttf, UiPanelBox.png, and reference tabletop layout to BattleScene!");
        }

        private static Sprite ImportUiBoxSprite()
        {
            AssetDatabase.ImportAsset(UiBoxPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(UiBoxPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = new Vector4(28f, 24f, 28f, 24f);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(UiBoxPath);
        }

        private static void ApplyFontToPrefab(string prefabPath, Font font)
        {
            if (!File.Exists(Path.GetFullPath(prefabPath)))
            {
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (Text txt in root.GetComponentsInChildren<Text>(true))
                {
                    txt.font = font;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AdjustSeat(
            Transform canvasRoot,
            string seatName,
            Vector2 trayPos,
            Vector2 handPos,
            Vector2 badgeLocalPos,
            Vector2 statusLocalPos,
            float slotOffsetY)
        {
            Transform seatT = canvasRoot.Find(seatName);
            if (seatT == null)
            {
                return;
            }

            Transform tray = seatT.Find("TrayPanel");
            Transform hand = seatT.Find("HandContainer");
            if (tray != null)
            {
                var trayRt = tray.GetComponent<RectTransform>();
                trayRt.anchoredPosition = trayPos;
                PrefabUtility.RecordPrefabInstancePropertyModifications(trayRt);

                // Fit CardboxArt tightly around 3 cards (244 vertical depth x 420 horizontal span)
                Transform cardboxArt = tray.Find("CardboxArt");
                if (cardboxArt != null)
                {
                    var artRt = cardboxArt.GetComponent<RectTransform>();
                    if (artRt != null)
                    {
                        artRt.anchoredPosition = Vector2.zero;
                        artRt.sizeDelta = new Vector2(244f, 420f);
                        EditorUtility.SetDirty(artRt);
                    }
                    var artImg = cardboxArt.GetComponent<Image>();
                    if (artImg != null)
                    {
                        artImg.preserveAspect = false;
                        EditorUtility.SetDirty(artImg);
                    }
                }

                // Align Slot_0, Slot_1, Slot_2 edge-to-edge filling the rectangular body of CardboxArt
                float[] slotXs = { -132f, 0f, 132f };
                for (int i = 0; i < 3; i++)
                {
                    Transform slotT = tray.Find($"Slot_{i}");
                    if (slotT != null)
                    {
                        var slotRt = slotT.GetComponent<RectTransform>();
                        slotRt.anchoredPosition = new Vector2(slotXs[i], slotOffsetY);
                        slotRt.sizeDelta = new Vector2(128f, 192f);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(slotRt);

                        // Hide inner placeholder slot frame so CardboxArt's recessed slots show cleanly
                        Image slotBg = slotT.GetComponent<Image>();
                        if (slotBg != null)
                        {
                            slotBg.enabled = false;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(slotBg);
                        }
                    }
                }

                Transform badge = tray.Find("PowerBadge");
                if (badge != null)
                {
                    var badgeRt = badge.GetComponent<RectTransform>();
                    badgeRt.anchoredPosition = badgeLocalPos;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(badgeRt);

                    Text badgeTxt = badge.GetComponentInChildren<Text>(true);
                    if (badgeTxt != null)
                    {
                        StyleText(badgeTxt, 28, Color.white, TextAnchor.MiddleCenter, addOutline: true);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(badgeTxt);
                    }
                }

                Transform status = tray.Find("SeatStatusText");
                if (status != null)
                {
                    var statusRt = status.GetComponent<RectTransform>();
                    statusRt.anchoredPosition = statusLocalPos;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(statusRt);

                    Text statusTxt = status.GetComponent<Text>();
                    if (statusTxt != null)
                    {
                        StyleText(statusTxt, 18, Color.white, TextAnchor.MiddleCenter, addOutline: true);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(statusTxt);
                    }
                }
            }

            if (hand != null)
            {
                var handRt = hand.GetComponent<RectTransform>();
                handRt.anchoredPosition = handPos;
                PrefabUtility.RecordPrefabInstancePropertyModifications(handRt);
            }
        }

        private static void ApplyUiBoxImage(Transform target, Sprite uiBoxSprite, Vector2 pos, Vector2 size)
        {
            var rt = target.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                EditorUtility.SetDirty(rt);
            }

            var img = target.GetComponent<Image>();
            if (img != null && uiBoxSprite != null)
            {
                img.sprite = uiBoxSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                EditorUtility.SetDirty(img);
            }
        }

        private static void StyleChildText(
            Transform parent,
            string childName,
            Vector2 pos,
            Vector2 size,
            int fontSize,
            Color color,
            TextAnchor alignment)
        {
            Transform child = parent.Find(childName);
            if (child == null)
            {
                return;
            }
            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }
            StyleText(child.GetComponent<Text>(), fontSize, color, alignment, addOutline: false);
        }

        private static void StyleText(Text txt, int fontSize, Color color, TextAnchor alignment, bool addOutline)
        {
            if (txt == null)
            {
                return;
            }

            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            Outline outline = txt.GetComponent<Outline>();
            if (addOutline)
            {
                if (outline == null)
                {
                    outline = txt.gameObject.AddComponent<Outline>();
                }
                outline.effectColor = DeepOutlineColor;
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }
            else if (outline != null)
            {
                Object.DestroyImmediate(outline);
            }

            EditorUtility.SetDirty(txt);
        }
    }
}
