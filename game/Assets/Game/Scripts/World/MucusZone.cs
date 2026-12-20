using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// A mucus floor that the cilia sweep along (design doc section 9.1, mucociliary clearance).
    /// It pushes the commander and every unit on it in the zone's blue arrow direction (its local +Z).
    /// Uses this object's BoxCollider as the area. At the start it also hangs sticky strands from the roof above it
    /// and puts droplet clouds in the air (playtest 6, see MucusStrands.cs).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MucusZone : MonoBehaviour
    {
        public static readonly List<MucusZone> All = new List<MucusZone>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); clearSpots.Clear(); }

        [Tooltip("Metres per second.")]
        public float pushSpeed = 2.5f;

        [Header("Strands and droplets (playtest 6)")]
        [Tooltip("Square metres of floor per hanging mucus strand (0 = none).")]
        public float metresPerStrand = 22f;
        [Tooltip("Square metres of floor per droplet cloud (0 = none).")]
        public float metresPerCloud = 110f;

        BoxCollider box;

        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }

        void Start()
        {
            var size = Vector3.Scale(box.size, transform.lossyScale);
            float area = Mathf.Abs(size.x * size.z);
            // Same layout every match, so the experiment groups all get the same level.
            var old = Random.state;
            Random.InitState(Mathf.RoundToInt(transform.position.x * 13f + transform.position.z * 7f));
            if (metresPerStrand > 0f)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(area / metresPerStrand), 2, 30);
                for (int i = 0; i < n; i++)
                {
                    var p = RandomPointOnFloor(out float floorY);
                    // Hang from the roof above; skip where there is no roof close enough.
                    if (!Physics.Raycast(new Vector3(p.x, floorY + 1f, p.z), Vector3.up, out var roof, 14f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (roof.point.y - floorY < 2.5f) continue;
                    MucusStrand.Create(transform, roof.point, floorY + Random.Range(0.5f, 1.3f));
                }
            }
            if (metresPerCloud > 0f)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(area / metresPerCloud), 1, 6);
                for (int i = 0; i < n; i++)
                {
                    var p = RandomPointOnFloor(out float floorY);
                    DropletCloud.Create(transform, new Vector3(p.x, floorY + Random.Range(1.8f, 2.6f), p.z), Random.Range(2.2f, 3.4f));
                }
            }
            Random.state = old;
        }

        Vector3 RandomPointOnFloor(out float floorY)
        {
            var h = box.size * 0.5f;
            var local = box.center + new Vector3(Random.Range(-h.x, h.x) * 0.85f, -h.y, Random.Range(-h.z, h.z) * 0.85f);
            var p = transform.TransformPoint(local);
            floorY = p.y;
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) floorY = hit.point.y;
            return p;
        }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        bool Contains(Vector3 p)
        {
            var local = transform.InverseTransformPoint(p) - box.center;
            var h = box.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y + 1f && Mathf.Abs(local.z) <= h.z;
        }

        struct ClearSpot { public Vector3 center; public float radius, until; }
        static readonly List<ClearSpot> clearSpots = new List<ClearSpot>();

        /// <summary>NA spray: neuraminidase dissolves the mucus here for a while (no push inside the spot).</summary>
        public static void Clear(Vector3 center, float radius, float seconds)
        {
            clearSpots.Add(new ClearSpot { center = center, radius = radius, until = Time.time + seconds });
        }

        public static bool IsCleared(Vector3 p)
        {
            for (int i = clearSpots.Count - 1; i >= 0; i--)
            {
                var s = clearSpots[i];
                if (Time.time >= s.until) { clearSpots.RemoveAt(i); continue; }
                var d = p - s.center; d.y = 0f;
                if (d.sqrMagnitude <= s.radius * s.radius) return true;
            }
            return false;
        }

        /// <summary>Push velocity at a point: the mucus (zero outside every zone) plus Ali's breathing (BreathingCycle).</summary>
        public static Vector3 PushAt(Vector3 p) => MucusPushAt(p) + BreathingCycle.PushAt(p);

        /// <summary>The mucus alone.</summary>
        public static Vector3 MucusPushAt(Vector3 p)
        {
            if (clearSpots.Count > 0 && IsCleared(p)) return Vector3.zero;
            for (int i = 0; i < All.Count; i++)
                if (All[i].Contains(p)) return All[i].transform.forward * All[i].pushSpeed;
            return Vector3.zero;
        }

        public static void PushAgent(NavMeshAgent agent)
        {
            if ((All.Count == 0 && BreathingCycle.Instance == null) || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            var p = agent.transform.position;
            var v = MucusPushAt(p);
            // Neuraminidase helps the virus cut through mucus (mutation); it doesn't change the air.
            var session = GameSession.Instance;
            if (session != null) v *= session.Mods.MucusFactor;
            v += BreathingCycle.PushAt(p);
            if (v != Vector3.zero) agent.Move(v * Time.deltaTime);
        }

        void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.9f, 0.4f, 0.5f);
            Gizmos.DrawWireCube(b.center, b.size);
            Gizmos.DrawLine(b.center, b.center + Vector3.forward * b.size.z * 0.5f);
        }
    }
}
