using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// Defense mode (design 14, docs/plan_step_4.md parts 1-3): you command the immune system and flu comes in.
    /// - Days: a calm (the shop, Tab), then a wave of flu viruses through the entry (the nose).
    /// - The viruses act on their own: they look for healthy cells, infect them, and every infected cell
    ///   releases new viruses that spread deeper (the same rules as attack mode, PathogenUnit.Seek and HostCell).
    /// - Your army: immune cells that follow you (ImmuneCell.Allied). Throw them with left click, call them back with R.
    /// - The stake: Ali's healthy cells (the airway lining). Lose when too much of it is infected.
    /// - Win: after the last wave, no virus and no infected cell left.
    /// GameSession switches the attack-only systems off while this runs.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class DefenseMode : MonoBehaviour
    {
        public static DefenseMode Instance { get; private set; }
        /// <summary>True while a defense match is being played.</summary>
        public static bool Active => Instance != null && Instance.running;
        /// <summary>Short-lived allied cells don't age in the calm (DefenseSettings.ageOnlyInWaves): ImmuneCell pushes its end back.</summary>
        public static bool AgingPaused => Active && Instance.S.ageOnlyInWaves && Instance.session.Phase != MatchPhase.Wave;
        public static float Leash => Instance != null && Instance.S != null ? Instance.S.followLeash : 14f;

        public DefenseSettings S => session != null && session.Config != null ? session.Config.defense : null;

        public int Day { get; private set; }
        public int Energy { get; private set; }
        public float PhaseEndsAt { get; private set; }
        /// <summary>0-1: the part of the airway lining that is still healthy.</summary>
        public float Healthy01 { get; private set; } = 1f;
        public float LowestHealthy01 { get; private set; } = 1f;
        public int VirusesKilled { get; private set; }
        public int EnergySpent { get; private set; }
        public int WavesSurvived { get; private set; }
        public int VirusesLeft => Unit.Red.Count + toSpawn.Count;
        public int InfectedCells { get; private set; }
        /// <summary>The lymph-node carry is done (part 4 of the plan; until then adaptive cells stay locked).</summary>
        public bool CarryDone { get; set; }
        public bool FeverOn { get; private set; }
        public float FeverSeconds { get; private set; }
        public bool AntibioticGiven { get; private set; }
        float feverCost;

        GameSession session;
        bool running, lastWave, toldDeep;
        float energyFraction, nextSpawn, nextMeasure;
        int nextSlot;
        readonly Queue<UnitDefinition> toSpawn = new Queue<UnitDefinition>();
        readonly HashSet<UnitDefinition> announced = new HashSet<UnitDefinition>();

        void Awake()
        {
            session = GetComponent<GameSession>();
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() => EventBus.Subscribe<UnitDied>(OnUnitDied);
        void OnDisable()
        {
            EventBus.Unsubscribe<UnitDied>(OnUnitDied);
            if (FeverOn) HostCell.FactorySpeed = 1f;
        }

        // ---------- Starting ----------

        /// <summary>Called by GameSession.StartMatch in defense mode.</summary>
        public void Begin()
        {
            if (S == null)
            {
                Debug.LogError("Defense mode needs Defense settings in the Game config (run the flu setup menu).", this);
                session.EndMatch(MatchResult.Quit, "Defense settings are missing.");
                return;
            }
            running = true;
            Day = 1;
            Energy = S.startingEnergy;
            nextSlot = 0;

            // Every area is open: the flu can go anywhere it can reach.
            foreach (var r in session.Regions) r.SetGateOpen(true);

            var c = Commander.Instance;
            if (c != null && c.GetComponent<DefenseOrders>() == null) c.gameObject.AddComponent<DefenseOrders>();
            // (Not ?? : in the editor GetComponent returns a "fake null" that ?? doesn't see as null.)
            if (!TryGetComponent<LymphNodeCarry>(out var carry)) carry = gameObject.AddComponent<LymphNodeCarry>();
            carry.Begin();

            // Your starting army.
            for (int i = 0; i < S.army.Count && i < S.startingCounts.Length; i++)
                for (int k = 0; k < S.startingCounts[i]; k++)
                    if (S.army[i].unit != null && c != null)
                        SpawnAlly(S.army[i].unit, c.transform.position + Army.SlotOffset(nextSlot, 2f) - c.FlatForward * 2f);

            // Cells that live in an area (alveolar macrophages in the air sacs) are on your side here: they guard their home.
            foreach (var r in session.Regions)
            {
                if (r.residentImmune == null) continue;
                for (int i = 0; i < r.residentCount; i++)
                {
                    var p = r.immuneSpawnPoints.Count > 0 ? r.immuneSpawnPoints[i % r.immuneSpawnPoints.Count].position : r.transform.position;
                    var cell = SpawnAlly(r.residentImmune, p + Random.insideUnitSphere * 3f);
                    if (cell != null) { cell.Home = r; cell.HoldAt(cell.transform.position); }
                }
            }

            // Vaccinated Ali (section 9.4): antibodies for the normal form are there from the start.
            if (session.Vaccinated && c != null && S.waves.Count > 0 && S.waves[0].virus != null)
            {
                UnitDefinition antibody = null;
                foreach (var r in S.army) if (r.unit != null && r.unit.behavior == ImmuneBehavior.Antibody) antibody = r.unit;
                if (antibody != null)
                {
                    for (int i = 0; i < S.vaccineAntibodies; i++)
                    {
                        var a = SpawnAlly(antibody, c.transform.position + Army.SlotOffset(nextSlot, 2f) - c.FlatForward * 2f);
                        if (a != null) a.FixedAntibodyForm = S.waves[0].virus;
                    }
                    Radio.Say($"Ali had his flu shot: {S.vaccineAntibodies} antibodies for the normal flu are ready. A changed flu won't fit them.");
                }
            }

            Measure();
            EventBus.Publish(new DayStarted { day = Day });
            StartCalm(S.firstCalmDuration);
            Radio.Say("You are the immune system now. Left click throws a cell, R calls them back, Tab is the shop.");
        }

        // ---------- The day loop ----------

        void Update()
        {
            if (!running) return;
            if (session.Phase == MatchPhase.Ended) { running = false; return; }

            UpdateFever();
            if (Time.time >= nextMeasure)
            {
                nextMeasure = Time.time + 0.5f;
                Measure();
                if (Healthy01 < S.loseHealthyBelow)
                {
                    SetFever(false);
                    session.EndMatch(MatchResult.Loss,
                        $"Only {Mathf.RoundToInt(Healthy01 * 100)}% of Ali's airway lining is still healthy. The flu won this time.");
                    return;
                }
            }

            if (session.Phase == MatchPhase.Calm)
            {
                if (Time.time >= PhaseEndsAt) StartWave();
            }
            else if (session.Phase == MatchPhase.Wave)
            {
                SpawnFromQueue();
                bool clear = toSpawn.Count == 0 && Unit.Red.Count == 0 && InfectedCells == 0;
                if (clear)
                {
                    if (lastWave) { Win(); return; }
                    EndWave();
                }
                // A wave that runs too long moves on to the next calm; the viruses inside keep going.
                else if (!lastWave && Time.time >= PhaseEndsAt && toSpawn.Count == 0) EndWave();
            }
        }

        void StartCalm(float duration)
        {
            session.Phase = MatchPhase.Calm;
            PhaseEndsAt = Time.time + duration;
            EventBus.Publish(new CalmStarted { day = Day, duration = duration });
        }

        /// <summary>The shop's "start the next wave now" button.</summary>
        public void StartWaveNow() { if (session.Phase == MatchPhase.Calm) PhaseEndsAt = Time.time; }

        void StartWave()
        {
            session.Phase = MatchPhase.Wave;
            lastWave = Day >= S.lastWaveDay;
            PhaseEndsAt = Time.time + S.maxWaveDuration;
            toSpawn.Clear();
            var list = new List<UnitDefinition>();
            foreach (var e in S.waves)
            {
                if (e.virus == null || Day < e.firstDay || Day > e.lastDay) continue;
                int n = Mathf.Min(e.maxCount, e.baseCount + Mathf.FloorToInt(e.extraPerDay * (Day - e.firstDay)));
                for (int i = 0; i < n; i++) list.Add(e.virus);
            }
            for (int i = list.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); }
            foreach (var v in list) toSpawn.Enqueue(v);
            nextSpawn = Time.time;
            EventBus.Publish(new WaveStarted { day = Day, enemyCount = list.Count });
            if (lastWave) Radio.Say("This is the last wave from outside. Clear every virus and every infected cell to win.");
        }

        void SpawnFromQueue()
        {
            while (toSpawn.Count > 0 && Time.time >= nextSpawn)
            {
                var def = toSpawn.Dequeue();
                nextSpawn = Time.time + S.spawnInterval;
                bool deep = Day >= S.deepLandingFromDay && Random.value < S.deepLandingShare;
                var deepRegion = deep ? DeepLandingRegion() : null;
                var v = Army.Spawn(def, deepRegion != null ? DeepPoint(deepRegion) : EntryPoint());
                if (v == null) continue;
                v.ScaleHealth(1f + S.virusHealthPerDay * Mathf.Max(0, Day - 1));
                v.StartSeeking();
                if (deepRegion != null && !toldDeep)
                {
                    toldDeep = true;
                    Radio.Say($"Some flu was breathed in on tiny droplets and landed deeper: the {deepRegion.displayName.ToLower()}! Watch the area bars.");
                }
                else if (announced.Add(def)) Radio.Say($"{def.displayName} coming in through the nose!");
            }
        }

        /// <summary>Where a deep landing goes: an area past the nose that has cells (big droplets stay in the nose, tiny ones get further).</summary>
        Region DeepLandingRegion()
        {
            var regions = session.Regions;
            var options = new List<Region>();
            for (int i = 3; i < regions.Count; i++) if (regions[i].Cells.Count > 0) options.Add(regions[i]);
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
        }

        static Vector3 DeepPoint(Region r)
        {
            var cell = r.Cells[Random.Range(0, r.Cells.Count)];
            return cell.Position + Random.insideUnitSphere.WithY(0f) * 2.5f;
        }

        /// <summary>Where flu comes in: the start of the airway (the nostril, where the attack commander starts).</summary>
        Vector3 EntryPoint()
        {
            var t = session.commanderStart != null ? session.commanderStart : session.transform;
            return t.position + Random.insideUnitSphere.WithY(0f) * 2.5f;
        }

        void EndWave()
        {
            WavesSurvived++;
            AddEnergy(S.energyPerWave);
            EventBus.Publish(new WaveEnded { day = Day });
            Day++;
            EventBus.Publish(new DayStarted { day = Day });
            Ticker.Post(PatientLine());
            // Innate cells keep arriving from the blood.
            var c = Commander.Instance;
            var neutrophil = S.army.Count > 0 ? S.army[0].unit : null;
            if (c != null && neutrophil != null)
                for (int i = 0; i < S.freeNeutrophilsPerDay; i++)
                    SpawnAlly(neutrophil, c.transform.position + Army.SlotOffset(nextSlot, 2f) - c.FlatForward * 3f);
            if (S.freeNeutrophilsPerDay > 0 && neutrophil != null)
                Radio.Say($"+{S.freeNeutrophilsPerDay} {neutrophil.displayName.ToLower()}s from the blood. +{S.energyPerWave} energy.");
            StartCalm(S.calmDuration);
        }

        /// <summary>Ali's news line for a new day, from how healthy his airway is (and the fever).</summary>
        string PatientLine()
        {
            if (FeverOn) return $"Ali's temperature: {S.feverTemperature:0} C. He's under two blankets.";
            if (Healthy01 > 0.9f) return Day <= 2 ? "Ali has a scratchy throat. Probably nothing." : "Ali feels a bit better today.";
            if (Healthy01 > 0.75f) return "Ali has a runny nose and a cough. He stayed home from school.";
            if (Healthy01 > 0.6f) return "Ali aches all over and can't stop coughing.";
            return "Ali is very ill. His airway lining is badly damaged.";
        }

        void Win()
        {
            running = false;
            SetFever(false);
            session.EndMatch(MatchResult.Win, "No flu virus and no infected cell is left. Ali is getting better!");
        }

        void Measure()
        {
            int healthy = 0, infected = 0, total = 0;
            foreach (var cell in HostCell.All)
            {
                total++;
                if (cell.IsHealthy) healthy++;
                else if (cell.IsInfected) infected++;
            }
            // A cell a killer T cell removed grows back after a while (HostCell.Regrow), so it only costs you for a time.
            Healthy01 = total > 0 ? (float)healthy / total : 1f;
            LowestHealthy01 = Mathf.Min(LowestHealthy01, Healthy01);
            InfectedCells = infected;
        }

        // ---------- Energy ----------

        void OnUnitDied(UnitDied e)
        {
            if (!running || e.unit == null || e.unit.Team != Team.Red) return;
            VirusesKilled++;
            energyFraction += S.energyPerVirus;
            int whole = Mathf.FloorToInt(energyFraction);
            if (whole <= 0) return;
            energyFraction -= whole;
            AddEnergy(whole);
            Effects.FloatText(e.unit.transform.position + Vector3.up * 1.2f, $"+{whole} energy", new Color(0.55f, 0.95f, 1f));
        }

        void AddEnergy(int n) { if (n > 0) Energy += n; }

        /// <summary>Why a recruit can't be bought now, or null if it can.</summary>
        public string WhyCantBuy(DefenseRecruit r)
        {
            if (r == null || r.unit == null) return "Not set up.";
            if (r.needsCarry && !CarryDone) return "Carry a virus sample to the lymph node first (it drops when your cells destroy a virus).";
            var carry = LymphNodeCarry.Instance;
            int ready = Mathf.Max(r.firstDay, r.needsCarry && carry != null ? carry.AdaptiveReadyDay : 0);
            if (Day < ready) return $"Getting ready in the lymph node: comes on day {ready}. Adaptive cells take days.";
            if (Energy < r.cost) return $"Needs {r.cost - Energy} more energy.";
            return null;
        }

        public bool Buy(DefenseRecruit r)
        {
            if (WhyCantBuy(r) != null) return false;
            Energy -= r.cost;
            EnergySpent += r.cost;
            var c = Commander.Instance;
            for (int i = 0; i < r.count; i++)
                if (c != null) SpawnAlly(r.unit, c.transform.position + Army.SlotOffset(nextSlot, 2f) - c.FlatForward * 2.5f);
            Sfx.Play(SfxId.Blip, 0.6f);
            return true;
        }

        // ---------- Fever (F) and the antibiotic ----------

        public void ToggleFever()
        {
            if (!FeverOn && Energy <= 0) { Radio.Say("No energy left for a fever."); return; }
            SetFever(!FeverOn);
            if (FeverOn) Radio.Say($"Fever on: {S.feverTemperature:0} C. Infected cells make viruses more slowly, but it costs energy every second.");
            else Radio.Say("Fever off. Back to 37 C.");
        }

        void SetFever(bool on)
        {
            FeverOn = on;
            HostCell.FactorySpeed = on ? S.feverFactorySpeed : 1f;
            EventBus.Publish(new FeverChanged { temperature = on ? S.feverTemperature : 37f });
        }

        void UpdateFever()
        {
            if (!FeverOn) return;
            FeverSeconds += Time.deltaTime;
            feverCost += S.feverEnergyPerSecond * Time.deltaTime;
            int whole = Mathf.FloorToInt(feverCost);
            if (whole <= 0) return;
            feverCost -= whole;
            Energy = Mathf.Max(0, Energy - whole);
            EnergySpent += whole;
            if (Energy == 0) { SetFever(false); Radio.Say("Out of energy: the fever breaks."); }
        }

        /// <summary>The shop's antibiotic: it costs energy and does nothing to a virus (design 12.2, goal 5).</summary>
        public void GiveAntibiotic()
        {
            if (Energy < S.antibioticCost) return;
            Energy -= S.antibioticCost;
            EnergySpent += S.antibioticCost;
            AntibioticGiven = true;
            EventBus.Publish(new AntibioticGiven { unitsHurt = 0 });
            Radio.Say("Antibiotics given... and nothing happened. They work on bacteria, not on viruses like flu.");
            Ticker.Post("The pills also kill some of Ali's helpful bacteria. Energy wasted.");
        }

        // ---------- Your army ----------

        public ImmuneCell SpawnAlly(UnitDefinition def, Vector3 position)
        {
            if (def == null || !NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas)) return null;
            var go = new GameObject(def.displayName + " (yours)");
            go.transform.SetParent(GameSession.ImmuneRoot, false);
            go.transform.position = hit.position;
            go.AddComponent<NavMeshAgent>();
            var cell = go.AddComponent<ImmuneCell>();
            cell.Allied = true;
            cell.SlotIndex = nextSlot++;
            cell.Init(def, 1f);
            // Antibodies are made for one form: one whose sample reached the lymph node (else the most common one now).
            if (def.behavior == ImmuneBehavior.Antibody)
            {
                var carried = LymphNodeCarry.Instance != null ? LymphNodeCarry.Instance.BestCarriedForm() : null;
                cell.FixedAntibodyForm = carried != null ? carried : MostCommonVirus();
            }
            Effects.Pop(cell.transform.position, def.color, def.size);
            return cell;
        }

        UnitDefinition MostCommonVirus()
        {
            var counts = new Dictionary<UnitDefinition, int>();
            UnitDefinition best = null;
            int most = 0;
            foreach (var u in Unit.Red)
            {
                counts.TryGetValue(u.Definition, out int n);
                counts[u.Definition] = ++n;
                if (n > most) { most = n; best = u.Definition; }
            }
            if (best == null && S.waves.Count > 0) best = S.waves[0].virus;
            return best;
        }

        public static IEnumerable<ImmuneCell> Allies()
        {
            foreach (var u in Unit.Blue) if (u is ImmuneCell c && c.Allied && c.IsAlive) yield return c;
        }

        public int CountAllies(UnitDefinition def, bool onlyFollowing)
        {
            int n = 0;
            foreach (var c in Allies()) if (c.Definition == def && (!onlyFollowing || c.IsFollowing)) n++;
            return n;
        }

        public int CountAllAllies()
        {
            int n = 0;
            foreach (var _ in Allies()) n++;
            return n;
        }

        public ImmuneCell ClosestFollowing(UnitDefinition def, Vector3 from)
        {
            ImmuneCell best = null;
            float bestSq = float.MaxValue;
            foreach (var c in Allies())
            {
                if (c.Definition != def || !c.IsFollowing || c.Home != null) continue;
                float d = (c.transform.position - from).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = c; }
            }
            return best;
        }

        public int RecallAll(Vector3 origin, float range)
        {
            int n = 0;
            foreach (var c in Allies())
            {
                if (c.IsFollowing || c.IsFlying || c.Home != null) continue;
                if ((c.transform.position - origin).sqrMagnitude > range * range) continue;
                c.FollowCommander();
                n++;
            }
            return n;
        }

        public bool Holding { get; private set; }

        public void ToggleHold(Vector3 point)
        {
            Holding = !Holding;
            foreach (var c in Allies())
            {
                if (c.Home != null) continue;
                if (Holding && c.IsFollowing) c.HoldAt(point);
                else if (!Holding && !c.IsFollowing && !c.IsFlying) c.FollowCommander();
            }
        }

        // ---------- Editor test keys (DebugKeys) ----------

        public void DebugAddEnergy(int n) => AddEnergy(n);

        public void DebugEndWave()
        {
            if (session.Phase != MatchPhase.Wave) return;
            toSpawn.Clear();
            if (!lastWave) EndWave();
        }

        public int DebugSpawnViruses(Vector3 at, int n)
        {
            var form = S.waves.Count > 0 ? S.waves[0].virus : null;
            if (form == null) return 0;
            int made = 0;
            for (int i = 0; i < n; i++)
            {
                var v = Army.Spawn(form, at + Army.SlotOffset(i, 1.2f));
                if (v == null) continue;
                v.StartSeeking();
                made++;
            }
            return made;
        }

        // ---------- Where viruses go ----------

        /// <summary>A virus with nothing to infect nearby walks deeper into the airway.</summary>
        public Vector3 DeeperPoint(Vector3 from, int slot)
        {
            var regions = session.Regions;
            if (regions.Count == 0) return from;
            var here = Region.At(from);
            int next = here != null ? Mathf.Min(here.Index + 1, regions.Count - 1) : 0;
            // Already in the deepest area: wander between its cells.
            if (here != null && here.Index == regions.Count - 1 && here.Cells.Count > 0)
                return here.Cells[(slot * 7 + (int)(Time.time / 6f)) % here.Cells.Count].Position;
            return regions[next].RallyPosition + Army.SlotOffset(slot, 2.5f);
        }
    }
}
