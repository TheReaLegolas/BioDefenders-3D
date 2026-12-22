using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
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
}
