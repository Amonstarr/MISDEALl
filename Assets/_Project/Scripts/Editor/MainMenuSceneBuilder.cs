using System.Collections.Generic;
using System.IO;
using ThePerfectLoser.Audio;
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
    /// Builds the Quiet Greed Main Menu scene (matching Frame 3.png) with sliced hanging sign
    /// buttons (PLAY & EXIT), hover/click effects, and audible placeholder BGM & SFX (.wav),
    /// without modifying or overwriting BattleScene.unity.
    /// </summary>
    [InitializeOnLoad]
    public static class MainMenuSceneBuilder
    {
        public const string MainMenuArtFolder = "Assets/_Project/Art/MainMenu";
        public const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        public const string BattleScenePath = "Assets/_Project/Scenes/BattleScene.unity";

        private static readonly Color WoodCameraFallbackColor = new Color(0.24f, 0.14f, 0.08f, 1f);

        static MainMenuSceneBuilder()
        {
            EditorApplication.delayCall += RunAutoBuildIfNeeded;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.delayCall += RunAutoBuildIfNeeded;
                }
            };
        }

        private static void RunAutoBuildIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            // One-time trigger: runs automatically until the placeholder BGM wav is materialized.
            bool needsInitialBuild =
                File.Exists(Path.GetFullPath($"{MainMenuArtFolder}/title_quiet_greed.png")) &&
                !File.Exists(Path.GetFullPath(PlaceholderAudioGenerator.BgmPath));

            if (needsInitialBuild)
            {
                BuildQuietGreedMainMenu(openSceneWhenDone: true);
            }
        }

        [MenuItem("Tools/ThePerfectLoser/Build Quiet Greed Main Menu")]
        public static void BuildQuietGreedMainMenuMenu()
        {
            BuildQuietGreedMainMenu(openSceneWhenDone: true);
        }

        public static void BuildQuietGreedMainMenu(bool openSceneWhenDone)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[QuietGreed] Please exit Play Mode first — the Main Menu scene will build automatically in Edit Mode.");
                return;
            }

            // Protect any unsaved edits in BattleScene (or any other open scene) before switching scenes.
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.isDirty && !string.IsNullOrEmpty(activeScene.path) && activeScene.path != MainMenuScenePath)
            {
                EditorSceneManager.SaveScene(activeScene);
            }

            Directory.CreateDirectory(Path.GetFullPath("Assets/_Project/Scenes"));

            Dictionary<string, Sprite> sprites = ImportMainMenuSprites();
            AudioLibrary audioLib = CardAssetGenerator.GenerateDefaultAudioLibrary();
            PlaceholderAudioGenerator.GenerateAndAssignPlaceholders(audioLib);

            BuildMainMenuSceneAsset(sprites, audioLib);
            UpdateBuildSettingsNonDestructive();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (openSceneWhenDone)
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[QuietGreed] MainMenu.unity built successfully (PLAY & EXIT wired with placeholder BGM + Hover/Click SFX)!");
        }

        public static Dictionary<string, Sprite> ImportMainMenuSprites()
        {
            AssetDatabase.Refresh();

            var map = new Dictionary<string, Sprite>
            {
                ["bg_wood_menu"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/bg_wood_menu.png", readable: false),
                ["title_quiet_greed"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/title_quiet_greed.png", readable: false),
                ["decor_fanned_cards"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/decor_fanned_cards.png", readable: false),
                ["decor_panda_mascot"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/decor_panda_mascot.png", readable: false),
                ["signpost_frame"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/signpost_frame.png", readable: false),
                ["btn_play_plaque"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/btn_play_plaque.png", readable: true),
                ["btn_exit_plaque"] = ConfigureAndLoadSprite($"{MainMenuArtFolder}/btn_exit_plaque.png", readable: true)
            };

            return map;
        }

        public static void BuildMainMenuSceneAsset(Dictionary<string, Sprite> sprites, AudioLibrary audioLib)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WoodCameraFallbackColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // 2. EventSystem wired to persistent InputSystem_Actions.inputactions
            CreateInputSystemEventSystem();

            // 3. Root AudioManager wired to DefaultAudioLibrary (with placeholder BGM + Hover/Click SFX)
            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();
            audioMgr.SetLibrary(audioLib);
            EditorUtility.SetDirty(audioMgr);

            // 4. 1920x1080 Canvas
            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 5. Full-screen Wood Plank Background
            var bgImg = CreateImage("WoodBackground", canvasGo.transform, sprites["bg_wood_menu"], raycast: false);
            StretchFull(bgImg.rectTransform);
            bgImg.preserveAspect = false;

            // 6. Right-Side Layered Artwork (Fanned Cards behind + Panda Mascot in front)
            var rightGroup = new GameObject("RightArtworkGroup", typeof(RectTransform));
            rightGroup.transform.SetParent(canvasGo.transform, false);
            StretchFull(rightGroup.GetComponent<RectTransform>());

            var cardsImg = CreateImage("FannedCardsDecor", rightGroup.transform, sprites["decor_fanned_cards"], raycast: false);
            SetAnchorAndPose(cardsImg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(1035f, 1055f));
            cardsImg.preserveAspect = true;

            var pandaImg = CreateImage("PandaMascotDecor", rightGroup.transform, sprites["decor_panda_mascot"], raycast: false);
            SetAnchorAndPose(pandaImg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-142f, -8f), new Vector2(1026f, 1014f));
            pandaImg.preserveAspect = true;

            // 7. Top-Left Hanging Title Board ("QUIET GREED")
            var titleImg = CreateImage("TitleSignImage", canvasGo.transform, sprites["title_quiet_greed"], raycast: false);
            SetAnchorAndPose(titleImg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(388f, 0f), new Vector2(694f, 372f));
            titleImg.preserveAspect = true;
            var titleSway = titleImg.gameObject.AddComponent<MenuButtonEffect>();
            titleSway.Configure(titleImg, interactive: false, idleSway: true, phaseOffset: 0.7f, alphaHitThreshold: 0f);
            EditorUtility.SetDirty(titleSway);

            // 8. Bottom-Left Signpost + Independent PLAY & EXIT Hanging Plaques
            var signpostGroup = new GameObject("SignpostGroup", typeof(RectTransform));
            signpostGroup.transform.SetParent(canvasGo.transform, false);
            var signpostRt = signpostGroup.GetComponent<RectTransform>();
            SetAnchorAndPose(signpostRt, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(782f, 742f));

            var postFrameImg = CreateImage("SignpostFrameImage", signpostGroup.transform, sprites["signpost_frame"], raycast: false);
            StretchFull(postFrameImg.rectTransform);
            postFrameImg.preserveAspect = false;

            Button playBtn = CreateHangingPlaqueButton(
                "PlayButton",
                signpostGroup.transform,
                sprites["btn_play_plaque"],
                anchoredPos: new Vector2(385.3f, 497.8f),
                size: new Vector2(540f, 189f),
                swayPhase: 0f);

            Button exitBtn = CreateHangingPlaqueButton(
                "ExitButton",
                signpostGroup.transform,
                sprites["btn_exit_plaque"],
                anchoredPos: new Vector2(364.3f, 269.0f),
                size: new Vector2(498f, 180f),
                swayPhase: 1.6f);

            // 9. Wire MainMenuUI controller
            var menuUI = canvasGo.AddComponent<MainMenuUI>();
            menuUI.SetReferences(playBtn, null, null, exitBtn, null);

            var menuSo = new SerializedObject(menuUI);
            menuSo.FindProperty("battleSceneName").stringValue = "BattleScene";
            menuSo.FindProperty("startGameButton").objectReferenceValue = playBtn;
            menuSo.FindProperty("quitButton").objectReferenceValue = exitBtn;
            menuSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menuUI);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void UpdateBuildSettingsNonDestructive()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true)
            };

            if (File.Exists(Path.GetFullPath(BattleScenePath)))
            {
                scenes.Add(new EditorBuildSettingsScene(BattleScenePath, true));
            }

            // Preserve any additional user scenes already in Build Settings.
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != MainMenuScenePath && existing.path != BattleScenePath)
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Sprite ConfigureAndLoadSprite(string assetPath, bool readable)
        {
            if (!File.Exists(Path.GetFullPath(assetPath)))
            {
                Debug.LogWarning($"[QuietGreed] Missing Main Menu sprite at {assetPath}");
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.npotScale != TextureImporterNPOTScale.None ||
                    importer.isReadable != readable;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.filterMode = FilterMode.Point;
                    importer.mipmapEnabled = false;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.maxTextureSize = 2048;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    importer.isReadable = readable;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Button CreateHangingPlaqueButton(
            string name,
            Transform parent,
            Sprite plaqueSprite,
            Vector2 anchoredPos,
            Vector2 size,
            float swayPhase)
        {
            var img = CreateImage(name, parent, plaqueSprite, raycast: true);
            SetAnchorAndPose(img.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), anchoredPos, size);
            img.preserveAspect = true;

            var button = img.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            var effect = img.gameObject.AddComponent<MenuButtonEffect>();
            effect.Configure(img, interactive: true, idleSway: true, phaseOffset: swayPhase, alphaHitThreshold: 0.1f);

            EditorUtility.SetDirty(button);
            EditorUtility.SetDirty(effect);
            return button;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = raycast;
            return img;
        }

        private static void SetAnchorAndPose(
            RectTransform rt,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void CreateInputSystemEventSystem()
        {
            var esGo = new GameObject("EventSystem");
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
    }
}
