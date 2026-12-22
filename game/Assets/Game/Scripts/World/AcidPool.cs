using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>A pool of stomach acid: hurts units that don't survive acid (damage type Acid). Norovirus walks through.</summary>
    public class AcidPool : MonoBehaviour
    {
        public Vector3 size = new Vector3(8f, 2f, 8f);
        float nextTick, nextBubble;
        static bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => told = false;

        bool Inside(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) <= size.x / 2f && l.y >= -1f && l.y <= size.y && Mathf.Abs(l.z) <= size.z / 2f;
        }

        void Update()
        {
            if (Time.time >= nextBubble)
            {
                nextBubble = Time.time + Random.Range(0.3f, 0.8f);
                var p = transform.TransformPoint(new Vector3(Random.Range(-0.45f, 0.45f) * size.x, 0.1f, Random.Range(-0.45f, 0.45f) * size.z));
                Effects.Sparks(p, new Color(0.75f, 1f, 0.3f), 2, 1.5f, 0.12f, true);
            }
            if (!AirwayClock.Running || Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;
            float dmg = GutSettings.Current.acidDamagePerSecond * 0.5f;
            bool anyInside = false;
            foreach (var u in Unit.Red.ToArray())
            {
                if (u == null || !Inside(u.transform.position)) continue;
                anyInside = true;
                Damage.Deal(u, new DamageInfo(DamageType.Acid, dmg, this));
            }
            var c = Commander.Instance;
            if (c != null && c.IsAlive && Inside(c.Position)) anyInside = true;
            if (anyInside && !told)
            {
                told = true;
                Radio.Say("Stomach acid! It kills most germs we swallow. Not us: our shell has no fatty envelope, and acid can't break it.");
                Encyclopedia.MeetEvent("event:acid");
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.7f, 1f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(Vector3.up * size.y / 2f, size);
        }
    }
}
