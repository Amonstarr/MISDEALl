using System.Collections.Generic;
using ThePerfectLoser.Core;
using UnityEngine;

namespace ThePerfectLoser.Cards
{
    /// <summary>
    /// Data-driven definition for a playable card.
    /// Placeholder artwork and colors can be swapped in the Inspector without modifying C#.
    /// </summary>
    [CreateAssetMenu(fileName = "CardData_", menuName = "ThePerfectLoser/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string cardId;
        [SerializeField] private string cardName;

        [Header("Stats & Rules")]
        [SerializeField] private int basePower;
        [SerializeField] private CardEffectType effectType;
        [TextArea(2, 4)]
        [SerializeField] private string description;

        [Header("Visuals (Day 2 Swappable)")]
        [SerializeField] private Sprite artwork;
        [SerializeField] private Sprite infoArtwork;
        [SerializeField] private Color cardColor = Color.white;

        public string CardId => cardId;
        public string CardName => cardName;
        public int BasePower => basePower;
        public CardEffectType EffectType => effectType;
        public string Description => description;
        public Sprite Artwork => artwork;
        public Sprite InfoArtwork => infoArtwork;
        public Color CardColor => cardColor;

        /// <summary>
        /// Populates fields from Editor generators or runtime fallback initialization.
        /// </summary>
        public void Configure(
            string id,
            string displayName,
            int power,
            CardEffectType effect,
            string effectDescription,
            Color color,
            Sprite sprite = null,
            Sprite infoSprite = null)
        {
            cardId = id;
            cardName = displayName;
            basePower = power;
            effectType = effect;
            description = effectDescription;
            cardColor = color;
            if (sprite != null)
            {
                artwork = sprite;
            }
            if (infoSprite != null)
            {
                infoArtwork = infoSprite;
            }
        }

        /// <summary>
        /// Zero-error fallback deck if Play Mode is entered before generating ScriptableObject assets.
        /// </summary>
        public static List<CardData> CreateRuntimeDefaultDeck()
        {
            var definitions = GetDefaultDefinitions();
            var list = new List<CardData>(definitions.Count);
            foreach (var def in definitions)
            {
                var card = CreateInstance<CardData>();
                card.name = $"CardData_{def.CardId}";
                card.Configure(def.CardId, def.CardName, def.BasePower, def.EffectType, def.Description, def.Color);
                list.Add(card);
            }
            return list;
        }

        public readonly struct DefaultCardSpec
        {
            public readonly string CardId;
            public readonly string CardName;
            public readonly int BasePower;
            public readonly CardEffectType EffectType;
            public readonly string Description;
            public readonly Color Color;

            public DefaultCardSpec(
                string cardId,
                string cardName,
                int basePower,
                CardEffectType effectType,
                string description,
                Color color)
            {
                CardId = cardId;
                CardName = cardName;
                BasePower = basePower;
                EffectType = effectType;
                Description = description;
                Color = color;
            }
        }

        public static IReadOnlyList<DefaultCardSpec> GetDefaultDefinitions()
        {
            return new List<DefaultCardSpec>
            {
                new DefaultCardSpec(
                    "knight",
                    "Knight",
                    8,
                    CardEffectType.None,
                    "No special effect. Reliable raw power.",
                    new Color(0.75f, 0.72f, 0.65f, 1f)),
                new DefaultCardSpec(
                    "berserker",
                    "Berserker",
                    6,
                    CardEffectType.Berserker,
                    "+3 Power if owner's Base Power is lower than the highest opponent Base Power.",
                    new Color(0.78f, 0.24f, 0.22f, 1f)),
                new DefaultCardSpec(
                    "guard",
                    "Guard",
                    5,
                    CardEffectType.Guard,
                    "Reduces all 3 opponents' total Power by 20%.",
                    new Color(0.28f, 0.45f, 0.62f, 1f)),
                new DefaultCardSpec(
                    "saboteur",
                    "Saboteur",
                    4,
                    CardEffectType.Saboteur,
                    "Reduces each opponent's highest-Power played card by 3 (min 0).",
                    new Color(0.45f, 0.34f, 0.56f, 1f)),
                new DefaultCardSpec(
                    "fallen",
                    "Fallen",
                    2,
                    CardEffectType.Fallen,
                    "If owner does not win this round, gain +5 Power on the next round.",
                    new Color(0.32f, 0.29f, 0.36f, 1f)),
                new DefaultCardSpec(
                    "avenger",
                    "Avenger",
                    3,
                    CardEffectType.Avenger,
                    "If owner does not win this round, reduce all 3 opponents' Power by 20% next round.",
                    new Color(0.68f, 0.35f, 0.18f, 1f)),
                new DefaultCardSpec(
                    "joker",
                    "Joker",
                    4,
                    CardEffectType.Joker,
                    "Copies 1 random card from the 9 cards played by the 3 opponents this round.",
                    new Color(0.79f, 0.64f, 0.16f, 1f)),
                new DefaultCardSpec(
                    "gambler",
                    "Gambler",
                    3,
                    CardEffectType.Gambler,
                    "50% chance to gain +6 Power, 50% chance to suffer -3 Power.",
                    new Color(0.26f, 0.58f, 0.42f, 1f)),
                new DefaultCardSpec(
                    "reversal",
                    "Reversal",
                    3,
                    CardEffectType.Reversal,
                    "If owner loses by Power, flips loss into a Round Win (Power unchanged).",
                    new Color(0.58f, 0.14f, 0.24f, 1f))
            };
        }
    }
}
