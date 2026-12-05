using System;
using System.Collections.Generic;
using System.IO;
using ThePerfectLoser.Cards;
using UnityEditor;
using UnityEngine;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Programmatically generates clean pixel-art placeholder sprites under Assets/_Project/Art/Placeholders/
    /// so Day 1 is visually cohesive and Day 2 artists can swap sprites directly in the Inspector.
    /// </summary>
    public static class PlaceholderArtGenerator
    {
        public const string ArtRoot = "Assets/_Project/Art/Placeholders";
        public const string IconsRoot = "Assets/_Project/Art/Placeholders/Icons";

        public static Dictionary<string, Sprite> GenerateAllPlaceholders()
        {
            EnsureFolder(ArtRoot);
            EnsureFolder(IconsRoot);

            var sprites = new Dictionary<string, Sprite>();

            sprites["WoodTableBg"] = CreateAndImportSprite(
                $"{ArtRoot}/WoodTableBg.png",
                BuildWoodTableTexture(320, 180),
                Vector4.zero);

            sprites["CrimsonTray"] = CreateAndImportSprite(
                $"{ArtRoot}/CrimsonTray.png",
                BuildBorderedPanelTexture(64, 64, new Color32(92, 15, 20, 255), new Color32(14, 7, 5, 255), new Color32(126, 26, 32, 255), 3),
                new Vector4(8, 8, 8, 8));

            sprites["CardSlotFrame"] = CreateAndImportSprite(
                $"{ArtRoot}/CardSlotFrame.png",
                BuildBorderedPanelTexture(48, 48, new Color32(40, 7, 9, 255), new Color32(14, 7, 5, 255), new Color32(72, 14, 18, 255), 2),
                new Vector4(6, 6, 6, 6));

            sprites["PowerBadgeTab"] = CreateAndImportSprite(
                $"{ArtRoot}/PowerBadgeTab.png",
                BuildBorderedPanelTexture(48, 32, new Color32(92, 15, 20, 255), new Color32(14, 7, 5, 255), new Color32(201, 162, 39, 255), 2),
                new Vector4(6, 6, 6, 6));

            sprites["CardFrontFrame"] = CreateAndImportSprite(
                $"{ArtRoot}/CardFrontFrame.png",
                BuildBorderedPanelTexture(64, 92, new Color32(34, 21, 18, 255), new Color32(14, 7, 5, 255), new Color32(201, 162, 39, 255), 2),
                new Vector4(6, 6, 6, 6));

            sprites["CardBackGeneric"] = CreateAndImportSprite(
                $"{ArtRoot}/CardBackGeneric.png",
                BuildCardBackTexture(64, 92),
                new Vector4(6, 6, 6, 6));

            foreach (var def in CardData.GetDefaultDefinitions())
            {
                string iconPath = $"{IconsRoot}/Icon_{def.CardId}.png";
                sprites[$"Icon_{def.CardId}"] = CreateAndImportSprite(
                    iconPath,
                    BuildCardIconTexture(def.CardId, def.Color),
                    Vector4.zero);
            }

            AssetDatabase.Refresh();
            return sprites;
        }

        private static Sprite CreateAndImportSprite(string assetPath, Texture2D tex, Vector4 border)
        {
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Texture2D BuildWoodTableTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var baseWood = new Color32(43, 27, 18, 255);     // #2B1B12
            var darkGrain = new Color32(30, 18, 11, 255);    // #1E120B
            var lightGrain = new Color32(56, 36, 24, 255);   // #382418
            var seam = new Color32(22, 13, 8, 255);

            var rng = new System.Random(1337);
            for (int y = 0; y < height; y++)
            {
                bool isPlankSeam = y % 18 == 0;
                for (int x = 0; x < width; x++)
                {
                    if (isPlankSeam)
                    {
                        tex.SetPixel(x, y, seam);
                        continue;
                    }

                    int roll = rng.Next(100);
                    if (roll < 12)
                        tex.SetPixel(x, y, darkGrain);
                    else if (roll < 20)
                        tex.SetPixel(x, y, lightGrain);
                    else
                        tex.SetPixel(x, y, baseWood);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBorderedPanelTexture(
            int width,
            int height,
            Color32 fill,
            Color32 outerBorder,
            Color32 innerHighlight,
            int outerThickness)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isOuter = x < outerThickness || x >= width - outerThickness ||
                                   y < outerThickness || y >= height - outerThickness;
                    bool isInner = x == outerThickness || x == width - outerThickness - 1 ||
                                   y == outerThickness || y == height - outerThickness - 1;

                    if (isOuter)
                        tex.SetPixel(x, y, outerBorder);
                    else if (isInner)
                        tex.SetPixel(x, y, innerHighlight);
                    else
                        tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCardBackTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var fill = new Color32(235, 235, 235, 255);
            var shade = new Color32(195, 195, 195, 255);
            var border = new Color32(45, 45, 45, 255);

            int cx = width / 2;
            int cy = height / 2;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (x < 2 || x >= width - 2 || y < 2 || y >= height - 2)
                    {
                        tex.SetPixel(x, y, border);
                        continue;
                    }
                    if (x == 5 || x == width - 6 || y == 5 || y == height - 6)
                    {
                        tex.SetPixel(x, y, shade);
                        continue;
                    }

                    int manhattan = Mathf.Abs(x - cx) + Mathf.Abs(y - cy);
                    if (manhattan >= 12 && manhattan <= 15)
                        tex.SetPixel(x, y, shade);
                    else
                        tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCardIconTexture(string cardId, Color tint)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 bg = new Color32(24, 15, 13, 255);
            Color32 fg = tint;
            Color32 highlight = new Color32(235, 220, 185, 255);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, bg);
                }
            }

            // Simple readable geometric emblem unique per cardId
            int pattern = Math.Abs(cardId.GetHashCode()) % 9;
            for (int y = 4; y < size - 4; y++)
            {
                for (int x = 4; x < size - 4; x++)
                {
                    int dx = Mathf.Abs(x - 16);
                    int dy = Mathf.Abs(y - 16);
                    bool draw = cardId switch
                    {
                        "knight" => (dx <= 2 && y >= 6 && y <= 25) || (dy <= 1 && dx <= 7 && y == 11),
                        "berserker" => Mathf.Abs(dx - dy) <= 2 && dx <= 9,
                        "guard" => dx <= 8 && dy <= 9 && (dx + dy <= 14),
                        "saboteur" => (x + y >= 28 && x + y <= 34) && dx <= 9,
                        "fallen" => y <= 18 && dx <= (18 - y),
                        "avenger" => dy <= 8 && (dx >= 5 || dy <= 2),
                        "joker" => (dx + dy == 9) || (dx <= 2 && dy <= 2),
                        "gambler" => (dx <= 8 && dy <= 8) && ((dx == 4 && dy == 4) || (dx == 0 && dy == 0)),
                        "reversal" => (dx <= 9 && (y == 11 || y == 21)) || (Mathf.Abs(x - y) <= 1),
                        _ => (dx * dx + dy * dy) <= 64 + pattern
                    };

                    if (draw)
                    {
                        bool centerAccent = dx <= 2 && dy <= 2;
                        tex.SetPixel(x, y, centerAccent ? highlight : fg);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static void EnsureFolder(string assetFolder)
        {
            string full = Path.GetFullPath(assetFolder);
            if (!Directory.Exists(full))
            {
                Directory.CreateDirectory(full);
            }
        }
    }
}
