using UnityEditor;
using UnityEditor.SceneManagement;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Pathogen Commander → Self-test: opens the flu scene, enters Play mode and lets SelfTest.cs play a match
    /// on its own. Results: the Console (lines starting with [SelfTest]) and a box on the Game view.
    /// </summary>
    public static class SelfTestMenu
    {
        const string ScenePath = "Assets/Game/Scenes/Flu.unity";

        [MenuItem("Pathogen Commander/Self-test/Defense mode (plays a match by itself, about 30 s)", priority = 1)]
        static void Defense() => Run("defense");

        [MenuItem("Pathogen Commander/Self-test/Attack mode (quick start check)", priority = 2)]
        static void Attack() => Run("attack");

        static void Run(string which)
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Self-test", "Stop Play mode first.", "OK"); return; }
            // The flu scene, or the new map (Flu v2) or the norovirus route if one of those is open.
            string open = EditorSceneManager.GetActiveScene().path;
            if (open != ScenePath && open != "Assets/Game/Scenes/Flu v2.unity" && open != "Assets/Game/Scenes/Noro.unity")
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                {
                    EditorUtility.DisplayDialog("Self-test", "There's no Flu scene yet. Run Pathogen Commander → Flu → Create flu route scene first.", "OK");
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath);
            }
            SelfTest.Request(which);
            EditorApplication.isPlaying = true;
        }
    }
}
