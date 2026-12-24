using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Makes the living airway's shapes (docs/superpowers/specs/2026-12-24-living-airway-design.md): curved tubes,
    /// shelves, rolled edges, mucus sheets and hairs. Only geometry, no Unity objects, so it can be checked outside
    /// Unity. Vertex colour: rgb = tint and shade, a = how much the spot swells with the breath (0 on floors).
    /// </summary>
    public static class TissueMesh
    {
        public class Data
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public int Add(Vector3 p, Vector3 normal, Color colour) { v.Add(p); n.Add(normal); c.Add(colour); return v.Count - 1; }

            /// <summary>Two triangles, turned so they face along 'facing'.</summary>
            public void Quad(int a, int b, int c2, int d, Vector3 facing) { Tri(a, b, c2, facing); Tri(a, c2, d, facing); }

            public void Tri(int a, int b, int c2, Vector3 facing)
            {
                var cross = Vector3.Cross(v[b] - v[a], v[c2] - v[a]);
                if (cross.sqrMagnitude < 1e-10f) return;
                t.Add(a);
                if (Vector3.Dot(cross, facing) >= 0f) { t.Add(b); t.Add(c2); } else { t.Add(c2); t.Add(b); }
            }
        }

        /// <summary>One slice of a tube: the middle of its floor, which way is right, and its size there.</summary>
        public struct Ring
        {
            public Vector3 floor, right;
            public float left, rightWidth, height;
            /// <summary>How bumpy (0-1).</summary>
            public float rough;
        }

        // ---------- Noise (own version, so the shapes are the same on every computer) ----------

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2147483647u + 1274126177u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777215f;
            }
        }

        /// <summary>Smooth noise, 0-1. period > 0 makes it repeat (for textures).</summary>
        public static float Noise(float x, float y, float z, int period = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
            float fx = x - xi, fy = y - yi, fz = z - zi;
            fx = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
            fy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            fz = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
            int x1 = xi + 1, y1 = yi + 1;
            if (period > 0) { xi = Mod(xi, period); x1 = Mod(x1, period); yi = Mod(yi, period); y1 = Mod(y1, period); }
            float a = Mix(Mix(Hash(xi, yi, zi), Hash(x1, yi, zi), fx), Mix(Hash(xi, y1, zi), Hash(x1, y1, zi), fx), fy);
            float b = Mix(Mix(Hash(xi, yi, zi + 1), Hash(x1, yi, zi + 1), fx), Mix(Hash(xi, y1, zi + 1), Hash(x1, y1, zi + 1), fx), fy);
            return Mix(a, b, fz);
        }

        static int Mod(int a, int b) { int m = a % b; return m < 0 ? m + b : m; }
        static float Mix(float a, float b, float k) => a + (b - a) * k;
        public static float Smooth(float a, float b, float x) { float k = Mathf.Clamp01((x - a) / (b - a)); return k * k * (3f - 2f * k); }

        static float Fbm(Vector3 p, float scale) =>
            Noise(p.x * scale, p.y * scale, p.z * scale) * 0.65f + Noise(p.x * scale * 2.1f + 7f, p.y * scale * 2.1f, p.z * scale * 2.1f + 3f) * 0.35f;

        // ---------- Tube ----------

        const int Around = 72;

        /// <summary>
        /// A tube you stand inside: a flat floor, round walls and a domed roof, bumpy except on the floor.
        /// Returns pieces of 'ringsPerPiece' slices each, so the camera and the lights can skip far ones.
        /// flareEnd: a collar at the end that hides the seam with a square opening.
        /// </summary>
        public static List<Data> Tube(IList<Ring> rings, int ringsPerPiece, Func<Vector3, Color> tint = null, bool flareEnd = false)
        {
            int rows = rings.Count;
            var pos = new Vector3[rows, Around];
            var inward = new Vector3[rows, Around];
            var colour = new Color[rows, Around];
            for (int i = 0; i < rows; i++)
            {
                var r = rings[i];
                var outline = Outline(r);
                var mid = r.floor + r.right * ((r.rightWidth - r.left) / 2f) + Vector3.up * (r.height * 0.5f);
                for (int k = 0; k < Around; k++)
                {
                    var o = outline[k];
                    var p = r.floor + r.right * o.x + Vector3.up * o.y;
                    var a = outline[(k + Around - 1) % Around]; var b = outline[(k + 1) % Around];
                    var tangent = r.right * (b.x - a.x) + Vector3.up * (b.y - a.y);
                    var outDir = Vector3.Cross(tangent, Vector3.Cross(r.right, Vector3.up)).normalized;
                    if (Vector3.Dot(outDir, p - mid) < 0f) outDir = -outDir;
                    // The floor stays (almost) flat: it only dips, never bumps up, so nothing sinks into it.
                    float floorness = Smooth(0.55f, 0.95f, -outDir.y);
                    float wall = 1f - floorness;
                    float small = Fbm(p + Vector3.one * 31f, 0.8f) - 0.5f;
                    float bump = wall * r.rough * WallBump(p) + floorness * r.rough * 0.09f * Fbm(p, 0.9f);
                    pos[i, k] = p + outDir * bump;
                    // Hollows are darker, bumps lighter; roofs a little darker than walls.
                    float shade = Mathf.Clamp01(0.9f - bump * 0.42f * wall - small * 0.25f - Smooth(0.6f, 1f, outDir.y) * 0.12f);
                    var tc = tint != null ? tint(p) : Color.white;
                    colour[i, k] = new Color(tc.r * shade, tc.g * shade, tc.b * shade, wall * r.rough);
                }
            }
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < Around; k++)
                {
                    var along = pos[Math.Min(rows - 1, i + 1), k] - pos[Math.Max(0, i - 1), k];
                    var round = pos[i, (k + 1) % Around] - pos[i, (k + Around - 1) % Around];
                    var nrm = Vector3.Cross(along, round).normalized;
                    var r = rings[i];
                    var mid = r.floor + r.right * ((r.rightWidth - r.left) / 2f) + Vector3.up * (r.height * 0.5f);
                    if (Vector3.Dot(nrm, mid - pos[i, k]) < 0f) nrm = -nrm;
                    inward[i, k] = nrm;
                }

            var pieces = new List<Data>();
            for (int start = 0; start < rows - 1; start += ringsPerPiece)
            {
                int end = Math.Min(rows - 1, start + ringsPerPiece);
                if (rows - 1 - end < ringsPerPiece / 3) end = rows - 1;
                var d = new Data();
                for (int i = start; i <= end; i++)
                    for (int k = 0; k < Around; k++) d.Add(pos[i, k], inward[i, k], colour[i, k]);
                for (int i = 0; i < end - start; i++)
                    for (int k = 0; k < Around; k++)
                    {
                        int k1 = (k + 1) % Around;
                        int a = i * Around + k, b = i * Around + k1, c = (i + 1) * Around + k1, e = (i + 1) * Around + k;
                        d.Quad(a, b, c, e, inward[start + i, k]);
                    }
                if (flareEnd && end == rows - 1) Flare(d, rings[rows - 1], end - start);
                pieces.Add(d);
                if (end == rows - 1) break;
            }
            return pieces;
        }

        static float WallBump(Vector3 p)
        {
            float big = Fbm(p, 0.22f) - 0.42f, small = Fbm(p + Vector3.one * 31f, 0.8f) - 0.5f;
            return Mathf.Max(-0.3f, big * 2.2f + small * 0.5f);
        }

        /// <summary>How far sideways the wall is from the middle line at height y (side: -1 left, +1 right), bumps included.</summary>
        public static float WallAt(Ring r, float y, int side)
        {
            float half = r.height * 0.5f, k = Mathf.Clamp01(Mathf.Abs(y / half - 1f)), e = y < half ? 8f : 2.5f;
            float x = (side < 0 ? r.left : r.rightWidth) * Mathf.Pow(1f - Mathf.Pow(k, e), 1f / e);
            return x + r.rough * WallBump(r.floor + r.right * (side * x) + Vector3.up * y);
        }

        static void Flare(Data d, Ring r, int lastRow)
        {
            var forward = Vector3.Cross(r.right, Vector3.up).normalized;
            var mid = r.floor + r.right * ((r.rightWidth - r.left) / 2f) + Vector3.up * (r.height * 0.5f);
            int baseA = lastRow * Around, first = d.v.Count;
            for (int k = 0; k < Around; k++)
            {
                var p = d.v[baseA + k];
                var o = p - mid;
                // Roof and walls flare outward; the floor stays level.
                var q = p + o * 0.45f + forward * 0.15f;
                if (o.y < -r.height * 0.4f) q.y = p.y - 0.03f;
                d.Add(q, forward, d.c[baseA + k]);
            }
            for (int k = 0; k < Around; k++)
            {
                int k1 = (k + 1) % Around;
                d.Quad(baseA + k, baseA + k1, first + k1, first + k, forward);
            }
        }

        /// <summary>The tube's cross-section: x to the right, y up from the floor, evenly spaced points.</summary>
        static Vector2[] Outline(Ring r)
        {
            const int dense = 480;
            var pts = new Vector2[dense + 1];
            float half = r.height * 0.5f;
            for (int i = 0; i <= dense; i++)
            {
                float a = (i / (float)dense) * Mathf.PI * 2f - Mathf.PI / 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float e = sa < 0f ? 8f : 2.5f;            // square-ish at the floor, round at the roof
                float x = Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 2f / e), y = Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 2f / e);
                pts[i] = new Vector2(x * (x < 0f ? r.left : r.rightWidth), half + y * half);
            }
            float total = 0f;
            for (int i = 0; i < dense; i++) total += (pts[i + 1] - pts[i]).magnitude;
            var res = new Vector2[Around];
            float step = total / Around, walked = 0f, want = 0f;
            for (int i = 0, k = 0; i < dense && k < Around; i++)
            {
                float seg = (pts[i + 1] - pts[i]).magnitude;
                while (k < Around && want <= walked + seg + 1e-5f)
                {
                    res[k++] = Vector2.Lerp(pts[i], pts[i + 1], seg < 1e-6f ? 0f : (want - walked) / seg);
                    want += step;
                }
                walked += seg;
            }
            return res;
        }

        /// <summary>Closes the start of a tube with a soft dome (the front of the nostril).</summary>
        public static Data Cap(Ring r, float depth)
        {
            var d = new Data();
            var forward = Vector3.Cross(r.right, Vector3.up).normalized;
            var outline = Outline(r);
            var mid = r.floor + r.right * ((r.rightWidth - r.left) / 2f) + Vector3.up * (r.height * 0.5f);
            const int steps = 8;
            for (int s = 0; s <= steps; s++)
            {
                float k = s / (float)steps, size = Mathf.Cos(k * Mathf.PI / 2f) * 1.06f, back = Mathf.Sin(k * Mathf.PI / 2f) * depth;
                for (int j = 0; j < Around; j++)
                {
                    var p = r.floor + r.right * outline[j].x + Vector3.up * outline[j].y;
                    var q = mid + (p - mid) * size - forward * back;
                    float shade = 0.95f - 0.3f * (Fbm(q, 0.7f));
                    d.Add(q, (mid - q + forward * 0.5f).normalized, new Color(shade, shade, shade, 0f));
                }
            }
            for (int s = 0; s < steps; s++)
                for (int j = 0; j < Around; j++)
                {
                    int j1 = (j + 1) % Around;
                    d.Quad(s * Around + j, s * Around + j1, (s + 1) * Around + j1, (s + 1) * Around + j, forward);
                }
            return d;
        }

        // ---------- Shelf (a floor inside a cavity) ----------

        /// <summary>
        /// A shelf of tissue: flat on top from height y0 (at z0) to y1 (at z1), sagging and bumpy underneath.
        /// The sag depends only on the place, so shelves next to each other fit.
        /// leftWall/rightWall(z, y): where that edge runs into the wall, so no gap opens there.
        /// </summary>
        public static Data Shelf(float x0, float x1, float z0, float z1, float y0, float y1,
            Func<float, float, float> leftWall = null, Func<float, float, float> rightWall = null)
        {
            var d = new Data();
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.8f)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 0.8f));
            var up = Vector3.Cross(new Vector3(0f, y1 - y0, z1 - z0), Vector3.right).normalized;
            Vector3 Top(int i, int j)
            {
                float kz = j / (float)nz;
                float y = Mix(y0, y1, kz), z = Mix(z0, z1, kz);
                float l = leftWall != null ? leftWall(z, y) : x0, r = rightWall != null ? rightWall(z, y) : x1;
                return new Vector3(Mix(l, r, i / (float)nx), y, z);
            }
            Vector3 Under(int i, int j)
            {
                var p = Top(i, j);
                float edge = Mathf.Min(1f, Mathf.Min(p.x - x0, x1 - p.x) / 1.5f + 0.35f);
                // Neighbours share their edges: the edge term is kept out along z, where shelves meet end to end.
                return p + Vector3.down * (0.45f + edge * 0.75f * Noise(p.x * 0.45f, 3f, p.z * 0.45f));
            }
            int first = 0;
            void Sheet(Func<int, int, Vector3> at, int na, int nb, Vector3 facing, bool under)
            {
                first = d.v.Count;
                for (int j = 0; j <= nb; j++)
                    for (int i = 0; i <= na; i++)
                    {
                        var p = at(i, j);
                        float s = (under ? 0.66f : 0.95f) - 0.22f * Noise(p.x * 0.9f, p.y, p.z * 0.9f);
                        d.Add(p, facing, new Color(s, s, s, 0f));
                    }
                for (int j = 0; j < nb; j++)
                    for (int i = 0; i < na; i++)
                    {
                        int a = first + j * (na + 1) + i;
                        d.Quad(a, a + 1, a + na + 2, a + na + 1, facing);
                    }
            }
            Sheet(Top, nx, nz, up, false);
            Sheet(Under, nx, nz, -up, true);
            // Rounded-looking normals on the bumpy underside.
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    var a = Under(Mathf.Min(nx, i + 1), j) - Under(Mathf.Max(0, i - 1), j);
                    var b = Under(i, Mathf.Min(nz, j + 1)) - Under(i, Mathf.Max(0, j - 1));
                    var nn = Vector3.Cross(a, b).normalized;
                    d.n[first + j * (nx + 1) + i] = nn.y > 0f ? -nn : nn;
                }
            Vector3 Between(Vector3 a, Vector3 b, int i) => i == 0 ? a : b;
            Sheet((i, j) => Between(Top(0, j), Under(0, j), i), 1, nz, Vector3.left, false);
            Sheet((i, j) => Between(Top(nx, j), Under(nx, j), i), 1, nz, Vector3.right, false);
            Sheet((i, j) => Between(Top(j, 0), Under(j, 0), i), 1, nx, Vector3.back, false);
            Sheet((i, j) => Between(Top(j, nz), Under(j, nz), i), 1, nx, Vector3.forward, false);
            return d;
        }

        /// <summary>A soft rolled edge from a to b (the lip of a turbinate), its top level with the line.</summary>
        public static Data Roll(Vector3 a, Vector3 b, float radius)
        {
            const int round = 14;
            var d = new Data();
            var dir = (b - a).normalized;
            var side = Vector3.Cross(Vector3.up, dir).normalized;
            var up = Vector3.Cross(dir, side);
            float len = (b - a).magnitude;
            int n = Mathf.Max(4, Mathf.CeilToInt(len / 0.4f));
            for (int i = -2; i <= n + 2; i++)
            {
                // The ends close like a capsule.
                float over = i < 0 ? -i / 2f : i > n ? (i - n) / 2f : 0f;
                float size = Mathf.Sqrt(Mathf.Max(0f, 1f - over * over));
                float s = Mathf.Clamp(i, 0, n) / (float)n * len + (i < 0 ? -over : over) * radius;
                var c = a + dir * s - up * (radius * 0.86f);
                float r = radius * (0.88f + 0.3f * Noise(c.x * 0.7f, c.y, c.z * 0.7f)) * size;
                for (int k = 0; k < round; k++)
                {
                    float an = k * Mathf.PI * 2f / round;
                    var o = side * Mathf.Cos(an) + up * Mathf.Sin(an);
                    float shade = 0.82f + 0.18f * Mathf.Sin(an);
                    d.Add(c + o * r, (o + dir * (i < 0 ? -over : over)).normalized, new Color(shade, shade, shade, 0f));
                }
            }
            for (int i = 0; i < n + 4; i++)
                for (int k = 0; k < round; k++)
                {
                    int k1 = (k + 1) % round, p = i * round;
                    d.Quad(p + k, p + k1, p + round + k1, p + round + k, d.n[p + k] + d.n[p + round + k]);
                }
            return d;
        }

        /// <summary>A sheet of mucus lying on the floor along a line of points, with wavy edges.</summary>
        public static Data Sheet(Func<float, Vector3> middle, float z0, float z1, float halfWidth)
        {
            const int across = 10;
            var d = new Data();
            int n = Mathf.CeilToInt((z1 - z0) / 0.7f);
            for (int i = 0; i <= n; i++)
            {
                float z = Mix(z0, z1, i / (float)n);
                var m = middle(z);
                float end = Mathf.Min(1f, Mathf.Min(z - z0, z1 - z) / 3f), taper = Mathf.Sqrt(Mathf.Max(0.02f, end * (2f - end)));
                float l = halfWidth * taper * (0.82f + 0.36f * Noise(z * 0.5f, 1f, 0f)), r = halfWidth * taper * (0.82f + 0.36f * Noise(z * 0.5f, 9f, 0f));
                for (int k = 0; k <= across; k++)
                {
                    float u = k / (float)across * 2f - 1f;
                    var p = m + Vector3.right * (u < 0f ? u * l : u * r);
                    // Thick in the middle, down to the floor at the edge.
                    float thick = 0.02f + 0.10f * (1f - u * u * u * u) * (0.6f + 0.4f * Noise(p.x * 0.8f, 0f, p.z * 0.8f));
                    p.y += Mathf.Abs(u) > 0.999f || i == 0 || i == n ? -0.12f : thick;
                    d.Add(p, Vector3.up, Color.white);
                }
            }
            int row = across + 1;
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= across; k++)
                {
                    var a = d.v[i * row + Mathf.Min(across, k + 1)] - d.v[i * row + Mathf.Max(0, k - 1)];
                    var b = d.v[Mathf.Min(n, i + 1) * row + k] - d.v[Mathf.Max(0, i - 1) * row + k];
                    var nn = Vector3.Cross(b, a).normalized;
                    d.n[i * row + k] = nn.y < 0f ? -nn : nn;
                }
            for (int i = 0; i < n; i++)
                for (int k = 0; k < across; k++) d.Quad(i * row + k, i * row + k + 1, (i + 1) * row + k + 1, (i + 1) * row + k, Vector3.up);
            return d;
        }

        /// <summary>A nose hair standing on the origin: thick at the root, straight, then bending over at the tip.</summary>
        public static Data Hair(float height, float radius, float bend, float angle)
        {
            const int round = 9, n = 14;
            var d = new Data();
            var lean = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, tip = Mathf.Max(0f, k - 0.35f) / 0.65f;
                var c = Vector3.up * (height * k * (1f - 0.12f * tip * tip)) + lean * (bend * tip * tip);
                float r = radius * (1f - 0.88f * k) * (k < 0.08f ? 1.6f - k * 7.5f : 1f);
                for (int j = 0; j < round; j++)
                {
                    float a = j * Mathf.PI * 2f / round;
                    var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float shade = 0.55f + 0.45f * k;
                    d.Add(c + o * r, o, new Color(shade, shade, shade, 0f));
                }
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < round; j++)
                {
                    int j1 = (j + 1) % round;
                    d.Quad(i * round + j, i * round + j1, (i + 1) * round + j1, (i + 1) * round + j, d.n[j] + d.n[j1]);
                }
            return d;
        }

        // ---------- Detail map ----------

        /// <summary>
        /// The tissue's repeating close-up texture: rg = bumps (a normal map), b = blood vessels, a = height.
        /// Soft folds, a hint of the cells lying side by side, and branching vessels under them.
        /// </summary>
        public static Color[] DetailMap(int size)
        {
            const int cells = 26;
            var h = new float[size * size];
            var vein = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, w = y / (float)size;
                    float warpX = (Noise(u * 5f, w * 5f, 11.5f, 5) - 0.5f) * 0.09f, warpY = (Noise(u * 5f, w * 5f, 23.5f, 5) - 0.5f) * 0.09f;
                    // Distance to the nearest cell middle, on a grid that wraps round.
                    float gx = (u + warpX) * cells, gy = (w + warpY) * cells, best = 9f, second = 9f;
                    int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int ix = Mod(cx + ox, cells), iy = Mod(cy + oy, cells);
                            float px = cx + ox + 0.15f + 0.7f * Hash(ix, iy, 5), py = cy + oy + 0.15f + 0.7f * Hash(ix, iy, 9);
                            float dist = Mathf.Sqrt((px - gx) * (px - gx) + (py - gy) * (py - gy));
                            if (dist < best) { second = best; best = dist; } else if (dist < second) second = dist;
                        }
                    float cobble = Smooth(0f, 0.6f, second - best);
                    float soft = Noise(u * 6f, w * 6f, 40.5f, 6) * 0.6f + Noise(u * 15f, w * 15f, 41.5f, 15) * 0.4f;
                    // Soft wrinkles: valleys where a warped noise crosses its middle.
                    float fold = Mathf.Abs(Noise((u + warpX * 2f) * 7f, (w + warpY * 2f) * 7f, 50.5f, 7) - 0.5f);
                    h[y * size + x] = cobble * 0.10f + soft * 0.55f + Smooth(0f, 0.16f, fold) * 0.35f;
                    // Vessels: the thin lines where a warped noise crosses its middle value, two sizes.
                    float n1 = Mathf.Abs(Noise((u + warpX * 1.5f) * 4f, (w + warpY * 1.5f) * 4f, 60.5f, 4) - 0.5f);
                    float n2 = Mathf.Abs(Noise((u - warpX) * 9f, (w + warpY) * 9f, 71.5f, 9) - 0.5f);
                    float patch = Smooth(0.35f, 0.6f, Noise(u * 3f, w * 3f, 80.5f, 3));
                    vein[y * size + x] = Mathf.Clamp01((1f - Smooth(0.006f, 0.030f, n1)) * 1f + (1f - Smooth(0.006f, 0.040f, n2)) * 0.7f * patch);
                }
            var res = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = h[y * size + Mod(x + 1, size)] - h[y * size + Mod(x - 1, size)];
                    float dy = h[Mod(y + 1, size) * size + x] - h[Mod(y - 1, size) * size + x];
                    float k = size / 512f * 11f;
                    var nn = new Vector3(-dx * k, -dy * k, 1f).normalized;
                    int i = y * size + x;
                    res[i] = new Color(nn.x * 0.5f + 0.5f, nn.y * 0.5f + 0.5f, vein[i], h[i]);
                }
            return res;
        }
    }
}
