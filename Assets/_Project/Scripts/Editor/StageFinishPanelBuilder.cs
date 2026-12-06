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
    /// Non-destructively imports all Stage Finish assets under Assets/_Project/Art/StageFinish/
    /// and builds StageFinishPanel inside BattleScene.unity wired to UIManager.
    /// </summary>
    [InitializeOnLoad]
    public static class StageFinishPanelBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/StageFinish";
        private const string BattleScenePath = "Assets/_Project/Scenes/BattleScene.unity";
        private const string FontPath = "Assets/_Project/Fonts/Pixelta.ttf";
        private const string BuiltPrefKey = "ThePerfectLoser_StageFinishPanel_v1";

        private static readonly Color DarkOutlineColor = new Color(0.06f, 0.04f, 0.03f, 1f);

        static StageFinishPanelBuilder()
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

            if (!File.Exists(Path.GetFullPath($"{ArtFolder}/panel_parchment_bg.jpg")))
            {
                return;
            }

            BuildStageFinishPanel();
            EditorPrefs.SetBool(BuiltPrefKey, true);
        }

        [MenuItem("Tools/ThePerfectLoser/Build Stage Finish Panel")]
        public static void BuildStageFinishPanelMenu()
        {
            BuildStageFinishPanel();
            EditorPrefs.SetBool(BuiltPrefKey, true);
        }

        public static void BuildStageFinishPanel()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[StageFinishBuilder] Exit Play Mode first to build StageFinishPanel.");
                return;
            }

            AssetDatabase.Refresh();

            Sprite panelBg = ImportSprite($"{ArtFolder}/panel_parchment_bg.jpg", Vector4.zero);
            Sprite titleFinish = ImportSprite($"{ArtFolder}/title_finish.png", Vector4.zero);

            Sprite charPanda = ImportSprite($"{ArtFolder}/char_panda.png", Vector4.zero);
            Sprite charShark = ImportSprite($"{ArtFolder}/char_avenger_shark.png", Vector4.zero);
            Sprite charDino = ImportSprite($"{ArtFolder}/char_berserker_dino.png", Vector4.zero);
            Sprite charKnight = ImportSprite($"{ArtFolder}/char_knight_bear.png", Vector4.zero);

            Vector4 barBorder = new Vector4(8f, 8f, 8f, 8f);
            Sprite barRed = ImportSprite($"{ArtFolder}/bar_red.png", barBorder);
            Sprite barPurple = ImportSprite($"{ArtFolder}/bar_purple.png", barBorder);
            Sprite barGreen = ImportSprite($"{ArtFolder}/bar_green.png", barBorder);
            Sprite barBlue = ImportSprite($"{ArtFolder}/bar_blue.png", barBorder);

            Sprite nextNormal = ImportSprite($"{ArtFolder}/btn_next_normal.png", Vector4.zero);
            Sprite nextPressed = ImportSprite($"{ArtFolder}/btn_next_pressed.png", Vector4.zero);

            Sprite fameLow = ImportSprite($"{ArtFolder}/fame_bar_low.png", Vector4.zero);
            Sprite fameMed = ImportSprite($"{ArtFolder}/fame_bar_medium.png", Vector4.zero);
            Sprite fameHigh = ImportSprite($"{ArtFolder}/fame_bar_high.png", Vector4.zero);

            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            // Preserve any unsaved scene changes before opening BattleScene
            Scene active = SceneManager.GetActiveScene();
            if (active.isDirty && !string.IsNullOrEmpty(active.path))
            {
                EditorSceneManager.SaveScene(active);
            }

            Scene battleScene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Single);
            GameObject canvasGo = GameObject.Find("TableCanvas");
            if (canvasGo == null)
            {
                Debug.LogError("[StageFinishBuilder] TableCanvas not found in BattleScene.");
                return;
            }

            // Remove old StageFinishPanel if rebuilding
            Transform existing = canvasGo.transform.Find("StageFinishPanel");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            // Full-screen semi-transparent dim overlay
            var rootGo = new GameObject("StageFinishPanel", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(rootGo.GetComponent<RectTransform>());
            var dimImg = rootGo.AddComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.52f);
            dimImg.raycastTarget = true;

            // Place right before EndingScreenPanel so EndingScreenPanel renders on top
            Transform endingT = canvasGo.transform.Find("EndingScreenPanel");
            if (endingT != null)
            {
                rootGo.transform.SetSiblingIndex(endingT.GetSiblingIndex());
            }

            // Main Parchment Card
            var cardGo = CreateImageGo("FinishCard", rootGo.transform, panelBg, Vector2.zero, new Vector2(1480f, 840f), raycast: true);
            cardGo.GetComponent<Image>().preserveAspect = false;

            // FINISH Title
            var titleGo = CreateImageGo("TitleFinishImage", cardGo.transform, titleFinish, new Vector2(0f, 345f), new Vector2(335f, 104f), raycast: false);
            titleGo.GetComponent<Image>().preserveAspect = true;

            // 4 Podium Columns Row
            var podiumRowGo = new GameObject("PodiumRow", typeof(RectTransform));
            podiumRowGo.transform.SetParent(cardGo.transform, false);
            var podiumRowRt = podiumRowGo.GetComponent<RectTransform>();
            podiumRowRt.anchoredPosition = new Vector2(0f, -128f);
            podiumRowRt.sizeDelta = new Vector2(1200f, 440f);

            float[] columnXs = { -420f, -140f, 140f, 420f };
            float[] previewHeights = { 300f, 225f, 160f, 105f };
            Sprite[] previewChars = { charPanda, charKnight, charShark, charDino };
            Sprite[] previewBars = { barRed, barBlue, barPurple, barGreen };
            string[] previewLabels = { "1st", "2nd", "3rd", "4th" };

            var slots = new StageFinishPanelUI.PodiumSlot[4];
            for (int i = 0; i < 4; i++)
            {
                var colGo = new GameObject($"Podium_{i}", typeof(RectTransform));
                colGo.transform.SetParent(podiumRowGo.transform, false);
                var colRt = colGo.GetComponent<RectTransform>();
                colRt.anchorMin = new Vector2(0.5f, 0.5f);
                colRt.anchorMax = new Vector2(0.5f, 0.5f);
                colRt.pivot = new Vector2(0.5f, 0f);
                colRt.anchoredPosition = new Vector2(columnXs[i], 0f);
                colRt.sizeDelta = new Vector2(210f, 440f);

                // Bar (grows upward from pivot Y=0)
                var barGo = new GameObject("BarImage", typeof(RectTransform));
                barGo.transform.SetParent(colGo.transform, false);
                var barRt = barGo.GetComponent<RectTransform>();
                barRt.anchorMin = new Vector2(0.5f, 0f);
                barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = Vector2.zero;
                barRt.sizeDelta = new Vector2(196f, previewHeights[i]);

                var barImg = barGo.AddComponent<Image>();
                barImg.sprite = previewBars[i];
                barImg.type = Image.Type.Sliced;
                barImg.color = Color.white;
                barImg.raycastTarget = false;

                // Rank label ("1st", "2nd", ...)
                var rankGo = new GameObject("RankText", typeof(RectTransform));
                rankGo.transform.SetParent(barGo.transform, false);
                var rankRt = rankGo.GetComponent<RectTransform>();
                rankRt.anchorMin = new Vector2(0.5f, 0f);
                rankRt.anchorMax = new Vector2(0.5f, 0f);
                rankRt.pivot = new Vector2(0.5f, 0.5f);
                rankRt.anchoredPosition = new Vector2(0f, 48f);
                rankRt.sizeDelta = new Vector2(180f, 48f);

                var rankTxt = rankGo.AddComponent<Text>();
                rankTxt.font = font;
                rankTxt.fontSize = 34;
                rankTxt.fontStyle = FontStyle.Bold;
                rankTxt.color = Color.white;
                rankTxt.alignment = TextAnchor.MiddleCenter;
                rankTxt.raycastTarget = false;
                rankTxt.text = previewLabels[i];
                AddOutline(rankGo, 2.5f);

                // Animal Character perched directly above the bar
                var charGo = new GameObject("CharacterImage", typeof(RectTransform));
                charGo.transform.SetParent(colGo.transform, false);
                var charRt = charGo.GetComponent<RectTransform>();
                charRt.anchorMin = new Vector2(0.5f, 0f);
                charRt.anchorMax = new Vector2(0.5f, 0f);
                charRt.pivot = new Vector2(0.5f, 0f);
                charRt.anchoredPosition = new Vector2(0f, previewHeights[i] + 8f);
                charRt.sizeDelta = new Vector2(154f, 154f);

                var charImg = charGo.AddComponent<Image>();
                charImg.sprite = previewChars[i];
                charImg.preserveAspect = true;
                charImg.color = Color.white;
                charImg.raycastTarget = false;

                slots[i] = new StageFinishPanelUI.PodiumSlot
                {
                    barRect = barRt,
                    barImage = barImg,
                    characterRect = charRt,
                    characterImage = charImg,
                    rankText = rankTxt
                };
            }

            // FAME Label
            var fameLabelGo = new GameObject("FameLabelText", typeof(RectTransform));
            fameLabelGo.transform.SetParent(cardGo.transform, false);
            var fameLabelRt = fameLabelGo.GetComponent<RectTransform>();
            fameLabelRt.anchoredPosition = new Vector2(0f, -180f);
            fameLabelRt.sizeDelta = new Vector2(300f, 48f);
            var fameLabelTxt = fameLabelGo.AddComponent<Text>();
            fameLabelTxt.font = font;
            fameLabelTxt.fontSize = 36;
            fameLabelTxt.fontStyle = FontStyle.Bold;
            fameLabelTxt.color = Color.white;
            fameLabelTxt.alignment = TextAnchor.MiddleCenter;
            fameLabelTxt.raycastTarget = false;
            fameLabelTxt.text = "FAME";
            AddOutline(fameLabelGo, 2.5f);

            // Fame Slidebar (3-state Low / Medium / High with Panda indicator)
            var fameBarGo = CreateImageGo("FameSlidebarImage", cardGo.transform, fameLow, new Vector2(0f, -278f), new Vector2(860f, 138f), raycast: false);
            var fameBarImg = fameBarGo.GetComponent<Image>();
            fameBarImg.preserveAspect = true;

            // NEXT Button (Bottom-Right of Parchment Card)
            var nextGo = CreateImageGo("NextButton", cardGo.transform, nextNormal, new Vector2(560f, -342f), new Vector2(210f, 80f), raycast: true);
            var nextImg = nextGo.GetComponent<Image>();
            nextImg.preserveAspect = true;

            var nextBtn = nextGo.AddComponent<Button>();
            nextBtn.transition = Selectable.Transition.SpriteSwap;
            var ss = nextBtn.spriteState;
            ss.highlightedSprite = nextPressed;
            ss.pressedSprite = nextPressed;
            ss.selectedSprite = nextPressed;
            nextBtn.spriteState = ss;

            var nextEffect = nextGo.AddComponent<MenuButtonEffect>();
            nextEffect.Configure(nextImg, interactive: true, idleSway: false, phaseOffset: 0f, alphaHitThreshold: 0f);

            // Attach StageFinishPanelUI on rootGo
            var finishUI = rootGo.AddComponent<StageFinishPanelUI>();
            finishUI.SetReferences(
                rootGo,
                nextBtn,
                slots,
                fameBarImg,
                fameLow,
                fameMed,
                fameHigh,
                charPanda,
                charShark,
                charDino,
                charKnight,
                barRed,
                barPurple,
                barGreen,
                barBlue);

            rootGo.SetActive(false);
            EditorUtility.SetDirty(finishUI);

            // Wire stageFinishPanelUI onto UIManager
            var uiMgr = canvasGo.GetComponent<UIManager>();
            if (uiMgr != null)
            {
                var uiSo = new SerializedObject(uiMgr);
                uiSo.FindProperty("stageFinishPanelUI").objectReferenceValue = finishUI;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiMgr);
            }

            EditorSceneManager.MarkSceneDirty(battleScene);
            EditorSceneManager.SaveScene(battleScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[StageFinishBuilder] Built StageFinishPanel in BattleScene.unity (Opsi A podium colors + Fame slidebar + NEXT button)!");
        }

        private static Sprite ImportSprite(string assetPath, Vector4 border)
        {
            if (!File.Exists(Path.GetFullPath(assetPath)))
            {
                Debug.LogWarning($"[StageFinishBuilder] Missing sprite: {assetPath}");
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static GameObject CreateImageGo(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = raycast;
            return go;
        }

        private static void AddOutline(GameObject go, float dist)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = DarkOutlineColor;
            outline.effectDistance = new Vector2(dist, -dist);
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
