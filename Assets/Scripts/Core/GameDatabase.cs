using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Single entry point to every data asset of the game.
    /// Lives in Assets/Resources/Data/GameDatabase.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "BRAINROT RUN/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public GameConfig config;
        public List<CharacterData> characters = new List<CharacterData>();
        public List<PowerUpData> powerUps = new List<PowerUpData>();
        public List<BiomeData> biomes = new List<BiomeData>();
        public ObstacleDatabase obstacles;
        public MissionConfig missions;
        public DailyRewardConfig dailyRewards;
        public ShopConfig shop;
        public AdConfig ads;
        public AudioLibrary audio;

        private static GameDatabase _instance;
        private static bool _loadAttempted;

        public static GameDatabase Instance
        {
            get
            {
                if (_instance == null && !_loadAttempted)
                {
                    _loadAttempted = true;
                    _instance = Resources.Load<GameDatabase>("Data/GameDatabase");
                    if (_instance == null)
                        Debug.LogError("[BrainrotRun] Resources/Data/GameDatabase.asset is missing. Run BRAINROT RUN > Validate Project.");
                }
                return _instance;
            }
        }

        public CharacterData GetCharacter(string id)
        {
            for (int i = 0; i < characters.Count; i++)
                if (characters[i] != null && characters[i].id == id) return characters[i];
            return characters.Count > 0 ? characters[0] : null;
        }

        public int IndexOfCharacter(string id)
        {
            for (int i = 0; i < characters.Count; i++)
                if (characters[i] != null && characters[i].id == id) return i;
            return 0;
        }

        public PowerUpData GetPowerUp(PowerUpType type)
        {
            for (int i = 0; i < powerUps.Count; i++)
                if (powerUps[i] != null && powerUps[i].type == type) return powerUps[i];
            return null;
        }
    }
}
