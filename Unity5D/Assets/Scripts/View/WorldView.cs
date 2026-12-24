using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>Draws one simulation: the boxes, the props made in Blender, the 4D hero and its echoes.</summary>
    public class WorldView
    {
        class BoxView { public BoxDef Def; public GameObject Solid, Edges; public MeshRenderer EdgeRenderer; }

        static readonly Color Cyan = new Color(0.2f, 0.75f, 1), Pink = new Color(1, 0.45f, 0.7f), Gold = new Color(1, 0.65f, 0.1f), Red = new Color(1, 0.1f, 0.15f);
        readonly Simulation sim;
        readonly GameObject root = new GameObject("World");
        readonly List<BoxView> boxes = new List<BoxView>();
        readonly List<(GameObject go, Figure4D fig)> shards = new List<(GameObject, Figure4D)>();
        readonly List<(PlateDef def, Material glow)> plates = new List<(PlateDef, Material)>();
        readonly List<(NodeDef def, Transform tr, Material glow)> nodes = new List<(NodeDef, Transform, Material)>();
        readonly List<GameObject> echoes = new List<GameObject>(); readonly List<HeroRig> echoRigs = new List<HeroRig>(); readonly HeroRig rig;
        readonly Figure4D hero, echoBody;
        readonly Transform heroTr, shadowTr, portal; readonly bool real = Look.Realistic;
        readonly Material glass, glow, timelineEdge, otherEdge, heroGlow, shadowMat, portalGlow;
        readonly ParticleSystem dust;
        readonly List<Object> owned = new List<Object>();
        readonly Transform[] hands = new Transform[2]; readonly Figure4D[] hands4 = new Figure4D[2]; readonly Quaternion[] lag = { Quaternion.identity, Quaternion.identity }; readonly List<Renderer> own = new List<Renderer>(); bool eyes; float stride, reaching;
        float walk, swing; Vector3 lastPos; Quaternion facing = Quaternion.Euler(0, 90, 0);

        public static Color ColorOf(Timeline t) => Color.HSVToRGB(Mathf.Repeat(0.53f + (t.Id - 1) * 0.618f, 1), 0.75f, 0.95f);

        public WorldView(Simulation sim)
        {
            this.sim = sim;
            glass = Resources.Load<Material>("Materials/Glass"); glow = Resources.Load<Material>("Materials/Glow");
            timelineEdge = Glow(Cyan, 1); otherEdge = Glass(Color.white, 0.5f, 0.3f);
            var wall4 = Named("Wall4"); var pink = Glow(Pink, 1); var cyan = Glow(new Color(0.75f, 0.95f, 1), 1); var gold = Glow(new Color(1, 0.8f, 0.2f), 1); var red = Glow(Red, real ? 3.5f : 2); var haze = Glass(Red, 0.22f, 1);
            var wall = Glass(Cyan, 0.38f, 0.2f); var door = Glass(new Color(1, 0.5f, 0.15f), 0.75f, 0.15f);

            Material puddles = null;
            foreach (var d in sim.Level.Boxes)
            {
                var v = new BoxView { Def = d };
                bool ground = d.Kind == Kind.Floor;
                var body = new MeshKit(ground ? 3 : d.Kind == Kind.Laser ? 2 : 1); bool lift = d.Move != null;
                if (ground) body.Ground(d.S, real, lift); else if (d.Kind == Kind.Wall4) body.RoundBox(Vector3.zero, d.S, 0.08f, 0, 2); else if (d.Kind == Kind.Laser) body.Beams(d.S); else body.Box(Vector3.zero, d.S);
                v.Solid = ground ? Make("Ground", body.ToMesh(), Named("Base"), Named(lift ? "LiftA" : "TileA"), Named(lift ? "LiftB" : "TileB"))
                    : d.Kind == Kind.Laser ? Make("Laser", body.ToMesh(), haze, red) : Make("Box", body.ToMesh(), d.Door ? door : d.Kind == Kind.Wall ? wall : wall4);
                if (real && ground && !lift)
                {
                    var pool = new MeshKit(); pool.Quad(new Vector3(0, d.S.y / 2 + 0.012f, 0), d.S.x - 0.1f, d.S.z - 0.1f);
                    var water = Make("Puddles", pool.ToMesh(), puddles ??= Own(Look.Puddles())); water.transform.SetParent(v.Solid.transform, false); water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                // The realistic style has no drawn lines, except on what belongs to a timeline.
                if (real && ground && d.When == null) { }
                else if (d.Kind != Kind.Laser)
                {
                    var e = new MeshKit(); e.Outline(d.S, real ? 0.03f : 0.035f);
                    v.Edges = Make("Edges", e.ToMesh(), d.Kind == Kind.Floor ? timelineEdge : d.Door ? gold : d.Kind == Kind.Wall ? cyan : pink);
                    v.EdgeRenderer = v.Edges.GetComponent<MeshRenderer>();
                    v.EdgeRenderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                else foreach (int s in new[] { -1, 1 })
                {
                    var cap = Prop("Emitter", red, v.Solid.transform);
                    cap.localPosition = new Vector3(0, s * d.S.y / 2, 0); cap.localScale = new Vector3(d.S.x * 2, 0.6f, d.S.z + 0.2f);
                }
                boxes.Add(v);
            }

            if (real)
            {
                var screen = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(3, -1), new Vector3(-1, 3) }, triangles = new[] { 0, 1, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 5000) };
                Make("Sunbeams", screen, Own(Look.Shafts())).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            portalGlow = Glow(Cyan, 1);
            portal = Prop("Portal", portalGlow, root.transform); portal.position = sim.Level.Portal;
            foreach (var p in sim.Level.Plates) { var m = Glow(Gold, 2); Prop("Plate", m, root.transform).position = p.P; plates.Add((p, m)); }
            foreach (var n in sim.Level.Nodes) { var m = Glow(Color.white, 2); var t = Prop("Node", m, root.transform); t.position = n.P; nodes.Add((n, t, m)); }
            var shardMat = Glow(new Color(1, 0.8f, 0.15f), 1.3f); var shardBody = Named("Gold");
            foreach (var s in sim.Level.Shards)
            {
                var fig = Figure4D.Shard();
                var go = Make("Shard", fig.Slice, shardMat, shardBody); go.transform.position = s + Vector3.up * 1.15f;
                Prop("Cradle", shardMat, go.transform).position = s;
                shards.Add((go, fig));
            }

            heroGlow = Glow(Cyan, 1);
            var echoMat = Glass(new Color(0.85f, 1, 1), 0.5f, 0.3f); var echoGlow = Glow(new Color(0.4f, 1, 0.8f), 1);
            if (sim.Level.FourD)
            {
                hero = Figure4D.Hero(); echoBody = Figure4D.Hero(); echoBody.Update(0, 0, 0);
                heroTr = Make("Hero", hero.Slice, Named("Suit4"), heroGlow, Named("Visor"), Named("Skin4")).transform;
                shadowMat = Glass(Color.white, 0.12f, 1); shadowTr = Make("4D shadow", hero.Shadow, shadowMat).transform;
                shadowTr.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                for (int i = 0; i < Simulation.MaxEchoes; i++) echoes.Add(Make("Echo", echoBody.Slice, echoMat, echoGlow, echoMat, echoMat));
            }
            else
            {
                rig = new HeroRig((n, p) => Prop(n, heroGlow, p), root.transform);
                for (int i = 0; i < Simulation.MaxEchoes; i++) { var e = new HeroRig((n, p) => Prop(n, echoGlow, p, echoMat), root.transform); echoRigs.Add(e); echoes.Add(e.Root.gameObject); }
            }

            own.AddRange((rig != null ? rig.Root : heroTr).GetComponentsInChildren<Renderer>()); Hands();
            Scenery(); dust = Dust();
            lastPos = sim.Pos;
        }

        // ---------- building blocks ----------
        Material Own(Material m) { owned.Add(m); return m; }
        Material Glass(Color c, float alpha, float emit)
        { var m = Own(new Material(glass)); SetGlass(m, c, alpha, emit); return m; }
        static void SetGlass(Material m, Color c, float alpha, float emit) { m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha)); m.SetColor("_EmissionColor", c * emit * alpha); }
        Material Glow(Color c, float power) { var m = Own(new Material(glow)); m.SetColor("_BaseColor", c * power); return m; }

        GameObject Make(string name, Mesh mesh, params Material[] mats)
        {
            owned.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            return go;
        }

        readonly Dictionary<string, Material> named = new Dictionary<string, Material>();
        Material Named(string name)
        {
            if (!named.TryGetValue(name, out var m)) named[name] = m = Own(Look.Make(name));
            return m;
        }
        /// <summary>A Blender model, in this style's version if there is one. Its material names say which game material to use. The wrapper keeps the model's own import rotation.</summary>
        Transform Prop(string name, Material glowMat, Transform parent, Material all = null)
        {
            var holder = new GameObject(name).transform; holder.SetParent(parent, false);
            var go = Object.Instantiate(Resources.Load<GameObject>("Models/" + (real ? "Real_" : "Toy_") + name) ?? Resources.Load<GameObject>("Models/" + name), holder);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "Glow" ? glowMat : all != null ? all : Named(m.name)).ToArray();
            return holder;
        }

        /// <summary>Height of the landscape: lakes under the bridges, a meadow level with the course, and hills around it.</summary>
        float Height(float x, float z)
        {
            float shore = sim.Level.ToWater(x, z), d = Mathf.Min(shore, sim.Level.ToCourse(x, z));
            float meadow = -0.06f + Mathf.SmoothStep(0, 1, (d - 4) / 8) * 0.8f * Mathf.PerlinNoise(x * 0.13f + 50, z * 0.13f + 50)
                + Mathf.SmoothStep(0, 1, (d - 10) / 45) * (3 + 13 * Mathf.PerlinNoise(x * 0.035f + 90, z * 0.035f + 90));
            return Mathf.Lerp(-2.6f, meadow, Mathf.SmoothStep(0, 1, (shore - Level.Shore + 1) / 1));
        }

        /// <summary>One continuous world around the course.</summary>
        void Scenery()
        {
            var level = sim.Level; var rnd = new System.Random(level.Name.Length * 7 + level.Boxes.Length);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var area = new Bounds(level.Spawn, Vector3.zero);
            foreach (var b in level.Boxes) if (b.Kind == Kind.Floor) area.Encapsulate(new Bounds(b.P, b.S));
            Vector3 lo = area.min, hi = area.max;

            // Fine grid near the course, wider steps further away.
            List<float> Lines(float a, float b)
            {
                var l = new List<float>(); for (float v = a - 8; v <= b + 8; v++) l.Add(v);
                for (float step = 1.5f, v = 0; v < 130; step = Mathf.Min(8, step * 1.25f)) { v += step; l.Insert(0, a - 8 - v); l.Add(b + 8 + v); }
                l.Sort(); return l;
            }
            var xs = Lines(Mathf.Floor(lo.x), Mathf.Ceil(hi.x)); var zs = Lines(Mathf.Floor(lo.z), Mathf.Ceil(hi.z));
            var p = new Vector3[xs.Count, zs.Count];
            for (int i = 0; i < xs.Count; i++) for (int j = 0; j < zs.Count; j++) p[i, j] = new Vector3(xs[i], Height(xs[i], zs[j]), zs[j]);
            var land = new MeshKit();
            for (int i = 0; i < xs.Count; i++) for (int j = 0; j < zs.Count; j++)
            {
                Vector3 dx = p[Mathf.Min(i + 1, xs.Count - 1), j] - p[Mathf.Max(i - 1, 0), j], dz = p[i, Mathf.Min(j + 1, zs.Count - 1)] - p[i, Mathf.Max(j - 1, 0)];
                land.V.Add(p[i, j]); land.N.Add(Vector3.Cross(dz, dx).normalized);
                if (i + 1 < xs.Count && j + 1 < zs.Count) { int k = i * zs.Count + j, q = k + zs.Count; land.Sub[0].AddRange(new[] { k, k + 1, q + 1, k, q + 1, q }); }
            }
            Make("Land", land.ToMesh(), Own(Look.Land()));
            var lake = new MeshKit(); lake.Box(new Vector3(area.center.x, -0.75f, area.center.z), new Vector3(area.size.x + 40, 0.02f, area.size.z + 40));
            Make("Water", lake.ToMesh(), Own(Look.Water())).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // A flower border (fun style) or a dry stone wall (realistic) where the course meets the meadow.
            var border = Field("Border", 45, true);
            foreach (var b in level.Boxes)
            {
                if (b.Kind != Kind.Floor || b.Move != null || b.When != null || b.P.y > 0) continue;
                Vector3 e = b.S / 2;
                void Edge(float x, float z, float turn) { if (level.IsLand(x, z)) border.Add(new Vector3(x, -0.06f, z), Quaternion.Euler(0, turn + (rnd.Next(2) * 180), 0), new Vector3(1, R(0.85f, 1.15f), 1)); }
                foreach (int s in new[] { -1, 1 })
                {
                    for (float v = -e.x + 0.5f; v < e.x; v++) Edge(b.P.x + v, b.P.z + s * (e.z + 0.4f), 0);
                    for (float v = -e.z + 0.5f; v < e.z; v++) Edge(b.P.x + s * (e.x + 0.4f), b.P.z + v, 90);
                }
            }
            Grass(lo, hi, R);
            // Small things in the grass, thicker near the course.
            void Strew(string kind, int count, float reach, float from, float to, float small, float big, bool clump)
            {
                var f = Field(kind, reach, false);
                for (int i = 0, tries = 0; i < count && tries < count * 12; tries++)
                {
                    float x = R(lo.x - to, hi.x + to), z = R(lo.z - to, hi.z + to), c = level.ToCourse(x, z); if (c < from || c > to || level.ToWater(x, z) < Level.Shore + 0.8f) continue;
                    if (clump && Mathf.PerlinNoise(x * 0.17f + count, z * 0.17f + 3) < 0.55f) continue;
                    f.Add(new Vector3(x, Height(x, z) - 0.015f, z), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(small, big)); i++;
                }
            }
            Strew("Flower", real ? 260 : 420, 30, 1.2f, 16, 0.8f, 1.5f, true);
            if (real) { Strew("Fern", 220, 38, 1.5f, 26, 0.7f, 1.4f, true); Strew("Pebbles", 260, 24, 1, 14, 0.8f, 1.6f, false); Strew("Twigs", 160, 22, 1, 16, 0.7f, 1.3f, false); }
            // Woods on the far hills, in simple models.
            foreach (var kind in new[] { "Tree1_Low", "Tree2_Low", "Tree3_Low" })
            {
                var f = Field(kind, 150, false, 24);
                for (int i = 0; i < (kind[4] == '3' ? 40 : 110); i++)
                {
                    float x = R(lo.x - 115, hi.x + 125), z = R(lo.z - 115, hi.z + 115); if (Mathf.Min(level.ToWater(x, z), level.ToCourse(x, z)) < 52) continue;
                    f.Add(new Vector3(x, Height(x, z) - 0.1f, z), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(1.4f, 2.6f));
                }
            }

            // Woods, cottages, rocks and flowers on the land.
            string[] kinds = { "Tree1", "Tree2", "Tree1", "Bush", "Tree2", "Tree3", "Rock" };
            var homes = new List<Vector2>();
            for (int i = 0, tries = 0; i < 150 && tries < 1500; tries++)
            {
                float x = R(lo.x - 55, hi.x + 65), z = R(lo.z - 55, hi.z + 55), d = Mathf.Min(level.ToWater(x, z), level.ToCourse(x, z));
                bool house = i < 7; string kind = house ? "House" : kinds[i % kinds.Length]; bool small = kind == "Bush" || kind == "Rock";
                if (d < (house ? 13 : small ? Level.Shore + 1.5f : 9) || d > (house ? 32 : small ? 20 : 60) || homes.Any(h => (h - new Vector2(x, z)).magnitude < (house ? 12 : 6))) continue;
                if (house) homes.Add(new Vector2(x, z));
                var t = house || small ? Prop(kind, timelineEdge, root.transform) : Tree(kind); if (house) Prop(real ? "Ivy" : "HouseFlowers", timelineEdge, t);
                t.position = new Vector3(x, Height(x, z) - (house ? 0.3f : 0.05f), z);
                t.localScale = Vector3.one * (house ? R(1.3f, 1.8f) : small ? R(1, 1.8f) : R(1.1f, 2.2f)); t.rotation = Quaternion.Euler(0, R(0, 360), 0); i++;
            }
            for (int i = 0; i < 22; i++)
            {
                bool cube = level.FourD && i % 5 == 4; if (real && !cube) continue; float side = i % 2 == 0 ? 1 : -1;
                var t = Prop(cube ? "Hypercube" : "Cloud", timelineEdge, root.transform);
                t.position = new Vector3(R(lo.x - 40, hi.x + 70), R(20, 38), cube ? side * R(20, 45) : side * R(5, 90));
                t.localScale = Vector3.one * R(1.2f, cube ? 1.8f : 3.2f); t.rotation = Quaternion.Euler(0, R(0, 360), cube ? R(0, 60) : 0);
            }
        }

        /// <summary>A tree with a simple version for far away.</summary>
        Transform Tree(string kind)
        {
            var t = Prop(kind, timelineEdge, root.transform); var near = t.GetComponentsInChildren<Renderer>(); var far = Prop(kind + "_Low", timelineEdge, t).GetComponentsInChildren<Renderer>();
            var group = t.gameObject.AddComponent<LODGroup>(); group.SetLODs(new[] { new LOD(0.2f, near), new LOD(0.005f, far) }); group.RecalculateBounds();
            // The light copy casts the shadow for the detailed one: nobody sees the difference on the ground, and it is much faster.
            foreach (var r in near) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var r in far) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var r in Prop(kind + "_Low", timelineEdge, t).GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return t;
        }

        // ---------- fields: thousands of copies of one mesh, drawn in groups by position ----------
        class Scatter
        {
            public Mesh Mesh; public Material[] Mats; public Matrix4x4 Model = Matrix4x4.identity; public float Reach, Cell; public bool Shadows;
            readonly Dictionary<(int, int), List<Matrix4x4>> cells = new Dictionary<(int, int), List<Matrix4x4>>(); readonly List<(Matrix4x4[] at, Bounds area)> groups = new List<(Matrix4x4[], Bounds)>();
            public void Add(Vector3 p, Quaternion turn, Vector3 size)
            {
                var key = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<Matrix4x4>();
                l.Add(Matrix4x4.TRS(p, turn, size) * Model);
            }
            public void Draw(Vector3 eye)
            {
                if (cells.Count > 0) { foreach (var l in cells.Values) for (int i = 0; i < l.Count; i += 1000) Group(l.GetRange(i, Mathf.Min(1000, l.Count - i)).ToArray()); cells.Clear(); }
                foreach (var (at, area) in groups)
                    if (area.SqrDistance(eye) < Reach * Reach)
                        for (int s = 0; s < Mats.Length; s++) Graphics.RenderMeshInstanced(new RenderParams(Mats[s]) { worldBounds = area, receiveShadows = true, shadowCastingMode = Shadows && area.SqrDistance(eye) < 100 ? ShadowCastingMode.On : ShadowCastingMode.Off }, Mesh, s, at);
            }
            void Group(Matrix4x4[] at)
            {
                var area = new Bounds(at[0].GetPosition(), Vector3.zero); foreach (var m in at) area.Encapsulate(m.GetPosition());
                area.Expand(Cell > 20 ? 24 : 2.5f); groups.Add((at, area));
            }
        }
        readonly List<Scatter> fields = new List<Scatter>();
        void DrawFields(Vector3 eye) { foreach (var f in fields) f.Draw(eye); }
        /// <summary>Many copies of a Blender model.</summary>
        Scatter Field(string name, float reach, bool shadows, float cell = 9)
        {
            var go = Resources.Load<GameObject>("Models/" + (real ? "Real_" : "Toy_") + name); var filter = go.GetComponentInChildren<MeshFilter>();
            var f = new Scatter { Mesh = filter.sharedMesh, Mats = filter.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Named(m.name)).ToArray(), Model = filter.transform.localToWorldMatrix, Reach = reach, Cell = cell, Shadows = shadows };
            fields.Add(f); return f;
        }

        void Grass(Vector3 lo, Vector3 hi, System.Func<float, float, float> R)
        {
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
            var f = new Scatter { Mesh = tuft, Mats = new[] { Named("Blade") }, Reach = Look.GrassReach, Cell = 9 }; fields.Add(f); const float reach = 13;
            float area = (hi.x - lo.x + 2 * reach) * (hi.z - lo.z + 2 * reach); int count = Mathf.Min(42000, (int)(area * 11));
            for (int i = 0; i < count; i++)
            {
                float x = R(lo.x - reach, hi.x + reach), z = R(lo.z - reach, hi.z + reach);
                if (!sim.Level.IsLand(x, z) || sim.Level.ToCourse(x, z) < 0.5f || sim.Level.ToWater(x, z) < Level.Shore + 0.6f) continue;
                f.Add(new Vector3(x, Height(x, z) - 0.02f, z), Quaternion.Euler(0, R(0, 360), 0), Vector3.one * R(0.7f, 1.4f) * (0.7f + 0.6f * Mathf.PerlinNoise(x * 0.3f, z * 0.3f)));
            }
        }

        ParticleSystem Dust()
        {
            var go = new GameObject("Dust"); go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.startLifetime = 8; main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(0.01f, real ? 0.022f : 0.035f); main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true; main.loop = true;
            var em = ps.emission; em.rateOverTime = 25;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36, 12, 26);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(0.5f, 1.6f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.2f, 1), new Keyframe(1, 0)));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = timelineEdge;
            ps.Play(); return ps;
        }

        // ---------- every frame ----------
        public void Refresh(float dt, Transform cam, bool first)
        {
            var eye = cam.position; DrawFields(eye); Eyes(dt, cam, first);
            // Things that would block the whole view when the camera is inside them.
            portal.gameObject.SetActive((eye - portal.position - Vector3.up * 1.5f).magnitude > (first ? 0.9f : 2.6f));
            var color = ColorOf(sim.Current); var state = sim.State();
            timelineEdge.SetColor("_BaseColor", color); heroGlow.SetColor("_BaseColor", color * 1.15f);

            Color ghost = default;
            foreach (var v in boxes)
            {
                var b = Simulation.BoxAt(v.Def, state);
                v.Solid.SetActive(b.On); v.Solid.transform.position = b.P;
                if (v.Edges == null) continue;
                // Things that exist only in other timelines are drawn as a faint outline.
                Timeline other = b.On ? null : sim.Timelines.FirstOrDefault(t => t != sim.Current && t.Choices.Count > 0 && Simulation.BoxAt(v.Def, sim.State(t, sim.T)).On);
                bool isGhost = other != null && !v.Def.Door && v.Def.Kind == Kind.Floor;
                v.Edges.SetActive(b.On || isGhost); v.Edges.transform.position = b.P;
                if (isGhost) ghost = ColorOf(other);
                if (v.Def.When != null && v.Def.Kind == Kind.Floor) v.EdgeRenderer.sharedMaterial = isGhost ? otherEdge : timelineEdge;
            }
            if (ghost != default) SetGlass(otherEdge, ghost, 0.55f, 0.5f);

            for (int i = 0; i < shards.Count; i++)
            {
                var (go, fig) = shards[i]; bool here = !sim.Shards.Contains(i); go.SetActive(here);
                if (!here) continue;
                // In the special mode the shard turns in 4D and its slice changes shape; in the regular game it is a solid 3D gem.
                if (sim.Level.FourD) fig.Update(sim.T * 1.3f + i, sim.T * 0.9f + 0.4f, 0.16f * Mathf.Sin(sim.T * 1.7f));
                else { fig.Update(0, 0, 0); go.transform.rotation = Quaternion.Euler(0, sim.T * 80, 0); }
            }
            foreach (var (def, m) in plates) m.SetColor("_BaseColor", sim.PlateDown(def.Id) ? new Color(0.3f, 1, 0.45f) * 1.6f : Gold);
            foreach (var (def, tr, m) in nodes)
            {
                tr.gameObject.SetActive((eye - tr.position - Vector3.up).magnitude > (first ? 0.6f : 1.4f));
                bool decided = sim.Current.Choices.ContainsKey(def.Id);
                m.SetColor("_BaseColor", decided ? color * 0.8f : Color.white * 1.5f);
                tr.rotation = Quaternion.Euler(0, sim.T * 50, 0);
            }
            portalGlow.SetColor("_BaseColor", sim.Shards.Count == shards.Count ? new Color(0.35f, 1, 0.5f) * 1.8f : new Color(0.7f, 0.72f, 0.8f));

            RefreshHero(dt, color); RefreshEchoes(dt);
            dust.transform.position = sim.Pos + Vector3.up * 2;
            var main = dust.main; main.simulationSpeed = Mathf.Abs(sim.Rate);
        }

        // ---------- first person: our own hands; the body only keeps its shadow ----------
        void Hands()
        {
            for (int i = 0; i < 2; i++)
            {
                if (hero != null) { hands4[i] = Figure4D.Hand(i * 2 - 1); hands[i] = Make("Hand", hands4[i].Slice, Named("Suit4"), heroGlow, Named("Visor"), Named("Skin4")).transform; }
                else { hands[i] = Prop("Hand", heroGlow, root.transform); if (i == 0) hands[i].localScale = new Vector3(-1, 1, 1); }
                foreach (var r in hands[i].GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                hands[i].gameObject.SetActive(false);
            }
        }
        public void ReachOut() => reaching = 1;
        void Eyes(float dt, Transform cam, bool first)
        {
            if (first != eyes)
            {
                eyes = first; foreach (var r in own) r.shadowCastingMode = first ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                if (shadowTr != null) shadowTr.gameObject.SetActive(!first); foreach (var h in hands) h.gameObject.SetActive(first);
            }
            if (!first) return;
            float speed = new Vector2(sim.Vel.x, sim.Vel.z).magnitude, go = sim.Grounded ? Mathf.Clamp01(speed / 5) : 0; stride += speed * dt * 1.7f; reaching = Mathf.MoveTowards(reaching, 0, dt * 1.6f);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; float a = Mathf.Sin(stride) * s * go, grab = i == 1 ? Mathf.Sin(reaching * Mathf.PI) : 0, air = sim.Grounded ? 0 : 0.03f;
                lag[i] = Quaternion.Slerp(lag[i], cam.rotation, 1 - Mathf.Exp(-22 * dt));      // the hands follow the look a little late
                // Drawn at half size and half distance, so they do not go into walls.
                var at = new Vector3(s * (0.155f - 0.03f * grab), -0.15f + air + 0.012f * Mathf.Abs(a) + 0.04f * grab, 0.2f + 0.035f * a + 0.16f * grab);
                hands[i].SetPositionAndRotation(cam.position + lag[i] * at, lag[i] * Quaternion.Euler(-14 - 6 * a, -s * 13, -s * 12));
                hands[i].localScale = new Vector3(hero == null && i == 0 ? -0.5f : 0.5f, 0.5f, 0.5f);
                hands4[i]?.Update(sim.Xw, sim.Yw, sim.W + 0.12f * grab);
            }
        }

        void RefreshHero(float dt, Color color)
        {
            var move = sim.Pos - lastPos; lastPos = sim.Pos;
            var flat = new Vector3(sim.Vel.x, 0, sim.Vel.z);
            if (eyes) facing = Quaternion.Euler(0, lag[0].eulerAngles.y, 0);
            else if (flat.magnitude > 0.5f && !sim.Won) facing = Quaternion.Slerp(facing, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-14 * dt));
            if (rig != null) { rig.Pose(sim.Pos, facing, sim.Grounded, dt); return; }
            walk += new Vector2(move.x, move.z).magnitude * 2.6f;
            float target = !sim.Grounded ? 0.5f : flat.magnitude > 0.5f && !sim.Won ? Mathf.Sin(walk) * 0.75f : 0;
            swing = Mathf.Lerp(swing, target, 1 - Mathf.Exp(-20 * dt));
            hero.Update(sim.Xw, sim.Yw, sim.W, swing, true);
            heroTr.SetPositionAndRotation(sim.Pos + Vector3.up * sim.Height / 2, facing);
            shadowTr.SetPositionAndRotation(heroTr.position, facing);
            SetGlass(shadowMat, color, Mathf.Lerp(0.3f, 0.8f, sim.W + 0.3f * Mathf.Sin(2 * Mathf.Max(sim.Xw, sim.Yw))), 1);
        }

        void RefreshEchoes(float dt)
        {
            for (int i = 0; i < echoes.Count; i++)
            {
                Vector3 p = default;
                bool on = i < sim.Current.Echoes.Count && sim.Current.Echoes[i].TryAt(sim.T, out p) && (p - sim.Pos).magnitude > 0.7f;
                echoes[i].SetActive(on);
                if (!on) continue;
                var tr = echoes[i].transform; var to = rig != null ? p : p + Vector3.up * 0.9f; var d = to - tr.position; d.y = 0;
                if (d.magnitude > 0.02f && d.magnitude < 2) tr.rotation = Quaternion.LookRotation(d);
                if (rig != null) echoRigs[i].Pose(to, tr.rotation, true, dt); else tr.position = to;
            }
        }

        public void Destroy() { Object.Destroy(root); foreach (var o in owned) Object.Destroy(o); if (hero != null) { Object.Destroy(hero.Shadow); Object.Destroy(echoBody.Shadow); foreach (var h in hands4) Object.Destroy(h.Shadow); } }
    }
}
