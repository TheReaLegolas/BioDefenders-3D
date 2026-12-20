using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Ali breathes (map redesign, docs/map_redesign_proposal.md): air flows toward the lungs while he breathes in
    /// and back toward the nose while he breathes out. The air pushes the commander and the viruses along the airway
    /// (MucusZone.PushAt adds it), so players learn to move on the in-breath. With a fever he breathes faster.
    /// The airway's direction comes from paths from the nose to the lungs (set by the setup menu).
    /// </summary>
    public class BreathingCycle : MonoBehaviour
    {
        public static BreathingCycle Instance { get; private set; }

        [Tooltip("The airway's centre line from the nose down to where it splits, then each lung's branch.")]
        public Vector3[] trunk = new Vector3[0];
        public Vector3[] rightBranch = new Vector3[0];
        public Vector3[] leftBranch = new Vector3[0];

        /// <summary>True while Ali breathes in.</summary>
        public bool Inhaling { get; private set; } = true;
        /// <summary>0 = fully out, 1 = fully in (the lungs' fill), smooth.</summary>
        public float Fill01 { get; private set; }
        /// <summary>The air's push now: + toward the lungs, - toward the nose (metres per second).</summary>
        public float Flow { get; private set; }

        static AirwaySettings S => AirwaySettings.Current;
        float phase, rate = 1f;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() => EventBus.Subscribe<FeverChanged>(OnFever);
        void OnDisable() => EventBus.Unsubscribe<FeverChanged>(OnFever);

        void OnFever(FeverChanged e) => rate = e.temperature >= S.feverFrom ? Mathf.Max(1f, S.feverBreathing) : 1f;

        void Update()
        {
            var s = S;
            float length = Inhaling ? Mathf.Max(0.5f, s.inSeconds) : Mathf.Max(0.5f, s.outSeconds);
            phase += Time.deltaTime * rate / length;
            if (phase >= 1f)
            {
                phase -= 1f;
                Inhaling = !Inhaling;
                // A soft whoosh at each turn: you hear the rhythm without any text.
                Sfx.Play(SfxId.Spray, 0.07f, Inhaling ? 0.5f : 0.4f, 0.5f);
            }
            float k = Mathf.Sin(phase * Mathf.PI);
            // The air only pushes once the match is on (not on the start screen or the end screen).
            Flow = !AirwayClock.Running ? 0f : Inhaling ? s.pushIn * k : -s.pushOut * k;
            Fill01 = Inhaling ? (1f - Mathf.Cos(phase * Mathf.PI)) / 2f : (1f + Mathf.Cos(phase * Mathf.PI)) / 2f;
        }

        /// <summary>The breathing push at a point (zero without a BreathingCycle in the scene).</summary>
        public static Vector3 PushAt(Vector3 p)
        {
            var b = Instance;
            if (b == null || !b.isActiveAndEnabled || Mathf.Abs(b.Flow) < 0.01f) return Vector3.zero;
            return b.AirwayDirection(p) * b.Flow;
        }

        /// <summary>Which way is "deeper" here: along the nearest piece of the airway's centre line (flat).</summary>
        public Vector3 AirwayDirection(Vector3 p)
        {
            float best = float.MaxValue;
            var dir = Vector3.forward;
            Nearest(trunk, p, ref best, ref dir);
            Nearest(rightBranch, p, ref best, ref dir);
            Nearest(leftBranch, p, ref best, ref dir);
            return dir;
        }

        static void Nearest(Vector3[] path, Vector3 p, ref float best, ref Vector3 dir)
        {
            if (path == null) return;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                var a = path[i];
                var seg = path[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, seg) / Mathf.Max(0.0001f, seg.sqrMagnitude));
                float d = (a + seg * t - p).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                var flat = seg; flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f) dir = flat.normalized;
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.85f, 1f, 0.8f);
            foreach (var path in new[] { trunk, rightBranch, leftBranch })
                if (path != null) for (int i = 0; i + 1 < path.Length; i++) Gizmos.DrawLine(path[i], path[i + 1]);
        }
    }
}
