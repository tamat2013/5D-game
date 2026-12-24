using System.Collections.Generic;
using UnityEngine;

namespace Game5D.View
{
    /// <summary>Collects geometry and turns it into a mesh.</summary>
    public class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<List<int>> Sub = new List<List<int>>();
        public MeshKit(int subMeshes = 1) { for (int i = 0; i < subMeshes; i++) Sub.Add(new List<int>()); }
        public void Clear() { V.Clear(); N.Clear(); foreach (var s in Sub) s.Clear(); }

        public void Box(Vector3 c, Vector3 s, int sub = 0)
        {
            for (int axis = 0; axis < 3; axis++) foreach (int sign in new[] { -1, 1 })
            {
                Vector3 n = Vector3.zero, u = Vector3.zero, w = Vector3.zero;
                n[axis] = sign; u[(axis + 1) % 3] = 1; w[(axis + 2) % 3] = sign;
                int k = V.Count;
                foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                { V.Add(c + Vector3.Scale(n + u * a + w * b, s) / 2); N.Add(n); }
                Sub[sub].AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
        }

        /// <summary>A flat rectangle that faces up.</summary>
        public void Quad(Vector3 c, float x, float z)
        {
            int k = V.Count; foreach (var (a, b) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { V.Add(c + new Vector3(a * x, 0, b * z) / 2); N.Add(Vector3.up); }
            Sub[0].AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        /// <summary>A box with rounded edges. Its top is exactly at c.y + s.y / 2.</summary>
        public void RoundBox(Vector3 c, Vector3 s, float r, int sub = 0, int seg = 1, Quaternion? turn = null)
        {
            var h = s / 2; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z))); var inner = h - Vector3.one * r; var q = turn ?? Quaternion.identity;
            int lines = 2 * seg + 2;
            float Line(int i, float size) => i <= seg ? -size + r * (1 - Mathf.Tan((seg - i) * Mathf.PI / 4 / seg)) : size - r * (1 - Mathf.Tan((i - seg - 1) * Mathf.PI / 4 / seg));
            for (int axis = 0; axis < 3; axis++) foreach (int sign in new[] { -1, 1 })
            {
                int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3, k = V.Count;
                for (int i = 0; i < lines; i++) for (int j = 0; j < lines; j++)
                {
                    var p = Vector3.zero; p[axis] = sign * h[axis]; p[a1] = Line(i, h[a1]); p[a2] = sign * Line(j, h[a2]);
                    var near = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    var n = (p - near).normalized; V.Add(c + q * (near + n * r)); N.Add(q * n);
                }
                for (int i = 0; i + 1 < lines; i++) for (int j = 0; j + 1 < lines; j++)
                { int v = k + i * lines + j; Sub[sub].AddRange(new[] { v, v + lines, v + lines + 1, v, v + lines + 1, v + 1 }); }
            }
        }

        /// <summary>Coloured trim along the 12 edges of a box.</summary>
        public void Outline(Vector3 s, float t)
        {
            for (int axis = 0; axis < 3; axis++) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Vector3 c = Vector3.zero, size = Vector3.one * t;
                c[(axis + 1) % 3] = a * s[(axis + 1) % 3] / 2; c[(axis + 2) % 3] = b * s[(axis + 2) % 3] / 2; size[axis] = s[axis] + t;
                Box(c, size);
            }
        }

        /// <summary>A platform: base (0) and two kinds of tiles (1, 2), so speed and distance can be read.</summary>
        public void Ground(Vector3 s, bool real, bool lift)
        {
            float t = Mathf.Min(real ? 0.1f : 0.16f, s.y / 2), gap = real ? 0.025f : lift ? 0.016f : 0.02f;
            RoundBox(new Vector3(0, -t / 4, 0), new Vector3(s.x - gap, s.y - t / 2, s.z - gap), real ? 0.03f : 0.06f);
            var rnd = new System.Random((int)(s.x * 13 + s.z * 7));
            if (!real && !lift)
            {
                // One paved floor inside a smooth kerb.
                float k = Mathf.Min(0.24f, Mathf.Min(s.x, s.z) * 0.12f); RoundBox(new Vector3(0, s.y / 2 - t / 2, 0), new Vector3(s.x - 2 * k, t, s.z - 2 * k), 0.012f, 1);
                foreach (int e in new[] { -1, 1 })
                {
                    Kerb(new Vector3(0, 0, e * (s.z - k) / 2), new Vector3(s.x, 0, k)); Kerb(new Vector3(e * (s.x - k) / 2, 0, 0), new Vector3(k, 0, s.z - 2 * k));
                }
                return;
            }
            void Kerb(Vector3 at, Vector3 size)
            {
                int axis = size.x > size.z ? 0 : 2, n = Mathf.Max(1, Mathf.RoundToInt(size[axis] / 1.2f)); float len = size[axis] / n;
                for (int i = 0; i < n; i++)
                {
                    var c = at + Vector3.up * (s.y / 2 - t / 2 + 0.012f); c[axis] += (i + 0.5f) * len - size[axis] / 2; var d = size; d.y = t + 0.024f; d[axis] = len; d -= new Vector3(0.012f, 0, 0.012f);
                    RoundBox(c, d, 0.035f, 2, 3);
                }
            }
            // The realistic floor is one cobbled surface: its photo has the stones and the joints.
            if (real && !lift) { Tile(s.x / 2, s.z / 2, s.x, s.z, 1, 0.022f, 1); return; }
            // Stone slabs in rows of different lengths, or the boards of a wooden lift.
            float row = lift ? 0.3f : 0.95f; int rows = Mathf.Max(1, Mathf.RoundToInt(s.z / row)); row = s.z / rows;
            for (int j = 0; j < rows; j++)
                for (float x = 0; x < s.x - 0.01f;)
                {
                    float len = lift ? s.x : 0.8f + 0.9f * (float)rnd.NextDouble(); if (s.x - x - len < 0.6f) len = s.x - x;
                    Tile(x + len / 2, (j + 0.5f) * row, len, row, 1 + rnd.Next(2), 0.022f, 1); x += len;
                }
            void Tile(float x, float z, float w, float d, int sub, float r, int seg) =>
                RoundBox(new Vector3(x - s.x / 2, s.y / 2 - t / 2, z - s.z / 2), new Vector3(w - gap, t, d - gap), r, sub, seg);
        }

        /// <summary>A laser gate: a haze (0) with bright upright beams in it (1).</summary>
        public void Beams(Vector3 s)
        {
            Box(Vector3.zero, s, 0); bool alongX = s.x > s.z; float len = Mathf.Max(s.x, s.z); int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.42f));
            for (int i = 0; i < n; i++) { float at = ((i + 0.5f) / n - 0.5f) * len; RoundBox(alongX ? new Vector3(at, 0, 0) : new Vector3(0, 0, at), new Vector3(0.07f, s.y, 0.07f), 0.03f, 1); }
        }

        public Mesh ToMesh(Mesh m = null)
        {
            if (m == null) m = new Mesh(); else m.Clear();
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.subMeshCount = Sub.Count;
            for (int i = 0; i < Sub.Count; i++) m.SetTriangles(Sub[i], i);
            return m;
        }
    }

    /// <summary>A figure made of 4D parts. Every frame it is turned and moved in 4D, then cut by our 3D world.</summary>
    public class Figure4D
    {
        struct Part { public Polytope4 Shape; public Vector4 At, Size; public int Sub; public float Swing, Pivot; }
        readonly List<Part> parts = new List<Part>();
        readonly MeshKit kit = new MeshKit(4);     // body, glowing accent, dark details, head and hands
        readonly List<Vector3> pts = new List<Vector3>(), wire = new List<Vector3>();
        readonly List<int> lines = new List<int>();
        readonly Vector4[] verts = new Vector4[24];
        public readonly Mesh Slice = new Mesh(), Shadow = new Mesh();

        Figure4D Add(Polytope4 s, Vector4 at, Vector4 size, int sub = 0, float swing = 0, float pivot = 0)
        { parts.Add(new Part { Shape = s, At = at, Size = size, Sub = sub, Swing = swing, Pivot = pivot }); return this; }

        Figure4D Box(float x, float y, float z, float sx, float sy, float sz, int sub = 0, float swing = 0, float w = 0.1f, float pivot = 0) =>
            Add(Polytope4.Tesseract, new Vector4(x, y, z, 0), new Vector4(sx, sy, sz, w), sub, swing, pivot);

        /// <summary>The 4D hero of the special mode. Its orbs sit at w = ±0.22, so only a turned or shifted body shows them.</summary>
        public static Figure4D Hero()
        {
            var f = new Figure4D().Box(0, -0.08f, 0, 0.21f, 0.23f, 0.15f).Box(0, -0.29f, 0, 0.225f, 0.035f, 0.165f, 1)      // suit and belt
                .Add(Polytope4.Cell16, new Vector4(0, 0, 0.15f, 0), Vector4.one * 0.11f, 1).Box(0, 0, -0.19f, 0.13f, 0.15f, 0.06f, 3)   // core and backpack
                .Add(Polytope4.Cell24, new Vector4(0, 0.5f, 0, 0), Vector4.one * 0.4f, 3).Box(0, 0.51f, 0.26f, 0.2f, 0.09f, 0.085f, 2); // head and visor
            foreach (int s in new[] { -1, 1 })
                f.Add(Polytope4.Cell16, new Vector4(0.1f * s, 0.51f, 0.345f, 0), new Vector4(0.045f, 0.07f, 0.03f, 0.2f), 1)              // eyes
                 .Box(0.32f * s, -0.07f, 0, 0.065f, 0.19f, 0.075f, 0, s, 0.12f, 0.12f).Add(Polytope4.Cell24, new Vector4(0.32f * s, -0.31f, 0, 0), Vector4.one * 0.13f, 3, s, 0.12f)
                 .Box(0.115f * s, -0.57f, 0, 0.075f, 0.25f, 0.09f, 0, -s, 0.12f, -0.32f).Box(0.115f * s, -0.84f, 0.04f, 0.095f, 0.06f, 0.15f, 3, -s, 0.12f, -0.32f)
                 .Add(Polytope4.Cell24, new Vector4(0, 0, 0, 0.22f * s), Vector4.one * 0.13f, 1);
            return f;
        }

        /// <summary>One 4D hand for the first person view: the wrist is at the origin and the fingers point forward. side: -1 left, 1 right.</summary>
        public static Figure4D Hand(int side)
        {
            var f = new Figure4D().Box(0, 0, -0.17f, 0.062f, 0.058f, 0.17f).Box(0, 0, 0.005f, 0.07f, 0.066f, 0.018f, 1).Box(0, 0, 0.075f, 0.058f, 0.03f, 0.06f, 3);
            for (int i = 0; i < 4; i++) { float x = -0.045f + 0.03f * i, l = 0.034f - 0.006f * Mathf.Abs(i - 1.4f); f.Box(x, -0.004f, 0.135f + l, 0.0125f, 0.0135f, l, 3).Box(x, -0.022f, 0.135f + 2.45f * l, 0.012f, 0.0125f, l * 0.62f, 3); }
            f.Box(-side * 0.072f, -0.012f, 0.085f, 0.016f, 0.016f, 0.042f, 3);
            foreach (int s in new[] { -1, 1 }) f.Add(Polytope4.Cell24, new Vector4(0, 0.01f, 0.07f, 0.2f * s), Vector4.one * 0.09f, 1);      // seen only while turned or shifted in 4D
            return f;
        }

        public static Figure4D Shard() => new Figure4D().Add(Polytope4.Cell24, Vector4.zero, Vector4.one * 0.42f, 1);

        public void Update(float xw, float yw, float w, float swing = 0, bool shadow = false)
        {
            kit.Clear(); wire.Clear(); lines.Clear();
            foreach (var p in parts)
            {
                int n = p.Shape.Verts.Length;
                for (int i = 0; i < n; i++)
                {
                    var v = Vector4.Scale(p.Shape.Verts[i], p.Size);
                    v += p.At;
                    if (p.Swing != 0)      // limbs turn around the shoulder or the hip
                    {
                        float a = p.Swing * swing, y = v.y - p.Pivot;
                        (v.y, v.z) = (y * Mathf.Cos(a) - v.z * Mathf.Sin(a) + p.Pivot, y * Mathf.Sin(a) + v.z * Mathf.Cos(a));
                    }
                    v = Math4D.Rotate(v, xw + 0.0007f, yw + 0.0011f); v.w += w;     // tiny turn avoids points exactly on the cut
                    verts[i] = v;
                    if (shadow) wire.Add((Vector3)v * (2 / (2 + v.w)));                     // perspective from 4D
                }
                Math4D.Slice(verts, p.Shape.Edges, pts);
                if (pts.Count > 3) Math4D.Hull(pts, kit.V, kit.N, kit.Sub[p.Sub]);
                if (shadow) foreach (var (a, b) in p.Shape.Edges) { lines.Add(wire.Count - n + a); lines.Add(wire.Count - n + b); }
            }
            kit.ToMesh(Slice);
            if (!shadow) return;
            Shadow.Clear(); Shadow.SetVertices(wire); Shadow.SetIndices(lines, MeshTopology.Lines, 0);
        }
    }
}
