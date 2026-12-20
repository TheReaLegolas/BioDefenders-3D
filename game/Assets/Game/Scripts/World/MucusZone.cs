using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// A mucus floor that the cilia sweep along (design doc section 9.1, mucociliary clearance).
    /// It pushes the commander and every unit on it in the zone's blue arrow direction (its local +Z).
    /// Uses this object's BoxCollider as the area.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MucusZone : MonoBehaviour
    {
        public static readonly List<MucusZone> All = new List<MucusZone>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); clearSpots.Clear(); }

        [Tooltip("Metres per second.")]
        public float pushSpeed = 2.5f;

        BoxCollider box;

        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }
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

        /// <summary>Push velocity at a point (zero outside every zone).</summary>
        public static Vector3 PushAt(Vector3 p)
        {
            if (clearSpots.Count > 0 && IsCleared(p)) return Vector3.zero;
            for (int i = 0; i < All.Count; i++)
                if (All[i].Contains(p)) return All[i].transform.forward * All[i].pushSpeed;
            return Vector3.zero;
        }

        public static void PushAgent(NavMeshAgent agent)
        {
            if (All.Count == 0 || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            var v = PushAt(agent.transform.position);
            // Neuraminidase helps the virus cut through mucus (mutation).
            var session = GameSession.Instance;
            if (session != null) v *= session.Mods.MucusFactor;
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
