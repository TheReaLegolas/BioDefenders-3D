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
    public partial class GameUI : MonoBehaviour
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
        // Longer cards (section 13): queued when you meet a cell, shown one by one in the calm.
        readonly Queue<UnitDefinition> calmCards = new Queue<UnitDefinition>();
        UnitDefinition calmCard;
        float calmCardLeft;
        const float CalmCardSeconds = 14f;

        bool hadLock;
        float scale = 1f;
        GUIStyle label, small, big, title, box, button, centered;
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
            EventBus.Subscribe<BannerMessage>(OnBanner);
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
            EventBus.Unsubscribe<BannerMessage>(OnBanner);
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
        void OnBanner(BannerMessage e) => Banner(e.main, e.sub);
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
        void OnWave(WaveStarted e)
        {
            if (session.IsDefense) Banner($"Day {e.day}", $"Flu incoming: {e.enemyCount} viruses through the nose");
            else Banner($"Day {e.day}", $"The body attacks: {e.enemyCount} immune cells");
        }
        void OnCalm(CalmStarted e)
        {
            if (e.day <= 1) return;
            Radio.Say(session.IsDefense ? "Wave held. Tab: the shop (the game waits while you choose)."
                                        : "The wave is over. Tab: mutations (the game waits while you choose).");
        }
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
            UpdateCalmCard();
            // News ticker: one line at a time, each for 5 seconds.
            if (Time.unscaledTime >= tickerUntil && tickerQueue.Count > 0)
            {
                tickerText = tickerQueue.Dequeue();
                tickerUntil = Time.unscaledTime + 5f;
            }

            // A card for every new kind of immune cell (section 13). Never pauses.
            // Attack: a card for each new immune cell. Defense: for each new virus and each of your new cells (defense texts).
            foreach (var u in session.IsDefense ? DefenseCardUnits() : Unit.Blue)
            {
                if (cardsSeen.Contains(u.Definition) || string.IsNullOrEmpty(CardText(u.Definition))) continue;
                cardsSeen.Add(u.Definition);
                cardUnit = u.Definition;
                cardUntil = Time.unscaledTime + 9f;
                if (logger != null) logger.CardsShown++;
                if (!string.IsNullOrEmpty(u.Definition.longCardText)) calmCards.Enqueue(u.Definition);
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

#if UNITY_EDITOR
        /// <summary>The self-test (SelfTest.cs) starts a match through the real start button.</summary>
        public void StartForTest(string participantCode, GameMode mode)
        {
            code = participantCode;
            chosenMode = mode;
            vaccinated = false;
            StartPressed();
        }
#endif

        void StartPressed()
        {
            var c = code.Trim().ToUpperInvariant();
            if (!CodePattern.IsMatch(c)) { startError = "Enter your participant code, like G-07."; return; }
            if (chosenMode == GameMode.Defense && !DefenseUnlocked(c))
            {
                startError = "Defense opens after your first win in attack mode.";
                return;
            }
            screen = Screen.Playing;
            SetPlayMode(true);
            session.StartMatch(c, vaccinated, chosenMode);
            if (session.IsDefense) { Banner("Defense", "You are Ali's immune system. Keep his airway healthy."); return; }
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
            if (!string.IsNullOrEmpty(session.Config.preventionToggle))
            {
                vaccinated = GUI.Toggle(new Rect(x, y, w, 30 * scale), vaccinated, "  " + session.Config.preventionToggle); y += 44 * scale;
            }
            else vaccinated = false;
            y = DrawModeChoice(x, y, w);

            if (!string.IsNullOrEmpty(startError)) { GUI.Label(new Rect(x, y, w, 30 * scale), $"<color=#ff8888>{startError}</color>", label); }
            y += 36 * scale;

            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (GUI.Button(new Rect(x, y, w, 56 * scale), "Start", button) || enter) StartPressed();
            y += 80 * scale;

            if (chosenMode == GameMode.Defense) GUI.Label(new Rect(x, y, w, 200 * scale), DefenseControls, small);
            else GUI.Label(new Rect(x, y, w, 200 * scale),
                "WASD move · Mouse look · Shift sprint · Space jump\n" +
                "1-4 choose a gun · Left click shoot viruses · Right click the gun's special · F switch strain\n" +
                $"E {WeaponSettings.Name(WeaponKind.Hook)} (grab a wall or cell and fly to it) · R call everyone back · G hold / follow · Q knife (3 in a row = heavy hit) · Tab mutations · Esc pause", small);
            y += 100 * scale;
            DrawSensitivity(x, y, w);
            y += 50 * scale;
            DrawDownloadButtons(x, y, w);
        }

        /// <summary>Mouse sensitivity slider (saved on this computer, so each student can set it once).</summary>
        void DrawSensitivity(float x, float y, float w)
        {
            // Four parts: mouse sensitivity, sound volume, screen shake and graphics (all saved on this computer).
            // Shake at 0% also stops head bob, recoil, the field-of-view changes and the hit colour split, for players who feel sick.
            float part = (w - 48 * scale) / 4f;
            float v = GameInput.SensitivityMultiplier;
            GUI.Label(new Rect(x, y, part * 0.55f, 30 * scale), $"Mouse: {v:0.0}x", small);
            float nv = GUI.HorizontalSlider(new Rect(x + part * 0.55f, y + 10 * scale, part * 0.45f, 20 * scale), v, 0.2f, 3f);
            if (!Mathf.Approximately(nv, v)) GameInput.SensitivityMultiplier = Mathf.Round(nv * 10f) / 10f;
            float vx = x + part + 16 * scale, vol = Sfx.Volume;
            GUI.Label(new Rect(vx, y, part * 0.55f, 30 * scale), $"Sound: {Mathf.RoundToInt(vol * 100)}%", small);
            float nvol = GUI.HorizontalSlider(new Rect(vx + part * 0.55f, y + 10 * scale, part * 0.45f, 20 * scale), vol, 0f, 1f);
            if (!Mathf.Approximately(nvol, vol)) Sfx.Volume = Mathf.Round(nvol * 20f) / 20f;
            float sx = x + 2f * (part + 16 * scale), shake = CameraShake.Strength;
            GUI.Label(new Rect(sx, y, part * 0.55f, 30 * scale), $"Shake: {Mathf.RoundToInt(shake * 100)}%", small);
            float nshake = GUI.HorizontalSlider(new Rect(sx + part * 0.55f, y + 10 * scale, part * 0.45f, 20 * scale), shake, 0f, 1f);
            if (!Mathf.Approximately(nshake, shake)) CameraShake.Strength = Mathf.Round(nshake * 10f) / 10f;
            // Graphics: click to go Low -> Medium -> High (F3 in a match shows the frame rate).
            float gx = x + 3f * (part + 16 * scale);
            if (GUI.Button(new Rect(gx, y, part, 30 * scale), $"Graphics: {GraphicsQuality.Name}"))
                GraphicsQuality.Level = (GraphicsQuality.Level + 1) % 3;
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

            // Droplet cloud: the view goes blurry and white (playtest 6).
            float fog = DropletCloud.Blur;
            if (fog > 0.01f)
            {
                var old = GUI.color;
                GUI.color = new Color(0.9f, 0.95f, 1f, 0.35f * fog);
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.8f * fog);
                GUI.DrawTexture(new Rect(0, 0, W, H), DropletTexture(), ScaleMode.ScaleAndCrop);
                GUI.color = old;
            }

            DrawHurt(c);
            DrawFloatingTexts();

            // Crosshair, with a hit marker: an X when your shot or knife hits, red when it kills.
            GUI.Label(new Rect(W / 2 - 20, H / 2 - 20 * scale, 40, 40 * scale), "+", centered);
            float sinceHit = Time.time - Effects.LastHitTime;
            if (sinceHit < 0.2f)
            {
                bool kill = Time.time - Effects.LastKillTime < 0.2f;
                var hm = new GUIStyle(big) { fontSize = Mathf.RoundToInt((kill ? 34 : 26) * scale) };
                GUI.Label(new Rect(W / 2 - 40, H / 2 - 40 * scale, 80, 80 * scale), kill ? "<color=#ff4060>X</color>" : "<color=#ffffff>x</color>", hm);
            }
            if (c != null && c.IsGrabbed)
                GUI.Label(new Rect(0, H * 0.62f, W, 40 * scale), "<color=#ff8080><b>GRABBED!</b> Press Q to hit the macrophage and break free</color>", centered);
            else if (c != null && c.SpeedFactor < 0.99f)
                GUI.Label(new Rect(0, H * 0.62f, W, 30 * scale), "<color=#d8f080>Stuck: slowed down</color>", centered);

            if (session.IsDefense)
            {
                DrawDefenseHud(c);
                DrawCalmCard();
                DrawNewCard();
                DrawHudCommon();
                return;
            }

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
                // The strain you shoot (F cycles it).
                var f = session.Config.playerForms[i];
                bool unlocked = session.IsFormUnlocked(f);
                bool selected = orders != null && orders.SelectedFormIndex == i;
                string text = unlocked ? $"{f.displayName}  ({Army.Count(f, true)} with me)" : $"{f.displayName}  (locked)";
                if (selected) text += "   [F]";
                GUI.Label(new Rect(ax, ay, aw, 24 * scale), selected ? $"<color=#ff9be0><b>> {text}</b></color>" : unlocked ? text : $"<color=#888888>{text}</color>", small);
                ay += 26 * scale;
            }

            // Bottom left: health and mutation points.
            if (c != null)
            {
                Panel(new Rect(6 * scale, H - 86 * scale, 300 * scale, 80 * scale));
                Bar(new Rect(12 * scale, H - 76 * scale, 288 * scale, 16 * scale), c.Health / c.MaxHealth, new Color(0.95f, 0.35f, 0.5f));
                // The line lights up gold for a moment when you earn a point.
                if (session.MutationPoints > shownPoints) pointsGainedAt = Time.time;
                shownPoints = session.MutationPoints;
                bool fresh = Time.time - pointsGainedAt < 1.2f;
                GUI.Label(new Rect(12 * scale, H - 56 * scale, 288 * scale, 30 * scale), fresh
                    ? $"<color=#ffd27a>Mutation points: <b>{session.MutationPoints}</b>  +1!</color>   (Tab)"
                    : $"Mutation points: <b>{session.MutationPoints}</b>   (Tab)", small);
                // Progress to the next point: infecting cells and killing immune cells fill it.
                Bar(new Rect(12 * scale, H - 24 * scale, 288 * scale, 6 * scale), session.PointProgress, new Color(1f, 0.82f, 0.45f));
                if (!c.IsAlive)
                    DrawCenter($"Back in {Mathf.CeilToInt(c.RespawnAt - Time.time)} s...");
            }

            DrawCalmCard();
            DrawHudCommon();

            DrawNewCard();

            DrawBodyMap(c);
            DrawWeaponBar(c);
            DrawUnderAttackArrow(c);
            DrawActThree(c);
        }

        void DrawNewCard()
        {
            // New enemy card, top right (never pauses).
            if (cardUnit != null && Time.unscaledTime < cardUntil)
            {
                float cw = 360 * scale;
                Panel(new Rect(W - cw - 18 * scale, 12 * scale, cw + 12, 120 * scale), 0.75f);
                GUI.Label(new Rect(W - cw - 12 * scale, 18 * scale, cw, 30 * scale), $"<b>{cardUnit.displayName}</b>", label);
                GUI.Label(new Rect(W - cw - 12 * scale, 48 * scale, cw, 80 * scale), CardText(cardUnit), small);
            }
        }

        /// <summary>The radio line and the big banner, in both modes.</summary>
        void DrawHudCommon()
        {
            // Radio line, bottom centre.
            if (Time.unscaledTime < radioUntil)
                GUI.Label(new Rect(W / 2 - 400 * scale, H - 120 * scale, 800 * scale, 60 * scale), $"<color=#9fe8ff>RADIO:</color> {radioText}", centered);

            // Banner.
            if (Time.unscaledTime < bannerUntil)
            {
                GUI.Label(new Rect(0, H * 0.24f, W, 70 * scale), bannerText, big);
                GUI.Label(new Rect(0, H * 0.24f + 70 * scale, W, 34 * scale), bannerSub, centered);
            }
        }

        // ---------- Field notes: the longer card in the calm (section 13) ----------

        void UpdateCalmCard()
        {
            // Only in the calm and while you're playing (not in Tab or the pause menu), so the wave never hides it.
            if (session.Phase != MatchPhase.Calm || screen != Screen.Playing) return;
            if (calmCard != null)
            {
                calmCardLeft -= Time.unscaledDeltaTime;
                if (calmCardLeft > 0f) return;
                calmCard = null;
            }
            if (calmCards.Count == 0) return;
            calmCard = calmCards.Dequeue();
            calmCardLeft = CalmCardSeconds;
            if (logger != null) logger.CalmCardsShown++;
        }

        void DrawCalmCard()
        {
            if (calmCard == null || session.Phase != MatchPhase.Calm) return;
            float cw = 430 * scale, ch = 190 * scale;
            float x = W - cw - 18 * scale, y = 150 * scale;
            Panel(new Rect(x, y, cw, ch), 0.8f);
            var old = GUI.color;
            GUI.color = calmCard.color;
            GUI.DrawTexture(new Rect(x, y, 6 * scale, ch), Texture2D.whiteTexture);   // the cell's colour as a stripe
            GUI.color = new Color(1f, 1f, 1f, 0.6f);
            GUI.DrawTexture(new Rect(x, y + ch - 3 * scale, cw * Mathf.Clamp01(calmCardLeft / CalmCardSeconds), 3 * scale), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(x + 16 * scale, y + 8 * scale, cw - 24 * scale, 24 * scale), "<color=#9fe8ff>FIELD NOTES</color>" +
                      (calmCards.Count > 0 ? $"  <color=#999999>({calmCards.Count} more)</color>" : ""), small);
            GUI.Label(new Rect(x + 16 * scale, y + 28 * scale, cw - 24 * scale, 28 * scale), $"<b>{calmCard.displayName}</b>", label);
            GUI.Label(new Rect(x + 16 * scale, y + 58 * scale, cw - 24 * scale, ch - 64 * scale), calmCard.longCardText, small);
        }

        // ---------- Weapon bar (bottom centre): key, name, cooldown ----------

        void DrawWeaponBar(Commander c)
        {
            var weapons = CommanderWeapons.Instance;
            var orders = CommanderOrders.Instance;
            if (weapons == null || orders == null || c == null) return;
            var guns = session.Weapons.guns;
            float bw = 150 * scale, bh = 58 * scale, gap = 8 * scale;
            float total = guns.Length * bw + (guns.Length - 1) * gap + 98 * scale;   // + the hook box
            float x = (W - total) / 2, y = H - bh - 14 * scale;
            var keyStyle = new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(13 * scale) };
            var nameStyle = new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(14 * scale) };
            var specialStyle = new GUIStyle(small) { alignment = TextAnchor.LowerLeft, fontSize = Mathf.RoundToInt(12 * scale) };
            for (int i = 0; i < guns.Length; i++)
            {
                var g = guns[i];
                var r = new Rect(x, y, bw, bh);
                bool unlocked = session.IsGunUnlocked(i);
                bool selected = orders.SelectedGunIndex == i;
                var old = GUI.color;
                // Selected gun: a bright frame, and the fill shows its fire cooldown.
                if (selected)
                {
                    GUI.color = g.color;
                    GUI.DrawTexture(new Rect(r.x - 3 * scale, r.y - 3 * scale, r.width + 6 * scale, r.height + 6 * scale), Texture2D.whiteTexture);
                }
                GUI.color = new Color(0.08f, 0.02f, 0.06f, selected ? 0.9f : 0.7f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                if (unlocked)
                {
                    float fire = selected ? orders.FireCooldown01 : 0f;
                    GUI.color = new Color(g.color.r, g.color.g, g.color.b, selected ? 0.4f : 0.18f);
                    GUI.DrawTexture(new Rect(r.x, r.y, r.width * (1f - fire), r.height), Texture2D.whiteTexture);
                    // The special's cooldown: a thin bar along the bottom.
                    var sc = WeaponSettings.ColorOf(g.special);
                    float cd = weapons.Cooldown01(g.special);
                    GUI.color = new Color(sc.r, sc.g, sc.b, cd > 0f ? 0.5f : 1f);
                    GUI.DrawTexture(new Rect(r.x, r.yMax - 4 * scale, r.width * (1f - cd), 4 * scale), Texture2D.whiteTexture);
                }
                GUI.color = old;
                string grey(string t) => unlocked ? t : $"<color=#777777>{t}</color>";
                GUI.Label(new Rect(r.x + 6 * scale, r.y + 2 * scale, bw - 8 * scale, 20 * scale), grey($"<b>{i + 1}</b>  {g.shortText}"), keyStyle);
                GUI.Label(new Rect(r.x + 6 * scale, r.y + 18 * scale, bw - 8 * scale, 22 * scale), grey(selected ? $"<b>{g.displayName}</b>" : g.displayName), nameStyle);
                GUI.Label(new Rect(r.x + 6 * scale, r.y, bw - 8 * scale, bh - 6 * scale),
                    unlocked ? $"<color=#cccccc>RMB: {WeaponSettings.Name(g.special)}</color>" : "<color=#777777>locked · Tab: achievements</color>", specialStyle);
                x += bw + gap;
            }
            DrawHookBox(weapons, x, y, bh, keyStyle, nameStyle);
        }

        /// <summary>The HA hook item (E), a small box right of the guns. Its fill shows the cooldown.</summary>
        void DrawHookBox(CommanderWeapons weapons, float x, float y, float bh, GUIStyle keyStyle, GUIStyle nameStyle)
        {
            if (!session.IsWeaponUnlocked(WeaponKind.Hook)) return;
            float bw = 92 * scale;
            var r = new Rect(x + 6 * scale, y, bw, bh);
            var col = WeaponSettings.ColorOf(WeaponKind.Hook);
            float cd = weapons.Cooldown01(WeaponKind.Hook);
            var old = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.06f, 0.75f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(col.r, col.g, col.b, cd > 0f ? 0.15f : 0.35f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * (1f - cd), r.height), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(r.x + 6 * scale, r.y + 2 * scale, bw - 8 * scale, 20 * scale), "<b>E</b>  Item", keyStyle);
            GUI.Label(new Rect(r.x + 6 * scale, r.y + 18 * scale, bw - 8 * scale, 22 * scale), cd > 0f ? "<color=#999999>HA hook</color>" : "<b>HA hook</b>", nameStyle);
        }

        static Texture2D dropletTexture, vignetteTexture, markTexture;
        int shownPoints;
        float pointsGainedAt = -999f;

        /// <summary>
        /// Being hurt (game feel): red at the edges of the screen instead of over the whole view, a red mark
        /// pointing to where the hit came from, and a slow red pulse when health is low.
        /// </summary>
        void DrawHurt(Commander c)
        {
            if (c == null) return;
            var old = GUI.color;
            float since = Time.time - c.LastHurtTime;
            float a = since < 0.35f ? 0.55f * (1f - since / 0.35f) : 0f;
            float low = c.IsAlive ? c.Health / Mathf.Max(1f, c.MaxHealth) : 0f;
            if (c.IsAlive && low < 0.35f) a = Mathf.Max(a, (0.35f - low) / 0.35f * (0.25f + 0.15f * Mathf.Sin(Time.time * 7f)));
            if (a > 0.01f)
            {
                GUI.color = new Color(0.85f, 0f, 0.1f, a);
                GUI.DrawTexture(new Rect(0, 0, W, H), VignetteTexture(), ScaleMode.StretchToFill);
            }

            // Direction marks: a red bar around the crosshair, on the side the hit came from.
            var fwd = c.FlatForward;
            float radius = Mathf.Min(W, H) * 0.22f;
            var marks = Commander.HurtMarks;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                float age = Time.time - marks[i].time;
                if (age > 1.2f) { marks.RemoveAt(i); continue; }
                var to = (marks[i].from - c.Position).WithY(0f);
                if (to.sqrMagnitude < 0.01f) continue;
                float angle = Vector3.SignedAngle(fwd, to, Vector3.up);   // 0 = ahead, 90 = right, 180 = behind
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(angle, new Vector2(W / 2f, H / 2f));
                GUI.color = new Color(1f, 0.15f, 0.2f, 0.9f * (1f - age / 1.2f));
                float mw = 150f * scale, mh = 26f * scale;
                GUI.DrawTexture(new Rect(W / 2f - mw / 2f, H / 2f - radius - mh / 2f, mw, mh), MarkTexture());
                GUI.matrix = matrix;
            }
            GUI.color = old;
        }

        /// <summary>"+0.5" floating up from immune cells you killed (Effects.FloatText).</summary>
        void DrawFloatingTexts()
        {
            var cam = Commander.Instance != null ? Commander.Instance.Eye : Camera.main;
            var texts = Effects.Texts;
            if (cam == null || texts.Count == 0) return;
            var style = new GUIStyle(centered) { fontSize = Mathf.RoundToInt(22 * scale), fontStyle = FontStyle.Bold };
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                float t = (Time.time - texts[i].time) / Effects.TextLife;
                if (t >= 1f) { texts.RemoveAt(i); continue; }
                var p = cam.WorldToScreenPoint(texts[i].position + Vector3.up * t * 1.2f);
                if (p.z <= 0f || p.z > 60f) continue;
                var col = texts[i].color; col.a = 1f - t * t;
                string hex = ColorUtility.ToHtmlStringRGBA(col);
                GUI.Label(new Rect(p.x - 60, H - p.y - 16 * scale, 120, 32 * scale), $"<color=#{hex}>{texts[i].text}</color>", style);
            }
        }

        /// <summary>Clear in the middle, solid at the edges (drawn once in code).</summary>
        static Texture2D VignetteTexture()
        {
            if (vignetteTexture != null) return vignetteTexture;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            t.SetPixels(px);
            t.Apply();
            vignetteTexture = t;
            return t;
        }

        /// <summary>A soft curved bar for the damage direction marks.</summary>
        static Texture2D MarkTexture()
        {
            if (markTexture != null) return markTexture;
            const int w = 96, h = 16;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;            // -1..1 along the bar
                float bend = (1f - u * u) * 0.35f;              // curved like a piece of a ring
                float v = (y + 0.5f) / h - bend;                // 0 = bottom
                float across = 1f - Mathf.Abs(v - 0.45f) / 0.3f;
                float along = 1f - Mathf.Pow(Mathf.Abs(u), 3f);
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(across) * Mathf.Clamp01(along));
            }
            t.SetPixels(px);
            t.Apply();
            markTexture = t;
            return t;
        }

        /// <summary>Soft blobs, like droplets on a lens (drawn once in code).</summary>
        static Texture2D DropletTexture()
        {
            if (dropletTexture != null) return dropletTexture;
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            var rnd = new System.Random(7);
            for (int k = 0; k < 70; k++)
            {
                float cx = (float)rnd.NextDouble() * n, cy = (float)rnd.NextDouble() * n, r = 4f + (float)rnd.NextDouble() * 22f;
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(n - 1, (int)(cx + r));
                int y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(n - 1, (int)(cy + r));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                    if (d > 1f) continue;
                    float a = (1f - d * d) * 0.55f;
                    var c = px[y * n + x];
                    px[y * n + x] = new Color(0.92f, 0.96f, 1f, Mathf.Max(c.a, a));
                }
            }
            t.SetPixels(px);
            t.Apply();
            dropletTexture = t;
            return t;
        }

        // ---------- Body map: where you are inside Ali, instead of a game-style minimap ----------

        static Texture2D bodyTexture, gutTexture, dotTexture;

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

        /// <summary>
        /// The body map for the gut routes (step 6): Ali's hand up by his mouth, the food pipe, the stomach
        /// (on his left, so the viewer's right) and the coiled small intestine.
        /// </summary>
        static Texture2D GutTexture()
        {
            if (gutTexture != null) return gutTexture;
            const int w = 128, h = 192;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fy = h - 1 - y;
                bool head = Sq((x - 64f) / 27f) + Sq((fy - 38f) / 33f) <= 1f;
                bool neck = x >= 52 && x <= 76 && fy >= 66 && fy <= 96;
                bool chest = fy >= 92 && Mathf.Abs(x - 64f) <= 58f - Mathf.Max(0f, 104f - fy) * 1.4f;
                bool hand = Sq((x - 18f) / 13f) + Sq((fy - 60f) / 17f) <= 1f;
                bool arm = x >= 10 && x <= 22 && fy >= 72 && fy <= 120;
                bool mouth = Mathf.Abs(x - 64f) <= 8f && Mathf.Abs(fy - 52f) <= 3f;
                bool pipe = Mathf.Abs(x - 64f) <= 3f && fy >= 52f && fy <= 112f;
                bool stomach = Sq((x - 76f) / 15f) + Sq((fy - 120f) / 11f) <= 1f;
                // The small intestine: a loose coil below the stomach.
                float gx = x - 62f, gy = fy - 152f;
                float ring = Mathf.Sqrt(gx * gx / 1.4f + gy * gy);
                bool gut = gy > -24f && gy < 24f && Mathf.Abs(gx) < 34f && (Mathf.Abs(ring - 20f) < 3.5f || Mathf.Abs(ring - 11f) < 3.5f || Mathf.Abs(Mathf.Sin(gx * 0.35f) * 5f + gy) < 2.5f && ring < 8f);
                Color c = Color.clear;
                if (head || neck || chest) c = new Color(1f, 0.85f, 0.85f, 0.22f);
                if (hand || arm) c = new Color(1f, 0.85f, 0.75f, 0.4f);
                if (stomach || gut) c = new Color(1f, 0.6f, 0.5f, 0.42f);
                if (mouth || pipe) c = new Color(1f, 0.7f, 0.75f, 0.55f);
                px[y * w + x] = c;
            }
            t.SetPixels32(px);
            t.Apply();
            return gutTexture = t;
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
            GUI.DrawTexture(new Rect(mx, my, mw, mh), session.Config.bodyMap == BodyMapStyle.Gut ? GutTexture() : BodyTexture());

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
        // ---------- Act 3: boss bar, fever, dendritic cell on the run (step 2.2b) ----------

        void DrawActThree(Commander c)
        {
            var body = BodyEvents.Instance;
            if (body == null) return;

            // Boss health, under the day panel.
            var boss = body.Boss;
            if (boss != null && boss.IsAlive)
            {
                float bw = 520 * scale, bx = W / 2 - bw / 2, by = 86 * scale;
                Panel(new Rect(bx - 6, by - 4, bw + 12, 46 * scale));
                GUI.Label(new Rect(bx, by - 2, bw, 22 * scale), $"<b>{boss.Definition.displayName}</b>", centered);
                Bar(new Rect(bx, by + 22 * scale, bw, 14 * scale), boss.Health / boss.MaxHealth, new Color(1f, 0.35f, 0.3f));
            }

            // Fever, under the day panel (and under the boss bar if there is one).
            if (body.FeverOn)
                GUI.Label(new Rect(W / 2 - 260 * scale, (boss != null && boss.IsAlive ? 136 : 84) * scale, 520 * scale, 24 * scale),
                    $"<color=#ff9a6a>Fever {body.Temperature:0.0} C: cells copy viruses slower</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            // A dendritic cell carrying a sample: a pink arrow and how far it is.
            if (c == null || !c.IsAlive) return;
            ImmuneCell runner = null;
            float best = float.MaxValue;
            foreach (var u in Unit.Blue)
                if (u is ImmuneCell ic && ic.CarryingSample)
                {
                    float d = (ic.transform.position - c.transform.position).sqrMagnitude;
                    if (d < best) { best = d; runner = ic; }
                }
            if (runner == null) return;
            var to = runner.transform.position - c.transform.position; to.y = 0f;
            GUI.Label(new Rect(0, H * 0.18f, W, 30 * scale), $"<color=#ffb3ff>Dendritic cell with a sample: {Mathf.RoundToInt(to.magnitude)} m. Catch it!</color>", centered);
            if (to.magnitude < 6f) return;
            var local = c.transform.InverseTransformDirection(to.normalized);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            var pos = new Vector2(W / 2, H / 2) + new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), -Mathf.Cos(angle * Mathf.Deg2Rad)) * (H * 0.3f);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pos);
            GUI.Label(new Rect(pos.x - 30, pos.y - 30, 60, 60), "<color=#ff8cff>^</color>", big);
            GUI.matrix = m;
        }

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

        // ---------- Mutation screen: one column per kind, everything visible at once ----------

        static readonly MutationCategory[] Columns =
            { MutationCategory.Copying, MutationCategory.GettingThrough, MutationCategory.Hiding, MutationCategory.FightingBack, MutationCategory.Armour };
        static readonly Dictionary<MutationCategory, Texture2D> categoryIcons = new Dictionary<MutationCategory, Texture2D>();

        void DrawTab()
        {
            float w = Mathf.Min(W - 40, 1440 * scale), h = Mathf.Min(H - 40, 660 * scale);
            float x = (W - w) / 2, y = (H - h) / 2;
            Panel(new Rect(x, y, w, h), 0.9f);
            DrawTabPages(x, y);
            if (tabPage == TabPage.Achievements)
            {
                DrawAchievements(x, y, w, h);
                DrawTabButtons(x, y, w, h);
                return;
            }
            if (tabPage == TabPage.Encyclopedia)
            {
                DrawEncyclopedia(x, y, w, h);
                DrawTabButtons(x, y, w, h);
                return;
            }
            if (session.IsDefense)
            {
                DrawDefenseShop(x, y, w, h);
                DrawTabButtons(x, y, w, h);
                return;
            }
            GUI.Label(new Rect(x, y + 8 * scale, w, 40 * scale), "Mutations", title);
            GUI.Label(new Rect(x, y + 48 * scale, w, 28 * scale),
                $"<b>{session.MutationPoints}</b> points   ·   the game is paused while you choose   ·   mouse over a card to learn more", centered);

            // Columns.
            var mutations = session.Config.mutations;
            float pad = 18 * scale, gap = 14 * scale;
            float colW = (w - pad * 2 - gap * (Columns.Length - 1)) / Columns.Length;
            float top = y + 88 * scale, infoH = 92 * scale, bottomH = 66 * scale;
            float areaH = h - (top - y) - infoH - bottomH - 10 * scale;
            int most = 1;
            foreach (var c in Columns)
            {
                int n = 0;
                foreach (var m in mutations) if (m != null && MutationInfo.CategoryOf(m) == c) n++;
                most = Mathf.Max(most, n);
            }
            float headH = 54 * scale;
            float cardH = Mathf.Min(122 * scale, (areaH - headH - gap * most) / most);

            MutationDefinition hovered = null;
            var mouse = Event.current.mousePosition;
            for (int ci = 0; ci < Columns.Length; ci++)
            {
                var cat = Columns[ci];
                var col = MutationInfo.ColorOf(cat);
                float cx = x + pad + ci * (colW + gap);
                // Column header: icon, name, what it is for.
                var old = GUI.color;
                GUI.color = col;
                GUI.DrawTexture(new Rect(cx, top + 4 * scale, 40 * scale, 40 * scale), CategoryIcon(cat));
                GUI.color = old;
                GUI.Label(new Rect(cx + 48 * scale, top, colW - 48 * scale, 26 * scale), $"<b>{MutationInfo.Title(cat)}</b>", label);
                GUI.Label(new Rect(cx + 48 * scale, top + 24 * scale, colW - 48 * scale, 24 * scale), $"<color=#bbbbbb>{MutationInfo.Subtitle(cat)}</color>", small);

                float cy = top + headH;
                foreach (var m in mutations)
                {
                    if (m == null || MutationInfo.CategoryOf(m) != cat) continue;
                    var card = new Rect(cx, cy, colW, cardH);
                    if (card.Contains(mouse)) hovered = m;
                    DrawMutationCard(m, card, col, card.Contains(mouse));
                    cy += cardH + gap;
                }
            }

            // Info bar: the full explanation of the card under the mouse.
            var info = new Rect(x + pad, y + h - bottomH - infoH, w - pad * 2, infoH - 8 * scale);
            Panel(info, 0.5f);
            if (hovered != null)
            {
                string why = session.IsBought(hovered) ? null : session.WhyCantBuy(hovered);
                GUI.Label(new Rect(info.x + 10 * scale, info.y + 6 * scale, info.width - 20 * scale, info.height - 10 * scale),
                    $"<b>{hovered.displayName}.</b> {hovered.description}" + (why != null ? $"\n<color=#ffb27a>{why}</color>" : ""), small);
            }
            else
                GUI.Label(new Rect(info.x + 10 * scale, info.y + 6 * scale, info.width - 20 * scale, info.height - 10 * scale),
                    "<color=#bbbbbb>Click a card to mutate. Some need another one first; two of them can't be owned together.</color>", small);

            DrawTabButtons(x, y, w, h);
        }

        void DrawTabButtons(float x, float y, float w, float h)
        {
            float pad = 18 * scale, bottomH = 66 * scale;
            float by = y + h - bottomH + 6 * scale;
            if (session.Phase == MatchPhase.Calm && GUI.Button(new Rect(x + pad, by, 300 * scale, 48 * scale), "Start the next wave now", button))
            {
                if (session.IsDefense) DefenseMode.Instance.StartWaveNow(); else session.Waves.StartWaveNow();
                screen = Screen.Playing; SetPlayMode(true);
            }
            if (GUI.Button(new Rect(x + w - pad - 200 * scale, by, 200 * scale, 48 * scale), "Back (Tab)", button))
            {
                screen = Screen.Playing; SetPlayMode(true);
            }
        }

        // ---------- Encyclopedia page of the Tab screen (section 13) ----------

        enum TabPage { Mutations, Encyclopedia, Achievements }
        TabPage tabPage;
        Encyclopedia.Entry selectedEntry;

        void DrawTabPages(float x, float y)
        {
            float bw = 150 * scale, bh = 32 * scale, bx = x + 18 * scale, by = y + 12 * scale;
            var old = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                var page = (TabPage)i;
                GUI.color = tabPage == page ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                string text = page == TabPage.Mutations ? (session.IsDefense ? "Shop" : "Mutations") : page == TabPage.Encyclopedia ? "Encyclopedia" : "Achievements";
                if (page == TabPage.Encyclopedia && Encyclopedia.Instance != null)
                    text += $" {Encyclopedia.Instance.MetCount}";
                if (page == TabPage.Achievements && Achievements.Instance != null)
                    text += $" {Achievements.Instance.EarnedCount}";
                if (GUI.Button(new Rect(bx + i * (bw + 8 * scale), by, bw, bh), text, button)) tabPage = page;
            }
            GUI.color = old;
        }

        void DrawAchievements(float x, float y, float w, float h)
        {
            var ach = Achievements.Instance;
            GUI.Label(new Rect(x, y + 8 * scale, w, 40 * scale), "Achievements", title);
            if (ach == null) return;
            float best = ach.BestTime();
            GUI.Label(new Rect(x, y + 48 * scale, w, 28 * scale),
                $"<b>{ach.EarnedCount}</b> of {Achievements.All.Length}   ·   fastest time to make Ali sick ({session.Config.routeName}): <b>{(best < 0f ? "no win yet" : FormatTime(best))}</b>", centered);

            float pad = 18 * scale, gap = 10 * scale, top = y + 92 * scale;
            float colW = (w - pad * 2 - gap) / 2f, rowH = 58 * scale;
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                var a = Achievements.All[i];
                bool have = ach.Has(a.id);
                bool later = !string.IsNullOrEmpty(a.comesWith);
                var r = new Rect(x + pad + (i % 2) * (colW + gap), top + (i / 2) * (rowH + gap), colW, rowH);
                var old = GUI.color;
                GUI.color = new Color(0.12f, 0.04f, 0.1f, have ? 1f : 0.75f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = have ? new Color(1f, 0.82f, 0.3f) : new Color(0.35f, 0.35f, 0.35f);
                GUI.DrawTexture(new Rect(r.x, r.y, 6 * scale, r.height), Texture2D.whiteTexture);
                GUI.color = old;
                string name = have ? $"<b>{a.name}</b>  <color=#ffd34d>done</color>" : later ? $"<color=#888888>{a.name}</color>" : a.name;
                string how = later ? $"<color=#777777>{a.how} (comes with {a.comesWith})</color>" : $"<color=#bbbbbb>{a.how}</color>";
                string gun = ach.OpensGun(a.id, out int key);
                if (gun != null) how += have ? $"  <color=#9fe8ff>Opened: {gun} ({key})</color>" : $"  <color=#9fe8ff>Opens: {gun} ({key})</color>";
                GUI.Label(new Rect(r.x + 14 * scale, r.y + 4 * scale, r.width - 20 * scale, 26 * scale), name, label);
                GUI.Label(new Rect(r.x + 14 * scale, r.y + 30 * scale, r.width - 20 * scale, 24 * scale), how, small);
            }
        }

        static readonly string[] EncyclopediaGroups = { "Your viruses", "Immune system", "The body" };

        void DrawEncyclopedia(float x, float y, float w, float h)
        {
            var book = Encyclopedia.Instance;
            GUI.Label(new Rect(x, y + 8 * scale, w, 40 * scale), "Encyclopedia", title);
            if (book == null) return;
            int found = 0;
            foreach (var e in book.Entries) if (book.IsMet(e)) found++;
            GUI.Label(new Rect(x, y + 48 * scale, w, 28 * scale),
                $"Found <b>{found}</b> of {book.Entries.Count}   ·   click a card to read it   ·   saved on this computer", centered);

            float pad = 18 * scale, gap = 14 * scale, infoH = 130 * scale, bottomH = 66 * scale;
            float top = y + 90 * scale;
            float colW = (w - pad * 2 - gap * 2) / 3f, tileH = 38 * scale;
            var mouse = Event.current.mousePosition;
            for (int gi = 0; gi < EncyclopediaGroups.Length; gi++)
            {
                float cx = x + pad + gi * (colW + gap), cy = top;
                GUI.Label(new Rect(cx, cy, colW, 26 * scale), $"<b>{EncyclopediaGroups[gi]}</b>", label);
                cy += 32 * scale;
                foreach (var e in book.Entries)
                {
                    if (e.group != EncyclopediaGroups[gi]) continue;
                    if (cy + tileH > y + h - bottomH - infoH - 8 * scale) break;
                    bool known = book.IsMet(e);
                    var r = new Rect(cx, cy, colW, tileH);
                    bool hover = r.Contains(mouse);
                    var old = GUI.color;
                    GUI.color = new Color(0.12f, 0.04f, 0.1f, selectedEntry == e ? 1f : hover ? 0.95f : 0.8f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = known ? e.color : new Color(0.4f, 0.4f, 0.4f);
                    GUI.DrawTexture(new Rect(r.x, r.y, 6 * scale, r.height), Texture2D.whiteTexture);
                    GUI.color = old;
                    GUI.Label(new Rect(r.x + 14 * scale, r.y + 8 * scale, r.width - 20 * scale, 24 * scale),
                        known ? e.name : "<color=#777777>???</color>", label);
                    if (hover && Event.current.type == EventType.MouseDown && known)
                    {
                        selectedEntry = e;
                        book.Open(e);
                        Event.current.Use();
                    }
                    cy += tileH + 6 * scale;
                }
            }

            var info = new Rect(x + pad, y + h - bottomH - infoH, w - pad * 2, infoH - 8 * scale);
            Panel(info, 0.5f);
            string text = selectedEntry != null
                ? $"<b>{selectedEntry.name}.</b> {selectedEntry.text}"
                : "<color=#bbbbbb>Cards appear as you meet things in the body. ??? = not met yet.</color>";
            GUI.Label(new Rect(info.x + 10 * scale, info.y + 6 * scale, info.width - 20 * scale, info.height - 10 * scale), text, small);
        }

        void DrawMutationCard(MutationDefinition m, Rect r, Color col, bool hover)
        {
            bool have = session.IsBought(m);
            string why = have ? null : session.WhyCantBuy(m);
            bool canBuy = !have && why == null;

            // Card background: tinted when owned, brighter under the mouse, dim when it can't be bought.
            var old = GUI.color;
            GUI.color = have ? new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f, 0.95f)
                      : new Color(0.16f, 0.12f, 0.16f, hover ? 1f : 0.92f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = canBuy || have ? col : new Color(0.45f, 0.45f, 0.45f);
            GUI.DrawTexture(new Rect(r.x, r.y, 5 * scale, r.height), Texture2D.whiteTexture);   // colour strip
            float icon = Mathf.Min(56 * scale, r.height - 16 * scale);
            GUI.DrawTexture(new Rect(r.x + 12 * scale, r.y + 8 * scale, icon, icon), m.icon != null ? m.icon : CategoryIcon(MutationInfo.CategoryOf(m)));
            GUI.color = old;

            float tx = r.x + 20 * scale + icon, tw = r.xMax - tx - 8 * scale;
            // Long names shrink to fit on one line instead of being cut off.
            var nameStyle = new GUIStyle(label) { wordWrap = false, clipping = TextClipping.Overflow };
            var nameContent = new GUIContent($"<b>{m.displayName}</b>");
            float nameW = tw - 50 * scale;
            while (nameStyle.fontSize > 11 && nameStyle.CalcSize(nameContent).x > nameW) nameStyle.fontSize--;
            GUI.Label(new Rect(tx, r.y + 4 * scale, nameW, 26 * scale), nameContent, nameStyle);
            GUI.Label(new Rect(r.xMax - 58 * scale, r.y + 4 * scale, 50 * scale, 26 * scale), $"<b>{m.cost}</b> pt", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
            GUI.Label(new Rect(tx, r.y + 30 * scale, tw, r.height - 58 * scale), MutationInfo.Short(m), small);

            string status = have ? "<color=#9dff9d><b>YOURS</b></color>"
                          : canBuy ? "<color=#ffe27a><b>CLICK TO MUTATE</b></color>"
                          : $"<color=#999999>{ShortWhy(m, why)}</color>";
            GUI.Label(new Rect(tx, r.yMax - 26 * scale, tw, 24 * scale), status, small);

            if (canBuy && GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                if (session.Buy(m)) Radio.Say($"Mutation: {m.displayName}!");
            }
        }

        string ShortWhy(MutationDefinition m, string why)
        {
            if (m.requires != null && !session.IsBought(m.requires)) return $"Needs {m.requires.displayName}";
            if (session.MutationPoints < m.cost) return $"Needs {m.cost - session.MutationPoints} more pt";
            return why ?? "";
        }

        /// <summary>Placeholder pictures, one per kind, drawn in code until there is real art.</summary>
        static Texture2D CategoryIcon(MutationCategory c)
        {
            if (categoryIcons.TryGetValue(c, out var t) && t != null) return t;
            const int s = 64;
            t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d; // distance outside the shape (<0 inside)
                switch (c)
                {
                    case MutationCategory.Copying:
                        // Two viruses side by side: one becomes two.
                        d = Mathf.Min(Ring(p, new Vector2(23, 32), 13, 3.5f), Disc(p, new Vector2(43, 32), 13));
                        break;
                    case MutationCategory.GettingThrough:
                    {
                        // An arrow through a wall of mucus.
                        float wall = Mathf.Max(Mathf.Abs(p.x - 30) - 4, Mathf.Abs(p.y - 32) - 24);
                        float shaft = Mathf.Max(Mathf.Abs(p.y - 32) - 4, Mathf.Max(8 - p.x, p.x - 44));
                        float head = Mathf.Max(p.x - 58, Mathf.Abs(p.y - 32) - (58 - p.x) * 0.8f);
                        head = Mathf.Max(head, 42 - p.x);
                        d = Mathf.Min(Mathf.Min(shaft, head), wall + (Mathf.Abs(p.y - 32) < 7 ? 99 : 0));
                        break;
                    }
                    case MutationCategory.Weapons:
                    {
                        // A crosshair: a ring with four ticks.
                        float ring = Ring(p, new Vector2(32, 32), 18, 3f);
                        float v = Mathf.Max(Mathf.Abs(p.x - 32) - 3f, Mathf.Abs(Mathf.Abs(p.y - 32) - 20) - 9f);
                        float hz = Mathf.Max(Mathf.Abs(p.y - 32) - 3f, Mathf.Abs(Mathf.Abs(p.x - 32) - 20) - 9f);
                        d = Mathf.Min(Mathf.Min(ring, Disc(p, new Vector2(32, 32), 4)), Mathf.Min(v, hz));
                        break;
                    }
                    case MutationCategory.Armour:
                    {
                        // A shield.
                        float top = p.y - 54f;
                        float side = Mathf.Abs(p.x - 32f) - 20f * Mathf.Clamp01((p.y - 8f) / 22f);
                        d = Mathf.Max(top, side);
                        break;
                    }
                    case MutationCategory.Hiding:
                    {
                        // A virus whose coat is broken up (a changed shape): a dashed ring around a dot.
                        float ang = Mathf.Atan2(p.y - 32, p.x - 32);
                        bool gap = Mathf.Repeat(ang * 8f / Mathf.PI, 2f) < 0.7f;
                        d = Mathf.Min(gap ? 99 : Ring(p, new Vector2(32, 32), 22, 4f), Disc(p, new Vector2(32, 32), 8));
                        break;
                    }
                    default:
                    {
                        // A spiky virus.
                        float ang = Mathf.Atan2(p.y - 32, p.x - 32);
                        float spikes = 18 + 9 * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 6f);
                        d = Vector2.Distance(p, new Vector2(32, 32)) - spikes;
                        break;
                    }
                }
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
            t.SetPixels32(px);
            t.Apply();
            categoryIcons[c] = t;
            return t;
        }

        static float Disc(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;
        static float Ring(Vector2 p, Vector2 c, float r, float thick) => Mathf.Abs(Vector2.Distance(p, c) - r) - thick;

        static readonly string[,] Controls =
        {
            { "W A S D", "move" },
            { "Mouse", "look" },
            { "Shift", "sprint" },
            { "Space", "jump" },
            { "1 2 3 4", "choose a gun (each fires a different flu particle)" },
            { "Left click", "shoot: every shot is a virus from your army" },
            { "Right click", "the gun's special (budding burst, PB1-F2 slam, NS1, NA)" },
            { "E", "HA hook: grab a wall or cell and pull yourself to it" },
            { "F", "switch the virus strain you shoot" },
            { "R", "call everyone nearby back (more ammo)" },
            { "G", "army holds this spot / follows you" },
            { "Q", "knife (3 in a row = heavy hit)" },
            { "Tab", "mutations (the game waits)" },
            { "Esc", "pause / resume" },
        };

        /// <summary>The attack controls, with this route's microbe and special names (step 6).</summary>
        string[,] AttackControls()
        {
            var t = (string[,])Controls.Clone();
            for (int i = 0; i < t.GetLength(0); i++)
            {
                if (t[i, 0] == "1 2 3 4") t[i, 1] = $"choose a gun (each fires a different {session.Config.microbeName} particle)";
                else if (t[i, 0] == "Right click")
                    t[i, 1] = $"the gun's special ({WeaponSettings.Name(WeaponKind.Budding)}, {WeaponSettings.Name(WeaponKind.Slam)}, " +
                              $"{WeaponSettings.Name(WeaponKind.Silencer)}, {WeaponSettings.Name(WeaponKind.Spray)})";
                else if (t[i, 0] == "E") t[i, 1] = $"{WeaponSettings.Name(WeaponKind.Hook)}: grab a wall or cell and pull yourself to it";
            }
            return t;
        }

        bool showControls;

        void DrawControls(Rect r)
        {
            Panel(r, 0.85f);
            GUI.Label(new Rect(r.x, r.y + 14 * scale, r.width, 44 * scale), "Controls", title);
            var table = session.IsDefense ? DefenseControlTable : AttackControls();
            float y = r.y + 70 * scale, row = Mathf.Min(30 * scale, (r.height - 150 * scale) / table.GetLength(0));
            var keyStyle = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < table.GetLength(0); i++)
            {
                GUI.Label(new Rect(r.x + 10 * scale, y, 150 * scale, row), $"<b><color=#ffd27a>{table[i, 0]}</color></b>", keyStyle);
                GUI.Label(new Rect(r.x + 172 * scale, y, r.width - 182 * scale, row), table[i, 1], new GUIStyle(small) { alignment = TextAnchor.MiddleLeft });
                y += row;
            }
        }

        void DrawPause()
        {
            float w = 520 * scale, h = 534 * scale, x = (W - w) / 2, y = (H - h) / 2;
            if (showControls)
            {
                DrawControls(new Rect(x, y, w, h));
                if (GUI.Button(new Rect(x + 30 * scale, y + h - 66 * scale, w - 60 * scale, 50 * scale), "Back", button)
                    || GameInput.TabDown) showControls = false;
                return;
            }
            Panel(new Rect(x, y, w, h), 0.85f);
            GUI.Label(new Rect(x, y + 14 * scale, w, 44 * scale), "Paused", title);
            float by = y + 80 * scale;
            if (GUI.Button(new Rect(x + 30 * scale, by, w - 60 * scale, 50 * scale), "Resume", button)) { screen = Screen.Playing; SetPlayMode(true); }
            by += 64 * scale;
            if (GUI.Button(new Rect(x + 30 * scale, by, w - 60 * scale, 50 * scale), "Controls", button)) showControls = true;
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
            float w = 700 * scale, x = (W - w) / 2, y = H * 0.1f;
            string head = session.IsDefense
                ? (session.Result == MatchResult.Win ? "ALI IS GETTING BETTER. YOU WIN!" : session.Result == MatchResult.Quit ? "MATCH ENDED" : "THE FLU WON")
                : (session.Result == MatchResult.Win ? "ALI IS SICK. YOU WIN!" : session.Result == MatchResult.Quit ? "MATCH ENDED" : "THE BODY WON");
            GUI.Label(new Rect(0, y, W, 70 * scale), head, big); y += 80 * scale;
            GUI.Label(new Rect(x, y, w, 90 * scale), session.ResultReason, centered); y += 100 * scale;

            var r = logger != null ? logger.Current : null;
            if (r != null)
            {
                if (session.IsDefense) GUI.Label(new Rect(x, y, w, 160 * scale), DefenseStats(r), centered);
                else GUI.Label(new Rect(x, y, w, 160 * scale),
                    $"Time {FormatTime(r.durationSeconds)} · reached day {r.dayReached} · waves survived {r.wavesSurvived}\n" +
                    $"Regions captured {r.regionsCaptured} · lost {r.regionsLost} · retreats {r.retreats}\n" +
                    $"Cells infected {r.cellsInfected} · viruses fired {r.unitsFiredTotal} · lost to the immune system {r.unitsLostToImmuneSystem}",
                    centered);
                y += 120 * scale;

                // New achievements and records (section 13.5).
                var ach = Achievements.Instance;
                if (ach != null && (ach.EarnedThisMatch.Count > 0 || ach.NewRecordThisMatch))
                {
                    var names = new List<string>();
                    foreach (var id in ach.EarnedThisMatch)
                    {
                        var info = System.Array.Find(Achievements.All, a => a.id == id);
                        if (info != null) names.Add(info.name);
                    }
                    string line = names.Count > 0 ? "<color=#ffd34d>Achievement: " + string.Join(", ", names) + "</color>" : "";
                    if (ach.NewRecordThisMatch) line += (line.Length > 0 ? "   ·   " : "") + $"<color=#ffd34d>New record: {FormatTime(r.durationSeconds)}</color>";
                    GUI.Label(new Rect(x, y, w, 26 * scale), line, centered);
                    y += 32 * scale;
                }

                // The doctor's report (section 13): what really happened, in 3 lines.
                var report = session.IsDefense ? DefenseReport() : DoctorReport.Lines(r);
                if (report.Length > 0)
                {
                    float rh = 150 * scale;
                    Panel(new Rect(x - 10 * scale, y, w + 20 * scale, rh), 0.55f);
                    GUI.Label(new Rect(x, y + 6 * scale, w, 24 * scale), "<color=#9fe8ff>DOCTOR'S REPORT</color>", small);
                    GUI.Label(new Rect(x, y + 28 * scale, w, rh - 30 * scale), "- " + string.Join("\n- ", report), small);
                    y += rh + 16 * scale;
                }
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
