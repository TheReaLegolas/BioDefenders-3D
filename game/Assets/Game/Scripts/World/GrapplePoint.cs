using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// A marked grapple point (pink glow on a receptor-rich spot): the HA hook snaps to it when you aim close to it,
    /// from a bit further than a plain wall. They're placed so they open shortcuts.
    /// </summary>
    public class GrapplePoint : MonoBehaviour
    {
        public static readonly List<GrapplePoint> All = new List<GrapplePoint>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The marked point nearest to where you aim (within maxAngle degrees and range, and in view), if any.</summary>
        public static bool Aim(Ray ray, float range, float maxAngle, out Vector3 point)
        {
            point = default;
            float bestAngle = maxAngle;
            bool found = false;
            foreach (var g in All)
            {
                var to = g.transform.position - ray.origin;
                float dist = to.magnitude;
                if (dist > range || dist < 1f) continue;
                float angle = Vector3.Angle(ray.direction, to);
                if (angle >= bestAngle) continue;
                // In view: nothing in the way before the point itself.
                if (Physics.Raycast(ray.origin, to / dist, out var hit, dist - 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                bestAngle = angle;
                point = g.transform.position;
                found = true;
            }
            return found;
        }
    }
}
