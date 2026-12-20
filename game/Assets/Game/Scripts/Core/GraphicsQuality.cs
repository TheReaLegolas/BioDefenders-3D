using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The Graphics setting (Low / Medium / High), saved on this computer (roadmap #18, the performance check).
    /// Low: the "Mobile" quality level (80% render scale), no screen effects, no shadows, few specks.
    /// Medium: "Mobile" with screen effects and shadows (the web build's default).
    /// High: the "PC" quality level, full resolution (the default in the editor and desktop builds).
    /// </summary>
    public static class GraphicsQuality
    {
        public static readonly string[] Names = { "Low", "Medium", "High" };
        public static event System.Action Changed;
        static int level = -1;
#if UNITY_EDITOR
        static int editorStartLevel = -1;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { level = -1; Changed = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAtStart() => Apply();

        public static int Level
        {
            get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt("graphics", DefaultLevel), 0, 2); return level; }
            set { level = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("graphics", level); Apply(); }
        }

        static int DefaultLevel => Application.platform == RuntimePlatform.WebGLPlayer ? 1 : 2;

        public static string Name => Names[Level];
        public static bool ScreenEffects => Level >= 1;
        public static bool Shadows => Level >= 1;
        public static bool Puffs => Level >= 1;

        public static void Apply()
        {
            int want = IndexOf(Level == 2 ? "PC" : "Mobile");
            if (want >= 0 && QualitySettings.GetQualityLevel() != want)
            {
#if UNITY_EDITOR
                // Play mode must not leave the editor on another quality level (it would show up in ProjectSettings).
                if (editorStartLevel < 0)
                {
                    editorStartLevel = QualitySettings.GetQualityLevel();
                    Application.quitting += () => { QualitySettings.SetQualityLevel(editorStartLevel, true); editorStartLevel = -1; };
                }
#endif
                QualitySettings.SetQualityLevel(want, true);
            }
            Changed?.Invoke();
        }

        static int IndexOf(string name)
        {
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
            return -1;
        }
    }
}
