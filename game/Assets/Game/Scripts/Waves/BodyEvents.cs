using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Act 3, "the body fights back" (design doc sections 6.1, 9.1, 9.5, 12.3; step 2.2b):
    /// - Fever: from act 3 Ali has a fever, and infected cells make viruses more slowly. The temperature rises each day.
    /// - Antibiotics: on one day the doctor gives Ali antibiotics. They only kill bacteria, so on the flu route
    ///   nothing happens, and the game says why.
    /// - Dendritic cells: catching one that carries a sample delays the adaptive cells (WaveDirector.AdaptiveDelay).
    /// - The boss: appears when the front reaches the last region and guards it (Region.Update asks BossGuards).
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class BodyEvents : MonoBehaviour
    {
        public static BodyEvents Instance { get; private set; }

        public bool FeverOn { get; private set; }
        public float Temperature { get; private set; } = 37f;
        public ImmuneCell Boss { get; private set; }

        GameSession session;
        bool antibioticDone, bossSpawned;
        float pillsUntil, pillsHitAt = -1f, nextGuardRadio;

        WaveSettings W => session.Config.waves;

        void Awake()
        {
            session = GetComponent<GameSession>();
            Instance = this;
        }

        void OnEnable()
        {
            EventBus.Subscribe<FrontAdvanced>(OnFront);
            EventBus.Subscribe<DayStarted>(OnDay);
            EventBus.Subscribe<CalmStarted>(OnCalm);
            EventBus.Subscribe<UnitDied>(OnUnitDied);
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<FrontAdvanced>(OnFront);
            EventBus.Unsubscribe<DayStarted>(OnDay);
            EventBus.Unsubscribe<CalmStarted>(OnCalm);
            EventBus.Unsubscribe<UnitDied>(OnUnitDied);
            HostCell.FactorySpeed = 1f;
            if (Instance == this) Instance = null;
        }

        // ---------- Fever ----------

        void OnFront(FrontAdvanced e)
        {
            if (!FeverOn && e.newFront != null && e.newFront.act >= W.feverFromAct) StartFever();
            // The boss waits in the last region.
            if (!bossSpawned && session.Config.boss != null && e.newFront != null && e.newFront.Index == session.Regions.Count - 1)
                SpawnBoss(e.newFront);
        }

        void StartFever()
        {
            FeverOn = true;
            Temperature = W.feverStartTemperature;
            // Fever slows how fast the virus copies itself inside cells (section 9.1).
            HostCell.FactorySpeed = W.feverFactorySpeed;
            EventBus.Publish(new FeverChanged { temperature = Temperature });
            Ticker.Post($"Ali has a fever: {Temperature:0.0} C. His body heats up to slow the virus down.");
            Radio.Say("Fever! Infected cells make new viruses more slowly now.");
        }

        void OnDay(DayStarted e)
        {
            if (!FeverOn || e.day <= 1) return;
            Temperature = Mathf.Min(W.feverMaxTemperature, Temperature + W.feverRisePerDay);
            EventBus.Publish(new FeverChanged { temperature = Temperature });
            Ticker.Post($"Ali's temperature: {Temperature:0.0} C.");
        }

        // ---------- Antibiotics (section 9.5) ----------

        void OnCalm(CalmStarted e)
        {
            if (antibioticDone || W.antibioticDay <= 0 || e.day != W.antibioticDay) return;
            antibioticDone = true;
            Ticker.Post("The doctor gave Ali antibiotics...");
            EventBus.Publish(new BannerMessage { main = "Antibiotics!", sub = "The doctor gave Ali antibiotics" });
            pillsUntil = Time.time + 3f;
            pillsHitAt = Time.time + 2.2f;
        }

        void Update()
        {
            if (Time.time < pillsUntil) RainPills();
            if (pillsHitAt > 0f && Time.time >= pillsHitAt)
            {
                pillsHitAt = -1f;
                // Through the shared damage rules: viruses take no damage from antibiotics (UnitDefinition multiplier 0).
                int hurt = 0;
                foreach (var u in Unit.Red.ToArray())
                    if (Damage.Deal(u, new DamageInfo(DamageType.Antibiotic, 999f)) > 0f) hurt++;
                EventBus.Publish(new AntibioticGiven { unitsHurt = hurt });
                Radio.Say(hurt == 0
                    ? $"...nothing happened! Antibiotics only kill bacteria. {Cap(session.Config.microbeName)} is a virus."
                    : $"The antibiotics killed {hurt} of our units!");
                Ticker.Post($"Antibiotics don't work on viruses: Ali's {session.Config.microbeName} goes on.");
            }
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        float nextPill;

        void RainPills()
        {
            var c = Commander.Instance;
            if (c == null || Time.time < nextPill) return;
            nextPill = Time.time + 0.08f;
            var p = c.transform.position + new Vector3(Random.Range(-12f, 12f), 9f, Random.Range(-12f, 12f));
            Pill.Drop(p);
        }

        // ---------- Dendritic cells (section 12.3) ----------

        void OnUnitDied(UnitDied e)
        {
            if (!(e.unit is ImmuneCell cell)) return;
            if (cell.CarryingSample)
            {
                session.Waves.DelayAdaptive(W.delayPerCatch);
                EventBus.Publish(new DendriticCaught { delayDays = session.Waves.AdaptiveDelay });
                Radio.Say("Caught it! The lymph node never got the sample, so antibodies and killer T cells come a day later.");
            }
            if (cell == Boss)
            {
                EventBus.Publish(new BossDefeated { boss = cell.Definition });
                EventBus.Publish(new BannerMessage { main = $"{cell.Definition.displayName} defeated!", sub = "The air sacs are open" });
                Boss = null;
            }
        }

        /// <summary>Where a dendritic cell runs with its sample: the spawn point furthest from it, toward the lymph nodes.</summary>
        public static Vector3 LymphExit(Vector3 from)
        {
            var s = GameSession.Instance;
            Vector3 best = from;
            float bestD = -1f;
            if (s == null) return best;
            for (int i = 0; i <= Mathf.Min(s.FrontIndex, s.Regions.Count - 1); i++)
                foreach (var p in s.Regions[i].immuneSpawnPoints)
                {
                    if (p == null) continue;
                    float d = (p.position - from).sqrMagnitude;
                    if (d > bestD) { bestD = d; best = p.position; }
                }
            return best;
        }

        public void SampleTaken(ImmuneCell cell)
        {
            EventBus.Publish(new DendriticGotSample { cell = cell });
            Radio.Say("A dendritic cell grabbed a piece of the virus! Catch it before it reaches the lymph node.");
        }

        public void SampleDelivered()
        {
            EventBus.Publish(new DendriticEscaped());
            Radio.Say("The dendritic cell reached the lymph node. Now the body learns our shape: adaptive cells are on their way.");
        }

        // ---------- Boss ----------

        void SpawnBoss(Region region)
        {
            bossSpawned = true;
            var at = region.immuneSpawnPoints.Count > 0 && region.immuneSpawnPoints[0] != null
                ? region.immuneSpawnPoints[0].position : region.transform.position;
            Boss = session.Waves.SpawnImmune(session.Config.boss, at, dayGrowth: false);   // a fixed fight, whatever the day
            if (Boss == null) return;
            Boss.Home = region;   // it guards this region
            EventBus.Publish(new BossAppeared { boss = Boss });
            EventBus.Publish(new BannerMessage { main = session.Config.boss.displayName, sub = $"It guards the {region.displayName.ToLower()}. Beat it to take the area." });
            CameraShake.Add(0.5f);
        }

        /// <summary>True while the boss is alive in this region (it can't be captured yet).</summary>
        public bool BossGuards(Region r)
        {
            if (Boss == null || !Boss.IsAlive || Boss.Home != r) return false;
            if (Time.time >= nextGuardRadio)
            {
                nextGuardRadio = Time.time + 20f;
                Radio.Say($"The {Boss.Definition.displayName.ToLower()} still guards the {r.displayName.ToLower()}. Beat it first!");
            }
            return true;
        }
    }

    /// <summary>A falling antibiotic pill (placeholder look): a two-coloured capsule that pops on the floor.</summary>
    public class Pill : MonoBehaviour
    {
        float vy;

        public static void Drop(Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(go.GetComponent<Collider>());
            go.name = "Antibiotic pill";
            go.transform.position = at;
            go.transform.rotation = Random.rotation;
            go.transform.localScale = new Vector3(0.25f, 0.35f, 0.25f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = UnitVisuals.MaterialFor(Random.value < 0.5f ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 1f, 1f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Pill>();
            Destroy(go, 4f);
        }

        void Update()
        {
            vy -= 20f * Time.deltaTime;
            var from = transform.position;
            var to = from + Vector3.up * vy * Time.deltaTime;
            transform.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0f);
            if (Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController))
            {
                Effects.Pop(hit.point, new Color(1f, 0.9f, 0.9f), 0.3f);
                Destroy(gameObject);
                return;
            }
            transform.position = to;
        }
    }
}
