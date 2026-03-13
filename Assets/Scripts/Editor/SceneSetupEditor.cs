using UnityEditor;
using UnityEngine;

namespace LoopRush.Editor
{
    [InitializeOnLoad]
    public static class SceneSetupEditor
    {
        static SceneSetupEditor()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode)
                return;

            string[] requiredFiles = { "cars.json", "tracks.json", "difficulty.json" };
            string dataDir = System.IO.Path.Combine(Application.dataPath, "Data");

            foreach (string file in requiredFiles)
            {
                string path = System.IO.Path.Combine(dataDir, file);
                if (!System.IO.File.Exists(path))
                {
                    Debug.LogError($"[SceneSetupEditor] Missing data file: {path}. Fix this before playing.");
                }
            }
        }
    }
}
