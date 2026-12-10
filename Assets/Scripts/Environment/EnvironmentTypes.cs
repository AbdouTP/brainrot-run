using System;
using UnityEngine;

namespace BrainrotRun
{
    public enum ObstacleKind
    {
        Jump = 0,   // low: jump over it
        Slide = 1,  // high bar / low tunnel: slide under it
        Solid = 2,  // wall / car: change lane
        Hole = 3    // hole in the road: must be airborne
    }

    [Serializable]
    public class ObstacleDefinition
    {
        public string id;
        public GameObject prefab;
        public ObstacleKind kind;
        [Tooltip("Slide obstacles: height of the opening (m).")]
        public float bottom;
        [Tooltip("Top of the collision volume (m).")]
        public float top = 1f;
        [Tooltip("Half length along the track (m).")]
        public float halfLength = 0.5f;
        [Tooltip("Half width (lane is 2.5 m wide).")]
        public float halfWidth = 1f;
        [Tooltip("Can drive toward the player.")]
        public bool canMove;
        [Tooltip("Bit mask of the biomes where it appears (1=City 2=Tropical 4=Desert 8=Candy).")]
        public int biomeMask = 15;
        public float weight = 1f;
        [Tooltip("Run distance (m) before it can appear.")]
        public float minDistance;
    }

    [Serializable]
    public class DecorEntry
    {
        [Tooltip("Resources path of the model.")]
        public string modelPath;
        public float weight = 1f;
        public float minX = 9f;
        public float maxX = 13f;
        [Tooltip("Length taken along the track (m).")]
        public float footprint = 9f;
        public float minScale = 0.95f;
        public float maxScale = 1.1f;
        public bool faceRoad = true;
        public bool randomYaw;
    }
}
