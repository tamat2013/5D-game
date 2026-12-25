using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>The parts of the open world that are different from universe to universe: they show the state of the land (Snap), also the states between two universes.</summary>
    public sealed partial class WorldView
    {
        readonly Dictionary<(Lot, int), Transform> lots = new Dictionary<(Lot, int), Transform>(); readonly List<(Transform tr, Lot lot, float size)> sprouts = new List<(Transform, Lot, float)>();
        readonly List<Transform> planted = new List<Transform>(), dots = new List<Transform>(); readonly List<Transform> fruits = new List<Transform>();
        Transform stone, pillar, seed; float treeTall; Mesh river; Vector3[] flow; Vector2 level5 = Vector2.one * 99; int extras; Material ghost;

        /// <summary>The parent of everything that rises and sinks with this lot.</summary>
        Transform Home(Lot lot, int eras)
        {
            if (lot == null) return AgeRoot(eras); if (lots.TryGetValue((lot, eras), out var t)) return t;
            t = new GameObject("Lot").transform; t.SetParent(root.transform, false); return lots[(lot, eras)] = t;
        }
        void RefreshLots()
        {
            foreach (var ((lot, eras), t) in lots) { bool on = (eras & age) != 0 && lot.Now > 0.02f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (on) t.localPosition = lot.Drop; }
            foreach (var (t, lot, size) in sprouts) { bool on = lot.Now > 0.02f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (on) t.localScale = Vector3.one * (size * lot.Now); }
        }

        // ---------- the river ----------
        const float RiverHalf = 13;
        void BuildRiver()
        {
            const int step = 2, n = 2 * Ground.Half / step + 1; var kit = new MeshKit(); var index = new Dictionary<int, int>(); bool Wet(int i, int j) => Levels.River(i * step - Ground.Half, j * step - Ground.Half) < RiverHalf;
            int At(int i, int j) { if (index.TryGetValue(i * n + j, out int v)) return v; index[i * n + j] = v = kit.V.Count; kit.V.Add(new Vector3(i * step - Ground.Half, 0, j * step - Ground.Half)); kit.N.Add(Vector3.up); return v; }
            for (int i = 0; i + 1 < n; i++) for (int j = 0; j + 1 < n; j++) if (Wet(i, j) || Wet(i + 1, j + 1)) { int a = At(i, j), b = At(i, j + 1), c = At(i + 1, j + 1), d = At(i + 1, j); kit.Sub[0].AddRange(new[] { a, b, c, a, c, d }); }
            flow = kit.V.ToArray(); river = kit.ToMesh(); river.MarkDynamic(); river.bounds = new Bounds(Vector3.zero, Vector3.one * 300); Make("River", river, waterMat = Own(Look.Water())).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        void RefreshRiver()
        {
            if (river == null) return; waterMat.SetFloat("_Ice", sim.Ice); var now = new Vector2(sim.S.WaterW, sim.S.WaterE); if ((now - level5).sqrMagnitude < 1e-7f) return; level5 = now;
            for (int i = 0; i < flow.Length; i++) flow[i].y = sim.WaterAt(flow[i].x, flow[i].z); river.vertices = flow; river.bounds = new Bounds(Vector3.zero, Vector3.one * 300);
        }

        // ---------- the stone, the pillar and the trees ----------
        static Bounds Extent(Transform t) { var all = t.GetComponentsInChildren<Renderer>(); var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); return b; }
        Transform Ball(string name, Material m, float r, Transform parent) { var kit = new MeshKit(); kit.RoundBox(Vector3.zero, Vector3.one * 2 * r, r, 0, 5); var t = Make(name, kit.ToMesh(), m).transform; t.SetParent(parent, false); t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return t; }
        /// <summary>A round stone that can really roll: a ball with bumps and a few flat faces.</summary>
        static Mesh Boulder(float r)
        {
            var kit = new MeshKit(); kit.RoundBox(Vector3.zero, Vector3.one * 2 * r, r, 0, 12); var mesh = kit.ToMesh(); var v = mesh.vertices; var faces = new Vector3[14]; for (int i = 0; i < faces.Length; i++) { float y = 1 - 2 * (i + 0.5f) / faces.Length, a = i * 2.4f + 0.5f * Mathf.Sin(i * 5); faces[i] = new Vector3(Mathf.Sqrt(1 - y * y) * Mathf.Cos(a), y, Mathf.Sqrt(1 - y * y) * Mathf.Sin(a)); }
            for (int i = 0; i < v.Length; i++) { var d = v[i].normalized; float k = 1.02f + 0.05f * (Mathf.PerlinNoise(d.x * 1.7f + 5, d.y * 1.7f + d.z * 1.1f + 9) - 0.5f) + 0.018f * Mathf.Sin(d.x * 9 + d.y * 7) * Mathf.Sin(d.z * 8 - d.y * 5); for (int n = 0; n < faces.Length; n++) k = Mathf.Min(k, Mathf.Lerp(k, (0.9f + 0.05f * (n % 3)) / Mathf.Max(0.3f, Vector3.Dot(d, faces[n])), 0.85f)); v[i] = d * r * k; }
            mesh.vertices = v; mesh.RecalculateNormals(); var up = mesh.normals; var sum = new Dictionary<Vector3Int, Vector3>(); Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 200);
            for (int i = 0; i < v.Length; i++) { sum.TryGetValue(Key(v[i]), out var was); sum[Key(v[i])] = was + up[i]; } for (int i = 0; i < v.Length; i++) up[i] = sum[Key(v[i])].normalized; mesh.normals = up; mesh.RecalculateBounds(); return mesh;
        }
        void BuildNature()
        {
            if (sim.Verses == null) return; ghost = Glass(Color.white, 0.4f, 1.3f);
            stone = Make("Boulder", Boulder(Levels.StoneR), Named(Load("Rock").GetComponentInChildren<MeshRenderer>().sharedMaterial.name)).transform;
            var kit = new MeshKit(); const float h = Levels.PillarH; kit.RoundBox(new Vector3(0, 0.35f, 0), new Vector3(2.5f, 0.7f, 2.5f), 0.08f); kit.RoundBox(new Vector3(0, h / 2, 0), new Vector3(1.9f, h - 1, 1.9f), 0.32f, 0, 4); kit.RoundBox(new Vector3(0, h - 0.35f, 0), new Vector3(2.4f, 0.7f, 2.4f), 0.08f);
            for (int i = 1; i < 6; i++) kit.RoundBox(new Vector3(0, i * h / 6, 0), new Vector3(2.02f, 0.22f, 2.02f), 0.06f);
            pillar = Make("Pillar", kit.ToMesh(), Named("Marble")).transform;
            seed = new GameObject("Seed").transform; seed.SetParent(root.transform, false); var glowing = Glow(new Color(0.75f, 1, 0.3f), 1.5f); Ball("Seed", glowing, 0.045f, seed); own.AddRange(seed.GetComponentsInChildren<Renderer>());
            var foot = sim.Level.Ground.On(sim.Level.Mother.x, sim.Level.Mother.y); for (int i = 0; i < 7; i++) { float a = i * 0.9f; var f = Ball("Seed", glowing, 0.12f, root.transform); f.position = foot + new Vector3(2.1f * Mathf.Cos(a), 2 + 0.28f * (i % 4), 2.1f * Mathf.Sin(a)); fruits.Add(f); }
            for (int i = 0; i < 12; i++) dots.Add(Ball("Path", ghost, 0.16f, root.transform));
        }
        void RefreshNature(Transform cam, bool first)
        {
            if (sim.Verses == null) return; RefreshRiver(); var s = sim.S; var g = sim.Level.Ground; float now = Time.time;
            var extra = sim.Level.Extra; for (; extras < extra.Count; extras++) { var d = extra[extras]; if (d.Skin == null) continue; var t = new GameObject("Step").transform; t.SetParent(root.transform, false); var k = new Kits(); Draw(k, d, Vector3.zero); k.Build(this, d.Skin, t); movers.Add((d, t)); }

            // Its rotation follows from the way it has gone, so it also rolls back.
            stone.position = sim.StoneAt; stone.rotation = Quaternion.AngleAxis(-s.Stone * 16.5f / Levels.StoneR * Mathf.Rad2Deg, Vector3.forward);
            var p = sim.Level.Pillar; float down = Mathf.Clamp01(Mathf.Abs(s.FallX) + Mathf.Abs(s.FallZ)), y = g.At(p.x, p.y); int dir = Mathf.Abs(s.FallX) > Mathf.Abs(s.FallZ) ? s.FallX > 0 ? 1 : 3 : s.FallZ > 0 ? 0 : 2;
            pillar.position = new Vector3(p.x, down > 0 ? Mathf.Lerp(y, Levels.Rest(g, p, dir) - 1, down) : y, p.y); pillar.rotation = Quaternion.Euler(90 * s.FallZ, 0, -90 * s.FallX);

            for (int i = 0; i < sim.Spots.Count; i++)
            {
                if (i == planted.Count) { var t = Tree("Tree2", root.transform); if (treeTall == 0) treeTall = Extent(t).size.y; t.position = g.On(sim.Spots[i].x, sim.Spots[i].y, -0.1f); t.rotation = Quaternion.Euler(0, i * 77, 0); planted.Add(t); }
                float tall = i < s.Trees.Length ? s.Trees[i] : 0; planted[i].gameObject.SetActive(tall > 0.15f); if (tall > 0.15f) planted[i].localScale = Vector3.one * ((tall + 1.5f * tall / Snap.High) / treeTall);
            }

            foreach (var f in fruits) f.gameObject.SetActive(!sim.Seed); seed.gameObject.SetActive(sim.Seed);
            if (first) seed.SetPositionAndRotation(cam.position + lag[1] * new Vector3(0.165f, -0.085f, 0.36f), lag[1]); else seed.position = sim.Pos + facing * new Vector3(0.3f, 0.86f, 0.32f);

            // A dotted line shows what will happen before it is done.
            var act = sim.Can(out var deed); for (int i = 0; i < dots.Count; i++)
            {
                bool on = act == Act.Push || act == Act.Topple; dots[i].gameObject.SetActive(on); if (!on) continue; float k = (i + Mathf.Repeat(now * 1.5f, 1)) / dots.Count;
                if (act == Act.Push) dots[i].position = Levels.Boulder(sim.Level, deed.Dir * k) + Vector3.up * 0.4f;
                else { float a = k * Mathf.PI / 2; var way = deed.Dir == 0 ? Vector3.forward : deed.Dir == 1 ? Vector3.right : deed.Dir == 2 ? Vector3.back : Vector3.left; dots[i].position = new Vector3(p.x, y, p.y) + way * (Mathf.Sin(a) * Levels.PillarH) + Vector3.up * (Mathf.Cos(a) * Levels.PillarH + 0.5f); }
                dots[i].localScale = Vector3.one * (1.2f - 0.5f * k);
            }
        }
    }
}
