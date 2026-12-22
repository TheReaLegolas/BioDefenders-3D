using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>Opens an encyclopedia card the first time the commander walks into this box (villi, peristalsis).</summary>
    public class CardZone : MonoBehaviour
    {
        public string cardId = "event:villi";
        public Vector3 size = new Vector3(10f, 6f, 10f);
        [Tooltip("Optional radio line the first time (per match).")]
        public string radioLine = "";
        bool done;
        float nextCheck;

        void Update()
        {
            if (done || !AirwayClock.Running || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var c = Commander.Instance;
            if (c == null || !c.IsAlive) return;
            var l = transform.InverseTransformPoint(c.Position);
            if (Mathf.Abs(l.x) > size.x / 2f || Mathf.Abs(l.y) > size.y / 2f || Mathf.Abs(l.z) > size.z / 2f) return;
            done = true;
            if (!string.IsNullOrEmpty(radioLine)) Radio.Say(radioLine);
            Encyclopedia.MeetEvent(cardId);
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.4f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
