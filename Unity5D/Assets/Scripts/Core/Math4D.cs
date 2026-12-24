using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>A convex 4D shape: vertices and edges.</summary>
    public class Polytope4
    {
        public Vector4[] Verts;
        public (int a, int b)[] Edges;

        // In these regular polytopes the edges are exactly the closest vertex pairs.
        Polytope4(IEnumerable<Vector4> verts)
        {
            Verts = verts.ToArray();
            float min = float.MaxValue;
            for (int i = 0; i < Verts.Length; i++) for (int j = 0; j < i; j++) min = Mathf.Min(min, Vector4.Distance(Verts[i], Verts[j]));
            var e = new List<(int, int)>();
            for (int i = 0; i < Verts.Length; i++) for (int j = 0; j < i; j++) if (Vector4.Distance(Verts[i], Verts[j]) < min + 1e-3f) e.Add((j, i));
            Edges = e.ToArray();
        }

        static IEnumerable<Vector4> Corners(float s)
        {
            for (int i = 0; i < 16; i++) yield return new Vector4((i & 1) == 0 ? -s : s, (i & 2) == 0 ? -s : s, (i & 4) == 0 ? -s : s, (i & 8) == 0 ? -s : s);
        }
        static IEnumerable<Vector4> Axes()
        {
            for (int i = 0; i < 4; i++) foreach (var s in new[] { -1f, 1f }) { var v = Vector4.zero; v[i] = s; yield return v; }
        }

        public static readonly Polytope4 Tesseract = new Polytope4(Corners(1));
        public static readonly Polytope4 Cell16 = new Polytope4(Axes());
        public static readonly Polytope4 Cell24 = new Polytope4(Axes().Concat(Corners(0.5f)));
    }

    /// <summary>The hero is a real 4D body; the 3D world only sees its slice at w = 0.</summary>
    public static class Math4D
    {
        /// <summary>Rotate by xw in the XW plane, then by yw in the YW plane.</summary>
        public static Vector4 Rotate(Vector4 v, float xw, float yw)
        {
            float c1 = Mathf.Cos(xw), s1 = Mathf.Sin(xw), c2 = Mathf.Cos(yw), s2 = Mathf.Sin(yw);
            float x = v.x * c1 - v.w * s1, w = v.x * s1 + v.w * c1;
            return new Vector4(x, v.y * c2 - w * s2, v.z, v.y * s2 + w * c2);
        }

        public static Vector4 Unrotate(Vector4 v, float xw, float yw)
        {
            float c1 = Mathf.Cos(xw), s1 = Mathf.Sin(xw), c2 = Mathf.Cos(yw), s2 = Mathf.Sin(yw);
            float y = v.y * c2 + v.w * s2, w = -v.y * s2 + v.w * c2;
            return new Vector4(v.x * c1 + w * s1, y, v.z, -v.x * s1 + w * c1);
        }

        /// <summary>Half size of a rotated 4D box along a 3D axis inside the w = 0 slice.</summary>
        public static float SliceExtent(Vector4 ext, Vector4 axis, float xw, float yw)
        {
            var d = Unrotate(axis, xw, yw);
            float m = float.MaxValue;
            for (int i = 0; i < 4; i++) if (Mathf.Abs(d[i]) > 1e-6f) m = Mathf.Min(m, ext[i] / Mathf.Abs(d[i]));
            return m;
        }

        /// <summary>Points where edges cross w = 0. Their convex hull is the visible slice.</summary>
        public static void Slice(Vector4[] verts, (int a, int b)[] edges, List<Vector3> result)
        {
            result.Clear();
            foreach (var (i, j) in edges)
            {
                Vector4 a = verts[i], b = verts[j];
                if (a.w > 0 == b.w > 0) continue;
                Vector3 p = Vector4.Lerp(a, b, a.w / (a.w - b.w));
                bool dup = false;
                foreach (var q in result) if ((q - p).sqrMagnitude < 1e-7f) { dup = true; break; }
                if (!dup) result.Add(p);
            }
        }

        static readonly List<Vector4> planes = new List<Vector4>();
        static readonly List<int> face = new List<int>();

        /// <summary>
        /// Appends a flat-shaded convex hull. Tries each plane through three points, so flat faces
        /// with many corners (common in slices of regular shapes) need no special care.
        /// </summary>
        public static int Hull(List<Vector3> pts, List<Vector3> v, List<Vector3> n, List<int> tri)
        {
            planes.Clear();
            const float eps = 1e-4f;
            for (int i = 0; i < pts.Count; i++) for (int j = i + 1; j < pts.Count; j++) for (int k = j + 1; k < pts.Count; k++)
            {
                var cross = Vector3.Cross(pts[j] - pts[i], pts[k] - pts[i]);
                float len = cross.magnitude;
                if (len < 1e-7f) continue;
                var nor = cross / len; float d = Vector3.Dot(nor, pts[i]);
                bool pos = false, neg = false;
                for (int q = 0; q < pts.Count && !(pos && neg); q++) { float s = Vector3.Dot(nor, pts[q]) - d; pos |= s > eps; neg |= s < -eps; }
                if (pos == neg) continue;
                if (pos) { nor = -nor; d = -d; }
                bool known = false;
                foreach (var p in planes) if (Vector3.Dot(p, nor) > 0.9995f && Mathf.Abs(p.w - d) < 1e-3f) { known = true; break; }
                if (known) continue;
                planes.Add(new Vector4(nor.x, nor.y, nor.z, d));
                AddFace(pts, nor, d, v, n, tri);
            }
            return planes.Count;
        }

        static void AddFace(List<Vector3> pts, Vector3 nor, float d, List<Vector3> v, List<Vector3> n, List<int> tri)
        {
            face.Clear();
            var c = Vector3.zero;
            for (int q = 0; q < pts.Count; q++) if (Mathf.Abs(Vector3.Dot(nor, pts[q]) - d) < 3e-4f) { face.Add(q); c += pts[q]; }
            c /= face.Count;
            var u = Vector3.Cross(nor, Mathf.Abs(nor.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var w = Vector3.Cross(nor, u);
            face.Sort((a, b) => Mathf.Atan2(Vector3.Dot(pts[a] - c, w), Vector3.Dot(pts[a] - c, u)).CompareTo(Mathf.Atan2(Vector3.Dot(pts[b] - c, w), Vector3.Dot(pts[b] - c, u))));
            int start = v.Count;
            foreach (int q in face) { v.Add(pts[q]); n.Add(nor); }
            // In Unity a triangle faces the viewer when Cross(b - a, c - a) points to the viewer.
            for (int q = 2; q < face.Count; q++) { tri.Add(start); tri.Add(start + q - 1); tri.Add(start + q); }
        }
    }
}
