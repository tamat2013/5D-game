using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>Grass and flowers: thousands of copies of a few meshes. They grow around the camera, cell by cell.</summary>
    public partial class WorldView
    {
        const float Cell = 9;

        class Scatter
        {
            public Mesh Mesh; public Material[] Mats; public Matrix4x4 Model = Matrix4x4.identity; public float Reach, Cell = WorldView.Cell; public int Eras = Era.All;
            readonly Dictionary<(int, int), List<Matrix4x4>> cells = new Dictionary<(int, int), List<Matrix4x4>>(); readonly List<(Matrix4x4[] at, Bounds area)> groups = new List<(Matrix4x4[], Bounds)>();
            public void Add(Vector3 p, Quaternion turn, Vector3 size)
            {
                var key = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<Matrix4x4>();
                l.Add(Matrix4x4.TRS(p, turn, size) * Model);
            }
            public void Draw(Vector3 eye, System.Func<float, float> much = null)
            {
                if (cells.Count > 0) { foreach (var l in cells.Values) for (int i = 0; i < l.Count; i += 1000) Group(l.GetRange(i, Mathf.Min(1000, l.Count - i)).ToArray()); cells.Clear(); }
                foreach (var (at, area) in groups)
                    if (area.SqrDistance(eye) < Reach * Reach && Mathf.CeilToInt(at.Length * (much == null ? 1 : much(area.center.x))) is var n && n > 0)
                        for (int s = 0; s < Mats.Length; s++) Graphics.RenderMeshInstanced(new RenderParams(Mats[s]) { worldBounds = area, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off }, Mesh, s, at, n);
            }
            void Group(Matrix4x4[] at)
            {
                var area = new Bounds(at[0].GetPosition(), Vector3.zero); foreach (var m in at) area.Encapsulate(m.GetPosition());
                area.Expand(Cell > 20 ? 24 : 2.5f); groups.Add((at, area));
            }
        }
        readonly List<Scatter> fields = new List<Scatter>();
        /// <summary>Many copies of a Blender model.</summary>
        Scatter Field(string name, float reach, float cell = Cell)
        {
            var filter = Load(name).GetComponentInChildren<MeshFilter>();
            var f = new Scatter { Mesh = filter.sharedMesh, Mats = filter.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Named(m.name)).ToArray(), Model = filter.transform.localToWorldMatrix, Reach = reach, Cell = cell };
            fields.Add(f); return f;
        }

        /// <summary>How much grass stands here: it goes away with the water.</summary>
        float Green(float x) => Mathf.Clamp01(sim.S.Life(x, sim.Land.Dna.Near) * 2.4f);
        Scatter tufts; readonly List<(Scatter field, int tries, float small, float big, bool clump)> small = new List<(Scatter, int, float, float, bool)>();
        readonly HashSet<(int, int)> grown = new HashSet<(int, int)>(); readonly List<Rect> under = new List<Rect>();

        void PrepareFields()
        {
            var rnd = new System.Random(5); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var kit = new MeshKit(); var uv = new List<Vector2>(); int blades = real ? 11 : 8, steps = 2;
            for (int b = 0; b < blades; b++)
            {
                bool stalk = real && b == 0; float a = R(0, 6.28f), h = stalk ? 0.52f : real ? R(0.14f, 0.36f) : R(0.09f, 0.2f), w = stalk ? 0.004f : real ? 0.0085f : 0.012f, lean = R(0.2f, 0.7f) * h, dry = stalk ? 1 : R(0, 1) * R(0, 1);
                var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var dir = new Vector3(-side.z, 0, side.x); var foot = new Vector3(R(-0.2f, 0.2f), 0, R(-0.2f, 0.2f)); int k = kit.V.Count;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, wide = w * (1 - t * t * 0.93f);
                    foreach (int s in new[] { -1, 1 }) { kit.V.Add(foot + side * (s * wide) + dir * (lean * t * t) + Vector3.up * (h * t)); kit.N.Add((Vector3.up + dir * 0.35f).normalized); uv.Add(new Vector2(dry, t)); }
                    if (i < steps) { int v = k + i * 2; kit.Sub[0].AddRange(new[] { v, v + 2, v + 3, v, v + 3, v + 1 }); }
                }
            }
            var tuft = kit.ToMesh(); tuft.SetUVs(0, uv); owned.Add(tuft);
            tufts = new Scatter { Mesh = tuft, Mats = new[] { Named("Blade") }, Reach = Look.GrassReach }; fields.Add(tufts);
            small.Add((Field("Flower", 30), real ? 9 : 14, 0.8f, 1.5f, true));
            if (real) { small.Add((Field("Fern", 38), 7, 0.7f, 1.4f, true)); small.Add((Field("Pebbles", 24), 4, 0.8f, 1.6f, false)); small.Add((Field("Twigs", 22), 3, 0.7f, 1.3f, false)); }
            if (sim.Level.Dna != null) { tufts.Eras = Era.From(Era.Beasts, Era.After); foreach (var f in small) f.field.Eras = tufts.Eras; }
        }

        /// <summary>Plants the cells near the camera: everything at once at first, then a few per frame.</summary>
        void Grow(Vector3 eye)
        {
            int budget = grown.Count == 0 ? 1000 : 2, ci = Mathf.FloorToInt(eye.x / Cell), cj = Mathf.FloorToInt(eye.z / Cell), n = Mathf.CeilToInt(Look.GrassReach / Cell);
            for (int ring = 0; ring <= n && budget > 0; ring++)
                for (int i = -ring; i <= ring && budget > 0; i++) for (int j = -ring; j <= ring && budget > 0; j++)
                    if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) == ring && grown.Add((ci + i, cj + j))) { Plant(ci + i, cj + j); budget--; }
        }
        static readonly float[] grass = { 1, 0.8f, 0.07f, 0.1f, 0.6f, 0.35f, 0.08f, 1.1f, 0.45f, 0.9f }, grass4 = { 1, 0.12f, 0.1f, 0.6f };
        void Plant(int ci, int cj)
        {
            float lush = sim.Level.FourD ? grass4[sim.Level.Theme] : grass[sim.Level.Dna.Biome] * (0.5f + 0.5f * sim.Level.Dna.Life);
            float x0 = ci * Cell, z0 = cj * Cell; if (new Vector2(x0, z0).magnitude > 118) return;
            var rnd = new System.Random(ci * 7919 + cj * 104729); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var land = sim.Level.Ground; float shore = sim.Level.HighWater + 0.28f; var cell = new Rect(x0, z0, Cell, Cell);
            under.Clear();
            foreach (var b in sim.Level.Boxes)
            {
                if (!b.Static || b.Kind == Kind.Decor || b.P.y - b.S.y / 2 > land.At(b.P.x, b.P.z) + 0.4f || b.S.x < 0.8f && b.S.z < 0.8f) continue;
                var r = new Rect(b.P.x - b.S.x / 2 - 0.08f, b.P.z - b.S.z / 2 - 0.08f, b.S.x + 0.16f, b.S.z + 0.16f); if (r.Overlaps(cell)) under.Add(r);
            }
            bool Free(float x, float z, float path)
            {
                float y = land.At(x, z); if (y < shore || land.Slope(x, z).sqrMagnitude > 0.8f) return false;
                foreach (var r in under) if (r.Contains(new Vector2(x, z))) return false;
                return sim.Level.Path(x, z) < path;
            }
            int count = (int)(Cell * Cell * (real ? 9 : 10) * lush);
            for (int i = 0; i < count; i++)
            {
                float x = x0 + R(0, Cell), z = z0 + R(0, Cell); if (!Free(x, z, R(0.1f, 0.7f))) continue;
                tufts.Add(land.On(x, z, -0.02f), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(0.7f, 1.4f) * (0.7f + 0.6f * Mathf.PerlinNoise(x * 0.3f + 60, z * 0.3f + 60)));
            }
            int kind = 0;
            foreach (var (field, tries, lo, hi, clump) in small)
            {
                kind += 37;
                for (int i = 0; i < tries * lush; i++)
                {
                    float x = x0 + R(0, Cell), z = z0 + R(0, Cell); if (clump && Mathf.PerlinNoise(x * 0.17f + kind + 90, z * 0.17f + 93) < 0.5f || !Free(x, z, 0.15f)) continue;
                    field.Add(land.On(x, z, -0.015f), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(lo, hi));
                }
            }
        }
    }
}
