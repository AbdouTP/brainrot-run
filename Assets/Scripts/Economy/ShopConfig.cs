using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [CreateAssetMenu(fileName = "ShopConfig", menuName = "BRAINROT RUN/Shop Config")]
    public class ShopConfig : ScriptableObject
    {
        [Header("Mystery chest (coins only)")]
        public int chestPrice = 750;
        public int chestMinCoins = 300;
        public int chestMaxCoins = 1500;
        [Range(0f, 1f)] public float chestSkinChance = 0.35f;

        [Header("Free coins (optional rewarded ad)")]
        public int freeCoinsAmount = 150;
        public int freeCoinsPerDay = 3;

        [Header("Real-money purchases (Google Play Billing)")]
        [Tooltip("Keep false until products exist in Play Console and Unity IAP is installed.")]
        public bool enableRealMoneyPurchases = false;
        public List<ShopProduct> products = new List<ShopProduct>();
    }
}
