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
        public void Outline(Vector3 at, Vector3 s, float t)
        {
            for (int axis = 0; axis < 3; axis++) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Vector3 c = Vector3.zero, size = Vector3.one * t;
                c[(axis + 1) % 3] = a * s[(axis + 1) % 3] / 2; c[(axis + 2) % 3] = b * s[(axis + 2) % 3] / 2; size[axis] = s[axis] + t;
                Box(at + c, size);
            }
        }

        /// <summary>A floor of boards laid side by side along its longer side.</summary>
        public void Boards(Vector3 c, Vector3 s, float width, float gap)
        {
            int along = s.x >= s.z ? 0 : 2, n = Mathf.Max(1, Mathf.RoundToInt(s[along] / width)); float w = s[along] / n;
            for (int i = 0; i < n; i++) { var p = c; p[along] += (i + 0.5f) * w - s[along] / 2; var q = s; q[along] = w - gap; RoundBox(p, q, 0.025f, i % 2 % Sub.Count); }
        }

        /// <summary>Beams on the edges of a box, and belts around a tall one.</summary>
        public void Frame(Vector3 c, Vector3 s, float t)
        {
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) RoundBox(c + new Vector3(i * (s.x - t) / 2, 0, k * (s.z - t) / 2), new Vector3(t, s.y, t), 0.025f);
            int belts = Mathf.Max(1, Mathf.RoundToInt(s.y / 1.5f));
            for (int b = 0; b <= belts; b++)
            {
                float y = Mathf.Lerp(-(s.y - t) / 2, (s.y - t) / 2, b / (float)belts);
                foreach (int i in new[] { -1, 1 })
                { RoundBox(c + new Vector3(0, y, i * (s.z - t) / 2), new Vector3(s.x - 2 * t, t, t * 0.9f), 0.025f); RoundBox(c + new Vector3(i * (s.x - t) / 2, y, 0), new Vector3(t * 0.9f, t, s.z - 2 * t), 0.025f); }
            }
        }

        /// <summary>Single bricks that stand out a little from a smooth wall.</summary>
        public void Bricks(Vector3 c, Vector3 s, float perMetre)
        {
            var rnd = new System.Random((int)(c.x * 31 + c.z * 17 + s.y * 7)); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            foreach (int axis in new[] { 0, 2 }) foreach (int sign in new[] { -1, 1 })
            {
                int side = 2 - axis; if (s[side] < 1.2f || s.y < 1.2f) continue;
                int n = Mathf.RoundToInt(s[side] * s.y * perMetre);
                for (int i = 0; i < n; i++)
                {
                    var size = Vector3.one * 0.1f; size[side] = R(0.45f, 0.8f); size.y = R(0.24f, 0.36f); var p = c; p[axis] += sign * s[axis] / 2;
                    p[side] += R(-1, 1) * (s[side] - size[side] - 0.2f) / 2; p.y += R(-1, 1) * (s.y - size.y - 0.2f) / 2; RoundBox(p, size, 0.04f, 0, 2);
                }
            }
        }

        /// <summary>Natural rock that fills a box: soft edges and an uneven surface. Its top stays level, so it can be walked on.</summary>
        public void Rock(Vector3 c, Vector3 s)
        {
            Vector3 h = s / 2 + Vector3.one * 0.12f; float r = Mathf.Min(0.4f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f); var inner = h - Vector3.one * r; float top = c.y + s.y / 2 + 0.03f;
            Vector3 At(int axis, int sign, float a, float b)
            {
                var p = Vector3.zero; p[axis] = sign * h[axis]; p[(axis + 1) % 3] = a; p[(axis + 2) % 3] = sign * b;
                var near = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z)); var n = (p - near).normalized; var q = c + near + n * r;
                float bump = Mathf.PerlinNoise(q.x * 0.9f + 40, q.y * 0.9f + q.z * 0.5f) * 0.6f + Mathf.PerlinNoise(q.z * 1.9f + 70, q.y * 1.9f - q.x) * 0.4f;
                q += n * ((bump - 0.35f) * 0.5f); q.y = Mathf.Min(q.y, top); return q;
            }
            for (int axis = 0; axis < 3; axis++) foreach (int sign in new[] { -1, 1 })
            {
                float ha = h[(axis + 1) % 3], hb = h[(axis + 2) % 3]; int na = Mathf.Clamp(Mathf.CeilToInt(ha * 2 / 0.35f), 3, 40), nb = Mathf.Clamp(Mathf.CeilToInt(hb * 2 / 0.35f), 3, 40), k = V.Count;
                for (int i = 0; i <= na; i++) for (int j = 0; j <= nb; j++)
                {
                    float a = -ha + 2 * ha * i / na, b = -hb + 2 * hb * j / nb; const float e = 0.12f; V.Add(At(axis, sign, a, b));
                    N.Add(Vector3.Cross(At(axis, sign, a + e, b) - At(axis, sign, a - e, b), At(axis, sign, a, b + e) - At(axis, sign, a, b - e)).normalized);
                    if (i < na && j < nb) { int v = k + i * (nb + 1) + j; Sub[0].AddRange(new[] { v, v + nb + 1, v + nb + 2, v, v + nb + 2, v + 1 }); }
                }
            }
        }

        /// <summary>A flat polygon with any number of corners, clockwise when seen from the front.</summary>
        public void Face(params Vector3[] p)
        {
            var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized; int k = V.Count; foreach (var q in p) { V.Add(q); N.Add(n); }
            for (int i = 1; i + 1 < p.Length; i++) Sub[0].AddRange(new[] { k, k + i, k + i + 1 });
        }

        /// <summary>The tiles of a gable roof (this mesh) over a filled attic (the other mesh). s = width, rise, depth; the ridge runs along the longer side.</summary>
        public void Gable(Vector3 c, Vector3 s, MeshKit attic, bool tiles)
        {
            bool alongX = s.x >= s.z; float len = alongX ? s.x : s.z, half = (alongX ? s.z : s.x) / 2, rise = s.y, over = 0.45f; var foot = c - Vector3.up * rise / 2; var turn = alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
            Vector3 P(float x, float y, float z) => foot + turn * new Vector3(x, y, z);
            float e = len / 2 - over, d = half - over, k = rise * over / half;
            foreach (int i in new[] { -1, 1 })
            {
                var end = new[] { P(i * e, 0, -d), P(i * e, k, -d), P(i * e, rise, 0), P(i * e, k, d), P(i * e, 0, d) }; if (i < 0) System.Array.Reverse(end); attic.Face(end);
                var side = new[] { P(-e, 0, i * d), P(-e, k, i * d), P(e, k, i * d), P(e, 0, i * d) }; if (i > 0) System.Array.Reverse(side); attic.Face(side);
            }
            attic.Face(P(-e, 0, d), P(-e, 0, -d), P(e, 0, -d), P(e, 0, d));
            float slope = Mathf.Sqrt(half * half + rise * rise), angle = Mathf.Atan2(rise, half) * Mathf.Rad2Deg; int rows = tiles ? Mathf.RoundToInt(slope / 0.5f) : 1, cols = tiles ? Mathf.RoundToInt(len / 0.72f) : 1; float row = slope / rows, col = len / cols;
            foreach (int i in new[] { -1, 1 })
            {
                var q = turn * Quaternion.Euler(i * angle, 0, 0);
                for (int r = 0; r < rows; r++)
                {
                    float at = (r + 0.5f) / rows; var mid = P(0, rise * at, i * half * (1 - at)) + q * Vector3.up * 0.08f; var lay = q * Quaternion.Euler(tiles ? i * -5 : 0, 0, 0);
                    for (int t = 0; t < cols; t++) RoundBox(mid + turn * new Vector3((t + 0.5f) * col - len / 2, 0, 0), new Vector3(col - (tiles ? 0.02f : 0), 0.14f, row + (tiles ? 0.1f : 0.06f)), 0.05f, (r * 7 + t * 3) % 5 / 3 % Sub.Count, 1, lay);
                }
            }
            RoundBox(P(0, rise + 0.1f, 0), new Vector3(len + 0.06f, 0.2f, 0.34f), 0.09f, 0, 2, turn);
        }

        /// <summary>A beam of light that gets thinner to the top.</summary>
        public void Ray(float r, float height)
        {
            const int n = 10;
            for (int i = 0; i < n; i++) { Vector3 D(int k) => new Vector3(Mathf.Cos(k * 6.2832f / n), 0, Mathf.Sin(k * 6.2832f / n)); Face(D(i) * r, Vector3.up * height, D(i + 1) * r); }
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
