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

    /// <summary>
    /// Ali washes his hands every so often (act 1). The water sweeps over the hand from one end to the other;
    /// viruses it passes are washed off unless they hide in a SafeSpot, and the commander is sent back.
    /// The start screen's box ("Ali washes his hands properly") makes it a longer wash with soap that misses less.
    /// </summary>
    public class HandWash : MonoBehaviour
    {
        [Tooltip("The hand's area, a box centred on this object (local axes). The water sweeps along its Z, from +Z to -Z.")]
        public Vector3 areaSize = new Vector3(30f, 8f, 90f);
        [Tooltip("The water's look: a flat see-through slab that moves.")]
        public Transform water;
        public Transform sendBackTo;
        [Tooltip("Washing stops once the front is past this region index (you've left the hand).")]
        public int lastHandRegion = 2;

        enum State { Dry, Warning, Washing }
        State state;
        float nextAt, stateEnds, sweepSeconds;
        bool proper, sentBack;
        int washed;
        readonly HashSet<Unit> passed = new HashSet<Unit>();
        static bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => told = false;

        void Start() { if (water != null) water.gameObject.SetActive(false); Schedule(); }

        void Schedule()
        {
            var s = GutSettings.Current;
            nextAt = Time.time + Random.Range(s.washEveryMin, s.washEveryMax);
        }

        void Update()
        {
            var session = GameSession.Instance;
            if (!AirwayClock.Running || session == null || session.IsDefense || session.FrontIndex > lastHandRegion)
            {
                if (state != State.Dry) EndWash(false);
                if (!AirwayClock.Running) Schedule();
                return;
            }
            var s = GutSettings.Current;
            switch (state)
            {
                case State.Dry:
                    if (Time.time < nextAt) break;
                    state = State.Warning;
                    stateEnds = Time.time + s.washWarning;
                    Sfx.Play(SfxId.Spray, 0.25f, 0.55f);
                    Ticker.Post("Ali walks to the sink and turns on the tap.");
                    if (!told)
                    {
                        told = true;
                        Radio.Say("Ali is going to wash his hands! Hide your viruses in a fold of skin or under the nail, or they go down the drain.");
                    }
                    break;
                case State.Warning:
                    if (Time.time < stateEnds) break;
                    state = State.Washing;
                    proper = session.Vaccinated;   // the start screen's prevention box
                    sweepSeconds = Mathf.Max(0.5f, proper ? s.properWashSeconds : s.rinseSeconds);
                    stateEnds = Time.time + sweepSeconds;
                    washed = 0;
                    sentBack = false;
                    passed.Clear();
                    if (water != null) water.gameObject.SetActive(true);
                    Sfx.Play(SfxId.Spray, 0.5f, 0.7f);
                    break;
                case State.Washing:
                    Sweep(s);
                    if (Time.time >= stateEnds) EndWash(true);
                    break;
            }
        }

        void Sweep(GutSettings s)
        {
            float k = 1f - Mathf.Clamp01((stateEnds - Time.time) / sweepSeconds);
            float edge = Mathf.Lerp(areaSize.z / 2f, -areaSize.z / 2f, k);
            if (water != null)
            {
                water.position = transform.TransformPoint(new Vector3(0f, 0.6f, edge));
                water.rotation = transform.rotation;
                water.localScale = new Vector3(areaSize.x, 1.2f, s.washBand * 2f);
            }
            float share = proper ? s.properWashShare : s.rinseShare;
            foreach (var u in Unit.Red.ToArray())
            {
                if (u == null || passed.Contains(u)) continue;
                var l = transform.InverseTransformPoint(u.transform.position);
                if (!InArea(l) || Mathf.Abs(l.z - edge) > s.washBand) continue;
                passed.Add(u);
                if (SafeSpot.Shelters(u.transform.position, proper) || Random.value > share) continue;
                Effects.Pop(u.transform.position, new Color(0.6f, 0.85f, 1f), u.Definition.size);
                u.Remove();
                washed++;
            }
            var c = Commander.Instance;
            if (c != null && c.IsAlive && !sentBack && sendBackTo != null)
            {
                var l = transform.InverseTransformPoint(c.Position);
                if (InArea(l) && Mathf.Abs(l.z - edge) <= s.washBand && !SafeSpot.Shelters(c.Position, proper))
                {
                    sentBack = true;
                    c.TeleportTo(sendBackTo.position);
                    CameraShake.Add(0.35f);
                    Radio.Say("Washed off! You land back on the door handle.");
                }
            }
        }

        bool InArea(Vector3 l) => Mathf.Abs(l.x) <= areaSize.x / 2f && l.y >= -2f && l.y <= areaSize.y && Mathf.Abs(l.z) <= areaSize.z / 2f;

        void EndWash(bool finished)
        {
            if (water != null) water.gameObject.SetActive(false);
            if (finished)
            {
                Ticker.Post(proper
                    ? $"Ali washed his hands with soap for 20 seconds. {washed} viruses went down the drain."
                    : $"Ali gave his hands a quick rinse. {washed} viruses went down the drain.");
                EventBus.Publish(new HandsWashed { unitsWashedOff = washed, properly = proper });
                Encyclopedia.MeetEvent("event:handwash");
            }
            state = State.Dry;
            Schedule();
        }

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.4f);
            Gizmos.DrawWireCube(Vector3.up * areaSize.y / 2f, areaSize);
        }
    }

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

    /// <summary>The stomach churns: its MucusZone's push swaps from one side to the other.</summary>
    [RequireComponent(typeof(MucusZone))]
    public class Churn : MonoBehaviour
    {
        MucusZone zone;
        float nextFlip;
        Quaternion baseRotation;

        void Awake() { zone = GetComponent<MucusZone>(); baseRotation = transform.rotation; }

        void Update()
        {
            var s = GutSettings.Current;
            zone.pushSpeed = AirwayClock.Running ? s.churnPush : 0f;
            if (Time.time < nextFlip) return;
            nextFlip = Time.time + Mathf.Max(1f, s.churnEvery);
            bool flipped = Quaternion.Angle(transform.rotation, baseRotation) > 90f;
            transform.rotation = flipped ? baseRotation : baseRotation * Quaternion.Euler(0f, 180f, 0f);
        }
    }

    /// <summary>
    /// Peristalsis: a squeezing wave pushes everything one way along the food pipe and the gut (it helps you along).
    /// Sets its MucusZone's push from GutSettings, in pulses. Ring look-parts pinch in time with it.
    /// </summary>
    [RequireComponent(typeof(MucusZone))]
    public class Peristalsis : MonoBehaviour
    {
        public List<Transform> rings = new List<Transform>();
        MucusZone zone;
        readonly List<Vector3> baseScales = new List<Vector3>();

        void Awake() => zone = GetComponent<MucusZone>();
        void Start() { foreach (var r in rings) baseScales.Add(r != null ? r.localScale : Vector3.one); }

        void Update()
        {
            var s = GutSettings.Current;
            float every = Mathf.Max(0.5f, s.peristalsisEvery);
            float wave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 2f * Mathf.PI / every)), 2f);
            zone.pushSpeed = AirwayClock.Running ? s.peristalsisPush * (0.25f + 0.75f * wave) : 0f;
            for (int i = 0; i < rings.Count && i < baseScales.Count; i++)
            {
                if (rings[i] == null) continue;
                // The squeeze travels along the rings, one after the other.
                float local = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 2f * Mathf.PI / every - i * 0.6f)), 4f);
                var b = baseScales[i];
                rings[i].localScale = new Vector3(b.x * (1f - 0.25f * local), b.y, b.z * (1f - 0.25f * local));
            }
        }
    }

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

    /// <summary>
    /// Vomiting (on the Game session object in the norovirus scene). Once the infection reaches the small intestine,
    /// Ali throws up now and then: your viruses in the stomach and food pipe are thrown out, and you're thrown
    /// back toward the mouth. A real symptom, and how norovirus reaches the next person (biology facts 129-130).
    /// </summary>
    public class VomitEvent : MonoBehaviour
    {
        [Tooltip("Boxes (world space) the vomit empties: the stomach and the food pipe.")]
        public Bounds[] areas = new Bounds[0];
        [Tooltip("Where things are thrown toward.")]
        public Transform mouth;

        bool started, warning;
        float nextAt, hitAt;
        static bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => told = false;

        bool Inside(Vector3 p) { foreach (var b in areas) if (b.Contains(p)) return true; return false; }

        void Update()
        {
            var session = GameSession.Instance;
            var s = GutSettings.Current;
            if (!AirwayClock.Running || session == null || session.IsDefense) { started = warning = false; return; }
            if (!started)
            {
                if (session.Front == null || session.Front.act < s.vomitFromAct) return;
                started = true;
                nextAt = Time.time + Random.Range(s.vomitEveryMin, s.vomitEveryMax) * 0.5f;
                return;
            }
            if (!warning && Time.time >= nextAt)
            {
                warning = true;
                hitAt = Time.time + s.vomitWarning;
                Ticker.Post("Ali suddenly feels very sick...");
                Sfx.Play(SfxId.Windup, 0.6f, 0.5f);
                if (!told)
                {
                    told = true;
                    Radio.Say("Ali is going to throw up! Everything in the stomach goes back out. Get out of the stomach!");
                }
            }
            if (warning && Time.time >= hitAt) Vomit(s);
        }

        void Vomit(GutSettings s)
        {
            warning = false;
            nextAt = Time.time + Random.Range(s.vomitEveryMin, s.vomitEveryMax);
            int n = 0;
            foreach (var u in Unit.Red.ToArray())
            {
                if (u == null || !Inside(u.transform.position) || Random.value > s.vomitShare) continue;
                Effects.Pop(u.transform.position, new Color(0.75f, 0.8f, 0.35f), u.Definition.size);
                u.Remove();
                n++;
            }
            var c = Commander.Instance;
            if (c != null && c.IsAlive && Inside(c.Position) && mouth != null)
            {
                var dir = mouth.position - c.Position;
                dir.y = 0f;
                c.Knockback(dir.normalized * s.vomitPush + Vector3.up * 4f);
            }
            CameraShake.Add(0.7f);
            Sfx.Play(SfxId.Cough, 0.9f, 0.6f);
            EventBus.Publish(new VomitHappened { unitsThrownOut = n });
            Encyclopedia.MeetEvent("event:vomit");
            Ticker.Post(n > 0
                ? $"*BLEURGH* Ali throws up. {n} viruses fly out with it. On the floor and the sink, they can reach the next person."
                : "*BLEURGH* Ali throws up.");
        }
    }
}
