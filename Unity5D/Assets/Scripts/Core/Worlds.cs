using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>Builds the whole world of a universe out of its Dna: land, plants, animals, the town of every age, three challenges, and a boss.</summary>
    public static partial class Levels
    {
        /// <summary>A place on the map with its own directions: u away from the middle of the world, v to its right.</summary>
        public struct Frame
        {
            public Vector2 C; public int Turn;      // 0 north, 1 east, 2 south, 3 west
            public Vector2 Out => Turn == 0 ? Vector2.up : Turn == 1 ? Vector2.right : Turn == 2 ? Vector2.down : Vector2.left;
            public Vector2 Right => new Vector2(Out.y, -Out.x);
            public Vector2 At(float u, float v = 0) => C + Out * u + Right * v;
            /// <summary>The wall that faces the middle of the world, as a side of Builder.Ring.</summary>
            public int Front => new[] { 0, 3, 2, 1 }[Turn];
        }
        public enum Trial { Climb, Tide, Stones, Runner, Growth, Wall, Past, Lift, Door, Carousel }
        public class Site { public Trial Kind; public Frame F; public float A, B; }

        static readonly Trial[][] lessons =
        {
            new[] { Trial.Climb, Trial.Runner, Trial.Tide }, new[] { Trial.Stones, Trial.Past, Trial.Carousel, Trial.Door }, new[] { Trial.Growth, Trial.Wall, Trial.Lift },
            (Trial[])Enum.GetValues(typeof(Trial)),
        };

        public static Level Make(Universe universe)
        {
            var dna = universe.Dna; int chapter = universe.Chapter; var dice = new Dice(dna.Seed); float s0 = dice.Range(0, 100), s1 = dice.Range(0, 100);
            var knot = Knots.Plan(universe);
            // A thing that belongs to one age must lie in a place that is open in every age.
            var turns = Shuffle(dice, 0, 1, 2, 3); var kinds = Shuffle(dice, lessons[Mathf.Min(chapter, 4) - 1]).ToList(); int aged = Enumerable.Range(0, 3).Count(knot.Aged);
            for (int i = 0; i < aged; i++) if (Slow(kinds[i])) { int k = kinds.FindIndex(i, x => !Slow(x)); (kinds[i], kinds[k]) = (kinds[k], kinds[i]); }
            var sites = Enumerable.Range(0, 4).Select(i => { var f = new Frame { Turn = turns[i] }; f.C = f.Out * 54 + f.Right * dice.Range(-12, 12); return new Site { F = f, Kind = i < 3 ? kinds[i] : 0 }; }).ToArray();
            bool boss = chapter % 3 == 0; var last = sites[3].F; var tide = sites.Take(3).FirstOrDefault(s => s.Kind == Trial.Tide);
            var ponds = Shuffle(dice, 0, 1, 2, 3).Take(2).Select(q => { float a = (45 + 90 * q + dice.Range(-6, 6)) * Mathf.Deg2Rad, r = dice.Range(54, 62); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }).ToArray();
            var pits = Enumerable.Range(0, 9).Select(i => new Vector3(dice.Range(-75, 75), dice.Range(-75, 75), dice.Range(7, 12))).ToArray();
            var trails = sites.Select(s => Line(s.F.Out.x * 6, s.F.Out.y * 6, s.F.Out.x * 24, s.F.Out.y * 24, s.F.At(-13).x, s.F.At(-13).y)).ToArray();
            var flats = sites.Select(s => new Vector3(s.F.C.x, s.F.C.y, s.F.Turn == last.Turn ? 18 : 14)).Append(new Vector3(0, 0, 33)).ToArray();

            float Raw(float x, float z)
            {
                switch (dna.Land)
                {
                    case Dna.Dunes: return 0.4f + 4.2f * Mathf.Pow(1 - Mathf.Abs(Mathf.Sin(x * 0.05f + s0 + 1.1f * Mathf.Sin(z * 0.035f + s1))), 1.4f) + 0.5f * Mathf.Sin(z * 0.09f + s0);
                    case Dna.Terraces: { float h = (Hills(x + s0, z + s1) + 1.2f) * 1.1f, k = Mathf.Floor(h / 1.3f); return 1.3f * (k + Smooth(0.6f, 1, h / 1.3f - k)); }
                    case Dna.Craters:
                    {
                        float h = 0.8f + 0.35f * Hills(x + s0, z + s1);
                        foreach (var p in pits) { float d = Dist(x, z, p.x, p.y) / p.z; if (d < 1.6f) h += d < 1 ? Mathf.Lerp(-1.2f, 2.2f, d * d * d) : 2.2f * (1 - Smooth(1, 1.6f, d)); }
                        return h;
                    }
                    case Dna.Ridges: { float n = 1 - Mathf.Abs(2 * Mathf.PerlinNoise(x * 0.028f + s0, z * 0.028f + s1) - 1); return 0.5f + 9 * Mathf.Pow(n, 5) + 0.3f * Hills(x, z); }
                    default: return Hills(x + s0, z + s1) * 1.2f + 2.5f * Mathf.PerlinNoise(x * 0.03f + s1, z * 0.03f + s0);
                }
            }
            float Shape(float x, float z)
            {
                float h = Mathf.Max(-0.2f, Raw(x, z)) * Open(x, z, flats) * (1 - 0.9f * Trail(x, z, trails, 5)) + Mountains(x, z, 82);
                foreach (var p in ponds) { float d = Dist(x, z, p.x, p.y); if (d < 26) h = Mathf.Min(h, d < 10 ? Mathf.Lerp(-3, 0, (d - 4) / 6) : (d - 10) * 0.6f); }
                if (tide != null)
                {
                    float d = Dist(x, z, tide.F.C.x, tide.F.C.y);
                    if (d < 36) h = Mathf.Min(h, d < 21 ? Mathf.Lerp(-4.5f, 0, (d - 14) / 7) : (d - 21) * 0.8f);
                    if (d < 21)
                    {
                        h = Mathf.Max(h, Mathf.Min(0.7f, 0.7f - (d - 4) * 0.85f)); var q = new Vector2(x, z) - tide.F.C;
                        if (Vector2.Dot(q, tide.F.Out) < 0) h = Mathf.Max(h, -1.95f - Mathf.Max(0, Mathf.Abs(Vector2.Dot(q, tide.F.Right)) - 4) * 1.2f);
                    }
                }
                return h;
            }
            var g = new Ground(Shape); var b = new Builder { Ground = g, Dice = dice, Dna = dna };

            var shards = sites.Take(3).Select(s => Build(b, s)).ToArray();
            Town(b); Well(b);
            var guard = boss ? Arena(b, last, chapter) : null; if (!boss) Landmark(b, last);
            for (int i = 0; i < 3; i++) { shards[i].Thing = knot.Items[i]; if (knot.Aged(i)) shards[i].Eras = knot.When[i]; }
            knot.Boss = guard; Knots.Cast(knot, sites, shards.Select(s => s.Eras).ToArray(), g);
            float Path(float x, float z) => Mathf.Max(Trail(x, z, trails, 1.2f), 1 - Smooth(7.5f, 9, Dist(x, z, 0, 0) + 0.4f * Mathf.Sin(x) * Mathf.Cos(z)));
            Wild(b, (x, z) => Path(x, z) > 0.02f || Dist(x, z, 0, 0) < 33 || sites.Any(s => Dist(x, z, s.F.C.x, s.F.C.y) < (s == tide ? 24 : 18)) || ponds.Any(p => Dist(x, z, p.x, p.y) < 12)
                ? 0 : (0.25f + 0.75f * dna.Life) * (0.2f + 0.8f * Smooth(0.3f, 0.6f, Mathf.PerlinNoise(x * 0.05f + s0, z * 0.05f + s1))));

            return new Level
            {
                Name = universe.Name, Dna = dna, Knot = knot, Spawn = new Vector3(0, 0, -11), Portal = Vector3.zero, Ground = g, Radius = 88, Path = Path, Sites = sites.Take(3).ToArray(), Boss = guard,
                Water = t => -1.4f - 0.9f * Mathf.Cos((HourOf(t) - 4) * Mathf.PI / 12), HighWater = -0.5f,
                Boxes = b.Boxes.ToArray(), Props = b.Props.ToArray(), Beasts = Beasts(b, sites), Shards = shards,
            };
        }
        static bool Slow(Trial t) => t == Trial.Growth || t == Trial.Wall || t == Trial.Past;
        static T[] Shuffle<T>(Dice dice, params T[] list) { var a = (T[])list.Clone(); for (int i = a.Length - 1; i > 0; i--) { int k = dice.Int(i + 1); (a[i], a[k]) = (a[k], a[i]); } return a; }

        // ---------- the challenges ----------
        static readonly string[] rocks = { "Rock", "Planks", "Stone", "Ice", "Mush", "Gem", "Rock", "Planks", "Coral", "Planks" };

        static ShardDef Build(Builder b, Site site)
        {
            var f = site.F; var dice = b.Dice; int start = b.Dna.Start; string rock = rocks[b.Dna.Biome];
            BoxDef Box(string skin, float u, float y, float v, float su, float h, float sv, Kind kind = Kind.Solid, Func<WorldState, bool> when = null)
            { var p = f.At(u, v); bool odd = f.Turn % 2 == 1; return b.Box(skin, p.x, y, p.y, odd ? su : sv, h, odd ? sv : su, kind, when); }
            Vector3 On(float u, float y, float v = 0) { var p = f.At(u, v); return new Vector3(p.x, y, p.y); }
            ShardDef Shard(float u, float y) => new ShardDef { P = On(u, y) };
            void Foot(int eras = Era.All) { Box("Stone", 0, -0.1f, 0, 1.3f, 0.35f, 1.3f).Eras = eras; }

            switch (site.Kind)
            {
                case Trial.Climb:
                {
                    int n = 6 + dice.Int(4); float step = 1.3f, top = step * n + 0.6f; site.A = n;
                    Box(rock, 0, -0.2f, 0, 2.6f, top + 0.2f, 2.6f); Box("Beam", 0, top - 0.22f, 0, 3, 0.25f, 3, Kind.Decor);
                    for (int i = 0; i < n; i++) { float a = i * Mathf.PI / 3, u = 2.5f * Mathf.Cos(a), v = 2.5f * Mathf.Sin(a), y = step * (i + 1); Box(rock, u, y - 0.3f, v, 2, 0.3f, 2); }
                    return Shard(0, top + 1);
                }
                case Trial.Tide: return Shard(0, 1.7f);
                case Trial.Stones:
                {
                    bool night = dice.Chance(0.6f); site.A = night ? 0 : 12;
                    for (int i = 0; i < 5; i++)
                    {
                        float top = 1.35f * (i + 1); var s = Box(night ? "Rock" : "Gold", -9 + i * 2.6f, 0.02f, 0, 2, top, 2); s.P.y = top / 2 - 0.02f;
                        s.Move = t => new Vector3(0, -(top + 0.15f) * (night ? 1 - Night(t) : Night(t)), 0);
                    }
                    Box(rock, 5.3f, -0.3f, 0, 5.4f, 7.9f, 5.4f);
                    return Shard(5.3f, 8.6f);
                }
                case Trial.Runner:
                {
                    float w = 0.7f * dice.Of(1, -1), r = 9; var s = Shard(0, 1.1f);
                    s.Move = t => new Vector3(r * Mathf.Cos(t * w), 0, r * Mathf.Sin(t * w)); return s;
                }
                case Trial.Growth:
                {
                    bool grows = start > Era.Beasts && (start == Era.After || dice.Chance(0.6f)); float t0 = Era.Start(start); const float high = 12; site.A = grows ? -1 : 1;
                    float H(float t) => 0.4f + (high - 0.4f) * (grows ? Smooth(t0 - 260, t0 - 30, t) : 1 - Smooth(t0 + 30, t0 + 260, t));
                    var pole = Box(grows ? "Bark" : "Ice", 0, -0.3f, 0, 3.4f, high + 0.3f, 3.4f); pole.Move = t => new Vector3(0, H(t) - high, 0);
                    var s = Shard(0, 1.1f); s.Move = t => new Vector3(0, H(t), 0); return s;
                }
                case Trial.Wall:
                {
                    bool back = start == Era.After || start > Era.Beasts && dice.Chance(0.5f); site.A = back ? -1 : 1;
                    b.Eras = back ? Era.From(start, Era.After) : Era.From(0, start); b.Ring("Stone", f.C.x, -0.3f, f.C.y, 12, 8, 12, 1);
                    foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Box("Stone", i * 5.5f, -0.3f, k * 5.5f, 2.4f, 9, 2.4f, Kind.Decor);
                    b.Eras = Era.All; Foot();
                    return Shard(0, 1.2f);
                }
                case Trial.Past:
                {
                    int era = start == Era.After || start > Era.Beasts && dice.Chance(0.5f) ? start - 1 : start + 1; site.A = era < start ? -1 : 1; Foot();
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Box("Stone", 5 * Mathf.Cos(a), -0.2f, 5 * Mathf.Sin(a), 0.9f, 1.6f + (i % 3) * 0.8f, 0.9f); }
                    var s = Shard(0, 1.2f); s.Eras = 1 << era; return s;
                }
                case Trial.Lift:
                {
                    const float h = 7; Box(rock, 2.2f, -0.3f, 0, 4, h + 0.3f, 4); var lift = Box("Metal", -1.6f, 0, 0, 3.4f, 0.3f, 3.4f);
                    lift.Move = t => { float k = Mathf.Repeat(t / 26, 1); return new Vector3(0, (h - 0.35f) * (Smooth(0.12f, 0.4f, k) - Smooth(0.62f, 0.9f, k)), 0); };
                    foreach (int k in new[] { -1, 1 }) Box("Beam", 0.1f, 0, k * 1.9f, 0.2f, h, 0.2f, Kind.Decor);
                    return Shard(2.2f, h + 1);
                }
                case Trial.Door:
                {
                    float open = dice.Of(4, 12, 19); site.A = open; b.Ring("Stone", f.C.x, -0.3f, f.C.y, 12, 8, 12, 1, f.Front, 3, 3.8f);
                    Box("Door", -5.5f, 0, 0, 0.4f, 3.5f, 3, Kind.Solid, w => Mathf.Repeat(HourOf(w.T) - open, 24) > 3); Foot();
                    return Shard(0, 1.2f);
                }
                default:
                {
                    float w = 0.22f * dice.Of(1, -1); site.A = w; Foot();
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 4; var p = Box(rock, 0, -0.2f, 0, 2.7f, 6, 2.7f);
                        p.Move = t => new Vector3(4.2f * Mathf.Cos(a + t * w), 0, 4.2f * Mathf.Sin(a + t * w));
                    }
                    return Shard(0, 1.2f);
                }
            }
        }

        // ---------- the town of every age ----------
        static void Town(Builder b)
        {
            var dna = b.Dna; var dice = b.Dice;
            if (dna.Folk == Dna.Nobody) { Stones(b); return; }
            for (int q = 0; q < 4; q++) for (int i = 0; i < 4; i++)
            {
                float a = (45 + 90 * q + (i < 2 ? (i * 2 - 1) * 24 : 0)) * Mathf.Deg2Rad, r = i < 2 ? 23 : i == 2 ? 15.5f : 27.5f, x = r * Mathf.Cos(a), z = r * Mathf.Sin(a); int plot = q * 4 + i;
                // The door looks at the square.
                int door = Mathf.Abs(x) > Mathf.Abs(z) ? (x > 0 ? 3 : 1) : z > 0 ? 0 : 2; bool big = i == 3;
                for (int style = Era.Stone; style <= Era.Future; style++)
                {
                    int mask = 0; for (int e = Era.Stone; e <= Era.Future; e++) if (dna.Style(e) == style) mask |= 1 << e;
                    if (mask == 0 || dice.Chance(style == Era.Stone ? 0.35f : 0.12f)) continue;
                    b.Eras = mask; House(b, style, x, z, door, big, plot);
                }
                b.Eras = 1 << Era.After; if (dice.Chance(0.75f)) Wreck(b, x, z, dna.Folk == Dna.Robots ? "Metal" : "Concrete", false);
                b.Eras = 1 << Era.Ruin; Wreck(b, x, z, "Burnt", true);
                b.Eras = Era.All;
            }
        }
        /// <summary>The well in the middle of the square, where everybody meets.</summary>
        static void Well(Builder b)
        {
            b.Eras = Era.From(Era.Ancient, Era.After); b.Box("Stone", 0, -0.2f, 0, 1.9f, 1, 1.9f); b.Box("Water", 0, 0.74f, 0, 1.4f, 0.1f, 1.4f, Kind.Decor);
            foreach (int i in new[] { -1, 1 }) b.Box("Beam", i * 0.8f, 0.7f, 0, 0.16f, 1.7f, 0.16f, Kind.Decor); b.Box("Beam", 0, 2.35f, 0, 2.1f, 0.16f, 0.2f, Kind.Decor); b.Eras = Era.All;
        }
        static void House(Builder b, int style, float x, float z, int door, bool big, int plot)
        {
            var dna = b.Dna; var dice = b.Dice; bool metal = dna.Folk == Dna.Robots; float grow = 1 + dna.Giant * 0.35f;
            if (dna.Folk == Dna.Dinos && style < Era.Future) { b.Model("Nest", x, z, (big ? 2.1f : 1.4f) * grow, 0); b.Box(null, x, 0, z, 2, 0.8f, 2); return; }
            if (dna.Folk == Dna.Fungi && style < Era.City)
            {
                float s = (big ? 2 : 1.4f) * grow; b.Model("Mushroom", x, z, s, 0); b.Box(null, x, 0, z, 1.4f * s, 4 * s, 1.4f * s);
                var o = door == 0 ? Vector2.down : door == 1 ? Vector2.right : door == 2 ? Vector2.up : Vector2.left; bool ns = door % 2 == 0;
                b.Box("Door", x + o.x * 0.66f * s, 0, z + o.y * 0.66f * s, ns ? 0.8f : 0.3f, 1.5f, ns ? 0.3f : 0.8f, Kind.Decor); return;
            }
            switch (style)
            {
                case Era.Stone: b.Model("Hut", x, z, (big ? 1.5f : 1.1f) * grow, dice.Next() * 360); b.Box(null, x, 0, z, 2.6f, 2.2f, 2.6f); break;
                case Era.Ancient:
                    if (!big)
                    {
                        float w = dice.Range(4, 5.5f), h = dice.Range(2.6f, 3.4f); string mud = metal ? "Metal" : "Mud";
                        b.Box(mud, x, -0.2f, z, w, h + 0.2f, w); b.Box(mud, x + 0.7f, h, z + 0.6f, w * 0.5f, 1.8f, w * 0.5f); b.Box("Stone", x, h - 0.02f, z, w + 0.3f, 0.22f, w + 0.3f, Kind.Decor); Front(b, x, z, w, w, door, 0, 2.1f); break;
                    }
                    for (int i = 0; i < 3; i++) b.Box("Stone", x, i * 0.35f - 0.1f, z, 9.4f - i * 0.8f, 0.45f, 9.4f - i * 0.8f);
                    for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) if (i % 3 == 0 || k % 3 == 0) b.Box("Marble", x - 3.3f + i * 2.2f, 1.05f, z - 3.3f + k * 2.2f, 0.75f, 4.2f, 0.75f);
                    b.Box("Marble", x, 5.25f, z, 8.2f, 0.6f, 8.2f); b.Gable("Roof", x, 5.85f, z, 8.6f, 8.6f, 2); b.Box("Gold", x, 1.05f, z, 1.2f, 2.2f, 1.2f); break;
                case Era.Village:
                    if (big || dice.Chance(0.35f)) b.House(x, z, dice.Range(6, 7), dice.Range(6, 7), 3, door, metal ? "Metal" : "Wall"); else b.Cottage(x, z, door * 90, 1.4f * Mathf.Min(1.2f, grow)); break;
                case Era.City:
                {
                    int floors = (big ? 4 : 2) + dice.Int(3) + (int)(dna.Giant * 3); float w = dice.Range(6, 7.4f), d = dice.Range(6, 7.4f), h = floors * 3.1f + 0.6f; string wall = metal ? "Metal" : dice.Of("Bricks", "Concrete", "Wall");
                    b.Box(wall, x, -0.2f, z, w, h + 0.2f, d); for (int i = 0; i < floors; i++) { b.Box("Glass", x, i * 3.1f + (i == 0 ? 1.3f : 1), z, w + 0.06f, 1.5f, d + 0.06f, Kind.Decor); foreach (int k in new[] { -1, 0, 1 }) { b.Box(wall, x + k * w * 0.31f, i * 3.1f + 0.9f, z, 0.5f, 1.75f, d + 0.2f, Kind.Decor); b.Box(wall, x, i * 3.1f + 0.9f, z + k * d * 0.31f, w + 0.2f, 1.75f, 0.5f, Kind.Decor); } }
                    b.Box("Stone", x, h, z, w + 0.4f, 0.35f, d + 0.4f); b.Box("Concrete", x + 1, h + 0.35f, z - 1, 1.8f, 1.4f, 1.8f); Front(b, x, z, w, d, door, 0, 2.5f); break;
                }
                case Era.Future:
                {
                    float w = dice.Range(4.6f, 6), h = (big ? 20 : 9) + dice.Range(0, 9) + dna.Giant * 8, y = 0; int parts = big ? 4 : 3;
                    for (int i = 0; i < parts; i++)
                    {
                        float k = 1 - i * 0.18f, part = h * (i == 0 ? 0.46f : 0.54f / (parts - 1)); b.Box("Metal", x, y - 0.1f, z, w * k, part + 0.1f, w * k); y += part;
                        b.Box("Neon", x, y - 0.3f, z, w * k + 0.16f, 0.16f, w * k + 0.16f, Kind.Decor); b.Box("Glass", x, y - part * 0.75f, z, w * k + 0.05f, part * 0.42f, w * k * 0.7f, Kind.Decor); b.Box("Glass", x, y - part * 0.75f, z, w * k * 0.7f, part * 0.42f, w * k + 0.05f, Kind.Decor);
                    }
                    b.Box("Metal", x, y, z, 0.2f, 4, 0.2f, Kind.Decor); b.Box("Neon", x, y + 4, z, 0.36f, 0.36f, 0.36f, Kind.Decor); Front(b, x, z, w, w, door, 0, 2.5f); break;
                }
            }
        }
        /// <summary>A closed door on the side that looks at the square.</summary>
        static void Front(Builder b, float x, float z, float w, float d, int side, float y, float h)
        {
            bool ns = side % 2 == 0; float sign = side == 0 || side == 3 ? -1 : 1, px = ns ? x : x + sign * w / 2, pz = ns ? z + sign * d / 2 : z;
            b.Box("Beam", px, y, pz, ns ? 1.8f : 0.3f, h + 0.18f, ns ? 0.3f : 1.8f, Kind.Decor); b.Box("Door", px, y, pz, ns ? 1.35f : 0.42f, h, ns ? 0.42f : 1.35f, Kind.Decor);
        }
        static void Wreck(Builder b, float x, float z, string skin, bool burnt)
        {
            var dice = b.Dice; int n = 3 + dice.Int(3);
            for (int i = 0; i < n; i++) { bool ns = dice.Chance(0.5f); float l = dice.Range(1.6f, 5), h = dice.Range(0.8f, burnt ? 3.4f : 6.5f); b.Box(skin, x + dice.Range(-3, 3), -0.3f, z + dice.Range(-3, 3), ns ? l : 0.45f, h + 0.3f, ns ? 0.45f : l); }
            if (burnt) b.Box("Ember", x, -0.12f, z, dice.Range(1.5f, 4), 0.15f, dice.Range(1.5f, 4), Kind.Decor);
            else { b.Plant(x + dice.Range(-2, 2), z + dice.Range(-2, 2), 1.3f); for (int i = 0; i < 3; i++) b.Props.Add(new PropDef { Kind = PropKind.Bush, P = new Vector3(x + dice.Range(-3.5f, 3.5f), 0, z + dice.Range(-3.5f, 3.5f)), Turn = dice.Next() * 360, Size = dice.Range(1, 1.8f), Eras = b.Eras }); }
        }
        /// <summary>Nobody ever lived here: rings of stones and old plants stand where the town would be.</summary>
        static void Stones(Builder b)
        {
            for (int i = 0; i < 20; i++)
            {
                float a = (i * 18 + 9) * Mathf.Deg2Rad, r = i % 2 == 0 ? 17 : 24, x = r * Mathf.Cos(a), z = r * Mathf.Sin(a); if (Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 4) continue;
                b.Eras = Era.From(Era.Dawn, Era.After); if (i % 3 != 0) b.Box(rocks[b.Dna.Biome] == "Planks" ? "Rock" : rocks[b.Dna.Biome], x, -0.4f, z, b.Dice.Range(1.2f, 2.4f), b.Dice.Range(2, 6.5f), b.Dice.Range(1.2f, 2.4f));
                else { b.Eras = Era.From(Era.Beasts, Era.After); b.Plant(x, z, b.Dice.Range(1.5f, 2.3f)); }
                b.Eras = 1 << Era.Ruin; Wreck(b, x, z, "Burnt", true); b.Eras = Era.All;
            }
        }

        static BossDef Arena(Builder b, Frame f, int chapter)
        {
            var dice = b.Dice; int kind = chapter == 3 ? 0 : dice.Int(3);
            for (int i = 0; i < 14; i++) { float a = (i + 0.5f) * Mathf.PI / 7; var p = f.At(17.5f * Mathf.Cos(a), 17.5f * Mathf.Sin(a)); if (Vector2.Distance(p, f.At(-17.5f)) < 5) continue; b.Box("Stone", p.x, -0.4f, p.y, 1.5f, 2.6f + 1.4f * (i % 3), 1.5f); }
            string[] first = { "ענק ", "שומר ", "נחש " }, of = { "האבן", "היער", "החול", "הקרח", "הנבגים", "הגביש", "הלבה", "השורשים", "האלמוג", "הזהב" };
            return new BossDef { Kind = kind, P = new Vector3(f.C.x, 0, f.C.y), Hits = Mathf.Min(7, 2 + chapter / 3), Speed = Mathf.Min(1.8f, 0.85f + chapter * 0.05f), Skin = rocks[b.Dna.Biome] == "Planks" ? "Rock" : rocks[b.Dna.Biome], Name = first[kind] + of[b.Dna.Biome], Seed = dice.Next() * 6 };
        }
        static void Landmark(Builder b, Frame f)
        {
            var dna = b.Dna; var dice = b.Dice; float x = f.C.x, z = f.C.y;
            if (dna.Biome == Dna.Desert || dna.Folk == Dna.Nobody && dna.Biome == Dna.Gold)
            {   // A pyramid that can be climbed.
                b.Eras = Era.From(Era.Ancient, Era.Ruin); for (int i = 0; i < 11; i++) b.Box("Mud", x, i * 1.15f - 0.3f, z, 22 - i * 1.95f, 1.45f, 22 - i * 1.95f); b.Box("Gold", x, 12.4f, z, 1.6f, 1.2f, 1.6f); b.Eras = Era.All;
            }
            else if (dna.Folk == Dna.Nobody) { b.Eras = Era.From(Era.Stone, Era.After); b.Plant(x, z, 5); b.Eras = Era.All; }
            else
            {   // They put up a statue of themselves.
                b.Eras = Era.From(Era.Ancient, Era.Ruin); string who = Folk(dna); float size = dna.Folk == Dna.Dinos ? 2 : 6; b.Box("Stone", x, -0.3f, z, 7, 2.3f, 7); b.Box("Stone", x, 0, z, 9, 0.6f, 9);
                b.Props.Add(new PropDef { Kind = PropKind.Model, Model = who, Skin = dice.Of("Marble", "Gold", "Rock"), P = new Vector3(x, 2, z), Turn = (f.Turn * 90 + 180) % 360, Size = size, Eras = b.Eras }); b.Box(null, x, 2, z, 2.6f, 8, 2.6f); b.Eras = Era.All;
            }
        }
        public static string Folk(Dna d) => d.Folk == Dna.Robots ? "Robot" : d.Folk == Dna.Dinos ? "Dino" : d.Folk == Dna.Fungi ? "Mushroom" : "Person";

        // ---------- the wild ----------
        static void Wild(Builder b, Func<float, float, float> density)
        {
            var taken = new List<Vector2>(); var dice = b.Dice; int alive = Era.From(Era.Beasts, Era.After); float big = 1 + b.Dna.Giant * 0.8f, gap = 3.6f + b.Dna.Giant * 2;
            for (int i = 0; i < 1500; i++)
            {
                float x = dice.Range(-83, 83), z = dice.Range(-83, 83), pick = dice.Next(), size = dice.Range(1.1f, 1.9f), y = b.Ground.At(x, z);
                if (x * x + z * z > 83 * 83 || y < -0.3f || !dice.Chance(density(x, z)) || b.Ground.Slope(x, z).magnitude > 0.7f || taken.Any(p => (p - new Vector2(x, z)).sqrMagnitude < gap * gap)) continue;
                taken.Add(new Vector2(x, z));
                if (pick < 0.72f)
                {
                    // Cities need room: some of the plants are not there while the town is big.
                    b.Eras = dice.Chance(0.2f + 0.3f * Mathf.Max(0, b.Dna.Tech)) ? alive & ~Era.Mask(Era.City, Era.Future) : alive; b.Plant(x, z, size * big);
                    if (dice.Chance(0.45f)) { b.Eras = 1 << Era.Ruin; b.Model("DeadTree", x, z, size * big, dice.Next() * 360); }
                    if (dice.Chance(0.3f)) b.Props.Add(new PropDef { Kind = PropKind.Rock, P = b.Ground.On(x, z, -0.15f), Turn = dice.Next() * 360, Size = size, Eras = 1 << Era.Dawn });
                }
                else b.Props.Add(pick < 0.88f ? new PropDef { Kind = PropKind.Bush, P = b.Ground.On(x, z), Turn = dice.Next() * 360, Size = size * big, Eras = alive } : new PropDef { Kind = PropKind.Rock, P = b.Ground.On(x, z, -0.15f), Turn = dice.Next() * 360, Size = size * 0.55f });
                b.Eras = Era.All;
            }
        }

        static BeastDef[] Beasts(Builder b, Site[] sites)
        {
            var dna = b.Dna; var dice = b.Dice; var all = new List<BeastDef>();
            void Add(int n, string model, int eras, float near, float far, float size, float speed, float fly = 0)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = dice.Next() * 6.283f, r = dice.Range(near, far), loop = Mathf.Min(dice.Range(4, 12), far > 30 ? 12 : 5);
                    all.Add(new BeastDef { Model = model, C = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, R = loop, Speed = speed / loop * dice.Of(1, -1), Phase = dice.Next() * 6.283f, Size = size * dice.Range(0.85f, 1.15f), Fly = fly * dice.Range(0.8f, 1.3f), Eras = eras });
                }
            }
            string who = Folk(dna); float grow = 1 + dna.Giant * 0.5f; int towns = Era.From(Era.Stone, Era.Future);
            Add(6, "Dino", dna.Folk == Dna.Dinos ? Era.From(Era.Beasts, Era.After) : 1 << Era.Beasts, 30, 72, 1.5f * grow, 1.1f); Add(4, "Bird", 1 << Era.Beasts, 10, 60, 2.2f, 4, 17);
            Add(5, "Mammoth", 1 << Era.Stone, 34, 70, grow, 0.8f); Add(5, "Bird", Era.From(Era.Stone, Era.After), 10, 65, 0.6f, 3, 13);
            if (dna.Folk != Dna.Nobody && dna.Folk != Dna.Dinos) Add(9, who, towns, 9, 24, (dna.Folk == Dna.Fungi ? 0.33f : 1) * grow, 1);
            if (dna.Folk == Dna.Dinos) Add(7, "Dino", towns, 9, 22, 0.4f, 1);
            if (dna.Folk == Dna.People) Add(5, "Robot", Era.Mask(Era.Future), 9, 24, 1, 1.4f);
            if (dna.Folk == Dna.Robots) Add(3, "Robot", 1 << Era.After, 9, 24, 1, 0.5f);
            return all.ToArray();
        }
    }
}
