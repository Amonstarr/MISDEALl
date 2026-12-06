using System.Collections.Generic;
using System.IO;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using UnityEditor;
using UnityEngine;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Editor menu generator for all 9 default CardData ScriptableObjects and DefaultAudioLibrary.
    /// </summary>
    [InitializeOnLoad]
    public static class CardAssetGenerator
    {
        public const string CardsFolder = "Assets/_Project/ScriptableObjects/Cards";
        public const string AudioFolder = "Assets/_Project/ScriptableObjects/Audio";
        public const string CardArtFolder = "Assets/_Project/Art/card";
        public const string CardPrefabPath = "Assets/_Project/Prefabs/CardPrefab.prefab";

        static CardAssetGenerator()
        {
            EditorApplication.delayCall += AutoBindAvengerFrontIfNeeded;
        }

        private static void AutoBindAvengerFrontIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            string avengerArtPath = $"{CardArtFolder}/Avenger.png";
            if (!File.Exists(Path.GetFullPath(avengerArtPath)))
            {
                return;
            }

            var importer = AssetImporter.GetAtPath(avengerArtPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            Sprite avengerFront = LoadFirstSprite(avengerArtPath);
            CardData avengerData = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/CardData_avenger.asset");
            if (avengerFront != null && avengerData != null && avengerData.Artwork != avengerFront)
            {
                avengerData.Configure(
                    avengerData.CardId,
                    avengerData.CardName,
                    avengerData.BasePower,
                    avengerData.EffectType,
                    avengerData.Description,
                    avengerData.CardColor,
                    avengerFront,
                    avengerData.InfoArtwork);
                EditorUtility.SetDirty(avengerData);
                AssetDatabase.SaveAssets();
                Debug.Log("[ThePerfectLoser] Bound Avenger.png to CardData_avenger.asset.");
            }
        }

        [MenuItem("Tools/ThePerfectLoser/Apply Current Card Artwork")]
        public static void ApplyCurrentCardArtworkMenu()
        {
            List<CardData> cards = GenerateAllCards();
            ApplyBackCardToPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ThePerfectLoser] Applied current card artwork to {cards.Count} CardData assets and CardPrefab.");
        }

        [MenuItem("Tools/ThePerfectLoser/Generate Default Card Assets")]
        public static void GenerateDefaultCardAssetsMenu()
        {
            var sprites = PlaceholderArtGenerator.GenerateAllPlaceholders();
            List<CardData> cards = GenerateAllCards(sprites);
            ApplyBackCardToPrefab();
            GenerateDefaultAudioLibrary();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ThePerfectLoser] Generated {cards.Count} CardData assets in {CardsFolder}.");
        }

        public static List<CardData> GenerateAllCards(Dictionary<string, Sprite> sprites = null)
        {
            Directory.CreateDirectory(Path.GetFullPath(CardsFolder));
            if (sprites == null)
            {
                sprites = PlaceholderArtGenerator.GenerateAllPlaceholders();
            }

            var defs = CardData.GetDefaultDefinitions();
            var result = new List<CardData>(defs.Count);

            foreach (var def in defs)
            {
                string assetPath = $"{CardsFolder}/CardData_{def.CardId}.asset";
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(assetPath);
                if (card == null)
                {
                    card = ScriptableObject.CreateInstance<CardData>();
                    AssetDatabase.CreateAsset(card, assetPath);
                }

                GetCardSprites(def.CardId, sprites, out Sprite frontSprite, out Sprite infoSprite);
                card.Configure(
                    def.CardId,
                    def.CardName,
                    def.BasePower,
                    def.EffectType,
                    def.Description,
                    def.Color,
                    frontSprite,
                    infoSprite);

                EditorUtility.SetDirty(card);
                result.Add(card);
            }

            return result;
        }

        private static void GetCardSprites(
            string cardId,
            Dictionary<string, Sprite> fallbackSprites,
            out Sprite frontSprite,
            out Sprite infoSprite)
        {
            string baseName = cardId switch
            {
                "knight" => "Knight",
                "berserker" => "Berserker",
                "guard" => "Guard",
                "saboteur" => "Saboteur",
                "fallen" => "Fallen",
                "avenger" => "Avenger",
                "joker" => "Tricktser",
                "gambler" => "Gambler",
                "reversal" => "Reversal",
                _ => cardId
            };

            infoSprite = LoadFirstSprite($"{CardArtFolder}/{baseName} Info.png");
            frontSprite = LoadFirstSprite($"{CardArtFolder}/{baseName}.png");

            if (frontSprite == null)
            {
                frontSprite = infoSprite;
            }
            if (frontSprite == null && fallbackSprites != null)
            {
                fallbackSprites.TryGetValue($"Icon_{cardId}", out frontSprite);
            }
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (direct != null)
            {
                return direct;
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is Sprite s)
                {
                    return s;
                }
            }
            return null;
        }

        private static void ApplyBackCardToPrefab()
        {
            Sprite backSprite = LoadFirstSprite($"{CardArtFolder}/Back Card.png");
            if (backSprite == null)
            {
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(CardPrefabPath);
            if (prefabRoot == null)
            {
                return;
            }

            try
            {
                Transform backTransform = prefabRoot.transform.Find("VisualRoot/FaceDownRoot/CardBack");
                if (backTransform != null && backTransform.TryGetComponent(out UnityEngine.UI.Image backImg))
                {
                    backImg.sprite = backSprite;
                    backImg.type = UnityEngine.UI.Image.Type.Simple;
                    backImg.preserveAspect = true;
                    backImg.color = Color.white;
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, CardPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        public static AudioLibrary GenerateDefaultAudioLibrary()
        {
            Directory.CreateDirectory(Path.GetFullPath(AudioFolder));
            string assetPath = $"{AudioFolder}/DefaultAudioLibrary.asset";
            AudioLibrary lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(assetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, assetPath);
                EditorUtility.SetDirty(lib);
            }
            return lib;
        }
    }
}
