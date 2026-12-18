using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathogenCommander.EngineTest
{
    /// <summary>
    /// Builds a bending tube mesh that you stand inside (faces point inward).
    /// The path of the tube comes from the bootstrap's Center/Right functions.
    /// </summary>
    public static class AirwayTube
    {
        public static Mesh Build(Func<float, Vector3> center, Func<float, Vector3> right,
            float z0, float z1, float radius, float ringStep, int sides, bool capStart, bool capEnd)
        {
            int rings = Mathf.Max(2, Mathf.CeilToInt((z1 - z0) / ringStep) + 1);
            var verts = new List<Vector3>(rings * sides + 2);
            var ringCenters = new Vector3[rings];
            var tris = new List<int>(rings * sides * 6 + sides * 6);

            for (int i = 0; i < rings; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)(rings - 1));
                Vector3 c = center(z);
                Vector3 r = right(z);
                ringCenters[i] = c;
                for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides;
                    verts.Add(c + radius * (Mathf.Cos(a) * r + Mathf.Sin(a) * Vector3.up));
                }
            }

            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = i * sides + j;
                    int b = i * sides + (j + 1) % sides;
                    int c = (i + 1) * sides + j;
                    int d = (i + 1) * sides + (j + 1) % sides;
                    Vector3 inward = ringCenters[i] - verts[a];
                    AddFacing(tris, verts, a, c, b, inward);
                    AddFacing(tris, verts, b, c, d, inward);
                }
            }

            if (capStart) AddCap(tris, verts, ringCenters[0], 0, sides, center(z1) - center(z0));
            if (capEnd) AddCap(tris, verts, ringCenters[rings - 1], (rings - 1) * sides, sides, center(z0) - center(z1));

            var mesh = new Mesh { name = "AirwayTube" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Returns a copy of the mesh with every triangle turned the other way.
        public static Mesh Flipped(Mesh source)
        {
            var copy = UnityEngine.Object.Instantiate(source);
            int[] t = copy.triangles;
            for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            copy.triangles = t;
            copy.RecalculateNormals();
            return copy;
        }

        static void AddCap(List<int> tris, List<Vector3> verts, Vector3 c, int first, int sides, Vector3 inward)
        {
            int ci = verts.Count;
            verts.Add(c);
            for (int j = 0; j < sides; j++)
                AddFacing(tris, verts, ci, first + j, first + (j + 1) % sides, inward);
        }

        // Unity treats the side where the corners go clockwise as the front.
        // The front side's normal is Cross(b - a, c - a); turn the triangle if it doesn't face "inward".
        static void AddFacing(List<int> tris, List<Vector3> verts, int a, int b, int c, Vector3 inward)
        {
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, inward) < 0f) (b, c) = (c, b);
            tris.Add(a); tris.Add(b); tris.Add(c);
        }
    }
}
