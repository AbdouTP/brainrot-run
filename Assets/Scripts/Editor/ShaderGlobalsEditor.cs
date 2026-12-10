using UnityEditor;

namespace BrainrotRun.Editor
{
    /// <summary>Sets the custom shader globals in edit mode so models are lit correctly in the Scene view.</summary>
    [InitializeOnLoad]
    public static class ShaderGlobalsEditor
    {
        static ShaderGlobalsEditor()
        {
            EditorApplication.delayCall += Apply;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) Apply();
            };
        }

        [MenuItem("BRAINROT RUN/Rendering/Refresh Scene View Lighting")]
        private static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            ShaderGlobals.Apply(AtmosphereSettings.Default, false);
        }
    }
}
