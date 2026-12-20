using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The performance check (roadmap #18). F3 shows frames per second, the slowest frames, units on the map and
    /// the Graphics setting; it works in the web build too, so the team can check the test MacBooks.
    /// Every match also logs its average and low FPS to the CSV (fps_avg, fps_low, graphics).
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class PerfOverlay : MonoBehaviour
    {
        /// <summary>The current match's numbers (kept while the match runs and the game isn't paused).</summary>
        public static int AverageFps => frames > 0 ? Mathf.RoundToInt(frames / Mathf.Max(0.001f, seconds)) : 0;
        /// <summary>The "1% low": the frame rate of the slowest 1% of frames.</summary>
        public static int LowFps
        {
            get
            {
                if (frames == 0) return 0;
                int want = Mathf.Max(1, frames / 100), seen = 0;
                for (int b = Buckets - 1; b >= 0; b--)
                {
                    seen += histogram[b];
                    if (seen >= want) return Mathf.RoundToInt(1000f / Mathf.Max(1f, b + 1));
                }
                return AverageFps;
            }
        }

        const int Buckets = 200;   // one per millisecond of frame time; the last one is "200 ms or slower"
        static readonly int[] histogram = new int[Buckets];
        static int frames;
        static float seconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ResetStats();

        static void ResetStats() { System.Array.Clear(histogram, 0, Buckets); frames = 0; seconds = 0f; }

        bool shown;
        GameSession session;
        MatchPhase lastPhase;
        float smooth = 60f, worstShown, worstTimer;
        GUIStyle style;

        void Awake() => session = GetComponent<GameSession>();

        void Update()
        {
            if (GameInput.PerfToggleDown) shown = !shown;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) smooth = Mathf.Lerp(smooth, 1f / dt, 0.05f);
            worstTimer -= dt;
            if (worstTimer <= 0f) { worstTimer = 2f; worstShown = 0f; }
            worstShown = Mathf.Max(worstShown, dt * 1000f);

            // A new match starts the numbers again.
            if (lastPhase == MatchPhase.NotStarted && session.Phase == MatchPhase.Calm) ResetStats();
            lastPhase = session.Phase;
            bool counting = (session.Phase == MatchPhase.Calm || session.Phase == MatchPhase.Wave) && Time.timeScale > 0f && dt > 0f && dt < 1f;
            if (!counting) return;
            frames++;
            seconds += dt;
            histogram[Mathf.Clamp((int)(dt * 1000f), 0, Buckets - 1)]++;
        }

        void OnGUI()
        {
            if (!shown) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(13 * Mathf.Max(1f, Screen.height / 900f)) };
            string text = $"FPS {Mathf.RoundToInt(smooth)}  (slowest frame {worstShown:0} ms)\n" +
                          $"This match: avg {AverageFps}, 1% low {LowFps}\n" +
                          $"Units: {Unit.Red.Count} virus, {Unit.Blue.Count} immune\n" +
                          $"Graphics: {GraphicsQuality.Name} ({QualitySettings.names[QualitySettings.GetQualityLevel()]})  ·  F3 hides";
            var size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(Screen.width - size.x - 12f, 12f, size.x, size.y), text, style);
        }
    }
}
