using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>What a world of the visitor is built from. The same plan always builds the same world; seed 0 is the town without doors.</summary>
    [Serializable] public class Plan { public int Seed, Size = 1, Theme; public bool Same(Plan p) => Seed == p.Seed && (Seed == 0 || Size == p.Size && Theme == p.Theme); }
    /// <summary>The ways to hide a crystal. Each one asks for another power of the visitor.</summary>
    public enum Riddle { House, Chest, Vault, Rock, Keep, Sky, Buttons, Mirror, Giant, Mouse, Well }

    /// <summary>The worlds of the visitor that nobody drew by hand: a plan says how big, how it looks and what is hidden there.</summary>
    public static partial class Levels
    {
        public static readonly string[] Themes = { "סתיו", "חורף", "מדבר", "לילה סגול" }, Sizes = { "קטן", "בינוני", "גדול" }; public static readonly int[] Crystals = { 5, 8, 11 };
        /// <summary>The worlds that are there from the beginning.</summary>
        public static readonly Plan[] Ready = { new Plan(), new Plan { Seed = 11, Theme = 1 }, new Plan { Seed = 23, Size = 0, Theme = 2 }, new Plan { Seed = 42, Size = 2, Theme = 3 } };
        public static Level Visit(Plan plan) => plan.Seed == 0 ? Special : Build(plan);

        // How much room it takes, from how far its hint is shown, where it was and how it was taken (for the chronicle), and the hint itself.
        static readonly (float Room, float Near, string Place, string How, string Hint)[] riddles =
        {
            (7, 9, "בבית בלי דלת", "נכנסתי דרך הקיר", "אין דלת. מחזיקים Shift ונכנסים דרך הקיר"),
            (3.5f, 5, "בתיבה סגורה", "הושטתי יד סביב הדופן", "התיבה סגורה בתלת־ממד. F מושיט יד סביב הדופן ומוציא מה שבפנים"),
            (7, 9, "בכספת הסגולה", "הסתובבתי לצד הדק ונכנסתי בחריץ", "קיר סגול קיים גם בממד הרביעי. E מסובב אותך לצד הדק, ואז נכנסים בחריץ"),
            (10, 13, "בחדר שבתוך הסלע", "עברתי דרך הסלע", "יש חדר בתוך הסלע. עם Shift רואים מה יש בתוך כל דבר"),
            (12.5f, 12, "במצודה", "עברתי קיר, הסתובבתי בחריץ והושטתי יד לתיבה", "כאן צריך כמה כוחות: Shift, אחר כך E, ובסוף F"),
            (5, 8, "בחדר הסגור באוויר", "עפתי לשם מחוץ לעולם", "חדר סגור באוויר. מחזיקים Shift, מסתכלים למעלה והולכים: מחוץ לעולם אין כוח משיכה"),
            (8, 7, "ליד שלושת הכפתורים", "לחצתי על שלושת הכפתורים יחד, והכלוב נפתח", "שלושה כפתורים סגורים, וצריך ללחוץ על כולם יחד. עומדים באמצע: F שולח אצבע לכל אחד"),
            (10.5f, 10, "ליד הכפפה", "הפכתי את הכפפה לתמונת הראי שלה, והכלוב נפתח", "הכפפה היא תמונת הראי של המקום שלה. לוקחים אותה (F), מסתובבים פעמיים (E, E) ומניחים"),
            (8, 9, "ליד האבן הכבדה", "נעמדתי על האבן בגודל של ענק, והכלוב נפתח", "האבן הזאת שוקעת רק תחת ענק. Q משנה כמה ממך נמצא בעולם הזה"),
            (7, 10, "בבית של העכברים", "נכנסתי בגודל של עכבר", "קיר סגול עם חור של עכבר. Q עושה אותך קטן"),
            (6, 9, "בבאר הסגולה", "עפתי מעל הקיר וירדתי פנימה", "קיר סגול בלי גג. מחזיקים Shift, עולים מעל הקיר ויורדים פנימה"),
        };

        /// <summary>Builds one riddle around a flat place, with its crystal.</summary>
        static ShardDef Hide(Builder b, Level level, Riddle kind, float x, float z)
        {
            var p = new Vector3(x, 1, z); var r = riddles[(int)kind]; void Roof(float y) => b.Box("Violet", x, y, z, 8.4f, 0.5f, 8.4f, Kind.Wall4);
            switch (kind)
            {
                case Riddle.House: b.House(x, z, 9, 7.5f, 3.2f, -1); p.y = 1.2f; break;
                case Riddle.Chest: b.Box("Chest", x, 0, z, 2, 1.3f, 2); p.y = 0.65f; break;
                case Riddle.Vault: b.Ring("Violet", x, -0.2f, z, 8, 4, 8, 0.7f, 3, 0.4f, 9, Kind.Wall4); Roof(3.8f); break;      // solid in W too, with one narrow slit
                case Riddle.Rock:
                    float y = b.Ground.At(x, z) - 0.5f; p.y = y + 1.5f;
                    b.Ring("Rock", x, y, z, 11, 4.4f, 11, 2.6f); b.Box("Rock", x, y + 4.4f, z, 9.4f, 1.6f, 9.6f); b.Box("Rock", x + 0.8f, y + 6, z + 0.6f, 6, 1.2f, 6.4f); b.Box("Rock", x - 5.5f, y, z + 2, 3, 2.6f, 6); b.Box("Rock", x + 3, y, z - 5.8f, 6, 3, 2.6f); break;
                case Riddle.Keep:      // stone outside, violet inside, a chest in the middle
                    b.Ring("Stone", x, -0.4f, z, 17, 7.4f, 15, 1); b.Ring("Violet", x, -0.2f, z, 8, 4, 8, 0.7f, 2, 0.4f, 9, Kind.Wall4); Roof(3.8f); b.Box("Chest", x, 0, z - 1, 2, 1.3f, 2); p = new Vector3(x, 0.65f, z - 1);
                    for (int i = -4; i <= 4; i++) foreach (int k in new[] { -1, 1 }) b.Box("Stone", x + i * 2, 7, z + k * 7, 1, 0.8f, 1, Kind.Decor); break;
                case Riddle.Sky:      // a closed room on a pole
                    b.Box("Stone", x, -0.3f, z, 1.3f, 12.3f, 1.3f); b.Box("Floor", x, 12, z, 5, 0.3f, 5); b.Ring("Wall", x, 12.3f, z, 5, 3, 5, 0.3f); b.Box("Planks", x, 15.3f, z, 5.6f, 0.3f, 5.6f); p.y = 13.2f;
                    foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) b.Box("Beam", x + i * 2.5f, 12.1f, z + k * 2.5f, 0.34f, 3.3f, 0.34f, Kind.Decor); break;
                case Riddle.Buttons:      // each button in its own closed glass case
                    level.Buttons = Enumerable.Range(0, 3).Select(i => new Vector3(x + 2.2f * Mathf.Sin(i * 2.094f), 1, z + 2.2f * Mathf.Cos(i * 2.094f))).ToArray();
                    foreach (var c in level.Buttons) b.Case(c); b.Cage(x + 5, z - 1, "buttons"); p = new Vector3(x + 5, 1, z - 1); break;
                case Riddle.Mirror:      // a left glove, and a place for a right one
                    var glove = new Vector3(x - 4, 1, z); var mould = new Vector3(x + 4, 1, z); b.Case(glove); b.Case(mould); b.Cage(x + 8, z - 2, "glove"); p = new Vector3(x + 8, 1, z - 2);
                    level.Items = new[] { new ItemDef { Id = "glove", P = glove } }; level.Slots = new[] { new SlotDef { Item = "glove", P = mould, Mirrored = true } }; break;
                case Riddle.Giant: b.Box("Stone", x, -0.35f, z, 3.4f, 0.5f, 3.4f); level.Plate = new Vector3(x, 0.15f, z); b.Cage(x + 5, z, "plate"); p.x += 5; break;
                case Riddle.Mouse: b.Ring("Violet", x, -0.2f, z, 8, 3, 8, 0.7f, 1, 0.8f, 1, Kind.Wall4); Roof(2.8f); p = new Vector3(x - 2, 0.8f, z); break;
                case Riddle.Well: b.Ring("Violet", x, -0.2f, z, 7, 5.2f, 7, 0.7f, -1, 0, 0, Kind.Wall4); break;      // no way in but from above
            }
            return new ShardDef { Riddle = kind, P = p, HintAt = new Vector3(x, 0, z), HintR = r.Near, Hint = r.Hint, Place = r.Place, How = r.How };
        }

        static readonly int[] plants = { -1, Dna.Ice, Dna.Desert, Dna.Mushroom }; static readonly float[] hours = { 16.6f, 10.5f, 17.8f, 21.5f };      // for each theme
        static Level Build(Plan plan)
        {
            var dice = new Dice(plan.Seed); float s0 = dice.Range(0, 100), s1 = dice.Range(0, 100), high = dice.Range(0.9f, 1.6f);
            // What is hidden here. The first two teach the first two powers, so every world has them.
            var kinds = new List<Riddle> { Riddle.House, Riddle.Chest }; var rest = Enumerable.Range(2, riddles.Length - 2).Select(i => (Riddle)i).ToList();
            while (kinds.Count < Crystals[plan.Size]) { int i = dice.Int(rest.Count); kinds.Add(rest[i]); rest.RemoveAt(i); }
            kinds = kinds.OrderByDescending(k => riddles[(int)k].Room).ToList();      // the big ones choose their place first
            var places = new List<Vector3>();      // x, z, radius; after the riddles come a few cottages
            foreach (float r in kinds.Select(k => riddles[(int)k].Room).Concat(Enumerable.Repeat(4.5f, 2 + plan.Size)))
                for (int i = 0; ; i++)
                {
                    float a = dice.Range(0, 2 * Mathf.PI), d = dice.Range(15 + r, 72 - r), x = Mathf.Sin(a) * d, z = Mathf.Cos(a) * d;
                    if (z < 0 && Mathf.Abs(x) < r + 3 || Dist(x, z, 0, -48) < r + 8 || places.Any(p => Dist(x, z, p.x, p.y) < r + p.z + 6 - i * 0.01f)) continue;      // the gap shrinks, so this always ends
                    places.Add(new Vector3(x, z, r)); break;
                }
            // Every place is joined to the nearest one that can be reached already.
            var joined = new List<Vector2> { Vector2.zero, new Vector2(0, -24), new Vector2(0, -48) }; var trails = new List<Vector2[]> { Line(0, -70, 0, 0) };
            foreach (var p in places.Select(p => new Vector2(p.x, p.y)).OrderBy(p => p.magnitude)) { trails.Add(new[] { joined.OrderBy(j => (j - p).sqrMagnitude).First(), p }); joined.Add(p); }
            var ways = trails.ToArray(); var flats = places.Select(p => new Vector3(p.x, p.y, p.z + 1)).Append(new Vector3(0, 0, 14)).Append(new Vector3(0, -48, 4)).ToArray();

            var raw = Relief(plan.Theme == 2 ? Dna.Dunes : dice.Of(Dna.Rolling, Dna.Rolling, Dna.Terraces, Dna.Craters, Dna.Ridges), s0, s1, dice);
            var g = new Ground((x, z) => Mathf.Max(-0.1f, raw(x, z) * high) * Open(x, z, flats) * (1 - 0.9f * Trail(x, z, ways, 5)) + Mountains(x, z, 78));
            var b = new Builder { Ground = g, Dice = dice, Dna = plants[plan.Theme] < 0 ? null : new Dna { Biome = plants[plan.Theme] } };
            var level = new Level { Name = NameOf(1, plan.Theme, plan.Seed), FourD = true, Theme = plan.Theme, StartHour = hours[plan.Theme], Spawn = g.On(0, -48), Portal = g.On(0, 0), Ground = g, Radius = 84, Path = (x, z) => Mathf.Max(Trail(x, z, ways, 1.3f), 1 - Smooth(8.5f, 10, Dist(x, z, 0, 0))) };
            level.Shards = kinds.Select((k, i) => Hide(b, level, k, places[i].x, places[i].y)).ToArray();
            for (int i = kinds.Count; i < places.Count; i++) b.Cottage(places[i].x, places[i].y, dice.Int(4) * 90, dice.Range(1.4f, 1.7f));
            for (int i = 0; i < 9; i++) { float a = i * 2 * Mathf.PI / 9; b.Box("Stone", 11.5f * Mathf.Sin(a), -0.4f, 11.5f * Mathf.Cos(a), 1.1f, 2.4f + 1.1f * (i % 3), 0.9f); }      // a ring of standing stones around the way home, open to the south
            b.Wild(1500, 80, 3.4f, (x, z) => level.Path(x, z) > 0.02f || Dist(x, z, 0, 0) < 14 || Dist(x, z, 0, -48) < 5 || places.Any(p => Dist(x, z, p.x, p.y) < p.z + 1)
                ? 0 : (plan.Theme == 2 ? 0.4f : 1) * (0.15f + 0.85f * Smooth(0.35f, 0.6f, Mathf.PerlinNoise(x * 0.055f + s0, z * 0.055f + s1))));
            level.Boxes = b.Boxes.ToArray(); level.Props = b.Props.ToArray(); level.Cages = b.Cages.ToArray(); return level;
        }

        // ---------- what a new world is called ----------
        public const string TownName = "עיר בלי דלתות";
        static readonly string[] lands = { "עולם", "ארץ", "ממלכת", "חלום" }, firsts = { "כפר", "גן", "עמק", "מבוך", "שדה", "יער" };
        static readonly string[][] lasts = { new[] { "העלים", "הרוח", "הערמונים", "הערפל" }, new[] { "השלג", "הקרח", "הכפור", "השקט" }, new[] { "החולות", "הדיונות", "השמש", "הנווד" }, new[] { "הפטריות", "הלילה", "האורות", "הקסם" } };
        /// <summary>mode 0: a world of the endless game, look is its biome; mode 1: a world of the visitor, look is its theme.</summary>
        public static string NameOf(int mode, int look, int seed) { var dice = new Dice(seed); return mode == 0 ? dice.Of(lands) + " " + Names[look].Substring(4) : seed == 0 ? TownName : dice.Of(firsts) + " " + dice.Of(lasts[look]); }

        /// <summary>The first land of an endless world that the player made: its nature, its people and its shape are chosen, the rest comes from the seed.</summary>
        public static Dna Born(int seed, int biome, int folk, int land)
        {
            var dice = new Dice(seed); var d = new Dna { Seed = seed, Biome = biome, Folk = folk, Land = land, Near = dice.Chance(0.5f) ? 1 : -1, Life = dice.Range(0.4f, 0.8f), Tech = dice.Range(-0.3f, 0.3f), Heat = dice.Range(-0.4f, 0.4f), Strange = dice.Range(0, 0.35f) };
            d.Gravity = dice.Chance(0.25f) ? dice.Range(0.7f, 0.95f) : 1; d.Giant = dice.Chance(0.2f) ? dice.Range(0.3f, 0.8f) : 0; d.Hue = dice.Range(-1, 1) * d.Strange; return d;
        }
    }
}
