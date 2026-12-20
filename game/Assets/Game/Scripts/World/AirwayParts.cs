using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
    /// <summary>True while a match is being played (the moving airway waits for the start).</summary>
    static class AirwayClock
    {
        public static bool Running
        {
            get
            {
                var s = GameSession.Instance;
                return s != null && s.Phase != MatchPhase.NotStarted && s.Phase != MatchPhase.Ended;
            }
        }
    }

    /// <summary>
    /// The epiglottis (map redesign, act 2): every 20-30 s Ali swallows. A sound and a shadow warn you, then the flap
    /// closes the way into the voice box for 2 s, and everything in front of it slides toward the food pipe.
    /// The flap is a moving NavMesh obstacle, so units wait for it (it's outside the level, not baked into the NavMesh).
    /// </summary>
    public class SwallowGate : MonoBehaviour
    {
        public Transform flap;
        [Tooltip("Where the flap sits when open (raised out of the way) and when closed (across the opening).")]
        public Vector3 openPosition, closedPosition;
        [Tooltip("Pushes everything in front of the flap toward the food pipe while it's closed.")]
        public MucusZone slide;
        [Tooltip("The warning shadow on the floor.")]
        public Renderer shadow;

        enum State { Open, Warning, Closed }
        State state;
        float nextAt, stateEnds;
        static bool told;

        void Start()
        {
            if (slide != null) slide.enabled = false;
            if (shadow != null) shadow.enabled = false;
            if (flap != null) flap.position = openPosition;
            Schedule();
        }

        void Schedule()
        {
            var s = AirwaySettings.Current;
            nextAt = Time.time + Random.Range(s.swallowEveryMin, s.swallowEveryMax);
        }

        void Update()
        {
            var s = AirwaySettings.Current;
            if (!AirwayClock.Running) { if (state != State.Open) Open(); return; }
            switch (state)
            {
                case State.Open:
                    if (Time.time < nextAt) break;
                    state = State.Warning;
                    stateEnds = Time.time + s.swallowWarning;
                    if (shadow != null) shadow.enabled = true;
                    Sfx.PlayAt(SfxId.Windup, transform.position, 0.6f, 0.6f);
                    if (!told)
                    {
                        told = true;
                        Radio.Say("Ali is about to swallow! The epiglottis will close the way down. Get off the flap.");
                    }
                    break;
                case State.Warning:
                    if (shadow != null) shadow.material.color = Color.Lerp(new Color(0f, 0f, 0f, 0.2f), new Color(0f, 0f, 0f, 0.6f), Mathf.PingPong(Time.time * 4f, 1f));
                    if (Time.time < stateEnds) break;
                    state = State.Closed;
                    stateEnds = Time.time + s.swallowClosed;
                    if (slide != null) { slide.pushSpeed = s.swallowSlide; slide.enabled = true; }
                    Sfx.PlayAt(SfxId.Slam, transform.position, 0.5f, 0.7f);
                    break;
                case State.Closed:
                    if (Time.time >= stateEnds) Open();
                    break;
            }
            if (flap != null)
            {
                var to = state == State.Closed ? closedPosition : openPosition;
                flap.position = Vector3.MoveTowards(flap.position, to, 30f * Time.deltaTime);
            }
        }

        void Open()
        {
            state = State.Open;
            if (slide != null) slide.enabled = false;
            if (shadow != null) shadow.enabled = false;
            Schedule();
        }
    }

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

    /// <summary>
    /// The vocal folds (act 2, the voice box): they open wide when Ali breathes in and narrow when he breathes out.
    /// When Ali tries to talk they snap shut for a moment. Each fold is a moving NavMesh obstacle.
    /// </summary>
    public class VocalFolds : MonoBehaviour
    {
        public Transform left, right;
        [Tooltip("Width of each fold (metres, across the voice box).")]
        public float foldWidth = 5f;
        float nextTalk, talkEnds;

        void Start() => nextTalk = Time.time + Random.Range(AirwaySettings.Current.talkEveryMin, AirwaySettings.Current.talkEveryMax);

        void Update()
        {
            var s = AirwaySettings.Current;
            if (AirwayClock.Running && Time.time >= nextTalk)
            {
                nextTalk = Time.time + Random.Range(s.talkEveryMin, s.talkEveryMax);
                talkEnds = Time.time + s.talkSeconds;
                Ticker.Post("Ali tries to say something. His voice is hoarse.");
                Sfx.PlayAt(SfxId.Windup, transform.position, 0.4f, 1.4f);
            }
            var b = BreathingCycle.Instance;
            float fill = b != null ? b.Fill01 : 1f;
            float gap = Time.time < talkEnds ? 0f : Mathf.Lerp(s.foldGapOut, s.foldGapIn, fill);
            float off = gap / 2f + foldWidth / 2f;
            var side = transform.right;
            if (left != null) left.position = Vector3.MoveTowards(left.position, transform.position - side * off, 12f * Time.deltaTime);
            if (right != null) right.position = Vector3.MoveTowards(right.position, transform.position + side * off, 12f * Time.deltaTime);
        }
    }

    /// <summary>
    /// The heart beside the left main bronchus (act 3): the wall beats. A beat shoves the commander away when close.
    /// </summary>
    public class HeartWall : MonoBehaviour
    {
        [Tooltip("The part that swells with each beat (look only, no collider).")]
        public Transform look;
        public Collider wall;
        Vector3 baseScale;
        float beatTime;
        int beatStep;

        void Start() { if (look != null) baseScale = look.localScale; }

        void Update()
        {
            var s = AirwaySettings.Current;
            float period = 60f / Mathf.Max(20f, s.heartBeatsPerMinute);
            beatTime += Time.deltaTime;
            // "Lub-dub": two beats close together, then a pause.
            float t = beatTime / period;
            if (t >= 1f) { beatTime -= period; t -= 1f; beatStep = 0; }
            float pulse = Mathf.Exp(-Mathf.Pow((t - 0.05f) * 18f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((t - 0.28f) * 18f, 2f));
            if (look != null) look.localScale = baseScale * (1f + 0.08f * pulse);
            if (beatStep == 0 && t >= 0.05f) { beatStep = 1; Beat(s, 1f); }
            else if (beatStep == 1 && t >= 0.28f) { beatStep = 2; Beat(s, 0.6f); }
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

    /// <summary>The air sacs swell and shrink with every breath (look only: the floor stays put for the NavMesh).</summary>
    public class InflatingRoom : MonoBehaviour
    {
        public List<Transform> parts = new List<Transform>();
        readonly List<Vector3> baseScales = new List<Vector3>();

        void Start() { foreach (var p in parts) baseScales.Add(p != null ? p.localScale : Vector3.one); }

        void Update()
        {
            var b = BreathingCycle.Instance;
            if (b == null) return;
            float k = 1f + AirwaySettings.Current.sacSwell * b.Fill01;
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null) parts[i].localScale = baseScales[i] * k;
        }
    }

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
