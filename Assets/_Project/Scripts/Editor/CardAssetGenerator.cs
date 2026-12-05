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
    public static class CardAssetGenerator
    {
        public const string CardsFolder = "Assets/_Project/ScriptableObjects/Cards";
        public const string AudioFolder = "Assets/_Project/ScriptableObjects/Audio";

        [MenuItem("Tools/ThePerfectLoser/Generate Default Card Assets")]
        public static void GenerateDefaultCardAssetsMenu()
        {
            var sprites = PlaceholderArtGenerator.GenerateAllPlaceholders();
            List<CardData> cards = GenerateAllCards(sprites);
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

                sprites.TryGetValue($"Icon_{def.CardId}", out Sprite icon);
                card.Configure(
                    def.CardId,
                    def.CardName,
                    def.BasePower,
                    def.EffectType,
                    def.Description,
                    def.Color,
                    icon);

                EditorUtility.SetDirty(card);
                result.Add(card);
            }

            return result;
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
