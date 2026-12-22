using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>The pyloric sphincter: the stomach's exit opens now and then (a door that moves out of the way).</summary>
    public class Pylorus : MonoBehaviour
    {
        public Transform door;
        public Vector3 openPosition, closedPosition;
        bool open;
        float nextChange;
        static bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => told = false;

        void Start() { if (door != null) door.position = closedPosition; }

        void Update()
        {
            var s = GutSettings.Current;
            if (!AirwayClock.Running) { open = false; nextChange = 0f; }
            else if (Time.time >= nextChange)
            {
                open = !open;
                nextChange = Time.time + (open ? s.pylorusOpenSeconds : Mathf.Max(1f, s.pylorusEvery - s.pylorusOpenSeconds));
                Sfx.PlayAt(open ? SfxId.Windup : SfxId.Slam, transform.position, 0.4f, 0.5f);
                var c = Commander.Instance;
                if (open && !told && c != null && Vector3.Distance(c.Position, transform.position) < 30f)
                {
                    told = true;
                    Radio.Say("The stomach's exit valve is opening! Get through before it squeezes shut.");
                    Encyclopedia.MeetEvent("event:pylorus");
                }
            }
            if (door != null) door.position = Vector3.MoveTowards(door.position, open ? openPosition : closedPosition, 12f * Time.deltaTime);
        }
    }
}
