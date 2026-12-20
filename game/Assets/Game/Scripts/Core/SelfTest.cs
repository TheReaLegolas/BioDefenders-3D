#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Editor-only self-test (menu Pathogen Commander → Self-test). It plays a match on its own in the flu scene and
    /// checks the main systems, writing "[SelfTest] PASS/FAIL ..." lines to the Console (and Editor.log), then stops
    /// Play mode. It uses the participant code ZZ-999, which tools/csv_summary.py leaves out.
    /// Never in a build: the whole file is inside #if UNITY_EDITOR.
    /// </summary>
    public class SelfTest : MonoBehaviour
    {
        public const string Code = "ZZ-999";
        const string FlagKey = "PathogenCommander.SelfTest";

        /// <summary>Called by the editor menu before it enters Play mode.</summary>
        public static void Request(string which) => UnityEditor.SessionState.SetString(FlagKey, which);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void MaybeRun()
        {
            string which = UnityEditor.SessionState.GetString(FlagKey, "");
            if (which == "") return;
            UnityEditor.SessionState.EraseString(FlagKey);
            var go = new GameObject("Self-test");
            go.AddComponent<SelfTest>().which = which;
        }

        string which;
        readonly List<string> lines = new List<string>();
        int passed, failed;
        float oldLoseLine = -1f;
        bool finished;

        void Check(bool ok, string what)
        {
            if (ok) passed++; else failed++;
            string line = (ok ? "PASS: " : "FAIL: ") + what;
            lines.Add(line);
            if (ok) Debug.Log("[SelfTest] " + line); else Debug.LogError("[SelfTest] " + line);
        }

        void Info(string what) { lines.Add("  " + what); Debug.Log("[SelfTest] " + what); }

        IEnumerator Start()
        {
            yield return null;   // let every Awake/OnEnable run
            var session = GameSession.Instance;
            var ui = FindAnyObjectByType<GameUI>();
            if (session == null || ui == null)
            {
                Check(false, "The scene has a GameSession and a GameUI (open the Flu scene: Pathogen Commander → Flu)");
                Finish();
                yield break;
            }
            Debug.Log($"[SelfTest] Starting the {which} test.");
            yield return which == "defense" ? Defense(session, ui) : Attack(session, ui);
            Finish();
        }

        // ---------- Attack (a quick check that defense didn't change it) ----------

        IEnumerator Attack(GameSession session, GameUI ui)
        {
            ui.StartForTest(Code, GameMode.Attack);
            yield return null;
            Check(!session.IsDefense && !DefenseMode.Active, "Attack match started, defense mode is off");
            Check(session.Phase != MatchPhase.NotStarted, $"Phase moved on from NotStarted (now {session.Phase})");
            var c = Commander.Instance;
            Check(c != null && !c.TryGetComponent<DefenseOrders>(out _), "The commander has no DefenseOrders");
            Check(session.Waves != null && session.Waves.enabled, "The wave director runs");
            Check(Unit.Red.Count > 0, $"Your starting viruses are there ({Unit.Red.Count})");
            bool allOpen = true;
            for (int i = 0; i < session.Weapons.guns.Length; i++) allOpen &= session.IsGunUnlocked(i);
            Check(session.Weapons.gunsFromAchievements || allOpen, "Every gun is open (Guns From Achievements is off)");
            Check(session.Front != null && session.FrontIndex == 0, $"The front starts at the first area ({(session.Front != null ? session.Front.displayName : "none")})");
            // Step 6: the norovirus route's parts, when that scene is open.
            if (session.Config.routeId == "noro")
            {
                Check(FindAnyObjectByType<HandWash>() != null && SafeSpot.All.Count > 0, $"Hand washing and {SafeSpot.All.Count} safe spots are there");
                Check(session.TryGetComponent<VomitEvent>(out _) && FindAnyObjectByType<Pylorus>() != null, "Vomiting and the stomach's exit valve are there");
                bool cellsOnlyInGut = true;
                foreach (var r in session.Regions) if (r.act < 3 && r.Cells.Count > 0) cellsOnlyInGut = false;
                Check(cellsOnlyInGut, "Body cells only in the small intestine");
                Check(Unit.Red.Count == session.Config.rules.startingUnits, $"Starting dose: {Unit.Red.Count} viruses");
            }
            // Step 5 polish: the parts are there, the graphics setting cycles, the frame rate is counted.
            Check(session.TryGetComponent<Ambience>(out _) && session.TryGetComponent<ScreenEffects>(out _) &&
                  session.TryGetComponent<AirMotes>(out _) && session.TryGetComponent<PerfOverlay>(out _),
                  "Ambience, screen effects, air specks and the F3 overlay are on the session");
            Check(ParticleKit.Material != null, "A particle material is there (specks and puffs can show)");
            int graphicsWas = GraphicsQuality.Level;
            var levelsSeen = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 3; i++) { GraphicsQuality.Level = (GraphicsQuality.Level + 1) % 3; yield return null; levelsSeen.Add(QualitySettings.names[QualitySettings.GetQualityLevel()]); }
            Check(GraphicsQuality.Level == graphicsWas, $"Graphics cycles Low/Medium/High and back (quality levels: {string.Join(", ", levelsSeen)})");
            yield return new WaitForSeconds(3f);
            Check(c != null && c.IsAlive, "The commander is alive after 3 s");
            Check(PerfOverlay.AverageFps > 0, $"Frame rate counted: avg {PerfOverlay.AverageFps}, 1% low {PerfOverlay.LowFps}");
            session.EndMatch(MatchResult.Quit, "Self-test");
            yield return null;
            var log = FindAnyObjectByType<MatchLogger>();
            var rec = log != null ? log.Current : null;
            Check(rec != null && rec.mode == "attack", "The match log says mode = attack");
            Check(rec != null && !string.IsNullOrEmpty(rec.gunsOpen), $"guns_open is logged ({(rec != null ? rec.gunsOpen : "-")})");
            Check(rec != null && rec.fpsAverage > 0 && !string.IsNullOrEmpty(rec.graphics), $"fps_avg / graphics are logged ({(rec != null ? rec.fpsAverage + " / " + rec.graphics : "-")})");
        }

        // ---------- Defense ----------

        IEnumerator Defense(GameSession session, GameUI ui)
        {
            var S = session.Config != null ? session.Config.defense : null;
            if (S == null)
            {
                Check(false, "The game config has Defense settings (run Pathogen Commander → Flu → Create flu route scene)");
                yield break;
            }
            ui.StartForTest(Code, GameMode.Defense);
            yield return null;
            var d = DefenseMode.Instance;
            var c = Commander.Instance;
            Check(session.IsDefense && DefenseMode.Active, "Defense match started");
            if (d == null || c == null || !DefenseMode.Active) yield break;
            Check(d.Day == 1 && session.Phase == MatchPhase.Calm, $"Day 1, calm (day {d.Day}, {session.Phase})");
            Check(c.TryGetComponent<DefenseOrders>(out _), "The commander has DefenseOrders");
            Check(!session.Waves.enabled, "The attack wave director is off");
            int start = 0;
            foreach (var n in S.startingCounts) start += n;
            int allies = d.CountAllAllies();
            Check(allies >= start, $"Starting army: {allies} allied cells (at least {start})");
            Check(Mathf.Approximately(d.Healthy01, 1f), $"Healthy cells start at 100% ({d.Healthy01 * 100f:0}%)");
            Check(LymphNodeCarry.Instance != null, "The lymph node is set up");

            // Shop.
            var neutro = S.army.Count > 0 ? S.army[0] : null;
            DefenseRecruit killerT = null;
            foreach (var r in S.army) if (r.unit != null && r.unit.behavior == ImmuneBehavior.KillerT) killerT = r;
            int e0 = d.Energy, a0 = d.CountAllAllies();
            Check(d.Buy(neutro), $"Bought {neutro.unit.displayName}s");
            Check(d.Energy == e0 - neutro.cost && d.CountAllAllies() >= a0 + neutro.count,
                $"Energy {e0} → {d.Energy}, cells {a0} → {d.CountAllAllies()}");
            if (killerT != null)
            {
                string why = d.WhyCantBuy(killerT);
                Check(why != null && why.Contains("Carry"), $"Killer T cells wait for the carry (\"{why}\")");
            }

            // Fever and the antibiotic.
            d.ToggleFever();
            Check(d.FeverOn && Mathf.Approximately(HostCell.FactorySpeed, S.feverFactorySpeed), $"Fever on: factory speed {HostCell.FactorySpeed}");
            d.ToggleFever();
            Check(!d.FeverOn && Mathf.Approximately(HostCell.FactorySpeed, 1f), "Fever off: factory speed back to 1");
            if (d.Energy < S.antibioticCost) d.DebugAddEnergy(S.antibioticCost);
            int e1 = d.Energy;
            d.GiveAntibiotic();
            Check(d.AntibioticGiven && d.Energy == e1 - S.antibioticCost, "Antibiotic given: costs energy, does nothing else");

            // Short-lived cells don't age in the calm.
            ImmuneCell shortLived = null;
            foreach (var a in DefenseMode.Allies()) if (!float.IsInfinity(a.LifeLeft)) { shortLived = a; break; }
            if (shortLived != null)
            {
                float before = shortLived.LifeLeft;
                yield return new WaitForSeconds(2f);
                Check(shortLived != null && shortLived.IsAlive && shortLived.LifeLeft > before - 0.3f,
                    $"A neutrophil doesn't age in the calm ({before:0.0} s → {(shortLived != null ? shortLived.LifeLeft : 0f):0.0} s left)");
            }

            // Throw, hold, recall.
            var thrown = neutro != null ? d.ClosestFollowing(neutro.unit, c.Position) : null;
            if (thrown != null)
            {
                var to = c.Position + c.FlatForward * 8f;
                if (Army.ResolveLanding(c.Position, to, out var landing)) to = landing;
                thrown.Launch(to, S.throwArcHeight);
                Check(thrown.IsFlying, "A thrown cell flies");
                yield return new WaitForSeconds(1.8f);
                Check(thrown != null && !thrown.IsFlying && !thrown.IsFollowing, "It lands and guards the spot");
                int back = d.RecallAll(c.Position, 200f);
                Check(back >= 1 && thrown.IsFollowing, $"R calls it back ({back} recalled)");
            }
            else Check(false, "Found a following neutrophil to throw");
            d.ToggleHold(c.Position);
            Check(d.Holding, "G: hold");
            d.ToggleHold(c.Position);
            Check(!d.Holding, "G again: follow");

            // Wave 1 at the nose, right where the commander and the army start.
            d.StartWaveNow();
            yield return new WaitForSeconds(0.2f);
            Check(session.Phase == MatchPhase.Wave, $"The wave started ({session.Phase})");
            float until = Time.time + 25f;
            while (d.VirusesKilled == 0 && Time.time < until) yield return null;
            Check(d.VirusesKilled > 0, $"Your cells destroyed viruses ({d.VirusesKilled})");
            Info($"Viruses left {d.VirusesLeft}, infected cells {d.InfectedCells}, healthy {d.Healthy01 * 100f:0}%, energy {d.Energy}");

            // The lymph-node carry.
            var carry = LymphNodeCarry.Instance;
            yield return null;
            Check(carry.SampleOnGround.HasValue || carry.Carrying, "A virus sample dropped (the first one always does)");
            if (carry.SampleOnGround.HasValue)
            {
                c.TeleportTo(carry.SampleOnGround.Value);
                yield return new WaitForSeconds(0.3f);
            }
            Check(carry.Carrying, "Walking onto it picks it up");
            if (carry.Carrying)
            {
                c.TeleportTo(carry.LymphNode);
                yield return new WaitForSeconds(0.3f);
                Check(carry.Carried.Count == 1 && d.CarryDone && carry.AdaptiveReadyDay == d.Day + 1,
                    $"Delivered at the lymph node (ready day {carry.AdaptiveReadyDay})");
                if (killerT != null)
                {
                    string why = d.WhyCantBuy(killerT);
                    Check(why != null && why.Contains("day"), $"Killer T cells now wait for their day (\"{why}\")");
                }
            }

            // End the wave: a new day, energy, free neutrophils.
            int day = d.Day, e2 = d.Energy;
            d.DebugEndWave();
            yield return null;
            Check(d.Day == day + 1 && session.Phase == MatchPhase.Calm, $"Day {d.Day}, calm");
            Check(d.Energy >= e2 + S.energyPerWave, $"Energy after the wave {e2} → {d.Energy} (+{S.energyPerWave})");

            // Losing: infect as much as possible, then move the lose line just above (put back afterwards).
            UnitDefinition flu = S.waves.Count > 0 ? S.waves[0].virus : null;
            int infected = 0;
            foreach (var cell in HostCell.All.ToArray()) if (flu != null && cell.Infect(flu)) infected++;
            yield return new WaitForSeconds(0.6f);
            Info($"Infected {infected} cells by hand: healthy {d.Healthy01 * 100f:0}%");
            Check(d.Healthy01 < 1f && d.InfectedCells > 0, "The healthy-cell measure sees infected cells");
            oldLoseLine = S.loseHealthyBelow;
            S.loseHealthyBelow = Mathf.Min(0.99f, d.Healthy01 + 0.05f);
            yield return new WaitForSeconds(0.8f);
            RestoreLoseLine();
            Check(session.Phase == MatchPhase.Ended && session.Result == MatchResult.Loss, $"Below the line, the match is lost ({session.Phase}, {session.Result})");
            Check(!DefenseMode.Active && Mathf.Approximately(HostCell.FactorySpeed, 1f), "Defense stopped; factory speed reset");

            var log = FindAnyObjectByType<MatchLogger>();
            var rec = log != null ? log.Current : null;
            Check(rec != null && rec.mode == "defense", "The match log says mode = defense");
            if (rec != null)
            {
                Check(rec.virusesKilled == d.VirusesKilled && rec.antibioticUsed && rec.samplesCarried >= 1,
                    $"Logged: viruses_killed {rec.virusesKilled}, antibiotic_used {rec.antibioticUsed}, samples_carried {rec.samplesCarried}, carry_day {rec.carryDay}");
                Check(rec.healthyLowestPercent <= rec.healthyEndPercent, $"Logged healthy: end {rec.healthyEndPercent}%, lowest {rec.healthyLowestPercent}%");
            }
        }

        void RestoreLoseLine()
        {
            var S = GameSession.Instance != null && GameSession.Instance.Config != null ? GameSession.Instance.Config.defense : null;
            if (S != null && oldLoseLine >= 0f) S.loseHealthyBelow = oldLoseLine;
            oldLoseLine = -1f;
        }

        void OnDestroy() => RestoreLoseLine();   // never leave the asset changed, even if the test breaks

        void Finish()
        {
            if (finished) return;
            finished = true;
            RestoreLoseLine();
            string summary = $"[SelfTest] DONE {which}: {passed} passed, {failed} failed.";
            if (failed == 0) Debug.Log(summary); else Debug.LogError(summary);
            StartCoroutine(StopSoon());
        }

        IEnumerator StopSoon()
        {
            yield return new WaitForSecondsRealtime(6f);
            UnityEditor.EditorApplication.isPlaying = false;
        }

        void OnGUI()
        {
            var r = new Rect(Screen.width - 620, 10, 610, 22 + 18 * lines.Count);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 8, r.y + 2, r.width, 20), $"<b>Self-test ({which})</b>  {passed} passed, {failed} failed{(finished ? " · done" : "...")}");
            for (int i = 0; i < lines.Count; i++)
            {
                GUI.color = lines[i].StartsWith("FAIL") ? new Color(1f, 0.5f, 0.5f) : lines[i].StartsWith("PASS") ? new Color(0.6f, 1f, 0.6f) : Color.white;
                GUI.Label(new Rect(r.x + 8, r.y + 20 + 18 * i, r.width - 10, 20), lines[i]);
            }
            GUI.color = Color.white;
        }
    }
}
#endif
