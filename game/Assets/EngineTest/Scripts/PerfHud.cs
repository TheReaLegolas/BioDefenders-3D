using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// On-screen numbers for the engine test: frame rate, unit counts, graphics API, load time,
    /// and a benchmark (B) that adds units step by step and records the frame rate at each step.
    /// </summary>
    public class PerfHud : MonoBehaviour
    {
        static readonly int[] BenchmarkSteps = { 50, 100, 200, 300, 400, 500, 700, 1000 };

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double PC_GetPageTimeMs();
#endif

        bool visible = true;
        float smoothedDt = 1f / 60f;
        float nextCountUpdate;
        string loadText;
        string counts = "";
        bool benchmarkRunning;
        readonly List<string> benchmarkLines = new List<string>();
        GUIStyle label, box, center;

        void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            loadText = $"Page opened → first frame: {PC_GetPageTimeMs() / 1000.0:0.0} s";
#else
            loadText = "Load time: only measured in the web build";
#endif
        }

        void Update()
        {
            smoothedDt = Mathf.Lerp(smoothedDt, Time.unscaledDeltaTime, 0.05f);

            if (InputShim.HudToggleDown) visible = !visible;
            if (!benchmarkRunning)
            {
                if (InputShim.SpawnDown) EngineTestBootstrap.Instance.SpawnWanderers(50);
                if (InputShim.ClearDown) EngineTestBootstrap.Instance.ClearUnits();
                if (InputShim.BenchmarkDown) StartCoroutine(RunBenchmark());
            }

            if (Time.unscaledTime >= nextCountUpdate)
            {
                nextCountUpdate = Time.unscaledTime + 0.25f;
                counts =
                    $"Viruses: {Unit.All.Count}  (with you {Unit.Count(Unit.State.Following)}, flying {Unit.Count(Unit.State.Flying)}, " +
                    $"seeking {Unit.Count(Unit.State.Seeking)}, resting {Unit.Count(Unit.State.Idle)}, wandering {Unit.Count(Unit.State.Wandering)})\n" +
                    $"Cells infected: {HostCell.InfectedCount} / {HostCell.All.Count}    Eaten by macrophages: {Macrophage.Eaten}";
            }
        }

        IEnumerator RunBenchmark()
        {
            benchmarkRunning = true;
            Macrophage.Paused = true;
            benchmarkLines.Clear();
            benchmarkLines.Add("Benchmark running… don't touch anything. (Macrophages paused.)");
            var boot = EngineTestBootstrap.Instance;

            foreach (int goal in BenchmarkSteps)
            {
                while (Unit.All.Count < goal)
                {
                    int made = boot.SpawnWanderers(Mathf.Min(50, goal - Unit.All.Count));
                    yield return null;
                    if (made == 0) break;
                }

                yield return new WaitForSecondsRealtime(2f); // let things settle

                int frames = 0;
                float time = 0f, worst = 0f;
                while (time < 4f)
                {
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    time += dt;
                    worst = Mathf.Max(worst, dt);
                    frames++;
                }

                float avg = frames / time;
                benchmarkLines.Add($"{Unit.All.Count,5} viruses: {avg,4:0} fps average, slowest frame {worst * 1000f:0} ms");
                if (avg < 30f) { benchmarkLines.Add("Stopped: under 30 fps."); break; }
            }

            benchmarkLines[0] = "Benchmark done. Take a screenshot of this list.";
            benchmarkRunning = false;
            Macrophage.Paused = false;
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true };
                box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8) };
                center = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            }

            // Crosshair
            GUI.DrawTexture(new Rect(w / 2f - 2f, h / 2f - 2f, 4f, 4f), Texture2D.whiteTexture);

            var commander = FirstPersonCommander.Instance;
            if (commander != null)
            {
                if (commander.IsRecalling) GUI.Label(new Rect(0, h / 2f + 20f, w, 24f), "Recalling…", center);
                string radio = commander.RadioLine;
                if (radio != null) GUI.Label(new Rect(0, h - 70f, w, 30f), "RADIO: " + radio, center);
            }
            if (Cursor.lockState != CursorLockMode.Locked)
                GUI.Label(new Rect(0, h / 2f - 60f, w, 30f), "Click to play", center);

            if (!visible) return;

            float fps = 1f / Mathf.Max(0.0001f, smoothedDt);
            string text =
                $"<b>FPS {fps:0}</b>  ({smoothedDt * 1000f:0.0} ms per frame)\n" +
                counts + "\n" +
                $"Graphics: {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceName}\n" +
                $"Screen: {Screen.width}×{Screen.height}\n" +
                loadText + "\n\n" +
                "<b>Controls</b>  WASD move · Shift sprint · Space jump · mouse look\n" +
                "Left click fire · hold right click recall · G hold/follow\n" +
                "<b>Test keys</b>  N +50 viruses · C clear viruses · B benchmark · H hide this · Esc free mouse";

            if (benchmarkLines.Count > 0) text += "\n\n<b>Benchmark</b>\n" + string.Join("\n", benchmarkLines);

            GUILayout.BeginArea(new Rect(10f, 10f, 560f, h - 20f));
            GUILayout.BeginVertical(box);
            GUILayout.Label(text, label);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
