using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PathogenCommander
{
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
