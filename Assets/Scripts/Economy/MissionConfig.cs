using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    [CreateAssetMenu(fileName = "MissionConfig", menuName = "BRAINROT RUN/Mission Config")]
    public class MissionConfig : ScriptableObject
    {
        public int missionsPerDay = 3;
        public List<MissionTemplate> templates = new List<MissionTemplate>();
        public int allCompletedBonus = 300;
    }
}
