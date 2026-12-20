using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// One area of a route, e.g. "Nasal cavity" (design doc section 7).
    /// Its BoxCollider (a trigger) marks the area. It publishes its control (0-1) and state, and the
    /// events RegionCaptured / RegionLost (section 15, contract 3). GameSession moves the front line.
    ///
    /// Region API for other code:
    ///   Region.All (in route order), Region.At(position), region.Control, region.State, region.IsOpen
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Region : MonoBehaviour
    {
        public static readonly List<Region> All = new List<Region>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        [Header("Identity")]
        public string displayName = "Region";
        [Tooltip("Order along the route: 0 = entry region.")]
        public int order;
        public RegionKind kind = RegionKind.InfectCells;
        [Tooltip("Act of the run this region belongs to: 1, 2 or 3 (section 6.1).")]
        public int act = 1;
        [Tooltip("Bronchi, bronchioles and air sacs: the lower airway (for the deep-lung mutation).")]
        public bool lowerAirway;

        [Header("Immune cells that live here from the start (e.g. alveolar macrophages)")]
        public UnitDefinition residentImmune;
        public int residentCount;
        [Tooltip("Ali's symptom when this region is captured (news ticker), e.g. \"Ali is sneezing.\"")]
        public string symptomLine = "";
        [Tooltip("Shown as the goal, e.g. \"Infect cells in the nasal cavity\".")]
        public string goalText = "";

        [Header("Places")]
        [Tooltip("Where the army regroups after a retreat, and where the commander respawns.")]
        public Transform rallyPoint;
        [Tooltip("Blocks the passage to the next region until this one is captured.")]
        public GameObject gateToNext;
        [Tooltip("Where immune cells enter this region.")]
        public List<Transform> immuneSpawnPoints = new List<Transform>();

        [Header("Cross regions")]
        public Transform crossGoal;
        public float crossRadius = 4f;
        [Tooltip("Units that must reach the far side together.")]
        public int crossRequired = 14;

        [Tooltip("Where this area is on the body map (HUD): 0-1 across, 0-1 down a front view of the head and chest. "
               + "Two points for areas that are on both sides (left and right lung).")]
        public Vector2[] bodyMapPoints = new Vector2[0];

        public float Control { get; private set; }
        public RegionState State { get; private set; } = RegionState.Enemy;
        public bool HadFoothold { get; private set; }
        public int Index { get; set; }
        /// <summary>True for every region up to and including the front.</summary>
        public bool IsOpen => GameSession.Instance == null || Index <= GameSession.Instance.FrontIndex;
        public bool IsFront => GameSession.Instance != null && Index == GameSession.Instance.FrontIndex;

        public readonly List<HostCell> Cells = new List<HostCell>();
        public int CellsTaken { get; private set; }
        public int UnitsAtGoal { get; private set; }

        BoxCollider box;
        float nextUpdate;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Vector3 RallyPosition => rallyPoint != null ? rallyPoint.position : transform.position;

        public bool Contains(Vector3 p)
        {
            if (box == null) box = GetComponent<BoxCollider>();
            var local = transform.InverseTransformPoint(p) - box.center;
            var h = box.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        public static Region At(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Contains(p)) return All[i];
            return null;
        }

        /// <summary>Called once by GameSession: finds the body cells inside this region.</summary>
        public void CollectCells()
        {
            Cells.Clear();
            foreach (var c in HostCell.All)
                if (Contains(c.transform.position)) { Cells.Add(c); c.Region = this; }
        }

        public string GoalLine
        {
            get
            {
                string text = !string.IsNullOrEmpty(goalText) ? goalText
                    : kind == RegionKind.Cross ? $"Get viruses through the {displayName.ToLower()}"
                    : $"Infect cells in the {displayName.ToLower()}";
                if (kind == RegionKind.Cross) return $"{text}: {UnitsAtGoal} / {CrossRequiredNow}";
                var rules = GameSession.Instance != null ? GameSession.Instance.Config.rules : null;
                int needed = Mathf.CeilToInt(Cells.Count * (rules != null ? rules.infectFractionToCapture : 0.7f));
                return $"{text}: {Mathf.Min(CellsTaken, needed)} / {needed}";
            }
        }

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Phase == MatchPhase.NotStarted || session.Phase == MatchPhase.Ended) return;
            if (Time.time < nextUpdate) return;
            nextUpdate = Time.time + 0.25f;

            Control = Mathf.Clamp01(MeasureControl(session.Config.rules));
            // A "get through" region stays full once taken, even after your units walk on.
            if (kind == RegionKind.Cross && State == RegionState.Captured) Control = 1f;
            // Defense mode only shows how infected each area is; nothing is captured or lost.
            if (session.IsDefense) return;
            if (!IsOpen) return;

            var rules = session.Config.rules;
            if (State == RegionState.Captured)
            {
                // Regions you only cross can't be lost once taken (section 7.3).
                if (kind != RegionKind.Cross && Control < rules.capturedLossThreshold) Lose();
                return;
            }

            if (Control >= 1f)
            {
                // A boss guards its region: no capture while it lives (step 2.2b).
                if (BodyEvents.Instance != null && BodyEvents.Instance.BossGuards(this)) Control = 0.99f;
                else { Capture(); return; }
            }
            if (Control >= rules.footholdThreshold) { HadFoothold = true; State = RegionState.Contested; }
            // Only infected-cell areas can be lost this way; in a "get through" area your units just walked out.
            else if (kind != RegionKind.Cross && HadFoothold && Control <= 0f && IsFront) Lose();
        }

        /// <summary>Viruses needed at the goal now: crossRequired, or your whole army if the rules say so and it's smaller.</summary>
        public int CrossRequiredNow
        {
            get
            {
                var rules = GameSession.Instance != null && GameSession.Instance.Config != null ? GameSession.Instance.Config.rules : null;
                if (rules == null || !rules.crossNeedsAtMostWholeArmy) return crossRequired;
                return Mathf.Clamp(Unit.Red.Count, 1, crossRequired);
            }
        }

        float MeasureControl(MatchRules rules)
        {
            if (kind == RegionKind.Cross)
            {
                int n = 0;
                if (crossGoal != null)
                {
                    float r2 = crossRadius * crossRadius;
                    var g = crossGoal.position;
                    foreach (var u in Unit.Red) if ((u.transform.position - g).sqrMagnitude <= r2) n++;
                }
                UnitsAtGoal = n;
                int need = CrossRequiredNow;
                return need > 0 ? (float)n / need : 1f;
            }

            int taken = 0;
            foreach (var c in Cells) if (c.CountsAsTaken) taken++;
            CellsTaken = taken;
            if (Cells.Count == 0) return 0f;
            return (float)taken / Cells.Count / Mathf.Max(0.01f, rules.infectFractionToCapture);
        }

        /// <summary>Debug key (editor only): infect what can be infected here and take the region now.</summary>
        public void DebugCapture(UnitDefinition form)
        {
            if (State == RegionState.Captured) return;
            if (kind != RegionKind.Cross && form != null)
                foreach (var c in Cells) if (c.IsInfectable) c.Infect(form);
            Capture();
        }

        void Capture()
        {
            State = RegionState.Captured;
            HadFoothold = true;
            SetGateOpen(true);
            EventBus.Publish(new RegionCaptured { region = this });
        }

        void Lose()
        {
            State = RegionState.Enemy;
            HadFoothold = false;
            EventBus.Publish(new RegionLost { region = this });
        }

        /// <summary>Called by GameSession when the front moves back past this region.</summary>
        public void ResetToEnemy()
        {
            State = RegionState.Enemy;
            HadFoothold = false;
            SetGateOpen(false);
        }

        public void SetGateOpen(bool open)
        {
            if (gateToNext == null || gateToNext.activeSelf != open) return;
            gateToNext.SetActive(!open);
            RuntimeNavMesh.RequestRebuild();
        }

        void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = kind == RegionKind.Cross ? new Color(1f, 0.8f, 0.2f, 0.15f) : new Color(1f, 0.3f, 0.4f, 0.12f);
            Gizmos.DrawCube(b.center, b.size);
            Gizmos.color = Gizmos.color * 3f;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
