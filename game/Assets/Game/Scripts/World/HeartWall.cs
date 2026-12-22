using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>
    /// The heart beside the left main bronchus (act 3): the wall beats. A beat shoves the commander away when close.
    /// </summary>
    public class HeartWall : MonoBehaviour
    {
        [Tooltip("The part that swells with each beat (look only, no collider).")]
        public Transform look;
        public Collider wall;
        Vector3 baseScale;
        float lastT;
        int beatStep;

        void Start() { if (look != null) baseScale = look.localScale; }

        void Update()
        {
            var s = AirwaySettings.Current;
            // The shared clock (Heartbeat): the wall, the sound and the low-health pulse beat together, faster with fever.
            float t = Heartbeat.T;
            if (t < lastT) beatStep = 0;
            lastT = t;
            if (look != null) look.localScale = baseScale * (1f + 0.08f * Heartbeat.Pulse);
            if (beatStep == 0 && t >= Heartbeat.Lub) { beatStep = 1; Beat(s, 1f); }
            else if (beatStep == 1 && t >= Heartbeat.Dub) { beatStep = 2; Beat(s, 0.6f); }
        }

        void Beat(AirwaySettings s, float strength)
        {
            var c = Commander.Instance;
            if (c == null || !c.IsAlive || wall == null) return;
            var closest = wall.ClosestPoint(c.Position + Vector3.up);
            var away = c.Position - closest; away.y = 0f;
            float d = away.magnitude;
            if (d > s.heartReach) { if (d < s.heartReach * 4f) Sfx.PlayAt(SfxId.Slam, closest, 0.25f * strength, 0.4f, 0.1f); return; }
            Sfx.PlayAt(SfxId.Slam, closest, 0.5f * strength, 0.4f, 0.1f);
            c.Knockback((d > 0.01f ? away / d : -transform.forward) * s.heartShove * strength + Vector3.up * strength);
            CameraShake.Add(0.15f * strength);
        }
    }
}
