using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Every obstacle and pickup prefab used by the track generator.</summary>
    [CreateAssetMenu(fileName = "ObstacleDatabase", menuName = "BRAINROT RUN/Obstacle Database")]
    public class ObstacleDatabase : ScriptableObject
    {
        public List<ObstacleDefinition> obstacles = new List<ObstacleDefinition>();
        public GameObject coinPrefab;
        public List<GameObject> powerUpPrefabs = new List<GameObject>();
        [Tooltip("Gate placed when entering a new environment.")]
        public string biomeGateModel = "Models/Environment/env_tunnel_arch";
        public string roadModel = "Models/Environment/env_road";
        public Material propsMaterial;
        public float movingCarSpeed = 9f;
        public float movingCarActivationDistance = 60f;

        public ObstacleDefinition Get(string id)
        {
            foreach (var o in obstacles)
                if (o != null && o.id == id) return o;
            return null;
        }

        public GameObject GetPowerUpPrefab(PowerUpType type)
        {
            foreach (var p in powerUpPrefabs)
            {
                if (p == null) continue;
                var pk = p.GetComponent<Pickup>();
                if (pk != null && pk.kind == PickupKind.PowerUp && pk.powerUp == type) return p;
            }
            return null;
        }
    }
}
