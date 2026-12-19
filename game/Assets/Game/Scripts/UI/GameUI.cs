using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PathogenCommander
{
    /// <summary>
    /// All screens for now, drawn with Unity's simple immediate-mode GUI (a placeholder until the real UI):
    /// start screen (participant code), HUD, Tab panel (mutations + front line), pause menu, end screen.
    /// HUD rules from design doc section 5: the goal is always on screen, army size is shown
    /// (with me / in the field / total), and an arrow points to units under attack.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        enum Screen { Start, Playing, Tab, Paused, End }

        GameSession session;
        MatchLogger logger;
        Screen screen = Screen.Start;

        string code = "";
        bool vaccinated;
        string startError = "";

        string radioText = "", tickerText = "", bannerText = "", bannerSub = "";
        float radioUntil, tickerUntil, bannerUntil;
        readonly Queue<string> tickerQueue = new Queue<string>();

        UnitDefinition cardUnit;
        float cardUntil;
        readonly HashSet<UnitDefinition> cardsSeen = new HashSet<UnitDefinition>();

        bool hadLock;
        float scale = 1f;
        GUIStyle label, small, big, title, box, button, centered;
        Vector2 shopScroll;
        static readonly Regex CodePattern = new Regex(@"^[A-Za-z]{1,3}-?\d{1,4}$");

        void Awake()
        {
            session = GetComponent<GameSession>();
            logger = GetComponent<MatchLogger>();
            // Typing the participant code must not walk the commander around.
            GameInput.GameplayEnabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnEnable()
        {
            EventBus.Subscribe<RadioMessage>(OnRadio);
            EventBus.Subscribe<TickerMessage>(OnTicker);
            EventBus.Subscribe<MatchEnded>(OnEnded);
            EventBus.Subscribe<RetreatStarted>(OnRetreat);
            EventBus.Subscribe<FrontAdvanced>(OnFront);
            EventBus.Subscribe<WaveStarted>(OnWave);
            EventBus.Subscribe<CalmStarted>(OnCalm);
            EventBus.Subscribe<AntibodiesLocked>(OnAntibodies);
            EventBus.Subscribe<CommanderDied>(OnCommanderDied);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<RadioMessage>(OnRadio);
            EventBus.Unsubscribe<TickerMessage>(OnTicker);
            EventBus.Unsubscribe<MatchEnded>(OnEnded);
            EventBus.Unsubscribe<RetreatStarted>(OnRetreat);
            EventBus.Unsubscribe<FrontAdvanced>(OnFront);
            EventBus.Unsubscribe<WaveStarted>(OnWave);
            EventBus.Unsubscribe<CalmStarted>(OnCalm);
            EventBus.Unsubscribe<AntibodiesLocked>(OnAntibodies);
            EventBus.Unsubscribe<CommanderDied>(OnCommanderDied);
            Time.timeScale = 1f;
        }

        // ---------- Event listeners ----------

        void OnRadio(RadioMessage e) { radioText = e.text; radioUntil = Time.unscaledTime + 4f; }
        void OnTicker(TickerMessage e) => tickerQueue.Enqueue(e.text);
        void OnRetreat(RetreatStarted e) => Banner("RETREAT!", $"Fall back to the {e.to.displayName.ToLower()}");
        int lastAct = 1;

        void OnFront(FrontAdvanced e)
        {
            var cfg = session.Config;
            int act = e.newFront.act;
            if (act != lastAct && act >= 1 && act <= cfg.actNames.Length)
            {
                // A new act (section 6.1): banner with its name and where we are.
                lastAct = act;
                string place = act <= cfg.actPlaces.Length ? cfg.actPlaces[act - 1] : "";
                Banner($"Act {act}: {cfg.actNames[act - 1]}", $"{place} · {e.newFront.GoalLine}");
                return;
            }
            Banner(e.newFront.displayName, e.newFront.GoalLine);
        }
        void OnWave(WaveStarted e) => Banner($"Day {e.day}", $"The body attacks: {e.enemyCount} immune cells");
        void OnCalm(CalmStarted e) { if (e.day > 1) Radio.Say("The wave is over. Tab: mutations (the game waits while you choose)."); }
        void OnCommanderDied(CommanderDied e) => Radio.Say("Commander down! Regrouping...");

        void OnAntibodies(AntibodiesLocked e)
        {
            if (e.form == null) return;
            // Only worth saying once antibodies exist in the fight.
            foreach (var u in Unit.Blue)
                if (u.Definition.behavior == ImmuneBehavior.Antibody)
                {
                    Radio.Say($"The antibodies are hunting our {e.form.displayName.ToLower()}!");
                    return;
                }
        }

        void OnEnded(MatchEnded e)
        {
            screen = Screen.End;
            SetPlayMode(false);
        }

        void Banner(string main, string sub)
        {
            bannerText = main;
            bannerSub = sub;
            bannerUntil = Time.unscaledTime + 3f;
        }

        // ---------- Input and screens ----------

        void SetPlayMode(bool playing)
        {
            GameInput.GameplayEnabled = playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            // The browser grants the mouse lock a moment later; Update notices when it arrives.
            hadLock = false;
            // Pause (Esc) and the mutation panel (Tab) both freeze the game, so there's time to read and choose.
            Time.timeScale = screen == Screen.Paused || screen == Screen.Tab ? 0f : 1f;
        }

        void Update()
        {
            // News ticker: one line at a time, each for 5 seconds.
            if (Time.unscaledTime >= tickerUntil && tickerQueue.Count > 0)
            {
                tickerText = tickerQueue.Dequeue();
                tickerUntil = Time.unscaledTime + 5f;
            }

            // A card for every new kind of immune cell (section 13). Never pauses.
            foreach (var u in Unit.Blue)
            {
                if (cardsSeen.Contains(u.Definition) || string.IsNullOrEmpty(u.Definition.cardText)) continue;
                cardsSeen.Add(u.Definition);
                cardUnit = u.Definition;
                cardUntil = Time.unscaledTime + 9f;
                if (logger != null) logger.CardsShown++;
                break;
            }

            switch (screen)
            {
                case Screen.Playing:
                    if (!hadLock && Cursor.lockState == CursorLockMode.Locked) hadLock = true;

                    if (GameInput.EscapeDown || (hadLock && Cursor.lockState != CursorLockMode.Locked))
                    {
                        // The browser frees the mouse on Esc by itself, so a lost lock also means "pause".
                        screen = Screen.Paused;
                        SetPlayMode(false);
                    }
                    else if (GameInput.TabDown)
                    {
                        screen = Screen.Tab;
                        SetPlayMode(false);
                    }
                    else if (!hadLock && GameInput.AnyClickDown)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                    break;
                case Screen.Tab:
                    if (GameInput.TabDown || GameInput.EscapeDown) { screen = Screen.Playing; SetPlayMode(true); }
                    break;
            }
        }

        void StartPressed()
        {
            var c = code.Trim().ToUpperInvariant();
            if (!CodePattern.IsMatch(c)) { startError = "Enter your participant code, like G-07."; return; }
            screen = Screen.Playing;
            SetPlayMode(true);
            session.StartMatch(c, vaccinated);
            var cfg = session.Config;
            if (cfg.actNames.Length > 0 && session.Front != null)
                Banner($"Act 1: {cfg.actNames[0]}", $"{(cfg.actPlaces.Length > 0 ? cfg.actPlaces[0] : "")} · {session.Front.GoalLine}");
        }

        // ---------- Drawing ----------

        void MakeStyles()
        {
            scale = Mathf.Max(0.75f, UnityEngine.Screen.height / 1080f);
            if (label != null && Mathf.Approximately(label.fontSize, Mathf.RoundToInt(20 * scale))) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * scale), wordWrap = true, richText = true };
            label.normal.textColor = Color.white;
            small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(16 * scale) };
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(centered) { fontSize = Mathf.RoundToInt(56 * scale), fontStyle = FontStyle.Bold };
            title = new GUIStyle(centered) { fontSize = Mathf.RoundToInt(36 * scale), fontStyle = FontStyle.Bold };
            box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            box.normal.background = Texture2D.whiteTexture;
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(20 * scale) };
            GUI.skin.textField.fontSize = Mathf.RoundToInt(26 * scale);
            GUI.skin.toggle.fontSize = Mathf.RoundToInt(20 * scale);
        }

        void OnGUI()
        {
            if (session == null || session.Config == null) return;
            MakeStyles();
            switch (screen)
            {
                case Screen.Start: DrawStart(); break;
                case Screen.Playing: DrawHud(); if (!hadLock) DrawCenter("Click to play"); break;
                case Screen.Tab: DrawHud(); DrawTab(); break;
                case Screen.Paused: DrawHud(); DrawPause(); break;
                case Screen.End: DrawEnd(); break;
            }
        }

        float W => UnityEngine.Screen.width;
        float H => UnityEngine.Screen.height;

        void Panel(Rect r, float alpha = 0.6f)
        {
            var old = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.06f, alpha);
            GUI.Box(r, GUIContent.none, box);
            GUI.color = old;
        }

        void Bar(Rect r, float fill, Color color)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawCenter(string text)
        {
            GUI.Label(new Rect(0, H * 0.5f + 30 * scale, W, 40 * scale), text, centered);
        }

        void DrawStart()
        {
            Panel(new Rect(0, 0, W, H), 0.55f);
            float w = 640 * scale, x = (W - w) / 2, y = H * 0.16f;
            GUI.Label(new Rect(0, y, W, 60 * scale), "PATHOGEN COMMANDER", title); y += 60 * scale;
            GUI.Label(new Rect(0, y, W, 34 * scale), $"{session.Config.routeName}  ·  core systems test", centered); y += 60 * scale;

            GUI.Label(new Rect(x, y, w, 30 * scale), "Participant code", label); y += 34 * scale;
            GUI.SetNextControlName("code");
            code = GUI.TextField(new Rect(x, y, w, 44 * scale), code, 8); y += 56 * scale;
            GUI.FocusControl("code");
            vaccinated = GUI.Toggle(new Rect(x, y, w, 30 * scale), vaccinated, "  Ali got his flu shot this year (harder)"); y += 44 * scale;

            if (!string.IsNullOrEmpty(startError)) { GUI.Label(new Rect(x, y, w, 30 * scale), $"<color=#ff8888>{startError}</color>", label); }
            y += 36 * scale;

            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (GUI.Button(new Rect(x, y, w, 56 * scale), "Start", button) || enter) StartPressed();
            y += 80 * scale;

            GUI.Label(new Rect(x, y, w, 200 * scale),
                "WASD move · Mouse look · Shift sprint · Space jump\n" +
                "Left click fire a virus · Hold right click call units back · G hold / follow\n" +
                "1-4 choose form · Q melee · Tab mutations · Esc pause", small);
            y += 100 * scale;
            DrawSensitivity(x, y, w);
            y += 50 * scale;
            DrawDownloadButtons(x, y, w);
        }

        /// <summary>Mouse sensitivity slider (saved on this computer, so each student can set it once).</summary>
        void DrawSensitivity(float x, float y, float w)
        {
            float v = GameInput.SensitivityMultiplier;
            GUI.Label(new Rect(x, y, w * 0.42f, 30 * scale), $"Mouse sensitivity: {v:0.0}x", small);
            float nv = GUI.HorizontalSlider(new Rect(x + w * 0.44f, y + 10 * scale, w * 0.56f, 20 * scale), v, 0.2f, 3f);
            if (!Mathf.Approximately(nv, v)) GameInput.SensitivityMultiplier = Mathf.Round(nv * 10f) / 10f;
        }

        void DrawDownloadButtons(float x, float y, float w)
        {
            int saved = MatchLogger.SavedCount;
            GUI.Label(new Rect(x, y, w, 28 * scale), $"Saved matches on this computer: {saved}", small);
            y += 32 * scale;
            GUI.enabled = saved > 0;
            if (GUI.Button(new Rect(x, y, w * 0.49f, 40 * scale), "Download results (CSV)", button)) MatchLogger.DownloadCsv();
            if (GUI.Button(new Rect(x + w * 0.51f, y, w * 0.49f, 40 * scale), "Download (JSON)", button)) MatchLogger.DownloadJson();
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(FileDownload.LastSavedPath))
                GUI.Label(new Rect(x, y + 46 * scale, w, 50 * scale), "Saved to " + FileDownload.LastSavedPath, small);
        }

        void DrawHud()
        {
            var c = Commander.Instance;
            var waves = session.Waves;

            // Hurt flash.
            if (c != null && Time.time - c.LastHurtTime < 0.25f)
            {
                var old = GUI.color; GUI.color = new Color(1f, 0f, 0f, 0.25f);
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = old;
            }

            // Crosshair.
            GUI.Label(new Rect(W / 2 - 20, H / 2 - 20 * scale, 40, 40 * scale), "+", centered);

            // Top centre: day, phase, ticker.
            string phase = session.Phase == MatchPhase.Calm
                ? $"Calm · next wave in {Mathf.CeilToInt(Mathf.Max(0f, waves.PhaseEndsAt - Time.time))} s"
                : session.Phase == MatchPhase.Wave ? $"WAVE · {waves.WaveRemaining} immune cells left" : "";
            Panel(new Rect(W / 2 - 260 * scale, 8 * scale, 520 * scale, 70 * scale));
            GUI.Label(new Rect(W / 2 - 260 * scale, 12 * scale, 520 * scale, 30 * scale), $"<b>Day {waves.Day}</b>   {phase}   {FormatTime(session.ElapsedTime)}", centered);
            if (Time.unscaledTime < tickerUntil)
                GUI.Label(new Rect(W / 2 - 260 * scale, 42 * scale, 520 * scale, 30 * scale), $"<color=#ffd27a>{tickerText}</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            // Top left: goal and the front line.
            float x = 12 * scale, y = 12 * scale, w = 400 * scale;
            Panel(new Rect(x - 6, y - 6, w + 12, (52 + 28 * session.Regions.Count) * scale));
            var front = session.Front;
            GUI.Label(new Rect(x, y, w, 30 * scale), front != null ? $"<b>Goal:</b> {front.GoalLine}" : "<b>Goal:</b> hold on!", label);
            y += 40 * scale;
            foreach (var r in session.Regions)
            {
                // Plain characters only: the default font has no symbols.
                string mark = r.State == RegionState.Captured ? "+" : r.IsFront ? ">" : r.IsOpen ? "-" : "x";
                GUI.Label(new Rect(x, y, 170 * scale, 24 * scale), $"{mark} {r.displayName}", small);
                Bar(new Rect(x + 175 * scale, y + 6 * scale, w - 180 * scale, 12 * scale), r.Control,
                    r.State == RegionState.Captured ? new Color(0.9f, 0.3f, 0.7f) : new Color(0.7f, 0.4f, 0.9f));
                y += 28 * scale;
            }

            // Bottom right: army and forms.
            float aw = 340 * scale, ah = (78 + 26 * session.Config.playerForms.Count) * scale;
            float ax = W - aw - 12 * scale, ay = H - ah - 12 * scale;
            Panel(new Rect(ax - 6, ay - 6, aw + 12, ah + 12));
            int with = Army.WithCommander, total = Army.Total;
            GUI.Label(new Rect(ax, ay, aw, 28 * scale), $"<b>Army</b> {with} with me · {total - with} in the field · {total} / {session.Config.rules.armyCap}", small);
            ay += 30 * scale;
            GUI.Label(new Rect(ax, ay, aw, 24 * scale), Army.Holding ? "Order: <b>HOLD</b> (G)" : "Order: follow (G)", small);
            ay += 28 * scale;
            var orders = c != null ? c.GetComponent<CommanderOrders>() : null;
            for (int i = 0; i < session.Config.playerForms.Count; i++)
            {
                var f = session.Config.playerForms[i];
                bool unlocked = session.IsFormUnlocked(f);
                bool selected = orders != null && orders.SelectedFormIndex == i;
                string text = unlocked ? $"{i + 1}  {f.displayName}  ({Army.Count(f, true)} with me)" : $"{i + 1}  {f.displayName}  (locked)";
                GUI.Label(new Rect(ax, ay, aw, 24 * scale), selected ? $"<color=#ff9be0><b>> {text}</b></color>" : unlocked ? text : $"<color=#888888>{text}</color>", small);
                ay += 26 * scale;
            }

            // Bottom left: health and mutation points.
            if (c != null)
            {
                Panel(new Rect(6 * scale, H - 76 * scale, 300 * scale, 70 * scale));
                Bar(new Rect(12 * scale, H - 66 * scale, 288 * scale, 16 * scale), c.Health / c.Settings.maxHealth, new Color(0.95f, 0.35f, 0.5f));
                GUI.Label(new Rect(12 * scale, H - 46 * scale, 288 * scale, 30 * scale),
                    $"Mutation points: <b>{session.MutationPoints}</b>   (Tab)", small);
                if (!c.IsAlive)
                    DrawCenter($"Back in {Mathf.CeilToInt(c.RespawnAt - Time.time)} s...");
            }

            // Radio line, bottom centre.
            if (Time.unscaledTime < radioUntil)
                GUI.Label(new Rect(W / 2 - 400 * scale, H - 120 * scale, 800 * scale, 60 * scale), $"<color=#9fe8ff>RADIO:</color> {radioText}", centered);

            // Banner.
            if (Time.unscaledTime < bannerUntil)
            {
                GUI.Label(new Rect(0, H * 0.24f, W, 70 * scale), bannerText, big);
                GUI.Label(new Rect(0, H * 0.24f + 70 * scale, W, 34 * scale), bannerSub, centered);
            }

            // New enemy card, top right (never pauses).
            if (cardUnit != null && Time.unscaledTime < cardUntil)
            {
                float cw = 360 * scale;
                Panel(new Rect(W - cw - 18 * scale, 12 * scale, cw + 12, 120 * scale), 0.75f);
                GUI.Label(new Rect(W - cw - 12 * scale, 18 * scale, cw, 30 * scale), $"<b>{cardUnit.displayName}</b>", label);
                GUI.Label(new Rect(W - cw - 12 * scale, 48 * scale, cw, 80 * scale), cardUnit.cardText, small);
            }

            DrawBodyMap(c);
            DrawUnderAttackArrow(c);
        }

        // ---------- Body map: where you are inside Ali, instead of a game-style minimap ----------

        static Texture2D bodyTexture, dotTexture;

        /// <summary>A front view of the head and chest, drawn once in code (placeholder until real art).</summary>
        static Texture2D BodyTexture()
        {
            if (bodyTexture != null) return bodyTexture;
            const int w = 128, h = 192;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fy = h - 1 - y; // texture rows go bottom-up; work top-down
                bool head = Sq((x - 64f) / 27f) + Sq((fy - 38f) / 33f) <= 1f;
                bool neck = x >= 52 && x <= 76 && fy >= 66 && fy <= 96;
                bool chest = fy >= 92 && Mathf.Abs(x - 64f) <= 58f - Mathf.Max(0f, 104f - fy) * 1.4f;
                bool lungL = Sq((x - 44f) / 19f) + Sq((fy - 146f) / 34f) <= 1f;
                bool lungR = Sq((x - 84f) / 17f) + Sq((fy - 146f) / 34f) <= 1f;
                bool airway = (Mathf.Abs(x - 64f) <= 3f && fy >= 44f && fy <= 118f) || (fy <= 50f && fy >= 30f && Mathf.Abs(x - 64f) <= 7f);
                Color c = Color.clear;
                if (head || neck || chest) c = new Color(1f, 0.85f, 0.85f, 0.22f);
                if (lungL || lungR) c = new Color(1f, 0.55f, 0.65f, 0.38f);
                if (airway) c = new Color(1f, 0.7f, 0.75f, 0.55f);
                px[y * w + x] = c;
            }
            t.SetPixels32(px);
            t.Apply();
            return bodyTexture = t;
        }

        static float Sq(float v) => v * v;

        static Texture2D DotTexture()
        {
            if (dotTexture != null) return dotTexture;
            const int s = 32;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - d));
            }
            t.SetPixels32(px);
            t.Apply();
            return dotTexture = t;
        }

        void DrawBodyMap(Commander c)
        {
            bool any = false;
            foreach (var r in session.Regions) if (r.bodyMapPoints != null && r.bodyMapPoints.Length > 0) { any = true; break; }
            if (!any) return;

            float mw = 150 * scale, mh = 225 * scale;
            float mx = W - mw - 18 * scale, my = H * 0.5f - mh * 0.62f;
            Panel(new Rect(mx - 6, my - 26 * scale, mw + 12, mh + 32 * scale), 0.45f);
            GUI.Label(new Rect(mx, my - 24 * scale, mw, 22 * scale), "<b>Inside Ali</b>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            GUI.DrawTexture(new Rect(mx, my, mw, mh), BodyTexture());

            var here = c != null && c.IsAlive ? Region.At(c.transform.position) : null;
            bool blink = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
            var old = GUI.color;
            foreach (var r in session.Regions)
            {
                if (r.bodyMapPoints == null) continue;
                Color col = r.State == RegionState.Captured ? new Color(0.85f, 0.3f, 0.75f)
                          : r.IsFront ? new Color(1f, 0.85f, 0.3f)
                          : new Color(0.55f, 0.55f, 0.6f);
                foreach (var p in r.bodyMapPoints)
                {
                    var center = new Vector2(mx + p.x * mw, my + p.y * mh);
                    float d = (r == here ? 14f : 9f) * scale;
                    if (r == here)
                    {
                        GUI.color = blink ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                        GUI.DrawTexture(new Rect(center.x - d, center.y - d, d * 2, d * 2), DotTexture());
                        d *= 0.6f;
                    }
                    GUI.color = col;
                    GUI.DrawTexture(new Rect(center.x - d / 2, center.y - d / 2, d, d), DotTexture());
                }
            }
            GUI.color = old;
            string where = here != null ? here.displayName : "Between areas";
            GUI.Label(new Rect(mx - 4, my + mh - 4 * scale, mw + 8, 24 * scale), $"You: <b>{where}</b>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        /// <summary>An arrow at the screen edge toward units of yours that were just hit (section 5).</summary>
        void DrawUnderAttackArrow(Commander c)
        {
            if (c == null || !c.IsAlive) return;
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (var u in Unit.Red)
            {
                if (Time.time - u.LastHurtTime > 1.5f) continue;
                sum += u.transform.position; n++;
            }
            if (n == 0) return;
            var to = sum / n - c.transform.position; to.y = 0f;
            if (to.magnitude < 12f) return;
            var local = c.transform.InverseTransformDirection(to.normalized);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            var center = new Vector2(W / 2, H / 2);
            var pos = center + new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), -Mathf.Cos(angle * Mathf.Deg2Rad)) * (H * 0.36f);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pos);
            GUI.Label(new Rect(pos.x - 30, pos.y - 30, 60, 60), "<color=#ff5050>^</color>", big);
            GUI.matrix = m;
        }

        void DrawTab()
        {
            float w = 720 * scale, h = 560 * scale, x = (W - w) / 2, y = (H - h) / 2;
            Panel(new Rect(x, y, w, h), 0.85f);
            GUI.Label(new Rect(x, y + 10 * scale, w, 40 * scale), "Mutations", title);
            GUI.Label(new Rect(x, y + 52 * scale, w, 30 * scale),
                session.Phase == MatchPhase.Calm ? $"Points: {session.MutationPoints}   ·   calm: you can mutate now" : $"Points: {session.MutationPoints}   ·   mutations change only in the calm between waves", centered);

            float ly = y + 96 * scale;
            var view = new Rect(x + 20 * scale, ly, w - 40 * scale, 300 * scale);
            var content = new Rect(0, 0, view.width - 20, Mathf.Max(view.height, session.Config.mutations.Count * 92 * scale));
            shopScroll = GUI.BeginScrollView(view, shopScroll, content);
            float iy = 0;
            foreach (var m in session.Config.mutations)
            {
                if (m == null) continue;
                bool have = session.IsBought(m);
                string why = session.WhyCantBuy(m);
                GUI.Label(new Rect(0, iy, content.width - 190 * scale, 28 * scale), $"<b>{m.displayName}</b>  ({m.cost} pt)", label);
                GUI.Label(new Rect(0, iy + 28 * scale, content.width - 190 * scale, 56 * scale), have ? "Yours. " + m.description : m.description, small);
                GUI.enabled = why == null;
                if (GUI.Button(new Rect(content.width - 180 * scale, iy + 8 * scale, 170 * scale, 40 * scale), have ? "Bought" : "Mutate", button))
                {
                    if (session.Buy(m)) Radio.Say($"Mutation: {m.displayName}!");
                }
                GUI.enabled = true;
                if (why != null && !have) GUI.Label(new Rect(content.width - 180 * scale, iy + 50 * scale, 180 * scale, 40 * scale), $"<color=#bbbbbb>{why}</color>", small);
                iy += 92 * scale;
            }
            GUI.EndScrollView();

            float by = y + h - 70 * scale;
            if (session.Phase == MatchPhase.Calm && GUI.Button(new Rect(x + 20 * scale, by, 300 * scale, 50 * scale), "Start the next wave now", button))
            {
                session.Waves.StartWaveNow();
                screen = Screen.Playing; SetPlayMode(true);
            }
            if (GUI.Button(new Rect(x + w - 220 * scale, by, 200 * scale, 50 * scale), "Back (Tab)", button))
            {
                screen = Screen.Playing; SetPlayMode(true);
            }
        }

        void DrawPause()
        {
            float w = 520 * scale, h = 470 * scale, x = (W - w) / 2, y = (H - h) / 2;
            Panel(new Rect(x, y, w, h), 0.85f);
            GUI.Label(new Rect(x, y + 14 * scale, w, 44 * scale), "Paused", title);
            float by = y + 80 * scale;
            if (GUI.Button(new Rect(x + 30 * scale, by, w - 60 * scale, 50 * scale), "Resume", button)) { screen = Screen.Playing; SetPlayMode(true); }
            by += 64 * scale;
            if (GUI.Button(new Rect(x + 30 * scale, by, w - 60 * scale, 50 * scale), "End this match", button))
            {
                Time.timeScale = 1f;
                session.EndMatch(MatchResult.Quit, "The player ended the match.");
            }
            by += 70 * scale;
            DrawSensitivity(x + 30 * scale, by, w - 60 * scale);
            by += 50 * scale;
            DrawDownloadButtons(x + 30 * scale, by, w - 60 * scale);
        }

        void DrawEnd()
        {
            Panel(new Rect(0, 0, W, H), 0.7f);
            float w = 700 * scale, x = (W - w) / 2, y = H * 0.18f;
            string head = session.Result == MatchResult.Win ? "ALI IS SICK. YOU WIN!" : session.Result == MatchResult.Quit ? "MATCH ENDED" : "THE BODY WON";
            GUI.Label(new Rect(0, y, W, 70 * scale), head, big); y += 80 * scale;
            GUI.Label(new Rect(x, y, w, 60 * scale), session.ResultReason, centered); y += 70 * scale;

            var r = logger != null ? logger.Current : null;
            if (r != null)
            {
                GUI.Label(new Rect(x, y, w, 160 * scale),
                    $"Time {FormatTime(r.durationSeconds)} · reached day {r.dayReached} · waves survived {r.wavesSurvived}\n" +
                    $"Regions captured {r.regionsCaptured} · lost {r.regionsLost} · retreats {r.retreats}\n" +
                    $"Cells infected {r.cellsInfected} · viruses fired {r.unitsFiredTotal} · lost to the immune system {r.unitsLostToImmuneSystem}",
                    centered);
                y += 130 * scale;
            }

            if (GUI.Button(new Rect(x, y, w, 56 * scale), "Play again", button))
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            y += 80 * scale;
            DrawDownloadButtons(x, y, w);
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
