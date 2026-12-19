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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { materials.Clear(); sphere = null; }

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
