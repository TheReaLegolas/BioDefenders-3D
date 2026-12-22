using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// The end of the food pipe (act 2 side path): a dead end. Viruses that get here are swallowed and lost,
    /// and the commander is sent back to the start of the throat. Flu infects airway cells, not the stomach.
    /// </summary>
    public class FoodPipeEnd : MonoBehaviour
    {
        public Vector3 size = new Vector3(6f, 6f, 6f);
        public Transform sendBackTo;
        float nextCheck;
        static bool told;

        bool Inside(Vector3 p)
        {
            var local = transform.InverseTransformPoint(p);
            return Mathf.Abs(local.x) <= size.x / 2f && Mathf.Abs(local.y) <= size.y / 2f && Mathf.Abs(local.z) <= size.z / 2f;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;
            var c = Commander.Instance;
            if (c != null && c.IsAlive && Inside(c.Position) && sendBackTo != null)
            {
                c.TeleportTo(sendBackTo.position);
                CameraShake.Add(0.3f);
                if (!told)
                {
                    told = true;
                    Radio.Say("Swallowed! That's the food pipe. Flu infects the cells of the airway, so it's a dead end. Back up you go.");
                }
            }
            int lost = 0;
            foreach (var u in Unit.Red.ToArray())
            {
                if (!Inside(u.transform.position)) continue;
                Effects.Pop(u.transform.position, u.Definition.color * 0.6f, u.Definition.size);
                u.Remove();
                lost++;
            }
            if (lost > 0 && !told)
            {
                told = true;
                Radio.Say("Viruses got swallowed down the food pipe. Flu infects the cells of the airway, not the stomach.");
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
