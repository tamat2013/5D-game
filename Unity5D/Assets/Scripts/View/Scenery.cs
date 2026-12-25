using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>Builds the world once: land, water, buildings, trees.</summary>
    public partial class WorldView
    {
        // ---------- land ----------
        void BuildLand()
        {
            var level = sim.Level; var g = level.Ground; var mat = landMat = Own(Look.Land()); const int part = 56;
            Vector3 Normal(int x, int z) { float H(int a, int b) => g[Mathf.Clamp(a, -Ground.Half, Ground.Half), Mathf.Clamp(b, -Ground.Half, Ground.Half)]; return new Vector3(H(x - 1, z) - H(x + 1, z), 2, H(x, z - 1) - H(x, z + 1)).normalized; }
            for (int px = -Ground.Half; px < Ground.Half; px += part) for (int pz = -Ground.Half; pz < Ground.Half; pz += part)
            {
                var kit = new MeshKit(); var uv = new List<Vector2>(); int n = part + 1;
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                {
                    int x = px + i, z = pz + j; kit.V.Add(new Vector3(x, g[x, z], z)); kit.N.Add(Normal(x, z)); uv.Add(new Vector2(level.Path(x, z), 0));
                    if (i < part && j < part) { int k = i * n + j, q = k + n; kit.Sub[0].AddRange(new[] { k, k + 1, q + 1, k, q + 1, q }); }
                }
                var m = kit.ToMesh(); m.SetUVs(0, uv); Make("Land", m, mat).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // The mountains behind the grid, in big steps. The inner row goes under the fine land, so there is no crack.
            const int step = 4, far = 200; int lines = 2 * far / step + 1; var ring = new MeshKit();
            for (int i = 0; i < lines; i++) for (int j = 0; j < lines; j++)
            {
                int x = -far + i * step, z = -far + j * step; bool inside = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < Ground.Half; float y = g.Shape(x, z);
                ring.V.Add(new Vector3(x, inside ? y - 3 : y, z)); ring.N.Add(new Vector3(g.Shape(x - 2, z) - g.Shape(x + 2, z), 4, g.Shape(x, z - 2) - g.Shape(x, z + 2)).normalized);
                if (i + 1 < lines && j + 1 < lines && Mathf.Max(Mathf.Abs(x + step / 2), Mathf.Abs(z + step / 2)) > Ground.Half - step) { int k = i * lines + j, q = k + lines; ring.Sub[0].AddRange(new[] { k, k + 1, q + 1, k, q + 1, q }); }
            }
            Make("Mountains", ring.ToMesh(), mat).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            if (!level.FourD) BuildRiver();
            else if (level.HighWater > -40)
            {
                var sea = new MeshKit(); sea.Quad(Vector3.zero, 2 * far, 2 * far); water = Make("Water", sea.ToMesh(), waterMat = Own(Look.Water())).transform; water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (real)
            {
                var screen = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(3, -1), new Vector3(-1, 3) }, triangles = new[] { 0, 1, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 5000) };
                Make("Sunbeams", screen, Own(Look.Shafts())).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------- everything made of boxes ----------
        /// <summary>One mesh per material, so a whole village is only a few draw calls.</summary>
        class Kits
        {
            readonly Dictionary<string, MeshKit> kits = new Dictionary<string, MeshKit>();
            public MeshKit this[string mat] { get { if (!kits.TryGetValue(mat, out var k)) kits[mat] = k = new MeshKit(mat.Split('+').Length); return k; } }
            public void Build(WorldView v, string name, Transform parent) { foreach (var (mat, kit) in kits) v.Make(name, kit.ToMesh(), mat.Split('+').Select(m => m == "Pink" ? v.pink : m == "Neon" ? v.neon : m == "Ember" ? v.ember : v.Named(m)).ToArray()).transform.SetParent(parent, false); }
        }
        Material pink;

        void BuildBoxes()
        {
            pink = Glow(new Color(1, 0.45f, 0.75f), 1.1f); var still = new Dictionary<(int, int, int), Kits>(); var rising = new Dictionary<(Lot, int), Kits>();
            foreach (var d in sim.Level.Boxes)
            {
                if (d.Skin == null) continue;
                if (d.Lot != null) { if (!rising.TryGetValue((d.Lot, d.Eras), out var k)) rising[(d.Lot, d.Eras)] = k = new Kits(); Draw(k, d, d.P); continue; }
                if (d.Static) { var key = (Mathf.FloorToInt(d.P.x / 40), Mathf.FloorToInt(d.P.z / 40), d.Eras); if (!still.TryGetValue(key, out var k)) still[key] = k = new Kits(); Draw(k, d, d.P); }
                if (d.Move != null) { var t = new GameObject("Moving").transform; t.SetParent(AgeRoot(d.Eras), false); var k = new Kits(); Draw(k, d, Vector3.zero); k.Build(this, d.Skin, t); movers.Add((d, t)); }
            }
            foreach (var (key, k) in still) k.Build(this, "Building", AgeRoot(key.Item3));
            foreach (var (key, k) in rising) k.Build(this, "Building", Home(key.Item1, key.Item2));
            foreach (var same in sim.Level.Boxes.Where(b => b.When != null && b.Skin != null).GroupBy(b => (b.When, b.Eras)))
            {
                var t = new GameObject("Choice").transform; t.SetParent(root.transform, false); var k = new Kits(); foreach (var d in same) Draw(k, d, d.P);
                k.Build(this, "Choice", t); groups.Add(new Group { When = same.Key.When, Eras = same.Key.Eras, Solid = t });
            }
        }

        void Draw(Kits k, BoxDef d, Vector3 c)
        {
            var s = d.S; string boards = real ? "Planks" : "LiftA+LiftB", wood = "Wood", stone = real ? "Paving" : "Stone";
            switch (d.Skin)
            {
                case "Stone": k[stone].RoundBox(c, s, real ? 0.03f : 0.06f); if (!real) k[stone].Bricks(c, s, 0.22f); break;
                case "Floor": k[boards].Boards(c, s, 0.32f, 0.01f); if (d.P.y > 0) Lamp(c + Vector3.up * 2.72f, Home(d.Lot, d.Eras)); break;
                case "Planks":
                    if (s.y <= 0.4f) { k[boards].Boards(c, s, 0.42f, 0.025f); break; }
                    k[boards].RoundBox(c, s - Vector3.one * 0.08f, 0.03f); k[wood].Frame(c, s, 0.16f); break;
                case "Door": k[real ? "Wood" : "Door"].RoundBox(c, s - Vector3.one * 0.08f, 0.03f); k[wood].Frame(c, s, 0.2f); break;
                case "Chest":
                    k[boards].RoundBox(c, s - Vector3.one * 0.06f, 0.05f, 0, 2); k[wood].Frame(c, s, 0.14f);
                    foreach (int i in new[] { -1, 1 }) k["Gold"].RoundBox(c + Vector3.right * (i * s.x * 0.28f), new Vector3(0.16f, s.y + 0.03f, s.z + 0.04f), 0.03f); k["Gold"].RoundBox(c + new Vector3(0, s.y * 0.15f, -s.z / 2), new Vector3(0.3f, 0.34f, 0.12f), 0.04f, 0, 2); break;
                case "Wall": k[real ? "Plaster" : "Wall"].RoundBox(c, s, 0.02f); break;
                case "Roof": k[real ? "Tiles" : "Roof+RoofB"].Gable(c, s, k[real ? "Plaster" : "Wall"], !real); break;
                case "Beam": k[wood].RoundBox(c, s, Mathf.Min(0.04f, Mathf.Min(s.x, s.z) * 0.2f), 0, 2); break;
                case "Rock": case "Ice": case "Gem": case "Coral": case "Bark": case "Burnt": k[d.Skin].Rock(c, s); break;
                case "Mush": k["Mush"].RoundBox(c, s, Mathf.Min(0.6f, Mathf.Min(s.y, Mathf.Min(s.x, s.z)) * 0.45f), 0, 5); break;
                case "Marble": if (s.x < 1 && s.y > 2) { k["Marble"].RoundBox(c, new Vector3(s.x * 0.8f, s.y, s.z * 0.8f), s.x * 0.38f, 0, 5); foreach (int i in new[] { -1, 1 }) k["Marble"].RoundBox(c + Vector3.up * (i * (s.y / 2 - 0.12f)), new Vector3(s.x, 0.24f, s.z), 0.05f, 0, 2); } else k["Marble"].RoundBox(c, s, 0.05f, 0, 2); break;
                case "Bricks": k["Bricks"].RoundBox(c, s, 0.03f); if (!real) k["Bricks"].Bricks(c, s, 0.1f); break;
                case "Metal": k["Steel"].RoundBox(c, s, Mathf.Min(0.08f, Mathf.Min(s.x, s.z) * 0.3f), 0, 2); break;
                case "Concrete": case "Mud": case "Gold": k[d.Skin].RoundBox(c, s, d.Skin == "Mud" ? Mathf.Min(0.16f, s.y * 0.4f) : 0.04f, 0, 2); break;
                case "Glass": k["Glazing"].Box(c, s); break;
                case "Neon": k["Neon"].RoundBox(c, s, 0.04f); break; case "Ember": k["Ember"].Rock(c, s); break;
                case "Violet": k["Wall4"].RoundBox(c, s, 0.06f, 0, 2); k["Pink"].Outline(c, s, 0.035f); break;
                case "Window":
                    int thin = s.x < s.z ? 0 : 2, side = 2 - thin; string frame = real ? wood : "Frame"; k["Window"].Box(c, s - Vector3.one * 0.04f);
                    void Bar(float a, float y, float wa, float hy, float t) { var p = c; p[side] += a; p.y += y; var q = Vector3.one; q[thin] = t; q[side] = wa; q.y = hy; k[frame].RoundBox(p, q, 0.025f, 0, 2); }
                    foreach (int i in new[] { -1, 1 }) { Bar(i * s[side] / 2, 0, 0.11f, s.y + 0.1f, 0.17f); Bar(0, i * s.y / 2, s[side] + 0.11f, 0.11f, 0.17f); }
                    Bar(0, 0, 0.05f, s.y, 0.13f); Bar(0, 0.1f, s[side], 0.05f, 0.13f); Bar(0, -s.y / 2 - 0.08f, s[side] + 0.3f, 0.08f, 0.32f);
                    foreach (int i in new[] { -1, 1 }) { var p = c; p[side] += i * (s[side] / 2 + 0.2f); var q = Vector3.one * 0.13f; q[side] = 0.27f; q.y = s.y + 0.06f; k[real ? "Shutter" : "Door"].RoundBox(p, q, 0.03f, 0, 2); }
                    break;
            }
        }
        /// <summary>A lamp under the ceiling of a room.</summary>
        void Lamp(Vector3 p, Transform parent)
        {
            var kit = new MeshKit(); kit.RoundBox(Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), 0.12f, 0, 4); kit.RoundBox(Vector3.up * 0.24f, new Vector3(0.03f, 0.3f, 0.03f), 0.01f);
            var t = Make("Lamp", kit.ToMesh(), Glow(new Color(1, 0.72f, 0.38f), 2.2f)).transform; t.SetParent(parent, false); t.localPosition = p; t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var l = t.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 8; l.intensity = real ? 9 : 5; l.color = new Color(1, 0.7f, 0.4f); l.shadows = LightShadows.None; lamps.Add(l);
        }

        // ---------- models ----------
        void BuildProps()
        {
            var level = sim.Level; var g = level.Ground; var dna = level.Dna; var rnd = new System.Random(11); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            foreach (var p in level.Props)
            {
                var at = p.P; if (p.Kind == PropKind.Bush && at.y == 0) at.y = g.At(at.x, at.z); var house = p.Lot != null && p.Kind == PropKind.House ? Home(p.Lot, p.Eras) : AgeRoot(p.Eras);
                var t = p.Kind == PropKind.Tree ? Tree("Tree" + (p.Variant + 1), house) : Prop(p.Kind == PropKind.Model ? p.Model : p.Kind.ToString(), dna == null ? timelineGlow : neon, house); if (p.Lot != null && p.Kind != PropKind.House) sprouts.Add((t, p.Lot, p.Size));
                if (p.Kind == PropKind.Model)
                {
                    var all = t.GetComponentsInChildren<Renderer>(); if (p.Skin != null) foreach (var r in all) r.sharedMaterials = r.sharedMaterials.Select(_ => Named(p.Skin)).ToArray();
                    var lod = t.gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.012f, all) }); lod.RecalculateBounds();
                }
                if (p.Kind == PropKind.House) Prop(real ? "Ivy" : "HouseFlowers", timelineGlow, t);
                t.SetPositionAndRotation(at, Quaternion.Euler(0, p.Turn, 0)); t.localScale = Vector3.one * p.Size;
            }
            // Loose rocks cover the outside of a big one.
            if (dna == null) foreach (var b in level.Boxes.Where(b => b.Skin == "Rock" && b.Static && b.P.y - b.S.y / 2 < g.At(b.P.x, b.P.z) + 1))
                for (float a = 0; a < 6.28f; a += 0.45f)
                {
                    float x = b.P.x + Mathf.Cos(a) * b.S.x * 0.6f, z = b.P.z + Mathf.Sin(a) * b.S.z * 0.6f; if (level.Shards.Any(s => new Vector2(s.P.x - x, s.P.z - z).magnitude < 5.6f)) continue;
                    var t = Prop("Rock", timelineGlow, root.transform); t.position = g.On(x, z, R(-0.4f, 0.1f)); t.rotation = Quaternion.Euler(R(-15, 15), R(0, 360), R(-15, 15)); t.localScale = Vector3.one * R(1.2f, 2.4f);
                }
            // Woods on the mountains, in simple models.
            int alive = dna == null ? Era.All : Era.From(Era.Beasts, Era.After); var woods = Woods(dna).Select(n => { var f = Field(n, 170, 30); f.Eras = alive; return f; }).ToArray(); var dead = dna == null ? null : Field("DeadTree", 170, 30); if (dead != null) dead.Eras = Era.Mask(Era.Ruin);
            int forest = dna == null ? 420 : (int)(420 * Mathf.Clamp01(0.15f + dna.Life));
            for (int i = 0, tries = 0; i < forest && tries < 5000; tries++)
            {
                float a = R(0, 6.2832f), r = R(level.Radius - 2, 150), x = r * Mathf.Cos(a), z = r * Mathf.Sin(a), y = g.Shape(x, z);
                if (y < 1 || Mathf.Abs(g.Shape(x + 1, z) - y) + Mathf.Abs(g.Shape(x, z + 1) - y) > 2.2f) continue;
                var turn = Quaternion.Euler(0, R(0, 360), 0); var size = Vector3.one * R(1.3f, 2.4f); var foot = new Vector3(x, y - 0.4f, z); woods[i % woods.Length].Add(foot, turn, size); if (i % 3 == 0) dead?.Add(foot, turn, size); i++;
            }
            if (!real) for (int i = 0; i < 16; i++)
            {
                float a = R(0, 6.28f), r = R(20, 130); var t = Prop("Cloud", timelineGlow, root.transform); t.position = new Vector3(r * Mathf.Cos(a), R(34, 52), r * Mathf.Sin(a)); t.localScale = Vector3.one * R(1.6f, 3.6f); t.rotation = Quaternion.Euler(0, R(0, 360), 0);
                foreach (var m in t.GetComponentsInChildren<Renderer>()) m.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>A tree with a simple version for far away.</summary>
        /// <summary>What grows on the mountains of every kind of world.</summary>
        static string[] Woods(Dna d) => d == null ? new[] { "Tree1_Low", "Tree2_Low", "Tree3_Low" } : d.Biome switch {
            Dna.Desert => new[] { "Cactus" }, Dna.Ice => new[] { "Pine" }, Dna.Mushroom => new[] { "Mushroom" }, Dna.Crystal => new[] { "Spike" }, Dna.Volcano => new[] { "DeadTree", "Spike" }, Dna.Jungle => new[] { "Palm", "Tree2_Low" }, Dna.Coral => new[] { "Coral" },
            Dna.Forest => new[] { "Pine", "Tree1_Low", "Tree3_Low" }, _ => new[] { "Tree1_Low", "Tree2_Low", "Tree3_Low" } };
        Transform Tree(string kind, Transform parent)
        {
            var t = Prop(kind, timelineGlow, parent); var near = t.GetComponentsInChildren<Renderer>(); var far = Prop(kind + "_Low", timelineGlow, t).GetComponentsInChildren<Renderer>();
            var group = t.gameObject.AddComponent<LODGroup>(); group.SetLODs(new[] { new LOD(0.2f, near), new LOD(0.005f, far) }); group.RecalculateBounds();
            // The light copy casts the shadow for the detailed one: nobody sees the difference on the ground, and it is much faster.
            foreach (var r in near) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var r in far) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var r in Prop(kind + "_Low", timelineGlow, t).GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return t;
        }
    }
}
