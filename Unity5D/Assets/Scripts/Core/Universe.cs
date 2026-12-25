using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>The ages every universe goes through. Ruin is not an age of its own: it is what follows the end of a destroyed universe.</summary>
    public static class Era
    {
        public const int Dawn = 0, Beasts = 1, Stone = 2, Ancient = 3, Village = 4, City = 5, Future = 6, After = 7, Ruin = 8, Count = 9;
        public const float Long = 400, Round = 8 * Long;      // seconds of world time. After one round of all the ages everything begins again: time has no first day and no last one
        public static readonly string[] Names = { "שחר העולם", "ימי הדינוזאורים", "ימי האדם הקדמון", "העת העתיקה", "ימי הכפרים", "ימי הערים", "העתיד הרחוק", "אחרי כולם", "אחרי החורבן" };
        public static int At(float t, float end = float.MaxValue) => t > end ? Ruin : Mathf.Clamp((int)(t / Long), 0, After);
        public static float Start(int era) => era * Long + 160;
        public static int Mask(params int[] eras) { int m = 0; foreach (int e in eras) m |= 1 << e; return m; }
        public static int From(int a, int b) { int m = 0; for (int e = a; e <= b; e++) m |= 1 << e; return m; }
        public const int All = -1;

        /// <summary>A moment counted from round 0: as far back or as far on as one likes.</summary>
        public static double Sum(int round, float t) => round * (double)Round + t;
        /// <summary>The same moment as a round and a time inside it.</summary>
        public static float Wrap(double at, out int round) { round = (int)Math.Floor(at / Round); float t = (float)(at - round * (double)Round); if (t < Round) return t; round++; return 0; }
        /// <summary>A time between two times, by the short way around.</summary>
        public static float Blend(float a, float b, float k) => Mathf.Repeat(a + (Mathf.Repeat(b - a + Round / 2, Round) - Round / 2) * k, Round);
        public static string Turn(int round) => round == 0 ? "" : round == 1 ? "הגלגול הבא" : round == -1 ? "הגלגול הקודם" : round > 0 ? $"{round} גלגולים קדימה" : $"{-round} גלגולים אחורה";

        // The first year of every age; the last number is the end of time.
        static readonly double[] years = { -4.5e9, -2.3e8, -3e5, -4000, 900, 1850, 2150, 9000, 90000 };
        public static double Year(float t) { float k = Mathf.Clamp(t / Long, 0, 7.999f); int e = (int)k; return years[e] + (years[e + 1] - years[e]) * (k - e); }
        public static string Say(double year)
        {
            if (year >= 0) return "שנת " + ((int)year).ToString("N0");
            return "לפני " + Amount(-year);
        }
        public static string Amount(double y) => y >= 1e9 ? $"{y / 1e9:0.0} מיליארד שנה" : y >= 2e6 ? $"{y / 1e6:0} מיליון שנה" : y >= 2000 ? $"{y / 1000:0} אלף שנה" : $"{Math.Max(1, y):0} שנה";
    }

    /// <summary>Everything that makes one universe different from another. The whole world is built from these numbers.</summary>
    [Serializable] public class Dna
    {
        public const int Meadow = 0, Forest = 1, Desert = 2, Ice = 3, Mushroom = 4, Crystal = 5, Volcano = 6, Jungle = 7, Coral = 8, Gold = 9, Biomes = 10;
        public const int People = 0, Robots = 1, Dinos = 2, Nobody = 3, Fungi = 4;
        public const int Rolling = 0, Dunes = 1, Terraces = 2, Craters = 3, Ridges = 4;
        public int Seed = 5, Biome, Folk, Land, Near = 1;      // Near: the arm of the river that feeds the town, -1 west or 1 east
        public float Peace = 0.5f, Tech, Life = 0.5f, Heat, Strange, Gravity = 1, Giant, Hue;
        public Dna Clone() => (Dna)MemberwiseClone();
        /// <summary>The same place in another round of time: the same hills and the same river, with other colours, and people who learn at another speed.</summary>
        public Dna In(int round)
        {
            if (round == 0) return this; var dice = new Dice(Dice.Mix(Seed, round)); var d = Clone();
            d.Tech = Mathf.Clamp(Tech + dice.Range(-1.2f, 1.2f), -1.5f, 1.5f); d.Heat = Mathf.Clamp(Heat + dice.Range(-0.5f, 0.5f), -0.8f, 0.8f); d.Strange = Mathf.Max(Strange, 0.5f); d.Hue = Hue + dice.Range(-0.3f, 0.3f); return d;
        }
    }

    /// <summary>One place in the endless land. Every universe has the same places; what became of them is different.</summary>
    [Serializable] public class Land { public int Id, From = -1, Side; public Dna Dna = new Dna(); }

    /// <summary>One universe: a list of things that were done, and its own clock, which goes on when nobody is there. All the rest follows from these.</summary>
    [Serializable] public class Universe
    {
        public int Id, Parent, Round, BornRound; public List<Deed> Deeds = new List<Deed>(); public float T, Flow = 1, Born;      // Born: when it split from its parent
        public double Edge, TrackAt; public bool Cut; public List<int> Track = new List<int>();      // Edge: the last moment that was lived here; Cut: the branch was pruned; Track: where the visitor was, every half second from TrackAt on
        [NonSerialized] public double Seen;      // up to when the chronicle knows what my deeds did here while I was away
        [NonSerialized] public Dictionary<(int, int), History> Made;
        /// <summary>The deed that split it from its parent.</summary>
        public Deed Cause => Parent == 0 ? null : Deeds.FirstOrDefault(d => d.At >= Birth);
        public double At { get => Era.Sum(Round, T); set => T = Era.Wrap(value, out Round); }
        public double Birth => Era.Sum(BornRound, Born);
        /// <summary>One round of the history of one land. Every round begins from the same first day.</summary>
        public History In(Land land, int round)
        {
            Made ??= new Dictionary<(int, int), History>(); if (Made.TryGetValue((land.Id, round), out var h)) return h; if (Made.Count > 12) Made.Clear();
            return Made[(land.Id, round)] = new History(land.Dna.In(round), Deeds.Where(d => d.Land == land.Id && d.Round == round));
        }
    }

    /// <summary>A small repeatable source of chance.</summary>
    public class Dice
    {
        uint s; public Dice(int seed) { s = (uint)seed * 2654435761u + 12345; for (int i = 0; i < 4; i++) Next(); }
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; if (s == 0) s = 1; return (s >> 8) / 16777216f; }
        public float Range(float a, float b) => a + (b - a) * Next();
        public int Int(int n) => Mathf.Min(n - 1, (int)(Next() * n));
        public bool Chance(float p) => Next() < p;
        public T Of<T>(params T[] list) => list[Int(list.Length)];
        /// <summary>One index, more often a heavy one.</summary>
        public int Weighted(IList<float> w) { float sum = 0; foreach (float x in w) sum += x; float r = Next() * sum; for (int i = 0; i < w.Count; i++) if ((r -= w[i]) <= 0) return i; return w.Count - 1; }
        public static int Mix(int a, int b) { unchecked { uint h = (uint)a * 374761393u + (uint)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return (int)((h ^ (h >> 16)) & 0x7fffffff); } }
    }
}
