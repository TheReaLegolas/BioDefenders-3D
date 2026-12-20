using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander
{
    /// <summary>
    /// Placeholder looks: a coloured sphere per unit until real low-poly models exist.
    /// One shared material per colour, so Unity can draw hundreds of units cheaply.
    /// To use a real model, set "Model Prefab" on the unit's definition asset.
    /// </summary>
    public static class UnitVisuals
    {
        static Mesh sphere;
        static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> clearMaterials = new Dictionary<Color, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { materials.Clear(); clearMaterials.Clear(); sphere = null; }

        /// <summary>A see-through version (alpha from the colour), for mucus, clouds and NETs.</summary>
        public static Material TransparentMaterial(Color color)
        {
            if (clearMaterials.TryGetValue(color, out var m) && m != null) return m;
            var config = GameSession.Instance != null ? GameSession.Instance.Config : null;
            if (config != null && config.transparentMaterial != null)
            {
                // A saved transparent material: its shader variant is in the web build for sure.
                m = new Material(config.transparentMaterial);
            }
            else
            {
                var template = config != null ? config.unitMaterial : null;
                m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                MakeTransparent(m);
            }
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            clearMaterials[color] = m;
            return m;
        }

        /// <summary>
        /// Switches a URP Lit material to Transparent (what the Inspector does when you pick
        /// Surface Type: Transparent). The editor setup menu uses this too, to save one as an asset.
        /// </summary>
        public static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetInt("_SrcBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            if (m.HasProperty("_ZWriteControl")) m.SetFloat("_ZWriteControl", 2f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public static Mesh Sphere
        {
            get
            {
                if (sphere == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sphere = tmp.GetComponent<MeshFilter>().sharedMesh;
                    Object.Destroy(tmp);
                }
                return sphere;
            }
        }

        public static Material MaterialFor(Color color)
        {
            if (materials.TryGetValue(color, out var m) && m != null) return m;
            var template = GameSession.Instance != null ? GameSession.Instance.Config.unitMaterial : null;
            m = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.enableInstancing = true;
            materials[color] = m;
            return m;
        }

        public static Transform Create(UnitDefinition def, Transform parent)
        {
            GameObject go;
            if (def.modelPrefab != null)
            {
                go = Object.Instantiate(def.modelPrefab, parent);
            }
            else
            {
                go = new GameObject("Visual");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = Sphere;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = MaterialFor(def.color);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            go.transform.localPosition = new Vector3(0f, def.size * 0.5f, 0f);
            go.transform.localScale = Vector3.one * def.size;
            return go.transform;
        }
    }

    /// <summary>
    /// Small one-shot effects (game feel, step 5): pops, flying sparks and floating text.
    /// Placeholders until real particles. Pooled, so a big fight doesn't make and throw away
    /// hundreds of objects a second (that matters in the web build on the school MacBooks).
    /// Spheres with the shared unit material are used on purpose: no extra shader that the web build could drop.
    /// </summary>
    public static class Effects
    {
        /// <summary>For the crosshair hit marker: when your shots last hit / killed an immune cell.</summary>
        public static float LastHitTime = -999f, LastKillTime = -999f;

        const int MaxPops = 120, MaxSparks = 160, MaxTexts = 24;
        static readonly Stack<PopEffect> freePops = new Stack<PopEffect>();
        static readonly Stack<SparkEffect> freeSparks = new Stack<SparkEffect>();
        static int livePops, liveSparks;
        static Transform root;

        /// <summary>Words that float up from the world and fade ("+0.5"), drawn by GameUI.</summary>
        public struct FloatingText { public Vector3 position; public string text; public Color color; public float time; }
        public static readonly List<FloatingText> Texts = new List<FloatingText>();
        public const float TextLife = 1.2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            freePops.Clear(); freeSparks.Clear(); Texts.Clear();
            livePops = liveSparks = 0; root = null;
            LastHitTime = LastKillTime = -999f;
        }

        static Transform Root
        {
            get
            {
                if (root == null)
                {
                    // A new scene: the old pooled objects went with the old one.
                    freePops.Clear(); freeSparks.Clear(); livePops = liveSparks = 0;
                    root = new GameObject("Effects").transform;
                }
                return root;
            }
        }

        public static void Hit(bool killed)
        {
            Sfx.Play(killed ? SfxId.Kill : SfxId.Hit, killed ? 0.7f : 0.45f, 1f, 0.025f);
            LastHitTime = Time.time;
            if (killed) { LastKillTime = Time.time; CameraShake.Add(0.06f); }
        }

        /// <summary>A bigger death: a pop plus pieces flying apart.</summary>
        public static void Burst(Vector3 position, Color color, float size)
        {
            Pop(position, color, size * 1.2f);
            ParticleKit.Puff(position + Vector3.up * size * 0.5f, color, size);
            Sparks(position + Vector3.up * size * 0.5f, color, size > 1f ? 10 : 6, 4f + size * 2f, size * 0.22f);
        }

        public static void Pop(Vector3 position, Color color, float size)
        {
            var r = Root;
            PopEffect p = null;
            while (freePops.Count > 0 && p == null) p = freePops.Pop();
            if (p == null)
            {
                if (livePops >= MaxPops) return;   // a huge fight: skip the extra pops rather than slow down
                var go = new GameObject("Pop");
                go.transform.SetParent(r, false);
                go.AddComponent<MeshFilter>().sharedMesh = UnitVisuals.Sphere;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p = go.AddComponent<PopEffect>();
                livePops++;
            }
            p.transform.position = position + Vector3.up * size * 0.5f;
            p.GetComponent<MeshRenderer>().sharedMaterial = UnitVisuals.MaterialFor(color);
            p.gameObject.SetActive(true);
            p.Play(size);
        }

        /// <summary>Little pieces that fly out, fall and shrink: hits, deaths, slams.</summary>
        public static void Sparks(Vector3 position, Color color, int count, float speed, float size = 0.15f, bool upward = false)
        {
            var r = Root;
            var mat = UnitVisuals.MaterialFor(color);
            for (int i = 0; i < count; i++)
            {
                SparkEffect sp = null;
                while (freeSparks.Count > 0 && sp == null) sp = freeSparks.Pop();
                if (sp == null)
                {
                    if (liveSparks >= MaxSparks) return;
                    var go = new GameObject("Spark");
                    go.transform.SetParent(r, false);
                    go.AddComponent<MeshFilter>().sharedMesh = UnitVisuals.Sphere;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    sp = go.AddComponent<SparkEffect>();
                    liveSparks++;
                }
                var dir = Random.onUnitSphere;
                if (upward || dir.y < 0f) dir.y = Mathf.Abs(dir.y) + (upward ? 0.6f : 0.1f);
                sp.transform.position = position;
                sp.GetComponent<MeshRenderer>().sharedMaterial = mat;
                sp.gameObject.SetActive(true);
                sp.Play(dir.normalized * speed * Random.Range(0.5f, 1f), size * Random.Range(0.7f, 1.3f));
            }
        }

        /// <summary>A short word that floats up from a point in the world (GameUI draws it).</summary>
        public static void FloatText(Vector3 position, string text, Color color)
        {
            if (Texts.Count >= MaxTexts) Texts.RemoveAt(0);
            Texts.Add(new FloatingText { position = position, text = text, color = color, time = Time.time });
        }

        internal static void Return(PopEffect p) { p.gameObject.SetActive(false); freePops.Push(p); }
        internal static void Return(SparkEffect s) { s.gameObject.SetActive(false); freeSparks.Push(s); }
    }

    public class PopEffect : MonoBehaviour
    {
        float start, size;
        const float Duration = 0.22f;

        public void Play(float s) { size = s; start = Time.time; Tick(); }

        void Update() => Tick();

        void Tick()
        {
            float t = (Time.time - start) / Duration;
            if (t >= 1f) { Effects.Return(this); return; }
            // Grows quickly, then shrinks away.
            float scale = size * (1f + 1.2f * t) * (1f - t * t);
            transform.localScale = Vector3.one * scale;
        }
    }

    public class SparkEffect : MonoBehaviour
    {
        Vector3 velocity;
        float start, life, size;

        public void Play(Vector3 v, float s)
        {
            velocity = v; size = s; start = Time.time;
            life = Random.Range(0.35f, 0.7f);
            transform.localScale = Vector3.one * size;
        }

        void Update()
        {
            float t = (Time.time - start) / life;
            if (t >= 1f) { Effects.Return(this); return; }
            float dt = Time.deltaTime;
            velocity += Vector3.down * 14f * dt;
            velocity *= 1f - 1.5f * dt;   // a little drag: the airway is wet, not empty space
            transform.position += velocity * dt;
            transform.localScale = Vector3.one * size * (1f - t);
        }
    }
}
