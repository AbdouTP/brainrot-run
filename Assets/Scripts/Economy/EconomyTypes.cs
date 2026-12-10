using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    public enum Rarity { Common = 0, Rare = 1, Epic = 2, Legendary = 3 }

    public static class RarityUtil
    {
        public static string Label(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return "RARE";
                case Rarity.Epic: return "ÉPIQUE";
                case Rarity.Legendary: return "LÉGENDAIRE";
                default: return "COMMUN";
            }
        }

        public static Color Color(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return new Color32(0x2E, 0xA8, 0xFF, 0xFF);
                case Rarity.Epic: return new Color32(0xB1, 0x5C, 0xFF, 0xFF);
                case Rarity.Legendary: return new Color32(0xFF, 0xB5, 0x1F, 0xFF);
                default: return new Color32(0x8C, 0xC8, 0x5A, 0xFF);
            }
        }
    }

    [Serializable]
    public class CharacterSkin
    {
        public string id = "classic";
        public string displayName = "Classique";
        public int price;
        public Material material;
        public Sprite icon;
    }

    public enum PowerUpType { Magnet = 0, Shield = 1, Turbo = 2, Multiplier = 3 }

    public enum MissionType
    {
        CollectCoins = 0,       // cumulative over the day
        RunDistance = 1,        // in a single run
        Jump = 2,               // cumulative
        Slide = 3,              // cumulative
        CollectPowerUps = 4,    // cumulative
        PlayRuns = 5,           // cumulative
        ReachScore = 6,         // in a single run
        ChangeLanes = 7,        // cumulative
        CollectCoinsSingle = 8  // in a single run
    }

    [Serializable]
    public class MissionTemplate
    {
        public MissionType type;
        [Tooltip("{0} is replaced by the target value.")]
        public string description = "Ramasse {0} pièces";
        public int[] targets = { 100, 200, 400 };
        public int[] rewards = { 150, 250, 400 };
    }

    public enum ProductKind { Consumable = 0, NonConsumable = 1 }

    [Serializable]
    public class ShopProduct
    {
        [Tooltip("Must match the product id created in Google Play Console.")]
        public string productId = "coins_pack_small";
        public string title = "Petit sac de pièces";
        public ProductKind kind = ProductKind.Consumable;
        public int coins = 2500;
        public bool removesAds;
        [Tooltip("Shown only when the store cannot return a localized price.")]
        public string fallbackPrice = "--";
    }
}
