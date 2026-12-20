using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// A body cell that a virus can infect (design doc section 8.2).
    /// Healthy → Infected (a factory: swells and releases new viruses of the form that infected it)
    /// → Burst (dead after its last release). Killer T cells destroy infected cells early.
    /// Cells destroyed by killer T cells grow back as healthy cells after a while (the airway lining repairs itself).
    /// Place these in a level by hand, or let the setup menu scatter them.
    /// </summary>
    public class HostCell : MonoBehaviour, IDamageable
    {
        public enum CellState { Healthy, Infected, Burst, Destroyed }

        public static readonly List<HostCell> All = new List<HostCell>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); FactorySpeed = 1f; }

        [Tooltip("Health against killer T cells once infected.")]
        public float infectedHealth = 30f;

        public CellState State { get; private set; } = CellState.Healthy;
        public UnitDefinition InfectedBy { get; private set; }
        public Region Region { get; set; }

        public bool IsHealthy => State == CellState.Healthy;
        /// <summary>Healthy and not warned by interferon: a virus can infect it now.</summary>
        public bool IsInfectable => State == CellState.Healthy && Time.time >= ProtectedUntil;
        /// <summary>Interferon from an infected neighbour protects this cell until this time (section 9.1).</summary>
        public float ProtectedUntil { get; private set; }
        public bool IsInfected => State == CellState.Infected;
        /// <summary>Counts toward region control: infected, or burst by the virus (not yet regrown).</summary>
        public bool CountsAsTaken => State == CellState.Infected || State == CellState.Burst;

        // IDamageable: only an infected cell can be hurt, and only by killer T cells.
        public Team Team => Team.Blue;
        public bool IsAlive => State == CellState.Infected;
        public Vector3 Position => transform.position;

        Renderer rend;
        Vector3 baseScale;
        float health;
        Coroutine routine, warnRoutine;

        void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            baseScale = transform.localScale;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public float ResistanceMultiplier(in DamageInfo hit) => hit.type == DamageType.KillerT ? 1f : 0f;

        public bool TakeDamage(float amount, in DamageInfo hit)
        {
            if (State != CellState.Infected) return false;
            health -= amount;
            if (health > 0f) return false;
            // Killer T cells make the infected cell die, taking its virus factory with it.
            SetState(CellState.Destroyed);
            EventBus.Publish(new CellDestroyed { cell = this, cause = hit.type });
            return true;
        }

        public bool Infect(UnitDefinition virus)
        {
            if (!IsInfectable) return false;
            InfectedBy = virus;
            health = infectedHealth;
            SetState(CellState.Infected);
            EventBus.Publish(new CellInfected { cell = this, by = virus });
            SendInterferon();
            return true;
        }

        /// <summary>
        /// Interferon (section 9.1): a newly infected cell warns its neighbours, which resist infection for a while.
        /// The NS1 blocker mutation weakens the warning.
        /// </summary>
        void SendInterferon()
        {
            var session = GameSession.Instance;
            if (session == null) return;
            var rules = session.Config.rules;
            float factor = session.Mods.InterferonFactor;
            // NS1 mostly shortens the warning; the alarm still reaches the nearest neighbours.
            float radius = rules.interferonRadius * Mathf.Lerp(1f, factor, 0.5f), duration = rules.interferonDuration * factor;
            if (radius <= 0.1f || duration <= 0.1f) return;
            float r2 = radius * radius;
            // Everything in range is warned, and always at least the 2 nearest healthy cells (within twice the range),
            // so the alarm also shows where cells are far apart (e.g. the windpipe).
            HostCell near1 = null, near2 = null;
            float d1 = 4f * r2, d2 = 4f * r2;
            int warned = 0;
            foreach (var c in All)
            {
                if (c == this || c.State != CellState.Healthy) continue;
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d <= r2) { c.Warn(duration); warned++; continue; }
                if (d < d1) { near2 = near1; d2 = d1; near1 = c; d1 = d; }
                else if (d < d2) { near2 = c; d2 = d; }
            }
            if (warned < 2 && near1 != null) { near1.Warn(duration); warned++; }
            if (warned < 2 && near2 != null) near2.Warn(duration);
        }

        /// <summary>NS1 silencer: forget any interferon warning, and ignore new ones for a while.</summary>
        public void Silence(float immunity)
        {
            SilencedUntil = Mathf.Max(SilencedUntil, Time.time + immunity);
            if (Time.time >= ProtectedUntil) return;
            ProtectedUntil = Time.time;
            if (warnRoutine != null) { StopCoroutine(warnRoutine); warnRoutine = null; }
            var cfg = GameSession.Instance != null ? GameSession.Instance.Config : null;
            if (State == CellState.Healthy && cfg != null) SetMaterial(cfg.cellMaterial);
        }

        public float SilencedUntil { get; private set; }
        public bool IsWarned => State == CellState.Healthy && Time.time < ProtectedUntil;

        /// <summary>NA spray: neuraminidase frees the next new virus from this infected cell right away.</summary>
        public void ReleaseNow() { if (State == CellState.Infected) releaseNow = true; }
        bool releaseNow;

        IEnumerator WaitOrRelease(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !releaseNow) yield return null;
            releaseNow = false;
        }

        void Warn(float duration)
        {
            if (Time.time < SilencedUntil) return;
            ProtectedUntil = Mathf.Max(ProtectedUntil, Time.time + duration);
            if (warnRoutine != null) StopCoroutine(warnRoutine);
            warnRoutine = StartCoroutine(WarnLook());
        }

        IEnumerator WarnLook()
        {
            var cfg = GameSession.Instance.Config;
            SetMaterial(cfg.warnedCellMaterial != null ? cfg.warnedCellMaterial : cfg.cellMaterial);
            while (Time.time < ProtectedUntil && State == CellState.Healthy) yield return null;
            if (State == CellState.Healthy) SetMaterial(cfg.cellMaterial);
            warnRoutine = null;
        }

        void SetState(CellState s)
        {
            State = s;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            var cfg = GameSession.Instance != null ? GameSession.Instance.Config : null;

            switch (s)
            {
                case CellState.Healthy:
                    transform.localScale = baseScale;
                    SetMaterial(cfg != null ? cfg.cellMaterial : null);
                    break;
                case CellState.Infected:
                    SetMaterial(cfg != null ? cfg.infectedCellMaterial : null);
                    routine = StartCoroutine(Factory());
                    break;
                case CellState.Burst:
                case CellState.Destroyed:
                    transform.localScale = baseScale * 0.55f;
                    SetMaterial(cfg != null ? cfg.deadCellMaterial : null);
                    Effects.Pop(transform.position, new Color(0.6f, 0.3f, 0.5f), baseScale.x);
                    Effects.Sparks(transform.position + Vector3.up * baseScale.y * 0.5f, new Color(0.6f, 0.3f, 0.5f), 8, 5f, baseScale.x * 0.15f);
                    // Cells killed by killer T cells are replaced by new healthy cells, so the region's control
                    // falls and the virus has to win it back. Cells the virus burst stay counted as taken.
                    if (s == CellState.Destroyed && cfg != null && cfg.rules.cellRegrowTime > 0f)
                        routine = StartCoroutine(Regrow(cfg.rules.cellRegrowTime));
                    break;
            }
        }

        void SetMaterial(Material m)
        {
            if (rend != null && m != null) rend.sharedMaterial = m;
        }

        IEnumerator Factory()
        {
            var session = GameSession.Instance;
            var rules = session.Config.rules;
            var mods = session.Mods;
            yield return WaitOrRelease(rules.factoryFirstRelease * mods.FirstReleaseFactor);
            // Mutations count at release time, so they also speed up factories that already exist.
            for (int i = 0; i < rules.factoryReleaseCount + mods.extraReleases
                     + (Region != null && Region.lowerAirway ? mods.extraReleasesDeepLung : 0); i++)
            {
                // Swell as new viruses are assembled inside.
                transform.localScale = baseScale * (1f + 0.08f * (i + 1));
                if (!Army.AtCap)
                {
                    var spawnAt = transform.position + Random.insideUnitSphere.normalized * baseScale.x;
                    var unit = Army.Spawn(InfectedBy, spawnAt);
                    if (unit != null)
                    {
                        // A small bud on the cell's surface: new flu viruses leave the cell by budding.
                        Effects.Pop(spawnAt, InfectedBy.color, InfectedBy.size * 0.8f);
                        // New viruses wait here; the commander collects them with recall (right click).
                        // Your ammo only grows if you keep infecting cells and collecting what they release.
                        // In defense mode nobody collects them: they go straight for the next cell.
                        if (DefenseMode.Active) unit.StartSeeking(); else unit.Wait();
                        EventBus.Publish(new CellReleasedUnit { cell = this, unit = unit });
                    }
                }
                yield return WaitOrRelease(rules.factoryReleaseInterval / (FactorySpeed * mods.FactorySpeed));
            }
            // The used-up cell bursts and dies.
            SetState(CellState.Burst);
        }

        /// <summary>Global factory speed (fever will lower it later: fever slows virus replication).</summary>
        public static float FactorySpeed = 1f;

        IEnumerator Regrow(float seconds)
        {
            yield return new WaitForSeconds(seconds * Random.Range(0.8f, 1.2f));
            InfectedBy = null;
            SetState(CellState.Healthy);
        }

        public static HostCell NearestHealthy(Vector3 from, float radius) => Nearest(from, radius, true);
        public static HostCell NearestInfected(Vector3 from, float radius) => Nearest(from, radius, false);

        static HostCell Nearest(Vector3 from, float radius, bool healthy)
        {
            HostCell best = null;
            float bestSq = radius * radius;
            foreach (var c in All)
            {
                if (healthy ? !c.IsInfectable : !c.IsInfected) continue;
                // Only cells in regions that are open to the player count (no infecting through walls).
                if (healthy && c.Region != null && !c.Region.IsOpen) continue;
                float d = (c.transform.position - from).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = c; }
            }
            return best;
        }
    }
}
