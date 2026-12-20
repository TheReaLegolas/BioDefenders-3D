using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Runs one match: the commander, the starting army, the front line, mutation points,
    /// the antibody lock, and win / lose (design doc sections 6 and 7).
    /// There is one in each level scene, next to a WaveDirector, a MatchLogger and the GameUI.
    /// </summary>
    [RequireComponent(typeof(WaveDirector))]
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }
        public static Transform UnitRoot { get; private set; }
        public static Transform ImmuneRoot { get; private set; }

        [Tooltip("All the numbers for this route.")]
        public GameConfig config;
        [Tooltip("Where the commander starts (its blue arrow is the facing).")]
        public Transform commanderStart;

        public GameConfig Config => config;
        public MatchPhase Phase { get; set; } = MatchPhase.NotStarted;
        public int FrontIndex { get; private set; }
        public int MutationPoints { get; private set; }
        public bool Vaccinated { get; private set; }
        public string ParticipantCode { get; private set; } = "";
        public float MatchStartTime { get; private set; }
        public float ElapsedTime => Phase == MatchPhase.NotStarted ? 0f : (Phase == MatchPhase.Ended ? endTime : Time.time) - MatchStartTime;
        public MatchResult Result { get; private set; }
        public string ResultReason { get; private set; } = "";
        public int Retreats { get; private set; }
        /// <summary>Attack (you are the flu) or defense (you are the immune system).</summary>
        public GameMode Mode { get; private set; }
        public bool IsDefense => Mode == GameMode.Defense;
        public WaveDirector Waves { get; private set; }
        public List<Region> Regions { get; } = new List<Region>();
        public Region Front => FrontIndex < Regions.Count ? Regions[FrontIndex] : null;

        /// <summary>The form antibodies currently hunt: the one you fired most recently (section 9.3).</summary>
        public UnitDefinition AntibodyTarget { get; private set; }

        /// <summary>The added-up effects of every mutation bought this match.</summary>
        public MutationModifiers Mods { get; } = new MutationModifiers();

        readonly HashSet<UnitDefinition> unlockedForms = new HashSet<UnitDefinition>();
        readonly HashSet<MutationDefinition> bought = new HashSet<MutationDefinition>();
        readonly Queue<UnitDefinition> recentShots = new Queue<UnitDefinition>();
        float endTime, nextWipeCheck;

        void Awake()
        {
            Instance = this;
            Waves = GetComponent<WaveDirector>();
            // Fever, antibiotics, dendritic cells and the boss (step 2.2b); added here so existing scenes get it too.
            if (GetComponent<BodyEvents>() == null) gameObject.AddComponent<BodyEvents>();
            if (GetComponent<PatientLog>() == null) gameObject.AddComponent<PatientLog>();
            if (GetComponent<LossCauses>() == null) gameObject.AddComponent<LossCauses>();
            if (GetComponent<Encyclopedia>() == null) gameObject.AddComponent<Encyclopedia>();
            if (GetComponent<Achievements>() == null) gameObject.AddComponent<Achievements>();
            if (GetComponent<Sfx>() == null) gameObject.AddComponent<Sfx>();
            if (GetComponent<DefenseMode>() == null) gameObject.AddComponent<DefenseMode>();
            // Step 5 polish: background sound, screen effects, floating specks, the F3 performance overlay.
            if (GetComponent<Ambience>() == null) gameObject.AddComponent<Ambience>();
            if (GetComponent<ScreenEffects>() == null) gameObject.AddComponent<ScreenEffects>();
            if (GetComponent<AirMotes>() == null) gameObject.AddComponent<AirMotes>();
            if (GetComponent<PerfOverlay>() == null) gameObject.AddComponent<PerfOverlay>();
#if UNITY_EDITOR
            // F8-F11 test shortcuts, only in the Unity editor (never in the build students play).
            if (GetComponent<DebugKeys>() == null) gameObject.AddComponent<DebugKeys>();
#endif
            UnitRoot = new GameObject("Army").transform;
            ImmuneRoot = new GameObject("Immune system").transform;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            EventBus.Unsubscribe<RegionCaptured>(OnRegionCaptured);
            EventBus.Unsubscribe<CellInfected>(OnCellInfectedPoints);
            EventBus.Unsubscribe<UnitDied>(OnUnitDiedPoints);
            EventBus.Unsubscribe<RegionLost>(OnRegionLost);
        }

        void Start()
        {
            if (config == null) { Debug.LogError("GameSession needs a Game Config asset.", this); enabled = false; return; }

            Regions.AddRange(Region.All);
            Regions.Sort((a, b) => a.order.CompareTo(b.order));
            for (int i = 0; i < Regions.Count; i++) { Regions[i].Index = i; Regions[i].SetGateOpen(false); }
            foreach (var r in Regions) r.CollectCells();

            if (RuntimeNavMesh.Instance != null) RuntimeNavMesh.Instance.BuildNow();
            else Debug.LogError("No RuntimeNavMesh in the scene: units can't walk.", this);

            foreach (var f in config.playerForms) if (f != null && f.startsUnlocked) unlockedForms.Add(f);

            EventBus.Subscribe<RegionCaptured>(OnRegionCaptured);
            EventBus.Subscribe<CellInfected>(OnCellInfectedPoints);
            EventBus.Subscribe<UnitDied>(OnUnitDiedPoints);
            EventBus.Subscribe<RegionLost>(OnRegionLost);

            // The commander is in the level before the match starts, so the start screen has a view.
            var start = commanderStart != null ? commanderStart : transform;
            Commander.Create(config.commander, start.position, start.rotation);
        }

        // ---------- Starting and ending ----------

        public void StartMatch(string participantCode, bool vaccinated, GameMode mode = GameMode.Attack)
        {
            ParticipantCode = participantCode;
            Vaccinated = vaccinated;
            MatchStartTime = Time.time;
            Phase = MatchPhase.Calm;
            Army.Reset();
            Mode = mode;

            if (mode == GameMode.Defense)
            {
                // The attack-only systems sit this one out: immune waves, act 3 events, the attack news lines.
                FrontIndex = Regions.Count - 1;
                Waves.enabled = false;
                if (TryGetComponent<BodyEvents>(out var body)) body.enabled = false;
                if (TryGetComponent<PatientLog>(out var log)) log.enabled = false;
                EventBus.Publish(new MatchStarted { participantCode = participantCode, vaccinated = vaccinated });
                GetComponent<DefenseMode>().Begin();
                Ticker.Post("Ali sat next to a classmate with the flu. The viruses are on their way in.");
                return;
            }

            var c = Commander.Instance;
            var def = config.playerForms.Count > 0 ? config.playerForms[0] : null;
            if (def != null)
                for (int i = 0; i < config.rules.startingUnits; i++)
                    Army.Spawn(def, c.transform.position + Army.SlotOffset(i, 2f) - c.FlatForward * 2f);

            // Immune cells that live in a region from the start (e.g. alveolar macrophages in the air sacs).
            foreach (var r in Regions)
            {
                if (r.residentImmune == null) continue;
                for (int i = 0; i < r.residentCount; i++)
                {
                    var p = r.immuneSpawnPoints.Count > 0 ? r.immuneSpawnPoints[i % r.immuneSpawnPoints.Count].position : r.transform.position;
                    var cell = Waves.SpawnImmune(r.residentImmune, p + Random.insideUnitSphere * 3f);
                    if (cell != null) cell.Home = r;
                }
            }

            EventBus.Publish(new MatchStarted { participantCode = participantCode, vaccinated = vaccinated });
            Waves.Begin();
            Ticker.Post(vaccinated ? config.preventionStartLine : config.startLine);
            if (!string.IsNullOrEmpty(config.introRadio)) Radio.Say(config.introRadio);
        }

        public void EndMatch(MatchResult result, string reason)
        {
            if (Phase == MatchPhase.Ended) return;
            Phase = MatchPhase.Ended;
            // A loss ends with one sentence on how the body did it (section 13, "Defeat line"). Attack mode only.
            if (result == MatchResult.Loss && LossCauses.Instance != null && !IsDefense)
            {
                string why = LossCauses.Instance.Sentence();
                if (!string.IsNullOrEmpty(why)) reason += " " + why;
            }
            Result = result;
            ResultReason = reason;
            endTime = Time.time;
            if (Achievements.Instance != null) Achievements.Instance.MatchEnding(result);   // before the logger saves the match
            EventBus.Publish(new MatchEnded { result = result, reason = reason });
        }

        float nextReinforcement, nextReinforcementRadio;
        int reinforcementForm;

        void Update()
        {
            if (Phase != MatchPhase.Calm && Phase != MatchPhase.Wave) return;
            if (IsDefense) return;   // DefenseMode runs the defense match
            if (Time.time >= nextReinforcement)
            {
                nextReinforcement = Time.time + Mathf.Max(1f, config.rules.reinforcementInterval);
                SendReinforcements();
            }
            if (Time.time < nextWipeCheck) return;
            nextWipeCheck = Time.time + 1f;

            // Losing the whole army (no units, no infected cells still making more) = game over (section 7.3).
            if (Army.Total == 0)
            {
                bool factories = false;
                foreach (var cell in HostCell.All) if (cell.IsInfected) { factories = true; break; }
                if (!factories) EndMatch(MatchResult.Loss, "Your whole army is gone, and no infected cells are left to make more viruses.");
            }
        }

        /// <summary>
        /// Areas you hold keep the infection going: infected cells there keep releasing viruses, which infect
        /// the cells next to them, and so on. The game shows this as new viruses walking up from behind the front.
        /// </summary>
        void SendReinforcements()
        {
            var rules = config.rules;
            var c = Commander.Instance;
            if (c == null || Army.Total >= rules.reinforcementArmyLimit || Army.AtCap) return;
            int held = 0;
            Region newest = null;
            foreach (var r in Regions)
                if (r.State == RegionState.Captured && (!config.reinforcementsOnlyFromCells || r.Cells.Count > 0)) { held++; newest = r; }
            int n = Mathf.Min(held * rules.reinforcementsPerCapturedRegion, rules.reinforcementArmyLimit - Army.Total);
            if (n <= 0 || newest == null) return;

            // They come in at the start of the front area (or the last area you hold), in your unlocked forms in turn.
            var from = Front != null ? Front.RallyPosition : newest.RallyPosition;
            int sent = 0;
            for (int i = 0; i < n; i++)
            {
                UnitDefinition form = null;
                for (int k = 0; k < config.playerForms.Count && form == null; k++)
                {
                    var f = config.playerForms[(reinforcementForm + k) % config.playerForms.Count];
                    if (f != null && IsFormUnlocked(f)) { form = f; reinforcementForm += k + 1; }
                }
                if (form == null) break;
                var u = Army.Spawn(form, from + Army.SlotOffset(i, 1.5f));
                if (u == null) continue;
                u.Follow();
                sent++;
            }
            if (sent > 0 && Time.time >= nextReinforcementRadio)
            {
                nextReinforcementRadio = Time.time + 45f;
                Radio.Say($"+{sent} new viruses from the areas you hold. The infection keeps spreading behind you.");
            }
        }

        // ---------- The front line (section 7) ----------

        /// <summary>Where the commander respawns: the last captured region, else the start.</summary>
        public Vector3 RespawnPoint
        {
            get
            {
                for (int i = Mathf.Min(FrontIndex, Regions.Count - 1); i >= 0; i--)
                    if (Regions[i].State == RegionState.Captured) return Regions[i].RallyPosition;
                return commanderStart != null ? commanderStart.position : transform.position;
            }
        }

        void OnRegionCaptured(RegionCaptured e)
        {
            if (IsDefense) return;
            AddPoints(config.rules.pointsPerRegionCaptured);
            if (!string.IsNullOrEmpty(e.region.symptomLine)) Ticker.Post(e.region.symptomLine);

            if (e.region.Index != FrontIndex) { Radio.Say($"We took back the {e.region.displayName.ToLower()}!"); return; }

            FrontIndex++;
            if (FrontIndex >= Regions.Count)
            {
                EndMatch(MatchResult.Win, "Every region is yours. Ali is sick in bed.");
                return;
            }
            Radio.Say($"{e.region.displayName} is ours! The way to the {Front.displayName.ToLower()} is open.");
            EventBus.Publish(new FrontAdvanced { newFront = Front });
        }

        void OnRegionLost(RegionLost e)
        {
            if (IsDefense) return;
            int lostIndex = e.region.Index;
            if (lostIndex == 0)
            {
                EndMatch(MatchResult.Loss, $"The immune system cleared the {e.region.displayName.ToLower()}, where you came in.");
                return;
            }

            // Automatic retreat (section 7.3): the front moves back to the lost region,
            // and everyone falls back to the region before it.
            for (int i = lostIndex; i < Regions.Count; i++) Regions[i].ResetToEnemy();
            FrontIndex = lostIndex;
            var to = Regions[lostIndex - 1];
            Retreats++;
            EventBus.Publish(new RetreatStarted { from = e.region, to = to });
            Radio.Say($"Retreat! We lost the {e.region.displayName.ToLower()}. Fall back to the {to.displayName.ToLower()}!");
            CameraShake.Add(0.4f);

            var rally = to.RallyPosition;
            Army.RetreatTo(rally);
            if (Commander.Instance != null) Commander.Instance.TeleportTo(rally);
        }

        // ---------- Mutations (section 8.4) ----------

        // Mutation points from what you do (playtest 6): infecting cells and killing immune cells, plus area bonuses.
        float pointFraction;

        void AddFraction(float amount)
        {
            if (Phase != MatchPhase.Calm && Phase != MatchPhase.Wave) return;
            if (IsDefense) return;   // defense uses energy instead (DefenseMode)
            pointFraction += amount;
            int whole = Mathf.FloorToInt(pointFraction);
            if (whole <= 0) return;
            pointFraction -= whole;
            AddPoints(whole);
        }

        void OnCellInfectedPoints(CellInfected e) => AddFraction(config.rules.pointsPerCellInfected);
        void OnUnitDiedPoints(UnitDied e)
        {
            if (e.unit == null || e.unit.Team != Team.Blue || IsDefense) return;
            float pts = e.unit.Definition.pointsOnKill;
            // Floating "+0.5" over the cell: killing immune cells is how you earn mutations (playtest 6).
            if (pts >= 0.1f && (Phase == MatchPhase.Calm || Phase == MatchPhase.Wave))
                Effects.FloatText(e.unit.transform.position + Vector3.up * (e.unit.Definition.size + 0.5f),
                    "+" + pts.ToString("0.##"), new Color(0.85f, 0.6f, 1f));
            AddFraction(pts);
        }

        /// <summary>Progress toward the next mutation point (0-1), for the HUD.</summary>
        public float PointProgress => pointFraction;

        public void AddPoints(int n)
        {
            if (n <= 0) return;
            MutationPoints += n;
            EventBus.Publish(new MutationPointsChanged { points = MutationPoints });
        }

        /// <summary>A new form arrives with a first batch next to the commander, so it can be used right away.</summary>
        void GiveStarterUnits(UnitDefinition form)
        {
            var c = Commander.Instance;
            int n = 0;
            if (c != null)
                for (int i = 0; i < config.rules.newFormStarterUnits && !Army.AtCap; i++)
                {
                    var u = Army.Spawn(form, c.transform.position - c.FlatForward * 2f + Army.SlotOffset(i, 2f));
                    if (u == null) continue;
                    u.Follow();
                    n++;
                }
            int key = config.playerForms.IndexOf(form) + 1;
            Radio.Say(n > 0
                ? $"Copying errors made {n} {form.displayName.ToLower()}es. They're with you: press {key}. Fire them into cells to make more."
                : $"{form.displayName} unlocked: press {key}. Fire them into cells to make more.");
        }

        public bool IsFormUnlocked(UnitDefinition def) => unlockedForms.Contains(def);

        // ---------- Weapons (section 8.6) ----------

        readonly HashSet<WeaponKind> unlockedWeapons = new HashSet<WeaponKind>();
        WeaponSettings fallbackWeapons;

        /// <summary>The weapon numbers: the config's asset, or defaults if it has none (e.g. the core test).</summary>
        public WeaponSettings Weapons
        {
            get
            {
                if (config.weapons != null) return config.weapons;
                if (fallbackWeapons == null) fallbackWeapons = ScriptableObject.CreateInstance<WeaponSettings>();
                return fallbackWeapons;
            }
        }

        readonly HashSet<int> unlockedGuns = new HashSet<int>();

        /// <summary>Every gun is open unless WeaponSettings.gunsFromAchievements is on; then a gun opens with its achievement (8.6).</summary>
        public bool IsGunUnlocked(int index)
        {
            var guns = Weapons.guns;
            if (index < 0 || index >= guns.Length) return false;
            if (!Weapons.gunsFromAchievements) return true;
            var g = guns[index];
            if (g.startsUnlocked || unlockedGuns.Contains(index)) return true;
            return !string.IsNullOrEmpty(g.unlockAchievement) && Achievements.Instance != null && Achievements.Instance.Has(g.unlockAchievement);
        }

        /// <summary>What opens a locked gun, for the radio and the gun bar ("" if it's open).</summary>
        public string GunUnlockHint(int index)
        {
            if (IsGunUnlocked(index)) return "";
            var g = Weapons.guns[index];
            var info = System.Array.Find(Achievements.All, a => a.id == g.unlockAchievement);
            return info != null ? $"Earn \"{info.name}\": {info.how}" : "Locked.";
        }

        /// <summary>The 1-based numbers of the guns open now, e.g. "1;2;4" (for the log).</summary>
        public string OpenGuns()
        {
            var list = new List<string>();
            for (int i = 0; i < Weapons.guns.Length; i++) if (IsGunUnlocked(i)) list.Add((i + 1).ToString());
            return string.Join(";", list);
        }

        /// <summary>A special is usable when a gun you have carries it (or a card unlocked it).</summary>
        public bool IsWeaponUnlocked(WeaponKind k)
        {
            if (unlockedWeapons.Contains(k)) return true;
            if (k == WeaponKind.Hook && Weapons.hookStartsUnlocked) return true;   // the E item, not on a gun
            var guns = Weapons.guns;
            for (int i = 0; i < guns.Length; i++) if (guns[i].special == k && IsGunUnlocked(i)) return true;
            return false;
        }
        public bool IsBought(MutationDefinition m) => bought.Contains(m);

        /// <summary>Why a mutation can't be bought right now, or null if it can.</summary>
        public string WhyCantBuy(MutationDefinition m)
        {
            if (bought.Contains(m)) return "Already yours.";
            if (Phase != MatchPhase.Calm && Phase != MatchPhase.Wave) return "The match isn't running.";
            if (m.requires != null && !bought.Contains(m.requires)) return $"Needs {m.requires.displayName} first.";
            if (m.excludes != null && bought.Contains(m.excludes)) return $"Can't have it together with {m.excludes.displayName}.";
            foreach (var other in bought) if (other.excludes == m) return $"Can't have it together with {other.displayName}.";
            if (MutationPoints < m.cost) return $"Needs {m.cost} points (you have {MutationPoints}).";
            return null;
        }

        public bool Buy(MutationDefinition m)
        {
            if (WhyCantBuy(m) != null) return false;
            MutationPoints -= m.cost;
            bought.Add(m);
            Mods.Add(m);
            // Armour reaches the viruses you already have, too (section 8.4: upgrades reach living units).
            if (m.unitHealthBonus > 0f)
            {
                float before = 1f + Mods.unitHealthBonus - m.unitHealthBonus;
                foreach (var u in Unit.Red) u.ScaleHealth((before + m.unitHealthBonus) / before);
            }
            if (m.commanderHealthBonus > 0f && Commander.Instance != null) Commander.Instance.Heal(m.commanderHealthBonus);
            if (m.unlocksWeapon != WeaponKind.None)
            {
                unlockedWeapons.Add(m.unlocksWeapon);
                Radio.Say($"New weapon: {WeaponSettings.Name(m.unlocksWeapon)}. Key: {WeaponSettings.Key(m.unlocksWeapon)}.");
            }
            if (m.unlocksForm != null)
            {
                unlockedForms.Add(m.unlocksForm);
                GiveStarterUnits(m.unlocksForm);
            }
            EventBus.Publish(new MutationBought { mutation = m });
            EventBus.Publish(new MutationPointsChanged { points = MutationPoints });
            return true;
        }

        // ---------- Antibody lock (section 9.3) ----------

        public void RecordFired(UnitDefinition def)
        {
            recentShots.Enqueue(def);
            while (recentShots.Count > Mathf.Max(1, config.rules.antibodyLockWindow)) recentShots.Dequeue();

            var counts = new Dictionary<UnitDefinition, int>();
            UnitDefinition top = null;
            int best = 0;
            foreach (var d in recentShots)
            {
                counts.TryGetValue(d, out int n);
                counts[d] = ++n;
                if (n > best) { best = n; top = d; }
            }
            if (top == AntibodyTarget) return;
            AntibodyTarget = top;
            EventBus.Publish(new AntibodiesLocked { form = top });
        }
    }
}
