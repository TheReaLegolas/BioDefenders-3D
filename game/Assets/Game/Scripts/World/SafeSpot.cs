using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    // The gut routes' moving parts (step 6, norovirus; docs/plan_step_6_norovirus.md, contracts 18).
    // Numbers in GutSettings. All of them only act while a match runs (AirwayClock.Running).

    /// <summary>A fold of skin or the space under a nail: hand washing misses what hides here (biology fact 123).</summary>
    public class SafeSpot : MonoBehaviour
    {
        public static readonly List<SafeSpot> All = new List<SafeSpot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public Vector3 size = new Vector3(3f, 2.5f, 3f);
        [Tooltip("Missed even by a proper 20-second wash with soap (under the nails). Off = only a quick rinse misses it.")]
        public bool missedByProperWash;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool Inside(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) <= size.x / 2f && l.y >= -1f && l.y <= size.y && Mathf.Abs(l.z) <= size.z / 2f;
        }

        /// <summary>Is p sheltered from this wash?</summary>
        public static bool Shelters(Vector3 p, bool properWash)
        {
            foreach (var s in All) if (s.Inside(p) && (!properWash || s.missedByProperWash)) return true;
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.5f);
            Gizmos.DrawWireCube(Vector3.up * size.y / 2f, size);
        }
    }
}
