using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// The living airway (docs/superpowers/specs/2026-12-24-living-airway-design.md), used by the flu v2 scene.
    /// Round 1: tissue materials, one light mood per act, and the nose as real curved tissue. The tissue meshes are
    /// what you see, what you bump into, and what the units' NavMesh is built from, so the three always agree.
    /// </summary>
    public static partial class FluRouteSetup
    {
        const string MeshDir = "Assets/Game/Meshes/Flu v2";
        const string DetailPath = "Assets/Game/Materials/Tissue close-up.asset";
        const string TissueShader = "Pathogen Commander/Tissue";
        const float NoseEnd = 104f;

        // ================= Materials =================

        /// <summary>Wet tissue. If the shader doesn't work on this computer, plain URP Lit in the same colour (never pink).</summary>
        static Material Tissue(string name, Color colour, Color deep, float wet = 0.7f, float veins = 0.55f, float swell = 0f,
            float tiling = 0.22f, Vector3 flow = default, Color? rim = null, float bump = 1f)
        {
            var shader = Shader.Find(TissueShader);
            if (shader != null && (!shader.isSupported || ShaderUtil.ShaderHasError(shader)))
            {
                Debug.LogWarning("The tissue shader has an error on this computer: using plain materials. Tell Claude (Console, 'Tissue').");
                shader = null;
            }
            string path = $"{CoreTestSetup.MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (shader == null) return m != null && m.shader.name != TissueShader ? m : CoreTestSetup.Mat(name + " (plain)", colour);
            if (m != null && m.shader == shader) return m;   // keep the team's tuning
            bool made = m == null;
            if (made) m = new Material(shader); else m.shader = shader;
            m.SetColor("_BaseColor", colour);
            m.SetColor("_DeepColor", deep);
            m.SetColor("_VeinColor", Color.Lerp(deep, new Color(0.42f, 0.03f, 0.13f), 0.6f));
            m.SetColor("_RimColor", rim ?? Color.Lerp(colour, new Color(1f, 0.25f, 0.2f), 0.4f) * 0.6f);
            m.SetFloat("_VeinAmount", veins);
            m.SetFloat("_Bump", bump);
            m.SetFloat("_Wet", wet);
            m.SetFloat("_Swell", swell);
            m.SetFloat("_Tiling", tiling);
            m.SetVector("_Flow", flow);
            m.SetTexture("_DetailMap", DetailMap());
            if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D DetailMap()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DetailPath);
            if (tex != null) return tex;
            const int size = 512;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels(TissueMesh.DetailMap(size));
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, DetailPath);
            return tex;
        }

        /// <summary>The same set of materials as 'plain', with tissue for the floors, walls, ridges, mucus and gates.</summary>
        static CoreTestSetup.Mats LookMats(CoreTestSetup.Mats plain, string act, Color colour, Color deep, Color ridge)
        {
            return new CoreTestSetup.Mats
            {
                unit = plain.unit, cell = plain.cell, infected = plain.infected, dead = plain.dead, clear = plain.clear,
                wall = Tissue($"Tissue - {act} walls", colour, deep),
                floor = Tissue($"Tissue - {act} floor", Color.Lerp(colour, Color.white, 0.12f), deep, veins: 0.35f),
                ridge = Tissue($"Tissue - {act} ridges", ridge, Color.Lerp(ridge, deep, 0.6f), veins: 0.25f),
                gate = Tissue($"Tissue - {act} gates", deep * 1.15f, deep * 0.4f, veins: 0.9f, tiling: 0.35f),
                mucus = MucusMaterial(),
            };
        }

        /// <summary>Mucus: shiny green, sliding toward the nostril like the cilia push it.</summary>
        static Material MucusMaterial() => Tissue("Mucus (wet)", new Color(0.62f, 0.80f, 0.42f), new Color(0.49f, 0.68f, 0.33f),
            wet: 1.5f, veins: 0f, tiling: 0.16f, flow: new Vector3(0f, 0f, 0.5f), rim: new Color(0.35f, 0.5f, 0.2f), bump: 0.6f);

        static Material Glow(string name, Color colour)
        {
            string path = $"{CoreTestSetup.MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")) { color = colour };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ================= Meshes =================

        static Mesh SaveMesh(TissueMesh.Data d, string name)
        {
            Directory.CreateDirectory(MeshDir);
            string path = $"{MeshDir}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.SetVertices(d.v);
            mesh.SetNormals(d.n);
            mesh.SetColors(d.c);
            mesh.SetTriangles(d.t, 0);
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>A mesh in the scene. solid: you bump into it, and (under the level root) units can walk on it.</summary>
        static GameObject Place(Transform parent, TissueMesh.Data d, string name, Material m, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = SaveMesh(d, name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;   // you're inside it: it would put everything in shadow
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        static Transform Group(Transform parent, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            return g;
        }

        // ================= The nose =================

        /// <summary>How far the nose bends sideways at z: once in the nostril, once behind the nasal cavity. Straight at every gate.</summary>
        internal static float NoseBend(float z)
        {
            if (z > 0f && z < 26f) { float s = Mathf.Sin(Mathf.PI * z / 26f); return 4f * s * s; }
            if (z > 70f && z < 94f) { float s = Mathf.Sin(Mathf.PI * (z - 70f) / 24f); return -3.5f * s * s; }
            return 0f;
        }

        static float NoseFloor(float z) => z < 96f ? Y1 : Mathf.Lerp(Y1, Y2, (z - 96f) / 8f);

        /// <summary>A spot on the nose's floor, x metres to the side of the middle line.</summary>
        internal static Vector3 NosePoint(float x, float z) => new Vector3(NoseBend(z) + x, NoseFloor(z), z);

        /// <summary>Smooth steps through pairs of (z, value).</summary>
        static float Keys(float z, params float[] k)
        {
            if (z <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2)
                if (z < k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], TissueMesh.Smooth(k[i - 2], k[i], z));
            return k[k.Length - 1];
        }

        internal static TissueMesh.Ring NoseRing(float z)
        {
            float w = Keys(z, 0f, 4.8f, 6f, 6.2f, 20f, 6f, 24.5f, 3.15f, 27.5f, 3.15f, 29.6f, 12.3f, 66.5f, 12.3f, 68.6f, 3.15f,
                71.5f, 3.15f, 75f, 8f, 88.5f, 8f, 92.5f, 3.15f, NoseEnd, 3.15f);
            float h = Keys(z, 0f, 6.4f, 10f, 8.2f, 20f, 7.6f, 24.5f, 6.4f, 27.5f, 6.4f, 29.6f, 14.5f, 66.5f, 14.5f, 68.6f, 6.4f,
                71.5f, 6.4f, 76f, 8.8f, 88f, 8.8f, 92.5f, 6.4f, NoseEnd, 6.4f);
            // The opening of the ear tube, a pocket in the right wall behind the nose.
            float pocket = 3.2f * Mathf.Exp(-(z - 82f) * (z - 82f) / 5f);
            float rough = Keys(z, 0f, 0.06f, 5f, 1f, 20f, 1f, 24.5f, 0.35f, 27.5f, 0.35f, 30f, 0.8f, 66f, 0.8f, 68.6f, 0.35f,
                71.5f, 0.35f, 75f, 1f, 88f, 1f, 92.5f, 0.35f, 101f, 0.35f, NoseEnd, 0.12f);
            return new TissueMesh.Ring { floor = NosePoint(0f, z), right = Vector3.right, left = w, rightWidth = w + pocket, height = h, rough = rough };
        }

        internal static List<TissueMesh.Ring> NoseRings()
        {
            var rings = new List<TissueMesh.Ring>();
            for (float z = 0f; z < NoseEnd - 0.05f;)
            {
                rings.Add(NoseRing(z));
                // Closer together where the shape changes fast.
                bool steep = Mathf.Abs(NoseRing(z + 0.3f).left - NoseRing(z).left) > 0.25f;
                z += steep ? 0.2f : 0.6f;
            }
            rings.Add(NoseRing(NoseEnd));
            return rings;
        }

        /// <summary>The smell patch on the roof of the nasal cavity is yellowish (biology fact 142).</summary>
        internal static Color NoseTint(Vector3 p) =>
            Color.Lerp(Color.white, new Color(1f, 0.92f, 0.52f), p.z > 30f && p.z < 66f ? TissueMesh.Smooth(11.5f, 13.6f, p.y) : 0f);

        struct ShelfBox { public string name; public float x0, x1, z0, z1, y0, y1; public bool leftWall, rightWall; }

        /// <summary>
        /// The nasal cavity's shelves and ramps (map redesign, act 1 option A): the turbinates split it into three
        /// passages. Lower: short, with a mucus river. Middle: the main one. Upper: long and quiet, few cells.
        /// Units walk the ramps; the holes let you drop down (a shortcut).
        /// </summary>
        static List<ShelfBox> NasalShelves()
        {
            const float z0 = 29.2f, z1 = 66.9f;   // inside the end walls
            var l = new List<ShelfBox>();
            void Add(string n, float y0, float y1, float x0, float x1, float a, float b) =>
                l.Add(new ShelfBox { name = n, x0 = x0, x1 = x1, z0 = a, z1 = b, y0 = y0, y1 = y1, leftWall = x0 <= -12f, rightWall = x1 >= 12f });
            // The middle passage's floor (on the lower turbinate). Gaps: the ramp up (left, front), the ramp down (right, back), a hole.
            Add("Lower turbinate 1", D1, D1, -8f, -2f, z0, 55f);
            Add("Lower turbinate 2", D1, D1, 2f, 12f, z0, 55f);
            Add("Lower turbinate 3", D1, D1, -2f, 2f, z0, 46f);
            Add("Lower turbinate 4", D1, D1, -2f, 2f, 50f, 55f);
            Add("Lower turbinate 5", D1, D1, -12f, -8f, 41f, z1);
            Add("Lower turbinate 6", D1, D1, -8f, 8f, 55f, z1);
            // The upper passage's floor (on the middle turbinate).
            Add("Middle turbinate 1", D2, D2, -8f, 8f, z0, 58f);
            Add("Middle turbinate 2", D2, D2, -8f, -2f, 58f, 62f);
            Add("Middle turbinate 3", D2, D2, 2f, 8f, 58f, 62f);
            Add("Middle turbinate 4", D2, D2, -8f, 8f, 62f, z1);
            Add("Middle turbinate 5", D2, D2, 8f, 12f, 53f, z1);
            Add("Middle turbinate 6", D2, D2, -12f, -8f, z0, 55f);
            // Ramps: up on one side, down on the other.
            Add("Ramp up to the middle passage", Y1 - 0.1f, D1, -12f, -8f, 30f, 41f);
            Add("Ramp up to the upper passage", D1, D2, 8f, 12f, 42f, 53f);
            Add("Ramp down from the upper passage", D2, D1, -12f, -8f, 55f, 66f);
            Add("Ramp down from the middle passage", D1, Y1 - 0.1f, 8f, 12f, 55f, 66f);
            return l;
        }

        static void BuildNose(Transform t, Transform grapples, out GameObject gNostril, out GameObject gNasal, out GameObject gBack)
        {
            var deep = new Color(0.50f, 0.13f, 0.17f);
            var wall = Tissue("Tissue - nose walls", new Color(0.93f, 0.50f, 0.48f), deep, swell: 0.16f);
            var shelf = Tissue("Tissue - nose shelves", new Color(0.95f, 0.55f, 0.53f), deep, veins: 0.4f);
            var lip = Tissue("Tissue - turbinate edges", new Color(0.98f, 0.62f, 0.60f), new Color(0.66f, 0.24f, 0.28f), veins: 0.7f, tiling: 0.4f);
            var gate = Tissue("Tissue - nose gates", new Color(0.50f, 0.14f, 0.20f), new Color(0.2f, 0.03f, 0.07f), veins: 0.9f, tiling: 0.35f);
            var hairMat = Tissue("Nose hair", new Color(0.46f, 0.28f, 0.18f), new Color(0.24f, 0.12f, 0.08f), wet: 0.35f, veins: 0f, tiling: 0.9f, rim: new Color(0.25f, 0.15f, 0.1f), bump: 0.3f);
            var tissue = Group(t, "The nose (tissue)");
            // Things only to look at sit outside the level root, so units' paths ignore them.
            var looks = Group(null, "The nose (only looks: not baked into the NavMesh)");

            // The tube: nostril, nasal cavity, back of the nose, and the way down to the throat.
            var pieces = TissueMesh.Tube(NoseRings(), 28, NoseTint, flareEnd: true);
            for (int i = 0; i < pieces.Count; i++) Place(tissue, pieces[i], $"Nose tissue {i + 1}", wall, solid: true).isStatic = true;
            Place(tissue, TissueMesh.Cap(NoseRing(0f), 3f), "Nostril front", wall, solid: true).isStatic = true;
            SafetyFloor(t, 0f, 96f);

            // The nasal cavity's shelves, running into the walls.
            foreach (var s in NasalShelves())
                Place(tissue, TissueMesh.Shelf(s.x0, s.x1, s.z0, s.z1, s.y0, s.y1,
                    s.leftWall ? (z, y) => -TissueMesh.WallAt(NoseRing(z), y, -1) - 0.1f : (System.Func<float, float, float>)null,
                    s.rightWall ? (z, y) => TissueMesh.WallAt(NoseRing(z), y, 1) + 0.1f : (System.Func<float, float, float>)null),
                    s.name, shelf, solid: true).isStatic = true;
            // Rolled lips along every open edge.
            int n = 0;
            void Lip(float y, float xa, float za, float xb, float zb, float? yb = null) =>
                Place(looks, TissueMesh.Roll(new Vector3(xa, y, za), new Vector3(xb, yb ?? y, zb), 0.5f), $"Turbinate edge {++n}", lip, solid: false).isStatic = true;
            Lip(D1, -8f, 29.5f, -8f, 41f); Lip(D1, 8f, 55f, 8f, 66.8f);
            Lip(D1, -2f, 46f, 2f, 46f); Lip(D1, -2f, 50f, 2f, 50f); Lip(D1, -2f, 46f, -2f, 50f); Lip(D1, 2f, 46f, 2f, 50f);
            Lip(D2, 8f, 29.5f, 8f, 53f); Lip(D2, -8f, 55f, -8f, 66.8f);
            Lip(D2, -2f, 58f, 2f, 58f); Lip(D2, -2f, 62f, 2f, 62f); Lip(D2, -2f, 58f, -2f, 62f); Lip(D2, 2f, 58f, 2f, 62f);
            // The ramps' open sides.
            Lip(Y1, -8f, 30.5f, -8f, 41f, D1); Lip(D1, 8f, 42f, 8f, 53f, D2); Lip(D2, -8f, 55f, -8f, 66f, D1); Lip(D1, 8f, 55f, 8f, 65.5f, Y1);

            // Nose hairs: thick at the root, bending over at the tip.
            var hairs = new TissueMesh.Data[4];
            for (int i = 0; i < hairs.Length; i++) hairs[i] = TissueMesh.Hair(6f, 0.24f, 0.9f + 0.3f * i, i * 1.7f);
            for (int i = 0, tries = 0; i < 16 && tries < 400; tries++)
            {
                var p = NosePoint(Rand(-4.4f, 4.4f), Rand(7f, 17f));
                if (Physics.CheckSphere(p + Vector3.up * 3f, 1.1f)) continue;
                int kind = i % hairs.Length;
                var hair = Place(tissue, hairs[kind], $"Nose hair {kind + 1}", hairMat, solid: false);
                hair.transform.position = p;
                hair.transform.localScale = new Vector3(1f, Rand(0.9f, 1.15f), 1f);
                var c = hair.AddComponent<CapsuleCollider>();
                c.radius = 0.22f; c.height = 6f; c.center = Vector3.up * 3f;
                hair.AddComponent<NoseHair>();
                Physics.SyncTransforms();
                i++;
            }

            gNostril = NoseGate(t, 26f, gate); gNasal = NoseGate(t, 70f, gate); gBack = NoseGate(t, 94f, gate);

            // Mucus: a river under the lower turbinate, and a sheet over the floor behind the nose.
            var mucus = MucusMaterial();
            Place(looks, TissueMesh.Sheet(z => NosePoint(0f, z), 30.5f, 66f, 7.4f), "Mucus river (look)", mucus, solid: false);
            Place(looks, TissueMesh.Sheet(z => NosePoint(0f, z), 73.5f, 90.5f, 6.3f), "Mucus sheet (look)", mucus, solid: false);
            MucusPush(t, "Mucus river (lower passage)", new Vector3(0f, Y1, 48f), 22f, 36f, 2.8f);
            for (int i = 0; i < 4; i++) MucusPush(t, $"Mucus sheet {i + 1}", NosePoint(0f, 76f + i * 4f), 13f, 4f, 2f);

            // Grapple points: up to the middle passage, up to the upper one (twice).
            Grapple(grapples, new Vector3(-11f, D1 + 2.2f, 34f));
            Grapple(grapples, new Vector3(10f, D2 + 2f, 40f));
            Grapple(grapples, new Vector3(-10f, D2 + 2f, 47f));

            // Landmarks. The nostril: daylight. Behind the nose: the adenoid (a lumpy cushion on the roof) and the ear tube.
            var day = Ball(looks, "Daylight (the nostril's opening)", NosePoint(0f, 0f) + new Vector3(0f, 3.3f, -2.1f), new Vector3(5.6f, 4.2f, 0.5f), Glow("Daylight", new Color(2.2f, 2f, 1.75f)));
            day.isStatic = true;
            var adenoid = Group(looks, "Adenoid (immune tissue on the roof)");
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = 0.62f * Mathf.Sqrt(i);
                Ball(adenoid, "Lobe", NosePoint(Mathf.Cos(a) * r, 86f + Mathf.Sin(a) * r) + Vector3.up * (8.7f - 0.05f * i), Vector3.one * Rand(1.5f, 2f), lip).isStatic = true;
            }
            var ear = NoseRing(82f);
            Ball(looks, "Opening of the ear tube (Eustachian tube)", ear.floor + new Vector3(ear.rightWidth + 0.5f, 2.6f, 0f), new Vector3(0.9f, 2.6f, 1.7f), gate).isStatic = true;

            // Cells of the nasal cavity: 6 below, 6 in the middle, 4 up top. (The lower ones stay out of the ramp strips.)
            for (int i = 0; i < 6; i++) Cell(new Vector3(i % 2 == 0 ? -6f : 6f, Y1, Mathf.Lerp(32f, 64f, (i + 0.5f) / 6f)));
            for (int i = 0; i < 6; i++) Cell(new Vector3(i % 2 == 0 ? -6.5f : 6.5f, D1, Mathf.Lerp(31f, 53f, (i + 0.5f) / 6f)));
            for (int i = 0; i < 4; i++) Cell(new Vector3(i % 2 == 0 ? -6.5f : 6.5f, D2, Mathf.Lerp(32f, 64f, (i + 0.5f) / 4f)));

            // Light.
            var lights = Group(null, "Lights");
            Lamp(lights, "Daylight", NosePoint(0f, 0f) + new Vector3(0f, 5f, -4f), new Color(1f, 0.93f, 0.8f), 75f, 34f);
            Lamp(lights, "Nasal cavity, low", new Vector3(3f, 3f, 36f), new Color(1f, 0.62f, 0.55f), 14f, 16f);
            Lamp(lights, "Nasal cavity, middle", new Vector3(-4f, D1 + 3f, 50f), new Color(1f, 0.6f, 0.56f), 14f, 16f);
            Lamp(lights, "Nasal cavity, top (smell patch)", new Vector3(3f, D2 + 3.4f, 46f), new Color(1f, 0.86f, 0.5f), 16f, 18f);
            Lamp(lights, "Back of the nose", NosePoint(-1f, 79f) + Vector3.up * 5.5f, new Color(1f, 0.55f, 0.52f), 16f, 18f);
            Lamp(lights, "Ear tube", NosePoint(8.6f, 82f) + Vector3.up * 3f, new Color(1f, 0.72f, 0.4f), 8f, 9f);
        }

        static void CellsBackOfNose(int count)
        {
            for (int i = 0; i < count; i++)
                Cell(NosePoint((i % 2 == 0 ? -1f : 1f) * (6.1f - Rand(0f, 2f)), Mathf.Lerp(75.5f, 88.5f, (i + 0.5f) / count)));
        }

        /// <summary>Wider than the passage, so no gap opens at its sides. The tissue hides what sticks out.</summary>
        static GameObject NoseGate(Transform parent, float z, Material m)
        {
            var g = Box(parent, m, "Gate (opens when the region before it is captured)", NosePoint(0f, z) + Vector3.up * (H / 2f), new Vector3(8.6f, H, 0.8f));
            g.isStatic = false;
            return g;
        }

        /// <summary>Catches anything that slips through the tissue: solid, unseen, just under the lowest dips of the floor.</summary>
        static void SafetyFloor(Transform parent, float z0, float z1)
        {
            var go = new GameObject("Safety floor (unseen)");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, Y1 - 0.62f, (z0 + z1) / 2f);
            go.AddComponent<BoxCollider>().size = new Vector3(36f, 1f, z1 - z0);
        }

        static void MucusPush(Transform parent, string name, Vector3 at, float width, float length, float push)
        {
            var go = new GameObject(name + " (cilia push toward the nose)");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at + Vector3.up * 0.5f, Quaternion.LookRotation(Vector3.back));
            go.AddComponent<BoxCollider>().size = new Vector3(width, 1f, length);
            go.AddComponent<MucusZone>().pushSpeed = push;
        }

        static GameObject Ball(Transform parent, string name, Vector3 at, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.localScale = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static void Lamp(Transform parent, string name, Vector3 at, Color colour, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = colour; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
        }

        static void AddMood(GameObject session)
        {
            var mood = session.AddComponent<AirwayMood>();
            mood.look = CoreTestSetup.Asset<LookSettings>($"{CoreTestSetup.DataDir}/Look settings.asset", l => { });
            var sun = GameObject.Find("Soft light");
            if (sun != null) mood.above = sun.GetComponent<Light>();
        }
    }
}
