using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// A nose hair (design doc section 10.1): it catches viruses you fire through it.
    /// Walking units go around hairs (they block the NavMesh); only flying units get caught,
    /// so the lesson is "nose hairs filter what comes in". Uses this object's position, height and radius.
    /// </summary>
    public class NoseHair : MonoBehaviour
    {
        public static readonly List<NoseHair> All = new List<NoseHair>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); lastRadio = -99f; }

        [Tooltip("How close a flying unit must pass to get caught.")]
        public float catchRadius = 0.7f;
        public float height = 6f;

        static float lastRadio = -99f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>True if a unit flying through this point is caught by a hair.</summary>
        public static bool Catches(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var h = All[i];
                var b = h.transform.position;
                if (p.y < b.y - 0.5f || p.y > b.y + h.height) continue;
                float dx = p.x - b.x, dz = p.z - b.z;
                if (dx * dx + dz * dz > h.catchRadius * h.catchRadius) continue;
                if (Time.time - lastRadio > 6f)
                {
                    lastRadio = Time.time;
                    Radio.Say("The nose hairs caught it! Walk them through, don't fire through the hairs.");
                }
                return true;
            }
            return false;
        }
    }
}
