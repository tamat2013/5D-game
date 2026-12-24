using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>The people who can be talked to, the things that can be held or left in the ground, and the places where two universes touch.</summary>
    public partial class WorldView
    {
        // ---------- things ----------
        readonly Dictionary<Thing, (Mesh mesh, Material[] mats)> models = new Dictionary<Thing, (Mesh, Material[])>();
        Material Tint(string like, Color c) { var m = Own(Look.Make(like)); m.SetColor("_BaseColor", c); return m; }
        /// <summary>A thing about as big as a hand can carry. Its middle is at the origin.</summary>
        Transform Item(Thing thing, Transform parent)
        {
            if (thing == Thing.Heart) { var h = Prop("Heart", ember, parent); h.GetChild(0).localScale *= 0.3f; return h; }
            if (!models.TryGetValue(thing, out var m)) models[thing] = m = Shape3(thing);
            var t = Make(Things.Name(thing), m.mesh, m.mats).transform; t.SetParent(parent, false); return t;
        }
        (Mesh, Material[]) Shape3(Thing thing)
        {
            var k = new MeshKit(3); Quaternion Z(float a) => Quaternion.Euler(0, 0, a); Quaternion Y(float a) => Quaternion.Euler(0, a, 0); var up = Vector3.up;
            void Ball(Vector3 c, float r, int sub = 0, float tall = 1) => k.RoundBox(c, new Vector3(r * 2, r * 2 * tall, r * 2), r, sub, 5);
            (Mesh, Material[]) Done(params Material[] m) { while (m.Length < 3) m = m.Append(m[0]).ToArray(); return (k.ToMesh(), m); }
            switch (thing)
            {
                case Thing.Seed: Ball(new Vector3(0, -0.03f, 0), 0.11f, 0, 1.35f); Ball(new Vector3(0, 0.08f, 0), 0.125f, 1, 0.8f); k.RoundBox(up * 0.2f, new Vector3(0.03f, 0.1f, 0.03f), 0.012f, 1, 2, Z(14)); return Done(Tint("Cap", new Color(0.72f, 0.42f, 0.16f)), Named("Leather"));
                case Thing.Fruit: Ball(Vector3.zero, 0.15f); k.RoundBox(up * 0.18f, new Vector3(0.025f, 0.12f, 0.025f), 0.01f, 1, 2, Z(-12)); k.RoundBox(new Vector3(0.07f, 0.2f, 0), new Vector3(0.14f, 0.02f, 0.07f), 0.01f, 2, 2, Z(24)); return Done(Tint("Cap", new Color(0.92f, 0.16f, 0.12f)), Named("Leather"), Named("Leaf"));
                case Thing.Coal: for (int i = 0; i < 6; i++) k.RoundBox(new Vector3(Mathf.Cos(i * 2.4f), 0.5f * Mathf.Sin(i * 1.7f), Mathf.Sin(i * 2.4f)) * 0.075f, Vector3.one * (0.2f - 0.012f * i), 0.02f, 0, 1, Quaternion.Euler(i * 37, i * 61, i * 23)); return Done(Tint("Dark", new Color(0.05f, 0.05f, 0.06f)));
                case Thing.Diamond:
                {
                    const int n = 8; Vector3 P(int i, float r, float y) { float a = i * Mathf.PI / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                    for (int i = 0; i < n * 2; i += 2) { Flat(k, up * 0.1f, P(i + 2, 0.1f, 0.1f), P(i, 0.1f, 0.1f)); Flat(k, P(i, 0.1f, 0.1f), P(i + 2, 0.1f, 0.1f), P(i + 1, 0.19f, 0.02f)); Flat(k, P(i + 1, 0.19f, 0.02f), P(i + 2, 0.1f, 0.1f), P(i + 3, 0.19f, 0.02f)); Flat(k, P(i + 1, 0.19f, 0.02f), P(i + 3, 0.19f, 0.02f), up * -0.2f); }
                    var ice = Tint("Ice", new Color(0.75f, 0.95f, 1)); ice.SetColor("_EmissionColor", new Color(0.12f, 0.3f, 0.36f)); return Done(ice);
                }
                case Thing.Gear: for (int i = 0; i < 5; i++) k.RoundBox(Vector3.zero, new Vector3(0.44f, 0.09f, 0.075f), 0.015f, 0, 1, Y(i * 36)); for (int i = 0; i < 6; i++) k.RoundBox(Vector3.zero, new Vector3(0.33f, 0.075f, 0.1f), 0.015f, 0, 1, Y(i * 30)); Ball(Vector3.zero, 0.07f, 1, 1); return Done(Named("Steel"), Named("Gold"));
                case Thing.Flower: case Thing.Blue:
                    k.RoundBox(up * -0.1f, new Vector3(0.022f, 0.36f, 0.022f), 0.01f, 1, 2); k.RoundBox(new Vector3(0.06f, -0.14f, 0), new Vector3(0.14f, 0.015f, 0.05f), 0.007f, 1, 2, Z(35)); Ball(up * 0.1f, 0.045f, 2);
                    for (int i = 0; i < 7; i++) k.RoundBox(up * 0.1f + Y(i * 51.4f) * new Vector3(0.09f, 0.02f, 0), new Vector3(0.13f, 0.03f, 0.085f), 0.015f, 0, 3, Y(i * 51.4f) * Z(22)); return Done(Tint("Cap", thing == Thing.Blue ? new Color(0.16f, 0.34f, 0.95f) : new Color(0.95f, 0.13f, 0.16f)), Named("Leaf"), Named("Yellow"));
                case Thing.Egg:
                    Ball(Vector3.zero, 0.16f); for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(i * 83, i * 47, 0) * up; k.RoundBox(d * 0.148f, Vector3.one * (0.05f + 0.01f * (i % 3)), 0.03f, 1, 3); }
                    for (int i = 0; i < k.V.Count; i++) { var v = k.V[i]; float s = 1 - 0.9f * v.y; k.V[i] = new Vector3(v.x * s, v.y * 1.35f, v.z * s); } return Done(Tint("Cap", new Color(0.95f, 0.88f, 0.72f)), Tint("Cap", new Color(0.45f, 0.62f, 0.5f)));
                case Thing.Sword: case Thing.Rust:
                {
                    bool old = thing == Thing.Rust; k.RoundBox(new Vector3(0, 0.2f, 0), new Vector3(0.075f, old ? 0.46f : 0.62f, 0.018f), 0.008f); if (old) { k.RoundBox(new Vector3(0.012f, 0.45f, 0), new Vector3(0.045f, 0.09f, 0.017f), 0.008f, 0, 1, Z(18)); k.RoundBox(new Vector3(-0.03f, 0.2f, 0), new Vector3(0.05f, 0.07f, 0.03f), 0.01f, 0, 1, Z(40)); } else k.RoundBox(up * 0.5f, new Vector3(0.053f, 0.053f, 0.018f), 0.006f, 0, 1, Z(45));
                    k.RoundBox(up * -0.13f, new Vector3(0.24f, 0.04f, 0.05f), 0.015f, 1, 2); k.RoundBox(up * -0.22f, new Vector3(0.036f, 0.16f, 0.036f), 0.015f, 2, 2); Ball(up * -0.32f, 0.03f, 1); var rust = old ? Tint("Wood", new Color(0.55f, 0.25f, 0.1f)) : null; return Done(old ? rust : Named("Steel"), old ? rust : Named("Gold"), Named("Leather"));
                }
                case Thing.Shell: for (int i = 0; i < 9; i++) { float a = (i - 4) * 17; k.RoundBox(Z(a) * new Vector3(0, 0.05f, -0.02f * Mathf.Cos(a * Mathf.Deg2Rad)) + up * -0.08f, new Vector3(0.055f, 0.26f - 0.004f * Mathf.Abs(a) * 0.6f, 0.06f), 0.027f, i % 2, 3, Z(a)); } Ball(up * -0.12f, 0.05f, 0, 0.7f); return Done(Tint("Cap", new Color(1, 0.72f, 0.62f)), Tint("Cap", new Color(1, 0.93f, 0.85f)));
                default:
                {
                    const int n = 14; Vector3 P(int i, float z) { float a = Mathf.PI * i / n - Mathf.PI / 2; return new Vector3(Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, z); } Vector3 J(int i, float z) => new Vector3(i % 2 * 0.045f, Mathf.Lerp(-0.17f, 0.17f, i / 6f), z);
                    for (int i = 0; i < n; i++) { Flat(k, new Vector3(0.05f, 0, 0.02f), P(i, 0.02f), P(i + 1, 0.02f)); Flat(k, new Vector3(0.05f, 0, -0.02f), P(i + 1, -0.02f), P(i, -0.02f)); Flat(k, P(i, 0.02f), P(i, -0.02f), P(i + 1, -0.02f)); Flat(k, P(i, 0.02f), P(i + 1, -0.02f), P(i + 1, 0.02f)); }
                    for (int i = 0; i < 6; i++) { Flat(k, new Vector3(0.05f, 0, 0.02f), J(i + 1, 0.02f), J(i, 0.02f)); Flat(k, new Vector3(0.05f, 0, -0.02f), J(i, -0.02f), J(i + 1, -0.02f)); Flat(k, J(i, 0.02f), J(i + 1, 0.02f), J(i + 1, -0.02f)); Flat(k, J(i, 0.02f), J(i + 1, -0.02f), J(i, -0.02f)); }
                    return Done(Named("Gold"));
                }
            }
        }
        /// <summary>One flat triangle that is seen from both sides.</summary>
        static void Flat(MeshKit k, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            foreach (int s in new[] { 1, -1 }) { int i = k.V.Count; k.V.Add(a); k.V.Add(b); k.V.Add(c); for (int j = 0; j < 3; j++) k.N.Add(n * s); k.Sub[0].AddRange(s > 0 ? new[] { i, i + 1, i + 2 } : new[] { i, i + 2, i + 1 }); }
        }

        // ---------- people ----------
        class Actor { public Person P; public Transform Tr; public (Transform tr, Quaternion rest, string name)[] Limbs; public float Yaw, Home; }
        readonly List<Actor> actors = new List<Actor>(); readonly List<Transform> items = new List<Transform>(); static readonly string[] clothes = { "Cloth", "Scarf", "Lining", "Trousers", "Hide", "HideB", "Cap", "White" };
        /// <summary>The model of a person has a hat, long hair and a beard; everyone keeps only their own.</summary>
        static void Dress(Transform t, bool she, Dice dice) { bool hat = dice.Next() < (she ? 0.3f : 0.5f), beard = !she && dice.Next() < 0.45f; foreach (var c in t.GetComponentsInChildren<Transform>()) if (c.name == "Hat" && !hat || c.name == "Long" && !she || c.name == "Beard" && !beard) c.gameObject.SetActive(false); }
        void BuildFolk()
        {
            if (sim.Verses == null) return; int n = 0;
            foreach (var s in sim.Level.Shards) { var t = Item(s.Thing, root.transform); items.Add(t); }
            foreach (var p in sim.People)
            {
                var t = Prop(p.Model, neon, AgeRoot(p.Eras)); var dice = new Dice(p.Name.Aggregate(17 + n++, (h, c) => h * 31 + c)); t.localScale = Vector3.one * (p.Size * (0.94f + 0.12f * dice.Next())); Dress(t, p.She, dice);
                // Everyone wears their own colours, so they can be told apart from far.
                var own = new Dictionary<Material, Material>(); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    string name = named.FirstOrDefault(x => x.Value == m).Key; bool hair = p.Model == "Person" && (name == "Hair" || name == "Wood"); if (name == null || !hair && !clothes.Contains(name)) return m; if (own.TryGetValue(m, out var mine)) return mine;
                    mine = Own(Look.Make(name)); Color.RGBToHSV(mine.GetColor("_BaseColor"), out _, out float s, out float v); mine.SetColor("_BaseColor", hair ? Color.HSVToRGB(dice.Range(0.02f, 0.11f), dice.Range(0.25f, 0.65f), v * dice.Range(0.35f, 1.7f), true) : Color.HSVToRGB(dice.Next(), Mathf.Clamp(s, 0.3f, 0.58f), v * (Look.Realistic ? 0.5f : 0.8f), true)); return own[m] = mine;
                }).ToArray();
                float home = Mathf.Atan2(-p.P.x, -p.P.z) * Mathf.Rad2Deg; t.SetPositionAndRotation(p.P, Quaternion.identity);
                actors.Add(new Actor { P = p, Tr = t, Home = home, Yaw = home, Limbs = t.GetComponentsInChildren<Transform>().Where(x => x.name.StartsWith("Arm") || x.name.StartsWith("Leg")).Select(x => (x, x.rotation, x.name)).ToArray() });
            }
        }
        /// <summary>They breathe and look around in their own time, also while the time of the world stands still, so a talk feels like a talk.</summary>
        void RefreshFolk(float dt)
        {
            foreach (var a in actors)
            {
                if ((a.P.Eras & age) == 0) continue; var to = sim.Pos - a.P.P; bool talk = sim.Talk == a.P; float t = Time.time + a.Home, want = new Vector2(to.x, to.z).magnitude < 9 ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : a.Home + 25 * Mathf.Sin(t * 0.3f);
                a.Yaw = Mathf.LerpAngle(a.Yaw, want, 1 - Mathf.Exp(-4 * dt)); float wave = talk ? 1 : 0.12f, size = a.Tr.localScale.x;
                a.Tr.SetPositionAndRotation(a.P.P + Vector3.up * (size * (a.Limbs.Length == 0 ? 0.1f : 0.012f) * (1 + Mathf.Sin(t * (talk ? 5 : 1.8f)))), Quaternion.Euler(talk ? 3 * Mathf.Sin(t * 3.1f) : 0, a.Yaw, 1.5f * Mathf.Sin(t * 0.9f)));
                foreach (var (tr, rest, name) in a.Limbs)
                {
                    bool arm = name.StartsWith("Arm"), left = name.EndsWith("A"); float side = left ? 1 : -1;
                    tr.rotation = a.Tr.rotation * (arm ? Quaternion.Euler(-wave * (left ? 34 + 26 * Mathf.Sin(t * 2.7f) : 12 + 12 * Mathf.Sin(t * 2.1f + 1)), 0, side * wave * 8 * Mathf.Sin(t * 1.7f)) : Quaternion.identity) * rest;
                }
            }
        }

        // ---------- what lies around, grows, or is in the hand ----------
        readonly Dictionary<Laid, (int stage, Transform tr)> laid = new Dictionary<Laid, (int, Transform)>(); Thing held; Transform inHand;
        void RefreshItems(Transform cam, bool first)
        {
            if (sim.Verses == null) return;
            for (int i = 0; i < items.Count; i++) { bool here = sim.ItemHere(i); items[i].gameObject.SetActive(here); if (here) items[i].SetPositionAndRotation(sim.ShardAt(i) + Vector3.up * (-0.15f + 0.05f * Mathf.Sin(Time.time * 1.6f + i)), Quaternion.Euler(0, Time.time * 40, 0)); }
            foreach (var l in laid.Keys.Where(l => !sim.Here.Laid.Contains(l)).ToList()) { if (laid[l].tr != null) Object.Destroy(laid[l].tr.gameObject); laid.Remove(l); }
            foreach (var l in sim.Here.Laid)
            {
                int stage = Mathf.Min(3, Simulation.Ages(l, sim.T)); if (sim.T < l.T) stage = -1; if (!laid.TryGetValue(l, out var was) || was.stage != stage) { if (was.tr != null) Object.Destroy(was.tr.gameObject); laid[l] = was = (stage, stage < 0 ? null : Lay(l, stage)); }
                if (was.tr != null && l.What == Thing.Egg && stage > 0) { float a = sim.T * 0.25f, r = 1.6f; var p = sim.Level.Ground.On(l.P.x + r * Mathf.Cos(a), l.P.z + r * Mathf.Sin(a)); was.tr.SetPositionAndRotation(p, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0)); }
            }
            if (held != sim.Holding) { held = sim.Holding; if (inHand != null) Object.Destroy(inHand.gameObject); inHand = held == Thing.None ? null : Item(held, root.transform); }
            if (inHand == null) return; bool sword = held == Thing.Sword || held == Thing.Rust;
            if (first) { inHand.localScale = Vector3.one * (sword ? 0.42f : 0.38f); inHand.SetPositionAndRotation(cam.position + lag[1] * new Vector3(0.165f, sword ? -0.07f : -0.085f, 0.36f), lag[1] * Quaternion.Euler(sword ? 24 : 12, -20, sword ? -14 : 0)); }
            else { inHand.localScale = Vector3.one * 0.9f; inHand.SetPositionAndRotation(sim.Pos + facing * new Vector3(0.3f, 0.86f, 0.32f), facing * Quaternion.Euler(sword ? 50 : 0, 0, 0)); }
        }
        Transform Lay(Laid l, int stage)
        {
            var home = new GameObject("Left here").transform; home.SetParent(root.transform, false); home.position = l.P; float turn = l.P.x * 77 + l.P.z * 31;
            Transform Put(Transform t, Vector3 at, float size, Quaternion q) { t.localPosition = at; t.localRotation = q; t.localScale *= size; return t; }
            var now = Things.Aged(l.What, stage);
            if (l.What == Thing.Seed && stage > 0)
            {
                float s = 0.7f + 0.35f * stage; Put(Prop("Tree1", neon, home), Vector3.zero, s, Quaternion.Euler(0, turn, 0));
                for (int i = 0; i < 7; i++) { float a = i * 2.4f; Put(Item(Thing.Fruit, home), new Vector3(Mathf.Cos(a) * (0.75f + 0.1f * (i % 3)), 1.7f + 0.17f * i, Mathf.Sin(a) * (0.75f + 0.1f * (i % 3))) * s, 0.7f, Quaternion.identity); }
            }
            else if ((l.What == Thing.Flower || l.What == Thing.Blue) && stage > 0) for (int i = 0; i < 12 + 8 * stage; i++) { float a = i * 2.4f, r = 0.32f * Mathf.Sqrt(i); var p = sim.Level.Ground.On(l.P.x + r * Mathf.Cos(a), l.P.z + r * Mathf.Sin(a)); Put(Item(now, home), p - l.P + Vector3.up * 0.26f, 0.9f + 0.15f * (i % 3), Quaternion.Euler(0, i * 50, 0)); }
            else if (l.What == Thing.Egg && stage > 0) Put(Prop("Dino", neon, home), Vector3.zero, 0.3f + 0.12f * stage, Quaternion.identity);
            else if (now == Thing.Sword || now == Thing.Rust) Put(Item(now, home), Vector3.up * 0.3f, 1, Quaternion.Euler(170, turn, 6));
            else Put(Item(now, home), Vector3.up * (l.What == Thing.Coal && stage == 1 ? 0.03f : 0.17f), 1, Quaternion.Euler(0, turn, 0));
            return home;
        }

        // ---------- where two universes touch ----------
        readonly Dictionary<int, (Transform tr, Material mat, Color c)> seams = new Dictionary<int, (Transform, Material, Color)>(); Mesh curtain;
        /// <summary>The place shows itself only around the moment that both universes share.</summary>
        void RefreshSeams()
        {
            if (sim.Verses == null) return;
            foreach (var s in sim.Seams())
            {
                if (!seams.TryGetValue(s.To.Id, out var v))
                {
                    if (curtain == null) { var k = new MeshKit(); k.Ray(1.1f, 11); curtain = k.ToMesh(); } var c = ColorOf(s.To.Id); var m = Glass(c, 0, 1.6f); var home = new GameObject("Touch").transform; home.SetParent(root.transform, false);
                    for (int i = 0; i < 3; i++) { var t = Make("Shimmer", curtain, m).transform; t.SetParent(home, false); t.localScale = new Vector3(1 - 0.27f * i, 1 - 0.2f * i, 1 - 0.27f * i); t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
                    seams[s.To.Id] = v = (home, m, c);
                }
                float near = Mathf.Clamp01((Simulation.SeamTime * 2.5f - Mathf.Abs(sim.T - s.T)) / (Simulation.SeamTime * 1.5f)); v.tr.gameObject.SetActive(near > 0.01f); if (near <= 0.01f) continue;
                v.tr.position = sim.Level.Ground.On(s.P.x, s.P.y); for (int i = 0; i < 3; i++) v.tr.GetChild(i).localRotation = Quaternion.Euler(3 * Mathf.Sin(Time.time * 0.9f + i * 2), Time.time * (i % 2 == 0 ? 30 : -45), 3 * Mathf.Cos(Time.time * 0.7f + i)); SetGlass(v.mat, v.c, near * (0.3f + 0.06f * Mathf.Sin(Time.time * 4)), 1.7f);
            }
        }
    }
}
