using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Sticky mucus hanging from the airway roof (playtest 6, design doc section 9.1). Walking into one slows you
    /// down for a moment. Neuraminidase (NA spray) cuts through them. Made at runtime by <see cref="MucusZone"/>.
    /// </summary>
    public class MucusStrand : MonoBehaviour
    {
        public static readonly List<MucusStrand> All = new List<MucusStrand>();
        static bool told;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); told = false; }

        public const float Slow = 0.45f;
        const float Reach = 0.65f;

        float top, bottom, phase, goneUntil;
        Transform look;

        public static void Create(Transform parent, Vector3 ceiling, float bottomY)
        {
            var go = new GameObject("Mucus strand");
            go.transform.SetParent(parent, true);
            go.transform.position = ceiling;
            var s = go.AddComponent<MucusStrand>();
            s.top = ceiling.y;
            s.bottom = bottomY;
            s.phase = Random.value * 10f;

            float length = ceiling.y - bottomY;
            var col = new Color(0.78f, 0.88f, 0.45f, 0.55f);
            s.look = new GameObject("Look").transform;
            s.look.SetParent(go.transform, false);
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(rope.GetComponent<Collider>());
            rope.transform.SetParent(s.look, false);
            rope.transform.localPosition = Vector3.down * length * 0.5f;
            rope.transform.localScale = new Vector3(0.16f, length * 0.5f, 0.16f);
            rope.GetComponent<Renderer>().sharedMaterial = UnitVisuals.TransparentMaterial(col);
            var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(drop.GetComponent<Collider>());
            drop.transform.SetParent(s.look, false);
            drop.transform.localPosition = Vector3.down * length;
            drop.transform.localScale = new Vector3(0.38f, 0.5f, 0.38f);
            drop.GetComponent<Renderer>().sharedMaterial = UnitVisuals.TransparentMaterial(col);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        bool Gone => Time.time < goneUntil;

        void Update()
        {
            bool gone = Gone;
            if (look.gameObject.activeSelf == gone) look.gameObject.SetActive(!gone);
            if (gone) return;

            // Sways a little in the moving air.
            look.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.9f + phase) * 6f, 0f, Mathf.Cos(Time.time * 0.7f + phase) * 6f);

            var c = Commander.Instance;
            if (c == null || !c.IsAlive) return;
            var p = c.transform.position;
            if (p.y > top || p.y + c.Settings.eyeHeight < bottom) return;
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > Reach * Reach) return;
            // Mutations that help with mucus (neuraminidase boost) help here too.
            var session = GameSession.Instance;
            float slow = session != null ? Mathf.Lerp(1f, Slow, session.Mods.MucusFactor) : Slow;
            c.Slow(slow, 0.4f);
            if (!told)
            {
                told = true;
                Radio.Say("Sticky mucus! Strands slow you down. NA spray (right click with gun 4) cuts them.");
            }
        }

        /// <summary>NA spray: strands near this point are cut for a while.</summary>
        public static int DissolveNear(Vector3 center, float radius, float seconds)
        {
            int n = 0;
            foreach (var s in All)
            {
                var d = s.transform.position - center; d.y = 0f;
                if (d.sqrMagnitude > radius * radius || s.Gone) continue;
                s.goneUntil = Time.time + seconds;
                Effects.Pop(new Vector3(s.transform.position.x, s.bottom + 0.5f, s.transform.position.z), new Color(0.78f, 0.88f, 0.45f), 0.6f);
                n++;
            }
            return n;
        }
    }

    /// <summary>
    /// A cloud of tiny mucus droplets floating in the airway (playtest 6). Inside one, your view blurs (GameUI).
    /// Air moving fast over the wet airway lining breaks it into droplets: the same droplets that carry flu out.
    /// </summary>
    public class DropletCloud : MonoBehaviour
    {
        public static readonly List<DropletCloud> All = new List<DropletCloud>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); blur = 0f; target = 0f; }

        static float blur, target;
        static int targetFrame = -1;
        /// <summary>0-1: how much the view is blurred right now.</summary>
        public static float Blur => blur;

        float radius, phase;
        Vector3 home;

        public static void Create(Transform parent, Vector3 center, float radius)
        {
            var go = new GameObject("Droplet cloud");
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            var c = go.AddComponent<DropletCloud>();
            c.radius = radius;
            c.home = center;
            c.phase = Random.value * 10f;
            var mat = UnitVisuals.TransparentMaterial(new Color(0.85f, 0.92f, 1f, 0.16f));
            // A few overlapping soft balls look more like a cloud than one sphere.
            for (int i = 0; i < 5; i++)
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(ball.GetComponent<Collider>());
                ball.transform.SetParent(go.transform, false);
                ball.transform.localPosition = i == 0 ? Vector3.zero : Random.insideUnitSphere * radius * 0.45f;
                ball.transform.localScale = Vector3.one * radius * (i == 0 ? 2f : Random.Range(1.1f, 1.5f));
                var r = ball.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            // Drifts slowly with the air.
            transform.position = home + new Vector3(Mathf.Sin(Time.time * 0.2f + phase), Mathf.Sin(Time.time * 0.31f + phase) * 0.3f, Mathf.Cos(Time.time * 0.17f + phase)) * 1.5f;

            var c = Commander.Instance;
            if (c != null && c.IsAlive && c.Eye != null)
            {
                float d = Vector3.Distance(c.Eye.transform.position, transform.position);
                if (d < radius * 1.1f)
                {
                    float strength = Mathf.Clamp01(1.2f - d / (radius * 1.1f));
                    if (targetFrame != Time.frameCount) { target = 0f; targetFrame = Time.frameCount; }
                    target = Mathf.Max(target, strength);
                }
            }

            // The first cloud eases the blur in and out for everyone.
            if (All.Count > 0 && All[0] == this)
            {
                float want = targetFrame >= Time.frameCount - 1 ? target : 0f;
                blur = Mathf.MoveTowards(blur, want, Time.deltaTime * (want > blur ? 2.5f : 1.2f));
            }
        }
    }
}
