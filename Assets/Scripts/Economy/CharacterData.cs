using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [CreateAssetMenu(fileName = "CharacterData", menuName = "BRAINROT RUN/Character")]
    public class CharacterData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Rarity rarity;
        public int price;
        [Tooltip("Resources path of the FBX model, without extension.")]
        public string modelPath;
        public float height = 1.6f;
        public AudioClip voice;
        public List<CharacterSkin> skins = new List<CharacterSkin>();

        public CharacterSkin GetSkin(int index)
        {
            if (skins == null || skins.Count == 0) return null;
            return skins[Mathf.Clamp(index, 0, skins.Count - 1)];
        }
    }
}
