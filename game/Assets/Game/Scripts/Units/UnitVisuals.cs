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

    /// <summary>Small one-shot effects. Placeholders until real particles and sounds (development step 5).</summary>
    public static class Effects
    {
        /// <summary>For the crosshair hit marker: when your shots last hit / killed an immune cell.</summary>
        public static float LastHitTime = -999f, LastKillTime = -999f;

        public static void Hit(bool killed)
        {
            Sfx.Play(killed ? SfxId.Kill : SfxId.Hit, killed ? 0.7f : 0.45f, 1f, 0.025f);
            LastHitTime = Time.time;
            if (killed) LastKillTime = Time.time;
        }

        /// <summary>A bigger death: a pop plus a few pieces flying apart.</summary>
        public static void Burst(Vector3 position, Color color, float size)
        {
            Pop(position, color, size * 1.2f);
            int n = size > 1f ? 6 : 3;
            for (int i = 0; i < n; i++)
            {
                var off = Random.insideUnitSphere * size * 0.8f;
                off.y = Mathf.Abs(off.y);
                Pop(position + off, color * 0.85f, size * Random.Range(0.25f, 0.45f));
            }
        }

        public static void Pop(Vector3 position, Color color, float size)
        {
            var go = new GameObject("Pop");
            go.transform.position = position + Vector3.up * size * 0.5f;
            go.AddComponent<MeshFilter>().sharedMesh = UnitVisuals.Sphere;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = UnitVisuals.MaterialFor(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<PopEffect>().Play(size);
        }
    }

    public class PopEffect : MonoBehaviour
    {
        float start, size;
        const float Duration = 0.22f;

        public void Play(float s) { size = s; start = Time.time; Update(); }

        void Update()
        {
            float t = (Time.time - start) / Duration;
            if (t >= 1f) { Destroy(gameObject); return; }
            // Grows quickly, then shrinks away.
            float scale = size * (1f + 1.2f * t) * (1f - t * t);
            transform.localScale = Vector3.one * scale;
        }
    }
}
