using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>The special map (the visitor from the fourth dimension), and the tools that build every world.</summary>
    public static partial class Levels
    {
        static Level special;
        public static Level Special => special ??= Town();

        // ---------- helpers ----------
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float Dist(float x, float z, float cx, float cz) => new Vector2(x - cx, z - cz).magnitude;
        static float Hills(float x, float z) => 1.7f + 1.5f * Mathf.Sin(x * 0.062f + 1) * Mathf.Cos(z * 0.055f) + 0.9f * Mathf.Sin(x * 0.11f - z * 0.09f + 2) + 0.35f * Mathf.Sin(x * 0.27f + z * 0.23f);
        static float Hill(float x, float z, float cx, float cz, float r, float h) { float d = Dist(x, z, cx, cz) / r; return d >= 1 ? 0 : h * (1 - d * d) * (1 - d * d); }
        static float Mountains(float x, float z, float from)
        {
            float a = Mathf.Atan2(z, x), r = new Vector2(x, z).magnitude - from - 2.5f * Mathf.Sin(a * 5) - 1.5f * Mathf.Sin(a * 11 + 1);
            return r <= 0 ? 0 : Mathf.Min(r * 1.7f, 20 + 9 * Mathf.Sin(a * 7) + 5 * Mathf.Sin(a * 13 + 2) + 2 * Mathf.Sin(x * 0.2f) + Mathf.Min(r * 0.06f, 8));
        }
        /// <summary>1 in open land, 0 in the flat places (x, z, radius).</summary>
        static float Open(float x, float z, Vector3[] flats) { float m = 1; foreach (var f in flats) m *= Smooth(f.z, f.z + 14, Dist(x, z, f.x, f.y)); return m; }
        static float Trail(float x, float z, Vector2[][] trails, float width)
        {
            float best = 100; var p = new Vector2(x, z);
            foreach (var t in trails)
                for (int i = 0; i + 1 < t.Length; i++)
                {
                    var d = t[i + 1] - t[i]; float k = Mathf.Clamp01(Vector2.Dot(p - t[i], d) / d.sqrMagnitude);
                    best = Mathf.Min(best, (p - t[i] - d * k).magnitude);
                }
            best += 0.5f * Mathf.Sin(x * 0.7f) * Mathf.Cos(z * 0.6f);
            return 1 - Smooth(width * 0.7f, width * 1.5f, best);
        }
        static Vector2[] Line(params float[] xz) => Enumerable.Range(0, xz.Length / 2).Select(i => new Vector2(xz[2 * i], xz[2 * i + 1])).ToArray();

        /// <summary>Collects the things that stand on the land.</summary>
        class Builder
        {
            public Dice Dice; public Dna Dna; public int Eras = Era.All;      // the ages in which the next things exist
            public readonly List<BoxDef> Boxes = new List<BoxDef>(); public readonly List<PropDef> Props = new List<PropDef>();
            public Ground Ground; uint seed = 7;
            /// <summary>What the next things rise and sink with, if anything.</summary>
            public Lot Lot; public readonly List<Lot> Lots = new List<Lot>();
            public Lot Hang(float deep, Func<Snap, float> much) { Lot = new Lot { Deep = deep, Much = much }; Lots.Add(Lot); return Lot; }
            public float Random() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 16777216f; }

            /// <summary>A box by the middle of its bottom face.</summary>
            public BoxDef Box(string skin, float x, float y, float z, float w, float h, float d, Kind kind = Kind.Solid, Func<WorldState, bool> when = null)
            { var b = new BoxDef { Kind = kind, Skin = skin, P = new Vector3(x, y + h / 2, z), S = new Vector3(w, h, d), When = when, Eras = Eras, Lot = Lot }; Boxes.Add(b); return b; }

            /// <summary>A closed glass case on a foot; the view draws the glass.</summary>
            public void Case(Vector3 p) { Box("Stone", p.x, 0, p.z, 0.9f, 0.55f, 0.9f); Box(null, p.x, 0.55f, p.z, 0.8f, 0.9f, 0.8f); Box("Beam", p.x, 1.45f, p.z, 0.9f, 0.1f, 0.9f); }
            public readonly List<(Vector3, string)> Cages = new List<(Vector3, string)>();
            /// <summary>A violet box, solid in W too, that is gone once the flag is set.</summary>
            public void Cage(float x, float z, string flag)
            {
                Func<WorldState, bool> shut = s => !s.Flags.Contains(flag); Cages.Add((new Vector3(x, 1, z), flag));
                Box(null, x, -0.2f, z, 1.8f, 2.4f, 1.8f, Kind.Wall4, shut);
                foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Box("Violet", x + i * 0.85f, -0.2f, z + k * 0.85f, 0.16f, 2.3f, 0.16f, Kind.Decor, shut);
                foreach (float y in new[] { 0f, 2.05f }) Box("Violet", x, y, z, 1.95f, 0.15f, 1.95f, Kind.Decor, shut);
            }
            /// <summary>A wall ring. Sides: 0 south, 1 east, 2 north, 3 west; one side may have a gap in its middle.</summary>
            public void Ring(string skin, float x, float y, float z, float w, float h, float d, float t, int side = -1, float gap = 1.6f, float gapH = 2.5f, Kind kind = Kind.Solid)
            {
                for (int s = 0; s < 4; s++)
                {
                    bool ns = s % 2 == 0; float len = ns ? w : d - 2 * t, sign = s == 0 || s == 3 ? -1 : 1;
                    float cx = ns ? x : x + sign * (w - t) / 2, cz = ns ? z + sign * (d - t) / 2 : z;
                    void Part(float off, float l, float y0, float hh) { if (l > 0 && hh > 0) Box(skin, cx + (ns ? off : 0), y0, cz + (ns ? 0 : off), ns ? l : t, hh, ns ? t : l, kind); }
                    if (s != side) { Part(0, len, y, h); continue; }
                    float part = (len - gap) / 2;
                    Part(-(gap + part) / 2, part, y, h); Part((gap + part) / 2, part, y, h); Part(0, gap, y + gapH, h - gapH);
                }
            }
            /// <summary>A real house with a room inside. door: its side, or -1 for a house without a door.</summary>
            public void House(float x, float z, float w, float d, float h, int door, string wall = "Wall", string roof = "Roof")
            {
                float y = Ground.At(x, z); const float t = 0.3f;
                Box("Stone", x, y - 0.6f, z, w + 0.3f, 0.75f, d + 0.3f);
                Box("Floor", x, y + 0.15f, z, w - 2 * t, 0.03f, d - 2 * t);
                Ring(wall, x, y + 0.15f, z, w, h, d, t, door);
                foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Box("Beam", x + i * w / 2, y + 0.15f, z + k * d / 2, 0.34f, h, 0.34f, Kind.Decor);
                foreach (int k in new[] { -1, 1 })
                {
                    Box("Beam", x, y + h - 0.05f, z + k * d / 2, w, 0.24f, 0.36f, Kind.Decor); Box("Beam", x + k * w / 2, y + h - 0.05f, z, 0.36f, 0.24f, d, Kind.Decor);
                }
                for (int s = 0; s < 4; s++)
                {
                    bool ns = s % 2 == 0; float sign = s == 0 || s == 3 ? -1 : 1, off = (ns ? w : d) * 0.29f;
                    foreach (int k in new[] { -1, 1 })
                        Box("Window", x + (ns ? k * off : sign * (w / 2 + 0.01f)), y + 1.25f, z + (ns ? sign * (d / 2 + 0.01f) : k * off), ns ? 1.05f : 0.1f, 1.15f, ns ? 0.1f : 1.05f, Kind.Decor);
                    if (s != door) continue;
                    foreach (int k in new[] { -1, 1 }) Box("Beam", x + (ns ? k * 0.9f : sign * w / 2), y + 0.15f, z + (ns ? sign * d / 2 : k * 0.9f), 0.22f, 2.5f, 0.22f, Kind.Decor);
                    Box("Beam", x + (ns ? 0 : sign * w / 2), y + 2.6f, z + (ns ? sign * d / 2 : 0), ns ? 2.2f : 0.3f, 0.24f, ns ? 0.3f : 2.2f, Kind.Decor);
                    Box("Stone", x + (ns ? 0 : sign * (w / 2 + 0.5f)), y - 0.5f, z + (ns ? sign * (d / 2 + 0.5f) : 0), ns ? 1.8f : 0.9f, 0.58f, ns ? 0.9f : 1.8f);
                }
                Gable(roof, x, y + 0.15f + h, z, w + 0.9f, d + 0.9f, Mathf.Min(w, d) * 0.42f);
            }
            /// <summary>A roof: one drawn prism over a hidden staircase of boxes, so it can be walked on.</summary>
            public void Gable(string skin, float x, float y, float z, float w, float d, float rise)
            {
                Box(skin, x, y, z, w, rise, d, Kind.Decor); int n = Mathf.CeilToInt(rise / 0.36f);
                for (int i = 0; i < n; i++)
                {
                    float k = 1 - (i + 0.5f) / n; bool alongX = w >= d;
                    Box(null, x, y + i * rise / n, z, alongX ? w : w * k, rise / n, alongX ? d * k : d);
                }
            }
            /// <summary>A house that is only a shell; its model is drawn by the view.</summary>
            public void Cottage(float x, float z, float turn, float size)
            {
                float y = Ground.At(x, z); Props.Add(new PropDef { Kind = PropKind.House, P = new Vector3(x, y, z), Turn = turn, Size = size, Eras = Eras, Lot = Lot });
                Box(null, x, y, z, 2.9f * size, 2.05f * size, 2.9f * size);
                for (int i = 0; i < 5; i++) { float k = 3.5f * size * (0.9f - i * 0.2f); bool alongX = Mathf.Abs(Mathf.Repeat(turn, 180)) < 45 || Mathf.Repeat(turn, 180) > 135;
                    Box(null, x, y + (2.05f + i * 0.27f) * size, z, alongX ? 3.5f * size : k, 0.27f * size, alongX ? k : 3.5f * size); }
            }
            public void Tree(float x, float z, float size, int variant)
            {
                float y = Ground.At(x, z); Props.Add(new PropDef { Kind = PropKind.Tree, P = new Vector3(x, y - 0.05f, z), Turn = Random() * 360, Size = size, Variant = variant, Eras = Eras, Lot = Lot });
                Box(null, x, y - 0.5f, z, 0.45f * size, 3.6f * size, 0.45f * size);
            }
            public void Model(string model, float x, float z, float size, float turn) => Props.Add(new PropDef { Kind = PropKind.Model, Model = model, P = Ground.On(x, z, -0.05f), Turn = turn, Size = size, Eras = Eras, Lot = Lot });
            /// <summary>A tall plant of this land, with its trunk.</summary>
            public void Plant(float x, float z, float size)
            {
                string m = null; float w = 0.45f, h = 3.6f, r = Dice.Next();
                switch (Dna.Biome)
                {
                    case Dna.Forest: size *= 1.3f; if (r < 0.5f) m = "Pine"; break;
                    case Dna.Desert: m = r < 0.7f ? "Cactus" : "Palm"; break;
                    case Dna.Ice: m = r < 0.75f ? "Pine" : "Spike"; break;
                    case Dna.Mushroom: m = "Mushroom"; size *= 0.5f + r; w = 0.7f; break;
                    case Dna.Crystal: m = "Spike"; size *= 0.6f + r; w = 1; break;
                    case Dna.Volcano: m = r < 0.75f ? "DeadTree" : "Spike"; break;
                    case Dna.Jungle: size *= 1.15f; if (r < 0.6f) m = "Palm"; break;
                    case Dna.Coral: m = "Coral"; w = 0.6f; h = 2.4f; break;
                }
                if (m == null) { Tree(x, z, size, (int)(Dice.Next() * 3)); return; }
                Model(m, x, z, size, Dice.Next() * 360); Box(null, x, Ground.At(x, z) - 0.5f, z, w * size, h * size, w * size);
            }
            /// <summary>Trees, bushes and rocks in the free places, always the same ones.</summary>
            public void Wild(int tries, float radius, float gap, Func<float, float, float> density)
            {
                var taken = new List<Vector2>();
                for (int i = 0; i < tries; i++)
                {
                    float x = (Random() * 2 - 1) * radius, z = (Random() * 2 - 1) * radius, pick = Random(), size = 1.15f + Random() * 0.75f;
                    if (x * x + z * z > radius * radius || Random() > density(x, z) || Ground.Slope(x, z).magnitude > 0.7f || taken.Any(p => (p - new Vector2(x, z)).sqrMagnitude < gap * gap)) continue;
                    if (Boxes.Any(b => b.Skin != null && Mathf.Abs(b.P.x - x) < b.S.x / 2 + 2.5f && Mathf.Abs(b.P.z - z) < b.S.z / 2 + 2.5f)) continue;
                    taken.Add(new Vector2(x, z));
                    if (pick < 0.68f) { if (Dna == null) Tree(x, z, size, (int)(Random() * 3)); else Plant(x, z, size); }
                    else Props.Add(new PropDef { Kind = pick < 0.9f ? PropKind.Bush : PropKind.Rock, P = Ground.On(x, z, pick < 0.9f ? 0 : -0.15f), Turn = Random() * 360, Size = pick < 0.9f ? size : size * 0.55f });
                }
            }
        }

        static float HourOf(float t) => Mathf.Repeat(8 + t * 24 / Level.Day, 24);
        /// <summary>0 by day, 1 from 21 to 3.</summary>
        public static float Night(float t) { float fromMidnight = Mathf.Abs(Mathf.Repeat(HourOf(t) + 12, 24) - 12); return 1 - Smooth(3, 4.5f, fromMidnight); }

        // ---------- the visitor from the fourth dimension ----------
        static Level Town()
        {
            var flats = new[] { new Vector3(0, 0, 40), new Vector3(-54, 2, 11), new Vector3(55, -14, 9), new Vector3(-46, -34, 9) };
            var g = new Ground((x, z) => (Hills(x, z) * 1.25f + Hill(x, z, 52, 30, 20, 6)) * Open(x, z, flats) + Mountains(x, z, 78));
            var b = new Builder { Ground = g }; var level = new Level { Name = TownName, FourD = true, StartHour = 16.6f, Spawn = g.On(0, -48), Portal = g.On(0, 0), Ground = g, Radius = 84 };

            // A town where nobody needs doors.
            const float wall = 31;
            b.Ring("Stone", 0, -0.4f, 0, 2 * wall, 5.4f, 2 * wall, 1.2f);
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) { b.Box("Stone", i * wall, -0.4f, k * wall, 5, 8, 5); b.Box("Stone", i * wall, 7.6f, k * wall, 5.7f, 0.7f, 5.7f, Kind.Decor); }
            for (int i = -14; i <= 14; i++) foreach (int k in new[] { -1, 1 })
            { b.Box("Stone", i * 2, 5, k * (wall - 0.6f), 1, 0.8f, 1.2f, Kind.Decor); b.Box("Stone", k * (wall - 0.6f), 5, i * 2, 1.2f, 0.8f, 1, Kind.Decor); }

            b.House(-4, -21, 6.5f, 5.5f, 3, -1); b.House(17, -20, 6, 7.5f, 3, -1); b.House(-21, 4, 6, 7, 3, -1); b.House(22, -3, 6, 7.5f, 3.4f, -1); b.House(-20, 19, 8, 6.5f, 3, -1);
            level.Shards = new[] {
                Hide(b, level, Riddle.House, -16, -13), Hide(b, level, Riddle.Chest, 9, -7), Hide(b, level, Riddle.Vault, 18, 13), Hide(b, level, Riddle.Rock, -54, 2), Hide(b, level, Riddle.Keep, -1, 19),
                Hide(b, level, Riddle.Sky, 9, -25), Hide(b, level, Riddle.Buttons, -11, -3.5f), Hide(b, level, Riddle.Mirror, 17, 23), Hide(b, level, Riddle.Giant, 54, -14), Hide(b, level, Riddle.Mouse, -46, -34) };

            var trails = new[] { Line(0, -70, 0, -32), Line(0, -30, 0, 10), Line(-30, 2, 28, 2), Line(-32, 2, -47, 2), Line(-8, 2, -14, -8), Line(6, 2, 13, 12), Line(32, 2, 40, -4, 52, -13), Line(-36, 2, -40, -20, -40, -34) };
            float Path(float x, float z) => Mathf.Max(Trail(x, z, trails, 1.3f), 1 - Smooth(8.5f, 10, Dist(x, z, 0, 0)));
            b.Wild(1500, 80, 3.4f, (x, z) => Path(x, z) > 0.02f || Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 36 && !(Mathf.Abs(x) > 24 && Mathf.Abs(z) > 24 && Mathf.Abs(x) < 28 && Mathf.Abs(z) < 28) || Dist(x, z, -54, 2) < 10 || Dist(x, z, 0, -48) < 5 || Dist(x, z, 55, -14) < 9 || Dist(x, z, -46, -34) < 9
                ? 0 : 0.15f + 0.85f * Smooth(0.35f, 0.6f, Mathf.PerlinNoise(x * 0.055f + 30, z * 0.055f + 11)));

            level.Path = Path; level.Boxes = b.Boxes.ToArray(); level.Props = b.Props.ToArray(); level.Cages = b.Cages.ToArray(); return level;
        }
    }
}
