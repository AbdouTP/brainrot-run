using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>COINS currency, characters, skins and power-up upgrades.</summary>
    public static class Economy
    {
        public static event Action<int> CoinsChanged;
        public static event Action CollectionChanged;

        private static SaveData D => SaveManager.Data;
        private static GameDatabase Db => GameDatabase.Instance;

        public static int Coins => D.coins;

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            D.coins = (int)Math.Min((long)int.MaxValue - 1, (long)D.coins + amount);
            SaveManager.Save();
            CoinsChanged?.Invoke(D.coins);
        }

        public static bool CanAfford(int amount) => D.coins >= amount;

        public static bool TrySpend(int amount)
        {
            if (amount < 0 || D.coins < amount) return false;
            D.coins -= amount;
            SaveManager.Save();
            CoinsChanged?.Invoke(D.coins);
            return true;
        }

        // ---------------------------------------------------------------- characters
        public static bool IsCharacterUnlocked(string id) => D.unlockedCharacters.Contains(id);

        public static bool TryUnlockCharacter(CharacterData c)
        {
            if (c == null || IsCharacterUnlocked(c.id)) return false;
            if (!TrySpend(c.price)) return false;
            GrantCharacter(c.id);
            return true;
        }

        public static void GrantCharacter(string id)
        {
            if (D.unlockedCharacters.Contains(id)) return;
            D.unlockedCharacters.Add(id);
            SaveManager.Save();
            CollectionChanged?.Invoke();
        }

        public static string SelectedCharacterId => D.selectedCharacter;

        public static CharacterData SelectedCharacter => Db != null ? Db.GetCharacter(D.selectedCharacter) : null;

        public static void SelectCharacter(string id)
        {
            if (!IsCharacterUnlocked(id)) return;
            D.selectedCharacter = id;
            SaveManager.Save();
            CollectionChanged?.Invoke();
        }

        public static int UnlockedCount => D.unlockedCharacters.Count;

        // ---------------------------------------------------------------- skins
        private static string SkinKey(string id, int index) => id + ":" + index;

        public static bool IsSkinUnlocked(string characterId, int index)
        {
            return index == 0 || D.unlockedSkins.Contains(SkinKey(characterId, index));
        }

        public static bool TryBuySkin(CharacterData c, int index)
        {
            if (c == null || index <= 0 || index >= c.skins.Count) return false;
            if (IsSkinUnlocked(c.id, index)) return false;
            if (!IsCharacterUnlocked(c.id)) return false;
            if (!TrySpend(c.skins[index].price)) return false;
            GrantSkin(c.id, index);
            return true;
        }

        public static void GrantSkin(string characterId, int index)
        {
            string key = SkinKey(characterId, index);
            if (index == 0 || D.unlockedSkins.Contains(key)) return;
            D.unlockedSkins.Add(key);
            SaveManager.Save();
            CollectionChanged?.Invoke();
        }

        public static int GetSelectedSkin(string characterId)
        {
            foreach (var s in D.selectedSkins)
                if (s.characterId == characterId) return s.skinIndex;
            return 0;
        }

        public static void SelectSkin(string characterId, int index)
        {
            if (!IsSkinUnlocked(characterId, index)) return;
            foreach (var s in D.selectedSkins)
            {
                if (s.characterId == characterId)
                {
                    s.skinIndex = index;
                    SaveManager.Save();
                    CollectionChanged?.Invoke();
                    return;
                }
            }
            D.selectedSkins.Add(new SkinSelection { characterId = characterId, skinIndex = index });
            SaveManager.Save();
            CollectionChanged?.Invoke();
        }

        // ---------------------------------------------------------------- power-ups
        public static int GetPowerUpLevel(PowerUpType type)
        {
            foreach (var p in D.powerUpLevels)
                if (p.type == (int)type) return p.level;
            return 0;
        }

        public static int GetUpgradeCost(PowerUpData data)
        {
            if (data == null) return -1;
            int level = GetPowerUpLevel(data.type);
            return level >= data.MaxLevel ? -1 : data.upgradeCosts[level];
        }

        public static bool TryUpgradePowerUp(PowerUpData data)
        {
            int cost = GetUpgradeCost(data);
            if (cost < 0 || !TrySpend(cost)) return false;
            foreach (var p in D.powerUpLevels)
            {
                if (p.type == (int)data.type)
                {
                    p.level++;
                    SaveManager.Save();
                    CollectionChanged?.Invoke();
                    return true;
                }
            }
            D.powerUpLevels.Add(new PowerUpLevel { type = (int)data.type, level = 1 });
            SaveManager.Save();
            CollectionChanged?.Invoke();
            return true;
        }

        public static float GetPowerUpDuration(PowerUpType type)
        {
            var data = Db != null ? Db.GetPowerUp(type) : null;
            return data != null ? data.DurationAtLevel(GetPowerUpLevel(type)) : 10f;
        }

        public static void NotifyCollectionChanged() => CollectionChanged?.Invoke();
    }
}
