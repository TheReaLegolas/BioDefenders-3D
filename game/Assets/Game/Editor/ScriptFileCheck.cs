using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// After every compile: warns about a game MonoBehaviour or ScriptableObject whose class is not in a file with
    /// the same name. Unity can't save those in scenes or assets: the scene builders would add them, and they'd be
    /// lost on load ("references runtime script in scene file", "missing script"). Classes only ever added while
    /// the game runs (effects, shots) are fine, so this is a warning, not an error.
    /// </summary>
    [InitializeOnLoad]
    static class ScriptFileCheck
    {
        // Only added at runtime, never saved in a scene: allowed to share a file.
        static readonly HashSet<string> RuntimeOnly = new HashSet<string>
        {
            "MucusStrand", "DropletCloud", "Pill", "PopEffect", "SparkEffect", "ImmuneShot", "NetTrap",
        };

        static ScriptFileCheck() => EditorApplication.delayCall += () => Check();

        [MenuItem("Pathogen Commander/Self-test/Check script file names", priority = 20)]
        static void CheckFromMenu()
        {
            int bad = Check();
            if (bad == 0) Debug.Log("[ScriptFileCheck] All game scripts that scenes can hold are in files with their own name.");
        }

        static int Check()
        {
            var saved = new HashSet<System.Type>();
            foreach (var guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Game" }))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                var type = script != null ? script.GetClass() : null;
                if (type != null) saved.Add(type);
            }

            int bad = 0;
            foreach (var t in TypeCache.GetTypesDerivedFrom<Object>())
            {
                if (t.Namespace == null || !t.Namespace.StartsWith("PathogenCommander")) continue;
                if (t.IsAbstract || t.IsGenericType || t.IsNested || t.Namespace.Contains("EditorTools")) continue;
                if (t.Namespace.Contains("EngineTest")) continue;   // the old engine test lives outside Assets/Game
                if (!typeof(MonoBehaviour).IsAssignableFrom(t) && !typeof(ScriptableObject).IsAssignableFrom(t)) continue;
                if (typeof(Editor).IsAssignableFrom(t) || typeof(EditorWindow).IsAssignableFrom(t)) continue;
                if (saved.Contains(t) || RuntimeOnly.Contains(t.Name)) continue;
                bad++;
                Debug.LogWarning($"[ScriptFileCheck] {t.Name} is not in a file called {t.Name}.cs. Unity will drop it from " +
                                 "saved scenes and assets. Move it to its own file.");
            }
            return bad;
        }
    }
}
