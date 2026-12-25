using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>Builds a land: a river with two arms, a stone balanced where they part, a tall pillar, an old tree, and people who will come one day.
    /// Everything that can be different from world to world hangs on a Lot, and follows the state of the land.</summary>
    public static partial class Levels
    {
        /// <summary>A place on the map with its own directions: u away from the middle of the world, v to its right.</summary>
        public struct Frame
        {
            public Vector2 C; public int Turn;      // 0 north, 1 east, 2 south, 3 west
            public Vector2 Out => Turn == 0 ? Vector2.up : Turn == 1 ? Vector2.right : Turn == 2 ? Vector2.down : Vector2.left;
            public Vector2 Right => new Vector2(Out.y, -Out.x);
            public Vector2 At(float u, float v = 0) => C + Out * u + Right * v;
        }
        /// <summary>Where the river parts: between these two lines its height changes from that of an arm to that of the whole river.</summary>
        public const float Fork0 = 57, Fork1 = 66, StoneR = 3.2f, PillarH = 18;
        static readonly Vector2[] west = Line(0, 118, 0, 66, -16, 52, -36, 34, -47, 8, -45, -30, -51, -60, -47, -118);
        public static readonly string[] Names = { "עמק האחו", "עמק היער", "עמק המדבר", "עמק הקרח", "עמק הפטריות", "עמק הגבישים", "עמק הגעש", "עמק הג׳ונגל", "עמק האלמוגים", "עמק הזהב" };

        /// <summary>0 on the land that drinks from the west arm, 1 on the land of the east arm. The town always lives on the near arm.</summary>
        public static float Side(float x, int near) => Smooth(-near * 16 - 10, -near * 16 + 10, x);
        /// <summary>How far a place is from the middle of the river.</summary>
        public static float River(float x, float z)
        {
            float best = 1000; var p = new Vector2(-Mathf.Abs(x), z);
            for (int i = 0; i + 1 < west.Length; i++) { var d = west[i + 1] - west[i]; float k = Mathf.Clamp01(Vector2.Dot(p - west[i], d) / d.sqrMagnitude); best = Mathf.Min(best, (p - west[i] - d * k).magnitude); }
            return best;
        }
        /// <summary>The pass in the mountains on each side; there is none in the north.</summary>
        public static Vector2 Gate(int side, float r) => side == 1 ? new Vector2(r, -20) : side == 2 ? new Vector2(0, -r) : side == 3 ? new Vector2(-r, -20) : new Vector2(0, r);
        static float Pass(float x, float z) => z < -70 && Mathf.Abs(x) < 20 ? Mathf.Abs(x) : Mathf.Abs(x) > 70 ? Mathf.Abs(z + 20) : 100;
        /// <summary>The stone on its way from the top of the hill into one arm of the river: roll is -1 in the west arm, 0 on the hill, 1 in the east arm.</summary>
        public static Vector3 Boulder(Level level, float roll) { float x = roll * 16, z = 48 + 4 * Mathf.Abs(roll); return level.Ground.On(x, z, StoneR - 0.3f); }

        static float Ramp(float x) => Mathf.Clamp01(x);
        /// <summary>1 while people build in this style.</summary>
        static float Fashion(Snap s, int style, float late) => (style == Era.Stone ? 1 : Ramp((s.Tech - style - late) * 12)) * (style == Era.Future ? 1 : Ramp((style + 1 + late - s.Tech) * 12));
        static readonly Vector3 Away = Vector3.down * 100;

        /// <summary>A new land grows out of the land the traveller came from, and out of what became of it.</summary>
        public static Dna Grow(Dna from, Snap s, int seed)
        {
            var dice = new Dice(seed); var d = from.Clone(); d.Seed = seed; d.Near = dice.Chance(0.5f) ? 1 : -1; float life = Mathf.Max(s.LifeW, s.LifeE), dry = Mathf.Min(s.LifeW, s.LifeE) < 0.25f ? 1 : 0, high = Mathf.Clamp01((s.Tech - 4) / 2) * s.Town;
            float ruin = s.Ruin, lush = Mathf.Clamp01(life * 2 - 1) * (1 - ruin), cold = s.Ice; var w = new float[Dna.Biomes];
            w[Dna.Meadow] = 0.4f; w[Dna.Forest] = 0.5f + lush; w[Dna.Desert] = 0.3f + 2 * dry; w[Dna.Ice] = 0.4f + 4 * cold; w[Dna.Mushroom] = 0.3f + lush; w[Dna.Crystal] = 0.3f + ruin + high; w[Dna.Volcano] = 0.2f + 3 * ruin; w[Dna.Jungle] = 0.3f + 1.5f * lush; w[Dna.Coral] = 0.4f; w[Dna.Gold] = 0.2f + dry + high;
            w[from.Biome] = 0; d.Biome = dice.Weighted(w); d.Folk = dice.Weighted(new[] { 2f, 0.4f + 2 * high, 0.5f + (s.T < Era.Long * 2 ? 2 : 0), 0.2f + ruin, 0.3f + (d.Biome == Dna.Mushroom ? 2 : 0) }); d.Land = dice.Int(5);
            d.Life = Mathf.Clamp01(0.3f + 0.5f * life + dice.Range(-0.2f, 0.2f)); d.Tech = Mathf.Clamp(high * 0.6f + dice.Range(-0.3f, 0.3f), -1, 1); d.Heat = dice.Range(-0.5f, 0.5f) + 0.5f * dry - 0.5f * cold; d.Strange = Mathf.Clamp01(from.Strange + dice.Range(0, 0.35f));
            d.Gravity = dice.Chance(0.3f) ? dice.Range(0.7f, 0.95f) : 1; d.Giant = dice.Chance(0.25f) ? dice.Range(0.3f, 0.8f) : 0; d.Hue = dice.Range(-1, 1) * d.Strange; return d;
        }

        /// <summary>The height of the open land: its shape, before the river, the paths and the flat places are cut into it.</summary>
        static Func<float, float, float> Relief(int land, float s0, float s1, Dice dice)
        {
            var pits = Enumerable.Range(0, 9).Select(i => new Vector3(dice.Range(-75, 75), dice.Range(-75, 75), dice.Range(7, 12))).ToArray();
            return (x, z) =>
            {
                switch (land)
                {
                    case Dna.Dunes: return 0.4f + 4.2f * Mathf.Pow(1 - Mathf.Abs(Mathf.Sin(x * 0.05f + s0 + 1.1f * Mathf.Sin(z * 0.035f + s1))), 1.4f) + 0.5f * Mathf.Sin(z * 0.09f + s0);
                    case Dna.Terraces: { float h = (Hills(x + s0, z + s1) + 1.2f) * 1.1f, k = Mathf.Floor(h / 1.3f); return 1.3f * (k + Smooth(0.6f, 1, h / 1.3f - k)); }
                    case Dna.Craters:
                    {
                        float h = 0.8f + 0.35f * Hills(x + s0, z + s1);
                        foreach (var p in pits) { float d = Dist(x, z, p.x, p.y) / p.z; if (d < 1.6f) h += d < 1 ? Mathf.Lerp(-1.2f, 2.2f, d * d * d) : 2.2f * (1 - Smooth(1, 1.6f, d)); }
                        return h;
                    }
                    case Dna.Ridges: { float k = 1 - Mathf.Abs(2 * Mathf.PerlinNoise(x * 0.028f + s0, z * 0.028f + s1) - 1); return 0.5f + 9 * Mathf.Pow(k, 5) + 0.3f * Hills(x, z); }
                    default: return Hills(x + s0, z + s1) * 1.2f + 2.5f * Mathf.PerlinNoise(x * 0.03f + s1, z * 0.03f + s0);
                }
            };
        }

        public static Level Make(Land land)
        {
            var dna = land.Dna; var dice = new Dice(dna.Seed); float s0 = dice.Range(0, 100), s1 = dice.Range(0, 100); int n = dna.Near, f = -n;
            var raw = Relief(dna.Land, s0, s1, dice);
            var pillar = new Vector2(f * 37, -12); var mother = new Vector2(f * 22, 30); var arena = new Frame { Turn = 2, C = new Vector2(n * 20, -58) }; var spire = new Vector2(f * 20, -52); var between = new Vector2(n * 20, 33); var far = new Vector2(f * 66, -14); var colony = new Vector2(f * 68, 14);
            var flats = new[] { new Vector3(0, 0, 33), new Vector3(0, 48, 13), new Vector3(pillar.x, pillar.y, 5), new Vector3(arena.C.x, arena.C.y, 19), new Vector3(spire.x, spire.y, 9), new Vector3(mother.x, mother.y, 5), new Vector3(between.x, between.y, 4), new Vector3(far.x, far.y, 5), new Vector3(colony.x, colony.y, 13), new Vector3(0, -84, 6), new Vector3(84, -20, 6), new Vector3(-84, -20, 6) };
            var trails = new[] { Line(0, 6, 0, 40), Line(0, -6, 0, -110), Line(f * 6, 0, f * 25, -9, pillar.x - f * 2, pillar.y), Line(n * 6, -20, arena.C.x, arena.C.y + 16), Line(f * 5, 5, mother.x - f * 3, mother.y - 3), Line(colony.x, colony.y - 4, far.x, far.y, f * 84, -20, f * 110, -20), Line(n * 60, -20, n * 110, -20) };

            float Shape(float x, float z)
            {
                float r = new Vector2(x, z).magnitude, h = Mathf.Max(-0.1f, raw(x, z)) * Open(x, z, flats) * (1 - 0.9f * Trail(x, z, trails, 5)) + Mountains(x, z, 82) * Smooth(4.5f, 15, Pass(x, z)) + Hill(x, z, 0, 48, 13, 3.4f);
                // The bed of the river cuts through everything. Where the stone falls it is narrow.
                float d = River(x, z); float at = z > 45 && z < 60 ? Mathf.Lerp(1, 0.6f, Smooth(45, 48, z) * (1 - Smooth(56, 60, z))) : 1; d /= at;
                return Mathf.Min(h, d < 4 ? -2.4f : d < 8 ? Mathf.Lerp(-2.4f, 0.4f, Smooth(4, 8, d)) : 0.4f + (d - 8) * Mathf.Lerp(0.5f, 1.7f, Smooth(74, 90, r)));
            }
            var g = new Ground(Shape); var b = new Builder { Ground = g, Dice = dice, Dna = dna }; var level = new Level { Name = Names[dna.Biome], Dna = dna, Ground = g, Spawn = new Vector3(0, 0, -11), Radius = 88, Pass = (x, z) => Pass(x, z) < 5, Pillar = pillar, Mother = mother, HighWater = History.WaterHigh, Water = _ => History.WaterMid };

            Town(b); Tower(b); Colony(b, colony);
            // The stone and the pillar. The view draws them; here they are only solid.
            var stone = b.Box(null, 0, 0, 0, 4.6f, 5.8f, 4.6f); stone.P = Vector3.zero; stone.Live = s => Boulder(level, s.Stone);
            b.Box(null, pillar.x, -1, pillar.y, 2, PillarH + 1, 2).Live = s => Mathf.Abs(s.FallX) + Mathf.Abs(s.FallZ) < 0.25f ? Vector3.zero : Away;
            for (int i = 0; i < 4; i++)
            {
                int turn = i; bool x = i % 2 == 1; float sign = i < 2 ? 1 : -1; var c = pillar + (x ? Vector2.right : Vector2.up) * (sign * PillarH / 2); float top = Rest(g, pillar, i);
                b.Box(null, c.x, top - 2, c.y, x ? PillarH : 2, 2, x ? 2 : PillarH).Live = s => (turn % 2 == 1 ? s.FallX : s.FallZ) * sign > 0.96f ? Vector3.zero : Away;
            }
            b.Box(null, mother.x, -0.5f, mother.y, 1.5f, 9, 1.5f); b.Props.Add(new PropDef { Kind = PropKind.Tree, P = g.On(mother.x, mother.y, -0.1f), Size = 2.6f, Variant = 1 });
            foreach (int i in new[] { 0, 1, 2 }) b.Box(rocks[dna.Biome] == "Planks" ? "Rock" : rocks[dna.Biome], spire.x + (i - 1) * 0.25f, -0.5f, spire.y + (1 - i) * 0.2f, 5.4f - i * 0.5f, 7 + i * 2.25f, 5.4f - i * 0.5f);
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 4.5f; b.Box("Stone", between.x + 3 * Mathf.Cos(a), -0.3f, between.y + 3 * Mathf.Sin(a), 0.7f, 1 + 0.5f * (i % 3), 0.7f); }
            foreach (int side in new[] { 1, 2, 3 }) foreach (int k in new[] { -1, 1 }) { var p = Gate(side, 82) + (side == 2 ? new Vector2(k * 4.6f, 0) : new Vector2(0, k * 4.6f)); b.Box("Stone", p.x, g.At(p.x, p.y) - 1, p.y, 1.4f, 6, 1.4f); }

            var shards = new[]
            {
                new ShardDef { P = new Vector3(far.x, g.At(far.x, far.y) + 1, far.y) }, new ShardDef { P = new Vector3(n * 47, -1.8f, 8) }, new ShardDef { P = new Vector3(0, LightY, 0) },
                new ShardDef { P = new Vector3(spire.x, 12, spire.y) }, new ShardDef { P = new Vector3(between.x, g.At(between.x, between.y) + 1, between.y), Between = true },
            };
            level.Boss = Arena(b, arena, 3 + 2 * land.Id);
            float Path(float x, float z) => Mathf.Max(Trail(x, z, trails, 1.2f), 1 - Smooth(7.5f, 9, Dist(x, z, 0, 0) + 0.4f * Mathf.Sin(x) * Mathf.Cos(z)));
            Wild(b, (x, z) => Path(x, z) > 0.02f || River(x, z) < 8.5f || Pass(x, z) < 7 || flats.Any(p => Dist(x, z, p.x, p.y) < p.z + (p.z > 30 ? 0 : 1)) ? 0 : (0.35f + 0.65f * dna.Life) * (0.2f + 0.8f * Smooth(0.3f, 0.6f, Mathf.PerlinNoise(x * 0.05f + s0, z * 0.05f + s1))));
            level.Path = Path; level.Shards = shards; level.Beasts = Beasts(b); level.Boxes = b.Boxes.ToArray(); level.Props = b.Props.ToArray(); level.Lots = b.Lots.ToArray(); return level;
        }
        /// <summary>The height of the top of the pillar when it lies on its side.</summary>
        public static float Rest(Ground g, Vector2 pillar, int dir)
        {
            var way = dir % 2 == 1 ? new Vector2(2 - dir, 0) : new Vector2(0, 1 - dir); if (River((pillar + way * 9).x, pillar.y + way.y * 9) < 6) return 0.4f;
            float sum = 0; for (int i = 1; i <= 6; i++) { var p = pillar + way * (i * 3); sum += g.At(p.x, p.y) / 6; } return sum + 1;
        }
        /// <summary>A grown tree can be climbed: steps go around the trunk up to a small floor in the crown, with room for a head beside it.</summary>
        public static void Climb(Level level, Vector2 at, Func<float> height)
        {
            float y = level.Ground.At(at.x, at.y); const float crown = 0.88f;
            void Add(string skin, float x, float up, float z, float w, float h, Func<Vector3> live) => level.Extra.Add(new BoxDef { Kind = Kind.Solid, Skin = skin, P = new Vector3(at.x + x, y + up - h / 2, at.y + z), S = new Vector3(w, h, w), Live = _ => live() });
            Add(null, 0, 0, 0, 0.9f, 12, () => height() < 1.5f ? Away : Vector3.up * (height() * crown)); Add("Planks", 0, 0, 0, 2.2f, 0.4f, () => height() < 6 ? Away : Vector3.up * (height() * crown));
            for (int i = 0; i < 28; i++) { float a = i * 0.42f, up = 0.4f * (i + 1); Add("Planks", 1.75f * Mathf.Cos(a), up, 1.75f * Mathf.Sin(a), 1.1f, 0.25f, () => height() > 6 && height() * crown > up + 0.05f ? Vector3.zero : Away); }
        }

        // The builder of a land: which stone, which wood.
        static readonly string[] rocks = { "Rock", "Planks", "Stone", "Ice", "Mush", "Gem", "Rock", "Planks", "Coral", "Planks" };
        static T[] Shuffle<T>(Dice dice, params T[] list) { var a = (T[])list.Clone(); for (int i = a.Length - 1; i > 0; i--) { int k = dice.Int(i + 1); (a[i], a[k]) = (a[k], a[i]); } return a; }

        /// <summary>Sixteen houses around the square. How many of them stand follows the number of people, and their style follows what they know.</summary>
        static void Town(Builder b)
        {
            var dna = b.Dna; var dice = b.Dice; if (dna.Folk == Dna.Nobody) { Stones(b); return; }
            var ranks = Shuffle(dice, 0, 1, 2, 3);
            for (int q = 0; q < 4; q++) for (int i = 0; i < 4; i++)
            {
                float a = (45 + 90 * q + (i < 2 ? (i * 2 - 1) * 24 : 0)) * Mathf.Deg2Rad, r = i < 2 ? 23 : i == 2 ? 15.5f : 27.5f, x = r * Mathf.Cos(a), z = r * Mathf.Sin(a); int plot = q * 4 + i, rank = (i == 2 ? 0 : i == 3 ? 3 : i + 1) * 4 + ranks[q];
                // The door looks at the square.
                int door = Mathf.Abs(x) > Mathf.Abs(z) ? (x > 0 ? 3 : 1) : z > 0 ? 0 : 2; bool big = i == 3; float late = dice.Next() * 0.12f;
                for (int style = Era.Stone; style <= Era.Future; style++) { int age = style; b.Hang(age == Era.Future ? 36 : age == Era.City ? 24 : 10, s => Ramp(s.Town * 16 - rank) * Fashion(s, age, late)); House(b, style, x, z, door, big, plot); }
                if (dice.Chance(0.75f)) { b.Hang(7, s => Ramp(s.Old * 16 - rank)); Wreck(b, x, z, dna.Folk == Dna.Robots ? "Metal" : "Concrete", false); }
                b.Hang(5, s => Ramp(s.Ruin * 3 - 0.2f * i)); Wreck(b, x, z, "Burnt", true); b.Lot = null;
            }
        }
        public const float LightY = 15.4f;
        /// <summary>The tower grows as long as more people than the land needs live here. Stairs go around it.</summary>
        static void Tower(Builder b)
        {
            b.Box("Stone", 0, -0.4f, 0, 2.2f, 0.7f, 2.2f); if (b.Dna.Folk == Dna.Nobody) return; string wall = b.Dna.Folk == Dna.Robots ? "Metal" : "Marble";
            b.Box(wall, 0, -14.6f, 0, 1.8f, 14.4f, 1.8f).Live = s => Vector3.up * Mathf.Clamp(s.Tower, 0, 14.4f); 
            for (int i = 0; i < 36; i++) { float a = i * 0.36f, top = 0.4f * (i + 1); b.Box(i % 6 == 5 ? "Gold" : "Stone", 1.9f * Mathf.Cos(a), top - 0.4f, 1.9f * Mathf.Sin(a), 1.35f, 0.4f, 1.35f).Live = s => s.Tower >= top ? Vector3.zero : Away; }
        }
        /// <summary>The village on the far bank, if somebody could ever cross the river.</summary>
        static void Colony(Builder b, Vector2 c)
        {
            if (b.Dna.Folk == Dna.Nobody) return;
            for (int i = 0; i < 4; i++) { float a = (45 + i * 90) * Mathf.Deg2Rad; int k = i; b.Hang(9, s => Ramp(s.Colony * 4 - k)); House(b, i == 3 ? Era.Stone : Era.Village, c.x + 8.5f * Mathf.Cos(a), c.y + 8.5f * Mathf.Sin(a), Mathf.Sin(a) > 0 ? 0 : 2, false, 20 + i); } b.Lot = null;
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
            else { b.Plant(x + dice.Range(-2, 2), z + dice.Range(-2, 2), 1.3f); for (int i = 0; i < 3; i++) b.Props.Add(new PropDef { Kind = PropKind.Bush, P = new Vector3(x + dice.Range(-3.5f, 3.5f), 0, z + dice.Range(-3.5f, 3.5f)), Turn = dice.Next() * 360, Size = dice.Range(1, 1.8f), Eras = b.Eras, Lot = b.Lot }); }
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
        public static string Folk(Dna d) => d.Folk == Dna.Robots ? "Robot" : d.Folk == Dna.Dinos ? "Dino" : d.Folk == Dna.Fungi ? "Mushroom" : "Person";

        // ---------- the wild ----------
        /// <summary>Every plant hangs on the life of its own side of the land: the greener it is, the more of them stand. Where the water is gone they die.</summary>
        static void Wild(Builder b, Func<float, float, float> density)
        {
            var taken = new List<Vector2>(); var dice = b.Dice; float big = 1 + b.Dna.Giant * 0.8f, gap = 3.6f + b.Dna.Giant * 2; int near = b.Dna.Near; float[] need = { 0.08f, 0.25f, 0.42f, 0.56f, 0.86f }; var alive = new Lot[10]; var dead = new Lot[2];
            for (int i = 0; i < 10; i++) { int side = i / 5; float from = need[i % 5]; alive[i] = b.Hang(9, s => Ramp(((side == 0 ? s.LifeW : s.LifeE) - from) * 9)); }
            for (int i = 0; i < 2; i++) { int side = i; dead[i] = b.Hang(7, s => Ramp((0.3f - (side == 0 ? s.LifeW : s.LifeE)) * 6) * Ramp((s.T - 500) / 80)); }
            for (int i = 0; i < 1700; i++)
            {
                float x = dice.Range(-83, 83), z = dice.Range(-83, 83), pick = dice.Next(), size = dice.Range(1.1f, 1.9f), y = b.Ground.At(x, z); int side = Side(x, near) < 0.5f ? 0 : 1; b.Lot = null;
                if (x * x + z * z > 83 * 83 || y < -0.3f || !dice.Chance(density(x, z)) || b.Ground.Slope(x, z).magnitude > 0.7f || taken.Any(p => (p - new Vector2(x, z)).sqrMagnitude < gap * gap)) continue;
                taken.Add(new Vector2(x, z)); b.Lot = alive[side * 5 + dice.Int(5)];
                if (pick < 0.72f) { b.Plant(x, z, size * big); if (dice.Chance(0.4f)) { b.Lot = dead[side]; b.Model("DeadTree", x, z, size * big, dice.Next() * 360); } }
                else if (pick < 0.88f) b.Props.Add(new PropDef { Kind = PropKind.Bush, P = b.Ground.On(x, z), Turn = dice.Next() * 360, Size = size * big, Lot = b.Lot });
                else b.Props.Add(new PropDef { Kind = PropKind.Rock, P = b.Ground.On(x, z, -0.15f), Turn = dice.Next() * 360, Size = size * 0.55f });
            }
            b.Lot = null;
        }

        static BeastDef[] Beasts(Builder b)
        {
            var dna = b.Dna; var dice = b.Dice; var all = new List<BeastDef>();
            void Add(int n, string model, int eras, float near, float far, float size, float speed, float fly = 0, Func<int, Func<Snap, float>> much = null)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector2 c = default; float loop = Mathf.Min(dice.Range(4, 12), far > 30 ? 12 : 5); for (int k = 0; k < 20; k++) { float a = dice.Next() * 6.283f, r = dice.Range(near, far); c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (fly > 0 || River(c.x, c.y) > loop + 8) break; }
                    all.Add(new BeastDef { Model = model, C = c, R = loop, Speed = speed / loop * dice.Of(1, -1), Phase = dice.Next() * 6.283f, Size = size * dice.Range(0.85f, 1.15f), Fly = fly * dice.Range(0.8f, 1.3f), Eras = eras, Talks = much != null, Lot = much == null ? null : b.Hang(0, much(i)) }); b.Lot = null;
                }
            }
            string who = Folk(dna); float grow = 1 + dna.Giant * 0.5f;
            Add(6, "Dino", dna.Folk == Dna.Dinos ? Era.From(Era.Beasts, Era.After) : 1 << Era.Beasts, 30, 72, 1.5f * grow, 1.1f); Add(4, "Bird", 1 << Era.Beasts, 10, 60, 2.2f, 4, 17);
            Add(5, "Mammoth", 1 << Era.Stone, 34, 70, grow, 0.8f); Add(5, "Bird", Era.From(Era.Stone, Era.After), 10, 65, 0.6f, 3, 13);
            if (dna.Folk == Dna.Nobody) return all.ToArray();
            Add(10, who, Era.All, 8, 22, dna.Folk == Dna.Fungi ? 0.33f : dna.Folk == Dna.Dinos ? 0.4f : grow, 1, 0, i => s => Ramp(s.Town * 13 - i));
            if (dna.Folk == Dna.People) Add(4, "Robot", Era.All, 9, 22, 1, 1.4f, 0, i => s => Ramp(s.Town * 6 - i) * Ramp((s.Tech - 6) * 9));
            return all.ToArray();
        }
    }
}
