using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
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
}
