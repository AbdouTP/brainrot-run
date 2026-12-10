// Small UI animation helpers live in their own files (Unity requires one
// MonoBehaviour per file with a matching name): UISpin, UIFloat, UIPulse.
namespace BrainrotRun
{
    public static class UIAnimations
    {
        /// <summary>Pops children in one after another (menu entrance).</summary>
        public static void StaggerPop(UnityEngine.Transform parent, float delayStep = 0.06f, float startDelay = 0.05f)
        {
            int i = 0;
            foreach (UnityEngine.Transform child in parent)
            {
                if (!child.gameObject.activeSelf) continue;
                Tweener.Scale(child, UnityEngine.Vector3.one * 0.4f, UnityEngine.Vector3.one, 0.35f, Ease.OutBack, startDelay + delayStep * i);
                i++;
            }
        }
    }
}
