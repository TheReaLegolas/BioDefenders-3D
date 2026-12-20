using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// The defense-mode screens (design 14, plan_step_4.md): the mode choice on the start screen, the HUD
    /// (healthy-cell pile, energy, your army, how infected each area is), the shop page of Tab, and the end screen lines.
    /// </summary>
    public partial class GameUI
    {
        GameMode chosenMode = GameMode.Attack;
        static readonly List<Unit> cardUnits = new List<Unit>();

        /// <summary>Defense cards: the viruses coming in, then your own cells.</summary>
        List<Unit> DefenseCardUnits()
        {
            cardUnits.Clear();
            cardUnits.AddRange(Unit.Red);
            cardUnits.AddRange(Unit.Blue);
            return cardUnits;
        }

        /// <summary>The shop card: the defense text (written from the immune system's side), else the attack card.</summary>
        static string ShopText(UnitDefinition d) => !string.IsNullOrEmpty(d.defenseCardText) ? d.defenseCardText : d.cardText ?? "";

        string CardText(UnitDefinition d) => d == null ? "" : session.IsDefense ? d.defenseCardText : d.cardText;

        const string DefenseControls =
            "WASD move · Mouse look · Shift sprint · Space jump\n" +
            "1-4 choose a kind of cell · Left click throw it (it guards where it lands) · R call your cells back\n" +
            "G hold / follow · F fever on/off · Q knife · E HA hook · Tab shop · Esc pause\n" +
            "Carry virus samples (they drop when your cells destroy a virus) to the green lymph node";

        static readonly string[,] DefenseControlTable =
        {
            { "WASD", "Move" }, { "Mouse", "Look" }, { "Shift", "Sprint" }, { "Space", "Jump" },
            { "1-4", "Choose a kind of immune cell" },
            { "Left click", "Throw a cell: it guards the spot where it lands" },
            { "R", "Call your cells back to you" },
            { "G", "Your cells hold this spot / follow you" },
            { "F", "Fever on / off (slows the virus, costs energy)" },
            { "Walk over", "Pick up a virus sample; carry it to the lymph node" },
            { "Q", "Knife (hits viruses)" },
            { "E", "Hook: fly to a wall" },
            { "Tab", "Shop (the game waits)" },
            { "Esc", "Pause" },
        };

        /// <summary>Defense opens after the first win (design 14). Always open in the Unity editor, for testing.</summary>
        bool DefenseUnlocked(string participantCode)
        {
            if (session.Config.defense == null) return false;
            return Application.isEditor || Achievements.HasWon(participantCode, session.Config.routeId);
        }

        float DrawModeChoice(float x, float y, float w)
        {
            if (session.Config.defense == null) return y;
            float half = (w - 10 * scale) / 2f;
            var old = GUI.color;
            GUI.color = chosenMode == GameMode.Attack ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            if (GUI.Button(new Rect(x, y, half, 40 * scale), "Attack: you are the flu", button)) { chosenMode = GameMode.Attack; startError = ""; }
            GUI.color = chosenMode == GameMode.Defense ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            if (GUI.Button(new Rect(x + half + 10 * scale, y, half, 40 * scale), "Defense: you are the immune system", button)) { chosenMode = GameMode.Defense; startError = ""; }
            GUI.color = old;
            return y + 50 * scale;
        }

        // ---------- HUD ----------

        void DrawDefenseHud(Commander c)
        {
            var d = DefenseMode.Instance;
            if (d == null || d.S == null) return;

            // Top centre: day, phase, ticker.
            string phase = session.Phase == MatchPhase.Calm
                ? $"Calm · flu arrives in {Mathf.CeilToInt(Mathf.Max(0f, d.PhaseEndsAt - Time.time))} s"
                : session.Phase == MatchPhase.Wave ? $"WAVE · {d.VirusesLeft} viruses · {d.InfectedCells} infected cells" : "";
            Panel(new Rect(W / 2 - 300 * scale, 8 * scale, 600 * scale, 70 * scale));
            GUI.Label(new Rect(W / 2 - 300 * scale, 12 * scale, 600 * scale, 30 * scale),
                $"<b>Day {d.Day}</b> / {d.S.lastWaveDay}   {phase}   {FormatTime(session.ElapsedTime)}", centered);
            if (Time.unscaledTime < tickerUntil)
                GUI.Label(new Rect(W / 2 - 300 * scale, 42 * scale, 600 * scale, 30 * scale), $"<color=#ffd27a>{tickerText}</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            // Top left: the healthy-cell pile and how infected each area is.
            float x = 12 * scale, y = 12 * scale, w = 400 * scale;
            Panel(new Rect(x - 6, y - 6, w + 12, (96 + 28 * session.Regions.Count) * scale));
            float pulse = d.Healthy01 < d.S.loseHealthyBelow + 0.1f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6f) : 1f;
            GUI.Label(new Rect(x, y, w, 28 * scale), $"<b>Ali's healthy cells:</b> {Mathf.RoundToInt(d.Healthy01 * 100)}%", label);
            y += 30 * scale;
            var barRect = new Rect(x, y, w, 18 * scale);
            Bar(barRect, d.Healthy01, Color.Lerp(new Color(1f, 0.3f, 0.3f), new Color(0.45f, 1f, 0.6f), Mathf.InverseLerp(d.S.loseHealthyBelow, 1f, d.Healthy01)) * new Color(1f, 1f, 1f, pulse));
            // The line you must not cross.
            var old = GUI.color;
            GUI.color = new Color(1f, 0.2f, 0.2f, 0.9f);
            GUI.DrawTexture(new Rect(x + w * d.S.loseHealthyBelow - 1, y - 3 * scale, 3 * scale, 24 * scale), Texture2D.whiteTexture);
            GUI.color = old;
            y += 26 * scale;
            GUI.Label(new Rect(x, y, w, 24 * scale), $"<color=#bbbbbb>Below {Mathf.RoundToInt(d.S.loseHealthyBelow * 100)}%, the flu wins.</color>", small);
            y += 30 * scale;
            foreach (var r in session.Regions)
            {
                // How infected each area is (the same measure attack mode uses to capture it).
                GUI.Label(new Rect(x, y, 170 * scale, 24 * scale), r.displayName, small);
                float inf = r.Cells.Count > 0 ? (float)r.CellsTaken / r.Cells.Count : 0f;
                Bar(new Rect(x + 175 * scale, y + 6 * scale, w - 180 * scale, 12 * scale), inf, new Color(0.9f, 0.35f, 0.6f));
                y += 28 * scale;
            }

            // Bottom right: your army.
            var orders = DefenseOrders.Instance;
            var army = d.S.army;
            float aw = 360 * scale, ah = (66 + 26 * army.Count) * scale;
            float ax = W - aw - 12 * scale, ay = H - ah - 12 * scale;
            Panel(new Rect(ax - 6, ay - 6, aw + 12, ah + 12));
            GUI.Label(new Rect(ax, ay, aw, 28 * scale), $"<b>Your immune cells</b> {d.CountAllAllies()}", small);
            ay += 30 * scale;
            GUI.Label(new Rect(ax, ay, aw, 24 * scale), d.Holding ? "Order: <b>HOLD</b> (G)" : "Order: follow (G)", small);
            ay += 28 * scale;
            for (int i = 0; i < army.Count; i++)
            {
                var a = army[i];
                if (a.unit == null) continue;
                bool selected = orders != null && orders.Selected == i;
                bool locked = d.WhyCantBuy(a) != null && d.CountAllies(a.unit, false) == 0 && (d.Day < a.firstDay || (a.needsCarry && !d.CarryDone));
                string text = $"{i + 1}  {a.unit.displayName}  ({d.CountAllies(a.unit, true)} with you · {d.CountAllies(a.unit, false)} in all)";
                GUI.Label(new Rect(ax, ay, aw, 24 * scale),
                    selected ? $"<color=#9fe8ff><b>> {text}</b></color>" : locked ? $"<color=#888888>{i + 1}  {a.unit.displayName} (locked)</color>" : text, small);
                ay += 26 * scale;
            }

            DrawCarry(c);

            // Bottom left: health, energy and the fever.
            if (c != null)
            {
                Panel(new Rect(6 * scale, H - 116 * scale, 300 * scale, 110 * scale));
                GUI.Label(new Rect(12 * scale, H - 112 * scale, 288 * scale, 28 * scale), d.FeverOn
                    ? $"<color=#ff9a6a><b>FEVER {d.S.feverTemperature:0} C</b></color>  viruses copy slower · costs energy (F)"
                    : "<color=#bbbbbb>37 C · F: fever</color>", small);
                Bar(new Rect(12 * scale, H - 76 * scale, 288 * scale, 16 * scale), c.Health / c.MaxHealth, new Color(0.45f, 0.8f, 1f));
                GUI.Label(new Rect(12 * scale, H - 56 * scale, 288 * scale, 30 * scale), $"Energy: <b>{d.Energy}</b>   (Tab: shop)", small);
                if (orders != null)
                    Bar(new Rect(12 * scale, H - 24 * scale, 288 * scale, 6 * scale), 1f - orders.Cooldown01, new Color(0.55f, 0.95f, 1f));
                if (!c.IsAlive) DrawCenter($"Back in {Mathf.CeilToInt(c.RespawnAt - Time.time)} s...");
            }
        }

        /// <summary>The lymph-node carry: where the sample is, and where to take it.</summary>
        void DrawCarry(Commander c)
        {
            var carry = LymphNodeCarry.Instance;
            if (carry == null || c == null) return;
            if (carry.Carrying)
            {
                float dist = (carry.LymphNode - c.Position).WithY(0f).magnitude;
                GUI.Label(new Rect(0, 86 * scale, W, 30 * scale),
                    $"<color=#ffc8ff><b>Carrying a {carry.CarryingForm.displayName.ToLower()} sample</b></color> · lymph node {Mathf.RoundToInt(dist)} m", centered);
                DrawWorldMarker(carry.LymphNode + Vector3.up * 3f, "LYMPH NODE", new Color(0.55f, 0.95f, 0.55f));
            }
            else if (carry.SampleOnGround.HasValue)
                DrawWorldMarker(carry.SampleOnGround.Value + Vector3.up * 1f, "SAMPLE", new Color(1f, 0.75f, 1f));
        }

        /// <summary>A label over a point in the world; when it's off screen, it sits at the edge pointing the way.</summary>
        void DrawWorldMarker(Vector3 world, string text, Color color)
        {
            var cam = Commander.Instance != null ? Commander.Instance.Eye : Camera.main;
            if (cam == null) return;
            var p = cam.WorldToScreenPoint(world);
            bool behind = p.z < 0f;
            float sx = p.x, sy = H - p.y;
            if (behind) { sx = W - sx; sy = H - sy; }
            float m = 60 * scale;
            bool off = behind || sx < m || sx > W - m || sy < m || sy > H - m;
            if (off)
            {
                // Push it to the screen edge, in the direction of the point.
                var dir = new Vector2(sx - W / 2f, sy - H / 2f);
                if (behind && dir.sqrMagnitude < 1f) dir = Vector2.down;
                float k = Mathf.Min((W / 2f - m) / Mathf.Max(1f, Mathf.Abs(dir.x)), (H / 2f - m) / Mathf.Max(1f, Mathf.Abs(dir.y)));
                sx = W / 2f + dir.x * k; sy = H / 2f + dir.y * k;
            }
            string hex = ColorUtility.ToHtmlStringRGB(color);
            var style = new GUIStyle(centered) { fontSize = Mathf.RoundToInt(18 * scale), fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(sx - 90 * scale, sy - 16 * scale, 180 * scale, 32 * scale), $"<color=#{hex}>{(off ? "> " : "")}{text}{(off ? " <" : "")}</color>", style);
        }

        // ---------- Shop (Tab) ----------

        void DrawDefenseShop(float x, float y, float w, float h)
        {
            var d = DefenseMode.Instance;
            if (d == null || d.S == null) return;
            GUI.Label(new Rect(x, y + 8 * scale, w, 40 * scale), "Shop", title);
            GUI.Label(new Rect(x, y + 48 * scale, w, 28 * scale),
                $"<b>{d.Energy}</b> energy   ·   the game is paused while you choose   ·   energy comes from every wave and from viruses you destroy", centered);

            var army = d.S.army;
            float pad = 18 * scale, gap = 14 * scale, top = y + 96 * scale;
            int n = army.Count + 1;   // + the antibiotic
            float cw = (w - pad * 2 - gap * (n - 1)) / n, ch = Mathf.Min(260 * scale, h - 230 * scale);
            for (int i = 0; i < army.Count; i++)
            {
                var a = army[i];
                if (a.unit == null) continue;
                var r = new Rect(x + pad + i * (cw + gap), top, cw, ch);
                string why = d.WhyCantBuy(a);
                Panel(r, why == null ? 0.75f : 0.4f);
                var old = GUI.color;
                GUI.color = a.unit.color;
                GUI.DrawTexture(new Rect(r.x + 10 * scale, r.y + 10 * scale, 28 * scale, 28 * scale), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(r.x + 46 * scale, r.y + 8 * scale, r.width - 56 * scale, 32 * scale), $"<b>{a.unit.displayName}</b>  x{a.count}", label);
                GUI.Label(new Rect(r.x + 10 * scale, r.y + 46 * scale, r.width - 20 * scale, r.height - 110 * scale),
                    ShopText(a.unit), small);
                GUI.enabled = why == null;
                if (GUI.Button(new Rect(r.x + 10 * scale, r.yMax - 56 * scale, r.width - 20 * scale, 44 * scale), $"Buy ({a.cost} energy)", button))
                    d.Buy(a);
                GUI.enabled = true;
                if (why != null)
                    GUI.Label(new Rect(r.x + 10 * scale, r.yMax - 96 * scale, r.width - 20 * scale, 40 * scale), $"<color=#ffb27a>{why}</color>", small);
            }

            // The antibiotic: a choice the doctor can make. It does nothing to flu (design 12.2, goal 5).
            var ar = new Rect(x + pad + army.Count * (cw + gap), top, cw, ch);
            Panel(ar, 0.6f);
            GUI.Label(new Rect(ar.x + 10 * scale, ar.y + 8 * scale, ar.width - 20 * scale, 32 * scale), "<b>Antibiotics</b>", label);
            GUI.Label(new Rect(ar.x + 10 * scale, ar.y + 46 * scale, ar.width - 20 * scale, ar.height - 110 * scale),
                d.AntibioticGiven ? "Given. Did it help?" : "The doctor can prescribe pills. Will they help against the flu?", small);
            GUI.enabled = d.Energy >= d.S.antibioticCost;
            if (GUI.Button(new Rect(ar.x + 10 * scale, ar.yMax - 56 * scale, ar.width - 20 * scale, 44 * scale), $"Give ({d.S.antibioticCost} energy)", button))
                d.GiveAntibiotic();
            GUI.enabled = true;
        }

        // ---------- End screen ----------

        string DefenseStats(MatchRecord r)
        {
            return $"Time {FormatTime(r.durationSeconds)} · reached day {r.dayReached} · waves held {r.wavesSurvived}\n" +
                   $"Viruses destroyed {r.virusesKilled} · energy spent {r.energySpent}\n" +
                   $"Healthy cells at the end {r.healthyEndPercent}% · lowest {r.healthyLowestPercent}%";
        }

        /// <summary>The doctor's report for defense: what the immune system really does against flu.</summary>
        string[] DefenseReport()
        {
            var d = DefenseMode.Instance;
            var lines = new List<string>();
            if (session.Result == MatchResult.Win)
                lines.Add("Ali's immune system cleared the flu. In real life that usually takes about a week.");
            else
                lines.Add("The flu infected too much of Ali's airway lining. Real flu can do this when the body can't keep up.");
            lines.Add("Viruses hide inside cells, where neutrophils and macrophages can't reach them. Killer T cells destroy infected cells, so they stop making new viruses.");
            if (d != null && d.AntibioticGiven)
                lines.Add("The antibiotics did nothing: they kill bacteria, and flu is a virus. Antiviral medicines are different.");
            if (LymphNodeCarry.Instance != null && LymphNodeCarry.Instance.Carried.Count == 0)
                lines.Add("No sample reached the lymph node, so no killer T cells or antibodies were made. In the body, dendritic cells do this job.");
            else if (d != null && d.Day < 5)
                lines.Add("Adaptive cells (killer T cells, antibodies) take days to get ready. That's why the first days are the hardest.");
            else
                lines.Add("Antibodies fit one shape of virus. A flu that has changed its shape gets past them, which is why there's a new flu shot every year.");
            return lines.ToArray();
        }
    }
}
