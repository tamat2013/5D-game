using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>What is special in the endless universes: things that live only in some ages, colours that change with time, animals, people and bosses.</summary>
    public partial class WorldView
    {
        // ---------- ages ----------
        readonly Dictionary<int, Transform> ages = new Dictionary<int, Transform>(); int age;
        /// <summary>The parent of everything that exists in the same ages.</summary>
        Transform AgeRoot(int eras)
        {
            if (eras == Era.All) return root.transform;
            if (!ages.TryGetValue(eras, out var t)) { ages[eras] = t = new GameObject("Ages " + eras).transform; t.SetParent(root.transform, false); }
            return t;
        }
        void RefreshAges() { if (age == sim.Age) return; age = sim.Age; foreach (var (eras, t) in ages) t.gameObject.SetActive((eras & age) != 0); }

        // ---------- colours ----------
        Material landMat, waterMat, neon, ember; Color aura;
        public static Color ColorOf(int id) => Color.HSVToRGB(Mathf.Repeat(0.53f + (id - 1) * 0.618f, 1), 0.75f, 0.95f);
        public static Color ColorOf(Simulation s) => ColorOf(s.Here.Id);
        void Paint()
        {
            bool town = sim.Level.FourD; int theme = sim.Level.Theme;
            Shader.SetGlobalFloat("_Snow", !town ? sim.Ice : theme == 1 ? 1 : 0); Shader.SetGlobalFloat("_DryW", town ? 0 : 1 - Mathf.Clamp01(sim.S.LifeW * 2.2f)); Shader.SetGlobalFloat("_DryE", town ? 0 : 1 - Mathf.Clamp01(sim.S.LifeE * 2.2f)); Shader.SetGlobalFloat("_SideX", town ? 0 : -sim.Land.Dna.Near * 16);
            if (town)
            {
                Look.Air = Color.clear; if (theme == 0) return;
                var m = Mood.Town(theme); m.Dress(named, landMat, waterMat, theme == 3 ? Look.Soil.Meadow : Look.Soil.Sand); Look.Air = new Color(m.Air.r, m.Air.g, m.Air.b, m.Tint); return;
            }
            var dna = sim.Level.Dna; int round = sim.To == null ? sim.Round : sim.Here.Round; var mood = Mood.Of(dna, sim.S, round); if (sim.To != null && sim.To.Round != round) mood = Mood.Mix(mood, Mood.Of(dna, sim.S, sim.To.Round), sim.K); mood.Dress(named, landMat, waterMat, Look.Ground(sim.Level.Dna, sim.T, sim.S.Ruin > 0.5f ? -1 : float.MaxValue)); Look.Air = new Color(mood.Air.r, mood.Air.g, mood.Air.b, mood.Tint);
            float night = Look.Night; neon.SetColor("_BaseColor", aura * Mathf.Lerp(1.1f, 2.4f, night)); ember.SetColor("_BaseColor", new Color(1, 0.3f, 0.05f) * (1.6f + 0.5f * Mathf.Sin(sim.T * 5)));
        }

        // ---------- animals and people ----------
        class Beast { public BeastDef Def; public Transform Tr; public (Transform tr, Quaternion rest, float side, bool wing)[] Limbs; }
        readonly List<Beast> beasts = new List<Beast>();
        void BuildBeasts()
        {
            foreach (var d in sim.Level.Beasts ?? new BeastDef[0])
            {
                var t = Prop(d.Model, neon, AgeRoot(d.Eras)); t.localScale = Vector3.one * d.Size; if (d.Model == "Person") { var dice = new Dice(beasts.Count * 77 + 5); Dress(t, beasts.Count % 2 == 0, dice); Colour(t, dice); }
                var limbs = t.GetComponentsInChildren<Transform>().Where(p => p.name.StartsWith("Leg") || p.name.StartsWith("Wing") || p.name.StartsWith("Arm"))
                    .Select(p => (p, p.rotation, p.name.Contains("A") && !p.name.StartsWith("Arm") || p.name.EndsWith("ArmB") ? 1f : -1f, p.name.StartsWith("Wing"))).ToArray();
                beasts.Add(new Beast { Def = d, Tr = t, Limbs = limbs });
            }
        }
        void RefreshBeasts(Vector3 eye)
        {
            float t = sim.Clock; var g = sim.Level.Ground;
            foreach (var b in beasts)
            {
                var d = b.Def; if ((d.Eras & age) == 0) continue; if (d.Lot != null && d.Lot.Now < 0.5f) { b.Tr.gameObject.SetActive(false); continue; }
                var at = d.At(t); if ((at - new Vector2(eye.x, eye.z)).sqrMagnitude > 130 * 130) { b.Tr.gameObject.SetActive(false); continue; }
                b.Tr.gameObject.SetActive(true); var way = d.At(t + 0.2f) - at; float pace = way.magnitude / 0.2f / Mathf.Max(0.3f, d.Size), step = d.Phase * 3 + t * (d.Fly > 0 ? 7 : 3.2f * Mathf.Max(0.5f, pace));
                float ground = Mathf.Max(g.At(at.x, at.y), sim.WaterAt(at.x, at.y) - 0.3f * d.Size), bob = d.Fly > 0 ? Mathf.Sin(t * 0.8f + d.Phase) * 0.8f : b.Limbs.Length == 0 ? Mathf.Abs(Mathf.Sin(step)) * 0.5f * d.Size : Mathf.Abs(Mathf.Sin(step)) * 0.05f * d.Size;
                // The nose points where it goes when time runs forward, so it walks backwards when time goes back.
                if (sim.Said != null && sim.Teller == d) { way = new Vector2(sim.Pos.x, sim.Pos.z) - at; step = 0; bob = 0; }
                b.Tr.SetPositionAndRotation(new Vector3(at.x, ground + d.Fly + bob, at.y), Quaternion.LookRotation(new Vector3(way.x, 0, way.y)));
                foreach (var (tr, rest, side, wing) in b.Limbs) tr.rotation = b.Tr.rotation * (wing ? Quaternion.AngleAxis(side * (10 + 32 * Mathf.Sin(step)), Vector3.forward) : Quaternion.AngleAxis(side * 28 * Mathf.Sin(step), Vector3.right)) * rest;
            }
        }

        // ---------- the boss ----------
        class Piece { public Transform Tr; public Renderer[] R; public Material[][] Calm, Hot; }
        readonly Dictionary<Shape, List<Piece>> pieces = new Dictionary<Shape, List<Piece>>(); readonly List<Transform> marks = new List<Transform>();
        Material bossCalm, bossHot, bossEye, bossFire, heartOn, heartOff, bubble, danger; float shake;
        void BuildBoss()
        {
            if (sim.Level.Boss == null) return;
            bossCalm = Named(sim.Level.Boss.Skin); bossHot = Own(Look.Make(sim.Level.Boss.Skin)); bossEye = Glow(new Color(1, 0.75f, 0.15f), 2); bossFire = Glow(new Color(1, 0.3f, 0.05f), 1.4f); heartOn = Glow(new Color(1, 0.25f, 0.5f), 2); heartOff = Glow(new Color(0.55f, 0.35f, 0.42f), 0.7f); bubble = Glass(new Color(0.4f, 0.75f, 1), 0.35f, 1.2f); danger = Glass(new Color(1, 0.15f, 0.1f), 0.6f, 1.2f);
        }
        Piece NewPiece(Shape shape)
        {
            string model = shape switch { Shape.Head => "BossHead", Shape.Fist => "BossFist", Shape.Heart => "Heart", Shape.Orb => "BossOrb", Shape.Shield => null, _ => "Rock" }; Transform t;
            if (model != null) t = Prop(model, shape == Shape.Heart ? heartOff : shape == Shape.Orb ? bossFire : bossEye, root.transform);
            else { var kit = new MeshKit(); kit.RoundBox(Vector3.zero, Vector3.one * 2, 1, 0, 10); t = Make("Shield", kit.ToMesh(), bubble).transform; }
            var r = t.GetComponentsInChildren<Renderer>(); var calm = r.Select(x => x.sharedMaterials.Select(m => m.name == "BossSkin" || m.name == "Rock" ? bossCalm : m).ToArray()).ToArray();
            return new Piece { Tr = t, R = r, Calm = calm, Hot = calm.Select(l => l.Select(m => m == bossCalm ? bossHot : m == heartOff ? heartOn : m).ToArray()).ToArray() };
        }
        void RefreshBoss(float dt)
        {
            if (bossCalm == null) return;
            var used = new Dictionary<Shape, int>(); int mark = 0; float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7); shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
            bossHot.SetColor("_BaseColor", bossCalm.GetColor("_BaseColor")); bossHot.SetColor("_EmissionColor", new Color(1, 0.12f, 0.04f) * (0.35f + 0.5f * pulse)); heartOn.SetColor("_BaseColor", new Color(1, 0.22f, 0.5f) * (1.6f + 1.4f * pulse));
            foreach (var p in sim.Boss)
            {
                if (!pieces.TryGetValue(p.Shape, out var pool)) pieces[p.Shape] = pool = new List<Piece>(); used.TryGetValue(p.Shape, out int n); used[p.Shape] = n + 1; if (n == pool.Count) pool.Add(NewPiece(p.Shape));
                var piece = pool[n]; bool hot = p.Role != Role.Calm; piece.Tr.gameObject.SetActive(true); for (int i = 0; i < piece.R.Length; i++) piece.R[i].sharedMaterials = hot ? piece.Hot[i] : piece.Calm[i];
                float size = p.Shape == Shape.Heart ? p.R * (p.Role == Role.Heart ? 1.15f + 0.2f * pulse : 0.9f) : p.Shape == Shape.Rock ? p.R * 0.95f : p.R; var at = p.P + Random.insideUnitSphere * (shake * 0.35f);
                piece.Tr.SetPositionAndRotation(at, Quaternion.Euler(p.Shape == Shape.Rock ? p.R * 80 : 0, p.Yaw + (p.Shape == Shape.Rock ? n * 137 : 0), 0)); piece.Tr.localScale = Vector3.one * size;
                if (p.Shape == Shape.Fist && p.P.y > 2)
                {   // Where the fist will fall.
                    if (mark == marks.Count) { var kit = new MeshKit(); Disc(kit); var m = Make("Danger", kit.ToMesh(), danger).transform; m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; marks.Add(m); }
                    var tr = marks[mark++]; tr.gameObject.SetActive(true); tr.position = new Vector3(p.P.x, sim.Level.Ground.At(p.P.x, p.P.z) + 0.12f, p.P.z); tr.localScale = Vector3.one * Mathf.Lerp(2.1f, 1.2f, (p.P.y - 1) / 7);
                }
            }
            foreach (var (shape, pool) in pieces) { used.TryGetValue(shape, out int n); for (int i = n; i < pool.Count; i++) pool[i].Tr.gameObject.SetActive(false); }
            for (int i = mark; i < marks.Count; i++) marks[i].gameObject.SetActive(false);
        }
        static void Disc(MeshKit kit)
        {
            kit.V.Add(Vector3.zero); kit.N.Add(Vector3.up); const int n = 28; for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; kit.V.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); kit.N.Add(Vector3.up); }
            for (int i = 0; i < n; i++) kit.Sub[0].AddRange(new[] { 0, 1 + (i + 1) % n, 1 + i });
        }
        public void Shake() => shake = 1;
    }
}
