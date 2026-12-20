using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// What immune cells throw at the commander (playtest 6), shooter style but based on the real cells:
    /// neutrophil granules and NETs, plasma cell antibodies, mast cell histamine.
    /// Placeholder looks (spheres and trails) until real effects (development step 5).
    /// </summary>
    public class ImmuneShot : MonoBehaviour
    {
        public enum Kind { Granule, Antibody, Histamine, Net }

        const float Gravity = 20f;

        Kind kind;
        UnitDefinition def;
        Object shooter;
        Vector3 velocity;
        bool lobbed;
        float dieAt;

        public static void Fire(Kind kind, Vector3 from, Vector3 velocity, bool lobbed, UnitDefinition def, Object shooter)
        {
            var go = new GameObject($"Immune shot ({kind})");
            go.transform.position = from;
            go.AddComponent<MeshFilter>().sharedMesh = UnitVisuals.Sphere;
            var r = go.AddComponent<MeshRenderer>();
            var color = ColorOf(kind);
            r.sharedMaterial = UnitVisuals.MaterialFor(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = Vector3.one * (kind == Kind.Granule ? 0.22f : kind == Kind.Antibody ? 0.3f : 0.55f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = UnitVisuals.MaterialFor(color);
            trail.time = kind == Kind.Antibody ? 0.25f : 0.12f;
            trail.widthMultiplier = go.transform.localScale.x * 0.8f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = go.AddComponent<ImmuneShot>();
            s.kind = kind; s.def = def; s.shooter = shooter; s.velocity = velocity; s.lobbed = lobbed;
            s.dieAt = Time.time + 4f;
        }

        /// <summary>Velocity that lobs a shot from 'from' to land on 'to' after 'time' seconds.</summary>
        public static Vector3 LobVelocity(Vector3 from, Vector3 to, float time)
        {
            time = Mathf.Max(0.2f, time);
            return (to - from) / time + 0.5f * Gravity * time * Vector3.up;
        }

        public static Color ColorOf(Kind k) => k switch
        {
            Kind.Granule => new Color(0.75f, 0.9f, 1f),
            Kind.Antibody => new Color(1f, 0.95f, 0.35f),
            Kind.Histamine => new Color(1f, 0.5f, 0.35f),
            _ => new Color(0.85f, 0.95f, 1f),
        };

        void Update()
        {
            float dt = Time.deltaTime;
            if (lobbed) velocity += Vector3.down * Gravity * dt;
            var from = transform.position;
            var to = from + velocity * dt;

            var c = Commander.Instance;
            if (c != null && c.IsAlive && kind != Kind.Net && kind != Kind.Histamine)
            {
                // The commander as a capsule from the feet to the eyes.
                var feet = c.transform.position + Vector3.up * 0.4f;
                var head = c.transform.position + Vector3.up * c.Settings.eyeHeight;
                if (SegmentDistance(from, to, feet, head) <= 0.55f + transform.localScale.x * 0.5f)
                {
                    HitCommander(c);
                    return;
                }
            }

            if (Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is CharacterController && c != null && kind != Kind.Net)
                {
                    if (kind == Kind.Histamine) Burst(hit.point); else HitCommander(c);
                    return;
                }
                if (!(hit.collider is CharacterController)) { Land(hit.point, hit.normal); return; }
            }
            transform.position = to;
            if (Time.time >= dieAt) { Land(to, Vector3.up); }
        }

        void HitCommander(Commander c)
        {
            var type = kind == Kind.Antibody ? DamageType.Antibody : DamageType.Physical;
            Damage.Deal(c, new DamageInfo(type, def.shotDamage, shooter));
            if (kind == Kind.Antibody) c.Knockback(velocity.normalized * 4f + Vector3.up * 2f);
            Effects.Pop(transform.position, ColorOf(kind), 0.5f);
            Destroy(gameObject);
        }

        void Land(Vector3 point, Vector3 normal)
        {
            switch (kind)
            {
                case Kind.Histamine: Burst(point); return;
                case Kind.Net:
                    // A NET only sticks to the floor; on a wall it slides down there.
                    if (normal.y < 0.5f && Physics.Raycast(point + normal * 0.3f, Vector3.down, out var floor, 10f, ~0, QueryTriggerInteraction.Ignore))
                        point = floor.point;
                    NetTrap.Create(point, def);
                    break;
                default:
                    Effects.Pop(point, ColorOf(kind), 0.3f);
                    break;
            }
            Destroy(gameObject);
        }

        /// <summary>Histamine: the area swells (inflammation), throwing the commander back.</summary>
        void Burst(Vector3 at)
        {
            var col = ColorOf(Kind.Histamine);
            Effects.Pop(at, col, def.blastRadius * 0.9f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Effects.Pop(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * def.blastRadius * 0.6f, col, 0.9f);
            }
            var c = Commander.Instance;
            if (c != null && c.IsAlive)
            {
                var to = c.transform.position - at;
                float d = to.WithY(0f).magnitude;
                if (d <= def.blastRadius)
                {
                    float f = Mathf.Lerp(1f, 0.4f, d / def.blastRadius);
                    Damage.Deal(c, new DamageInfo(DamageType.Physical, def.shotDamage * f, shooter));
                    var away = d > 0.1f ? to.WithY(0f) / d : Random.insideUnitSphere.WithY(0f).normalized;
                    c.Knockback(away * def.blastKnockback * f + Vector3.up * def.blastKnockback * 0.5f * f);
                    CameraShake.Add(0.4f);
                }
            }
            Destroy(gameObject);
        }

        static float SegmentDistance(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            // Closest points between two segments (sampled; shots move only a short way per frame).
            float best = float.MaxValue;
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector3.Lerp(a0, a1, i / 4f);
                var ab = b1 - b0;
                float t = Mathf.Clamp01(Vector3.Dot(p - b0, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector3.Distance(p, b0 + ab * t));
            }
            return best;
        }
    }

    /// <summary>
    /// A neutrophil extracellular trap (NET): a sticky web of DNA the neutrophil throws out.
    /// It slows the commander and traps and damages viruses inside it, then breaks down.
    /// </summary>
    public class NetTrap : MonoBehaviour
    {
        public static readonly List<NetTrap> All = new List<NetTrap>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        float radius, slow, until, nextTick;

        public static void Create(Vector3 at, UnitDefinition def)
        {
            var go = new GameObject("NET (neutrophil trap)");
            go.transform.position = at + Vector3.up * 0.05f;
            var n = go.AddComponent<NetTrap>();
            n.radius = def.netRadius; n.slow = def.netSlow; n.until = Time.time + def.netDuration;

            // Placeholder look: a pale disc with crossing strands.
            var col = ImmuneShot.ColorOf(ImmuneShot.Kind.Net);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(n.radius * 2f, 0.01f, n.radius * 2f);
            disc.GetComponent<Renderer>().sharedMaterial = UnitVisuals.TransparentMaterial(new Color(col.r, col.g, col.b, 0.3f));
            for (int i = 0; i < 6; i++)
            {
                var strand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(strand.GetComponent<Collider>());
                strand.transform.SetParent(go.transform, false);
                strand.transform.localRotation = Quaternion.Euler(0f, i * 30f + Random.Range(-8f, 8f), 0f);
                strand.transform.localPosition = Vector3.up * (0.05f + i * 0.02f);
                strand.transform.localScale = new Vector3(0.05f, 0.05f, n.radius * 2f);
                strand.GetComponent<Renderer>().sharedMaterial = UnitVisuals.MaterialFor(col);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Effects.Pop(at, col, n.radius);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            var d = p - transform.position;
            return Mathf.Abs(d.y) < 1.5f && d.WithY(0f).sqrMagnitude <= radius * radius;
        }

        void Update()
        {
            if (Time.time >= until) { Destroy(gameObject); return; }
            var c = Commander.Instance;
            if (c != null && c.IsAlive && Contains(c.transform.position)) c.Slow(slow, 0.25f);

            if (Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;
            // NETs trap and kill pathogens caught in them.
            for (int i = Unit.Red.Count - 1; i >= 0; i--)
            {
                if (i >= Unit.Red.Count) continue;
                var u = Unit.Red[i];
                if (u is PathogenUnit p && p.Current != PathogenUnit.State.Flying && Contains(u.transform.position))
                    Damage.Deal(u, new DamageInfo(DamageType.Physical, 2f, this));
            }
        }

        /// <summary>NA spray / slam can tear a NET apart.</summary>
        public static int ClearNear(Vector3 p, float r)
        {
            int n = 0;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var t = All[i];
                if ((t.transform.position - p).WithY(0f).magnitude <= r + t.radius * 0.5f) { Destroy(t.gameObject); n++; }
            }
            return n;
        }
    }

    /// <summary>The thin line a plasma cell shows while it aims, so you can dodge.</summary>
    public static class AimLine
    {
        public static LineRenderer Create(Transform parent, Color color)
        {
            var go = new GameObject("Aim line");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LineRenderer>();
            l.positionCount = 2;
            l.widthMultiplier = 0.04f;
            l.sharedMaterial = UnitVisuals.MaterialFor(color);
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.enabled = false;
            return l;
        }
    }
}
