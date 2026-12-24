using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>The two maps: the regular game and the visitor from the fourth dimension.</summary>
    public static class Levels
    {
        static Level[] all;
        public static Level[] All => all ??= new[] { Valley(), Town() };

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
            public readonly List<BoxDef> Boxes = new List<BoxDef>(); public readonly List<PropDef> Props = new List<PropDef>();
            public Ground Ground; uint seed = 7;
            public float Random() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 16777216f; }

            /// <summary>A box by the middle of its bottom face.</summary>
            public BoxDef Box(string skin, float x, float y, float z, float w, float h, float d, Kind kind = Kind.Solid, Func<WorldState, bool> when = null)
            { var b = new BoxDef { Kind = kind, Skin = skin, P = new Vector3(x, y + h / 2, z), S = new Vector3(w, h, d), When = when }; Boxes.Add(b); return b; }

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
            void Gable(string skin, float x, float y, float z, float w, float d, float rise)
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
                float y = Ground.At(x, z); Props.Add(new PropDef { Kind = PropKind.House, P = new Vector3(x, y, z), Turn = turn, Size = size });
                Box(null, x, y, z, 2.9f * size, 2.05f * size, 2.9f * size);
                for (int i = 0; i < 5; i++) { float k = 3.5f * size * (0.9f - i * 0.2f); bool alongX = Mathf.Abs(Mathf.Repeat(turn, 180)) < 45 || Mathf.Repeat(turn, 180) > 135;
                    Box(null, x, y + (2.05f + i * 0.27f) * size, z, alongX ? 3.5f * size : k, 0.27f * size, alongX ? k : 3.5f * size); }
            }
            public void Tree(float x, float z, float size, int variant)
            {
                float y = Ground.At(x, z); Props.Add(new PropDef { Kind = PropKind.Tree, P = new Vector3(x, y - 0.05f, z), Turn = Random() * 360, Size = size, Variant = variant });
                Box(null, x, y - 0.5f, z, 0.45f * size, 3.6f * size, 0.45f * size);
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
                    if (pick < 0.68f) Tree(x, z, size, (int)(Random() * 3));
                    else Props.Add(new PropDef { Kind = pick < 0.9f ? PropKind.Bush : PropKind.Rock, P = Ground.On(x, z, pick < 0.9f ? 0 : -0.15f), Turn = Random() * 360, Size = pick < 0.9f ? size : size * 0.55f });
                }
            }
        }

        // ---------- the regular game ----------
        static Level Valley()
        {
            const float lakeX = 52, lakeZ = 22, mesaX = 8, mesaZ = 62, fortX = 50, fortZ = -42, nodeX = -27, nodeZ = 6, towerX = -24, towerZ = 27;
            float River(float z) => -50 + 4 * Mathf.Sin(z * 0.05f);
            var flats = new[] { new Vector3(0, 2, 23), new Vector3(nodeX, nodeZ, 6), new Vector3(towerX, towerZ, 8), new Vector3(4, -52, 15), new Vector3(fortX, fortZ, 18), new Vector3(8, 46, 9), new Vector3(27, 22, 5), new Vector3(-70, 4, 4) };
            float Shape(float x, float z)
            {
                float lake = Dist(x, z, lakeX, lakeZ), river = Mathf.Abs(x - River(z)), mesa = Dist(x, z, mesaX, mesaZ);
                float h = (Hills(x, z) + Hill(x, z, -22, -44, 20, 7) + Hill(x, z, 34, 58, 17, 5)) * Open(x, z, flats) * Smooth(13, 30, river) * Smooth(27, 40, lake);
                h += Mountains(x, z, 82);
                h = Mathf.Max(h, Mathf.Min(7.6f, (12.5f - mesa) * 2.2f));
                h = Mathf.Min(h, Mathf.Lerp(-4.2f, 0, (river - 7.5f) / 5.5f) + Mathf.Max(0, river - 13) * 2.5f);
                if (lake < 27)
                {
                    h = Mathf.Min(h, Mathf.Lerp(-4.5f, 0, (lake - 19) / 7));
                    h = Mathf.Max(h, Mathf.Min(0.7f, 0.7f - (lake - 4.5f) * 0.85f));                                            // the island
                    if (x < lakeX) h = Mathf.Max(h, -1.95f - Mathf.Max(0, Mathf.Abs(z - lakeZ) - 1.6f) * 1.6f);   // the sand bar
                }
                return h;
            }
            var g = new Ground(Shape); var b = new Builder { Ground = g };

            // The village, with two open houses and a way up to a roof.
            b.House(-13, 8, 6.5f, 8.5f, 3, 1); b.House(13, 9, 6, 7.5f, 3, 3);
            b.Cottage(-14, -7, 90, 1.4f); b.Cottage(13.5f, -5, 270, 1.4f); b.Cottage(-7, 21, 180, 1.4f); b.Cottage(8, 22, 180, 1.4f); b.Cottage(20, 1, 270, 1.4f);
            b.Box("Planks", -7.9f, 0, 14, 1.4f, 1.2f, 1.4f); b.Box("Planks", -8.2f, 0, 11.7f, 1.7f, 2.4f, 1.7f); b.Box("Planks", -6.5f, 0, 14.6f, 0.9f, 0.6f, 0.9f);

            // A choice: a bridge over the river, or a tower to climb.
            bool Bridge(WorldState s) => s.Choice("build") == 0; bool Tower(WorldState s) => s.Choice("build") == 1;
            float bx = River(4);
            b.Box("Planks", bx, 0.05f, 4, 30, 0.3f, 3.2f, Kind.Solid, Bridge);
            foreach (int k in new[] { -1, 1 })
            {
                b.Box("Beam", bx, 1.15f, 4 + k * 1.6f, 30, 0.14f, 0.16f, Kind.Decor, Bridge);
                for (int i = 0; i <= 10; i++) b.Box("Beam", bx - 15 + i * 3, i % 2 == 0 ? -4.6f : 0.05f, 4 + k * 1.6f, 0.26f, i % 2 == 0 ? 5.9f : 1.2f, 0.26f, Kind.Decor, Bridge);
            }
            b.Box("Planks", towerX, 0, towerZ, 2.6f, 8.4f, 2.6f, Kind.Solid, Tower);
            b.Box("Beam", towerX, 8.2f, towerZ, 3, 0.25f, 3, Kind.Decor, Tower);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3; float x = towerX + 2.5f * Mathf.Cos(a), z = towerZ + 2.5f * Mathf.Sin(a), top = 1.3f * (i + 1);
                b.Box("Planks", x, top - 0.25f, z, 2, 0.25f, 2, Kind.Solid, Tower); b.Box("Beam", x, 0, z, 0.24f, top - 0.25f, 0.24f, Kind.Decor, Tower);
            }

            // Stones that stand only at night, in front of the cliff.
            for (int i = 0; i < 5; i++)
            {
                float top = 1.35f * (i + 1);
                var s = b.Box("Rock", mesaX, 0.02f, mesaZ - 20.8f + i * 2.6f, 2, top, 2);
                s.P.y = top / 2 - 0.02f; s.Move = t => new Vector3(0, -(top + 0.15f) * (1 - Night(t)), 0);
            }

            // The fort: the guard opens either the outer gate or the inner one.
            float fy = -0.3f;
            b.Ring("Stone", fortX, fy, fortZ, 24, 5.3f, 24, 1, 3, 3.2f, 3.9f); b.Ring("Stone", fortX, fy, fortZ, 11, 5.3f, 11, 0.8f, 2, 3, 3.7f);
            b.Box("Door", fortX - 11.5f, 0, fortZ, 0.3f, 3.6f, 3.2f, Kind.Solid, s => s.Choice("gate") != 0);
            b.Box("Door", fortX, 0, fortZ + 5.1f, 3, 3.4f, 0.3f, Kind.Solid, s => s.Choice("gate") != 1);
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) { b.Box("Stone", fortX + i * 11.5f, fy, fortZ + k * 11.5f, 3, 6.6f, 3); b.Box("Stone", fortX + i * 11.5f, 6.3f, fortZ + k * 11.5f, 3.5f, 0.5f, 3.5f, Kind.Decor); }
            for (int i = -5; i <= 5; i++) foreach (int k in new[] { -1, 1 })
            { b.Box("Stone", fortX + i * 1.9f, 5, fortZ + k * 11.5f, 0.9f, 0.7f, 1, Kind.Decor); b.Box("Stone", fortX + k * 11.5f, 5, fortZ + i * 1.9f, 1, 0.7f, 0.9f, Kind.Decor); }

            var trails = new[] { Line(0, -10, 0, 12), Line(0, 0, -20, 3, nodeX, nodeZ, -36, 4), Line(-66, 4, -73, 4), Line(nodeX, nodeZ, towerX - 1, towerZ - 6), Line(0, 8, 2, 28, 8, 39),
                Line(4, 2, 18, 14, 28, 22), Line(0, -8, 2, -26, 4, -40), Line(2, -26, 18, -36, 38, -42) };
            float Path(float x, float z) => Mathf.Max(Trail(x, z, trails, 1.1f), 1 - Smooth(6.5f, 8, Dist(x, z, 0, 2) + 0.4f * Mathf.Sin(x) * Mathf.Cos(z)));
            b.Wild(1500, 83, 3.6f, (x, z) =>
                g.At(x, z) < 0.03f && (Mathf.Abs(x - River(z)) < 15 || Dist(x, z, lakeX, lakeZ) < 28) || Path(x, z) > 0.02f || Dist(x, z, 0, 2) < 20 || Dist(x, z, 4, -52) < 13 || Dist(x, z, 8, 46) < 9 || Dist(x, z, mesaX, mesaZ) < 13
                || Dist(x, z, towerX, towerZ) < 7 || Dist(x, z, nodeX, nodeZ) < 5 || Mathf.Max(Mathf.Abs(x - fortX), Mathf.Abs(z - fortZ)) < 15 || Mathf.Abs(z - 4) < 4 && x < -20 ? 0 : 0.12f + 0.88f * Smooth(0.35f, 0.65f, Mathf.PerlinNoise(x * 0.05f + 9, z * 0.05f + 4)));

            return new Level
            {
                Name = "עמק הזמן", Spawn = g.On(0, -7), SpawnYaw = 0, Portal = g.On(0, 14), Ground = g, Radius = 88, Path = Path,
                Water = t => -1.4f - 0.9f * Mathf.Cos((HourOf(t) - 4) * Mathf.PI / 12), HighWater = -0.5f,
                Boxes = b.Boxes.ToArray(), Props = b.Props.ToArray(),
                Nodes = new[] {
                    new NodeDef { Id = "build", Label = "מה לבנות כאן?", P = g.On(nodeX, nodeZ), Options = new[] { "גשר מעל הנהר", "מגדל תצפית" } },
                    new NodeDef { Id = "gate", Label = "איזה שער ייפתח?", P = g.On(fortX - 16, fortZ + 3), Options = new[] { "השער החיצוני", "השער הפנימי" } } },
                Shards = new[] {
                    new ShardDef { P = new Vector3(-13, 6.7f, 9), HintAt = new Vector3(-8, 0, 13), HintR = 7, Hint = "הגביש על הגג. מטפסים על הארגזים" },
                    new ShardDef { P = g.On(lakeX, lakeZ, 1), HintAt = new Vector3(27, 0, 22), HintR = 12, Hint = "המים יורדים בלילה ועולים ביום. הליכה אחורה מחזירה את השעון" },
                    new ShardDef { P = new Vector3(mesaX, 8.6f, mesaZ), HintAt = new Vector3(8, 0, 42), HintR = 12, Hint = "האבנים יוצאות מהאדמה רק בלילה. הליכה הצידה עוצרת את השעון" },
                    new ShardDef { P = new Vector3(4, 1.1f, -52), Move = t => new Vector3(9 * Mathf.Cos(t * 0.7f), 0, 9 * Mathf.Sin(t * 0.7f)), HintAt = new Vector3(4, 0, -52), HintR = 17, Hint = "הגביש זז רק כשהזמן זז. הליכה הצידה עוצרת אותו" },
                    new ShardDef { P = g.On(-73, 4, 1), HintAt = new Vector3(-36, 0, 4), HintR = 8, Hint = "את הנהר חוצים בגשר. הוא קיים רק בקו זמן אחד" },
                    new ShardDef { P = new Vector3(towerX, 9.4f, towerZ), HintAt = new Vector3(towerX, 0, towerZ), HintR = 8, Hint = "המגדל קיים רק בקו זמן אחד" },
                    new ShardDef { P = g.On(fortX, fortZ, 1), HintAt = new Vector3(fortX, 0, fortZ), HintR = 18, Hint = "בכל קו זמן רק שער אחד פתוח" } },
            };
        }
        static float HourOf(float t) => Mathf.Repeat(8 + t * 24 / Level.Day, 24);
        /// <summary>0 by day, 1 from 21 to 3.</summary>
        public static float Night(float t) { float fromMidnight = Mathf.Abs(Mathf.Repeat(HourOf(t) + 12, 24) - 12); return 1 - Smooth(3, 4.5f, fromMidnight); }

        // ---------- the visitor from the fourth dimension ----------
        static Level Town()
        {
            var flats = new[] { new Vector3(0, 0, 40), new Vector3(-54, 2, 11), new Vector3(55, -14, 9), new Vector3(-46, -34, 9) };
            var g = new Ground((x, z) => (Hills(x, z) * 1.25f + Hill(x, z, 52, 30, 20, 6)) * Open(x, z, flats) + Mountains(x, z, 78));
            var b = new Builder { Ground = g };

            // A town where nobody needs doors.
            const float wall = 31;
            b.Ring("Stone", 0, -0.4f, 0, 2 * wall, 5.4f, 2 * wall, 1.2f);
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) { b.Box("Stone", i * wall, -0.4f, k * wall, 5, 8, 5); b.Box("Stone", i * wall, 7.6f, k * wall, 5.7f, 0.7f, 5.7f, Kind.Decor); }
            for (int i = -14; i <= 14; i++) foreach (int k in new[] { -1, 1 })
            { b.Box("Stone", i * 2, 5, k * (wall - 0.6f), 1, 0.8f, 1.2f, Kind.Decor); b.Box("Stone", k * (wall - 0.6f), 5, i * 2, 1.2f, 0.8f, 1, Kind.Decor); }

            b.House(-16, -13, 9, 7.5f, 3.2f, -1); b.House(-4, -21, 6.5f, 5.5f, 3, -1); b.House(17, -20, 6, 7.5f, 3, -1); b.House(-21, 4, 6, 7, 3, -1); b.House(22, -3, 6, 7.5f, 3.4f, -1); b.House(-20, 19, 8, 6.5f, 3, -1);
            // A closed chest on the square.
            b.Box("Chest", 9, 0, -7, 2, 1.3f, 2);
            // The violet vault: solid in W too, with one narrow slit.
            b.Ring("Violet", 18, -0.2f, 13, 8, 4, 8, 0.7f, 3, 0.4f, 9, Kind.Wall4); b.Box("Violet", 18, 3.8f, 13, 8.4f, 0.5f, 8.4f, Kind.Wall4);
            // A rock in the woods with a room inside.
            float ry = g.At(-54, 2) - 0.5f;
            b.Ring("Rock", -54, ry, 2, 11, 4.4f, 11, 2.6f); b.Box("Rock", -54, ry + 4.4f, 2, 9.4f, 1.6f, 9.6f); b.Box("Rock", -53.2f, ry + 6, 2.6f, 6, 1.2f, 6.4f); b.Box("Rock", -59.5f, ry, 4, 3, 2.6f, 6); b.Box("Rock", -51, ry, -3.8f, 6, 3, 2.6f);
            // The keep: stone outside, violet inside, a chest in the middle.
            b.Ring("Stone", -1, -0.4f, 19, 17, 7.4f, 15, 1); b.Ring("Violet", -1, -0.2f, 19, 8, 4, 8, 0.7f, 2, 0.4f, 9, Kind.Wall4); b.Box("Violet", -1, 3.8f, 19, 8.4f, 0.5f, 8.4f, Kind.Wall4);
            b.Box("Chest", -1, 0, 18, 2, 1.3f, 2);
            for (int i = -4; i <= 4; i++) foreach (int k in new[] { -1, 1 }) b.Box("Stone", -1 + i * 2, 7, 19 + k * 7, 1, 0.8f, 1, Kind.Decor);

            // Flying: a closed room on a pole.
            b.Box("Stone", 9, -0.3f, -25, 1.3f, 12.3f, 1.3f); b.Box("Floor", 9, 12, -25, 5, 0.3f, 5); b.Ring("Wall", 9, 12.3f, -25, 5, 3, 5, 0.3f); b.Box("Planks", 9, 15.3f, -25, 5.6f, 0.3f, 5.6f);
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) b.Box("Beam", 9 + i * 2.5f, 12.1f, -25 + k * 2.5f, 0.34f, 3.3f, 0.34f, Kind.Decor);
            // Several fingers: three buttons, each in its own closed glass case.
            var buttons = Enumerable.Range(0, 3).Select(i => new Vector3(-11 + 2.2f * Mathf.Sin(i * 2.094f), 1, -3.5f + 2.2f * Mathf.Cos(i * 2.094f))).ToArray();
            foreach (var p in buttons) b.Case(p); b.Cage(-6, -4.5f, "buttons");
            // The mirror: a left glove, and a place for a right one.
            var glove = new Vector3(13, 1, 23); var mould = new Vector3(21, 1, 23); b.Case(glove); b.Case(mould); b.Cage(25, 21, "glove");
            // The giant's stone, in the field east of the town.
            b.Box("Stone", 54, -0.35f, -14, 3.4f, 0.5f, 3.4f); b.Cage(59, -14, "plate");
            // A violet house for mice, in the field to the south-west.
            b.Ring("Violet", -46, -0.2f, -34, 8, 3, 8, 0.7f, 1, 0.8f, 1, Kind.Wall4); b.Box("Violet", -46, 2.8f, -34, 8.4f, 0.5f, 8.4f, Kind.Wall4);

            var trails = new[] { Line(0, -70, 0, -32), Line(0, -30, 0, 10), Line(-30, 2, 28, 2), Line(-32, 2, -47, 2), Line(-8, 2, -14, -8), Line(6, 2, 13, 12), Line(32, 2, 40, -4, 52, -13), Line(-36, 2, -40, -20, -40, -34) };
            float Path(float x, float z) => Mathf.Max(Trail(x, z, trails, 1.3f), 1 - Smooth(8.5f, 10, Dist(x, z, 0, 0)));
            b.Wild(1500, 80, 3.4f, (x, z) => Path(x, z) > 0.02f || Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 36 && !(Mathf.Abs(x) > 24 && Mathf.Abs(z) > 24 && Mathf.Abs(x) < 28 && Mathf.Abs(z) < 28) || Dist(x, z, -54, 2) < 10 || Dist(x, z, 0, -48) < 5 || Dist(x, z, 55, -14) < 9 || Dist(x, z, -46, -34) < 9
                ? 0 : 0.15f + 0.85f * Smooth(0.35f, 0.6f, Mathf.PerlinNoise(x * 0.055f + 30, z * 0.055f + 11)));

            return new Level
            {
                Name = "עיר בלי דלתות", FourD = true, StartHour = 16.6f, Spawn = g.On(0, -48), SpawnYaw = 0, Portal = g.On(0, 0), Ground = g, Radius = 84, Path = Path,
                Boxes = b.Boxes.ToArray(), Props = b.Props.ToArray(),
                Shards = new[] {
                    new ShardDef { P = new Vector3(-16, 1.2f, -13), HintAt = new Vector3(-16, 0, -13), HintR = 9, Hint = "אין דלת. מחזיקים Shift ונכנסים דרך הקיר" },
                    new ShardDef { P = new Vector3(9, 0.65f, -7), HintAt = new Vector3(9, 0, -7), HintR = 5, Hint = "התיבה סגורה בתלת־ממד. F מושיט יד סביב הדופן ומוציא מה שבפנים" },
                    new ShardDef { P = new Vector3(18, 1, 13), HintAt = new Vector3(18, 0, 13), HintR = 9, Hint = "קיר סגול קיים גם בממד הרביעי. E מסובב אותך לצד הדק, ואז נכנסים בחריץ" },
                    new ShardDef { P = new Vector3(-54, g.At(-54, 2) + 1, 2), HintAt = new Vector3(-54, 0, 2), HintR = 13, Hint = "יש חדר בתוך הסלע. עם Shift רואים מה יש בתוך כל דבר" },
                    new ShardDef { P = new Vector3(-1, 0.65f, 18), HintAt = new Vector3(-1, 0, 19), HintR = 12, Hint = "כאן צריך כמה כוחות: Shift, אחר כך E, ובסוף F" },
                    new ShardDef { P = new Vector3(9, 13.2f, -25), HintAt = new Vector3(9, 0, -25), HintR = 8, Hint = "חדר סגור באוויר. מחזיקים Shift, מסתכלים למעלה והולכים: מחוץ לעולם אין כוח משיכה" },
                    new ShardDef { P = new Vector3(-6, 1, -4.5f), HintAt = new Vector3(-11, 0, -3.5f), HintR = 7, Hint = "שלושה כפתורים סגורים, וצריך ללחוץ על כולם יחד. עומדים באמצע: F שולח אצבע לכל אחד" },
                    new ShardDef { P = new Vector3(25, 1, 21), HintAt = new Vector3(18, 0, 22), HintR = 10, Hint = "הכפפה היא תמונת הראי של המקום שלה. לוקחים אותה (F), מסתובבים פעמיים (E, E) ומניחים" },
                    new ShardDef { P = new Vector3(59, 1, -14), HintAt = new Vector3(55, 0, -14), HintR = 9, Hint = "האבן הזאת שוקעת רק תחת ענק. Q משנה כמה ממך נמצא בעולם הזה" },
                    new ShardDef { P = new Vector3(-48, 0.8f, -34), HintAt = new Vector3(-46, 0, -34), HintR = 10, Hint = "קיר סגול עם חור של עכבר. Q עושה אותך קטן" } },
                Items = new[] { new ItemDef { Id = "glove", P = glove } }, Slots = new[] { new SlotDef { Item = "glove", P = mould, Mirrored = true } }, Buttons = buttons, Plate = new Vector3(54, 0.15f, -14),
                Cages = b.Cages.ToArray(),
            };
        }
    }
}
