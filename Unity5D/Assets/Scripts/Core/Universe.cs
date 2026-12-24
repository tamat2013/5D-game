using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game5D
{
    /// <summary>The ages every universe goes through. Ruin is not an age of its own: it is what follows the end of a destroyed universe.</summary>
    public static class Era
    {
        public const int Dawn = 0, Beasts = 1, Stone = 2, Ancient = 3, Village = 4, City = 5, Future = 6, After = 7, Ruin = 8, Count = 9;
        public const float Long = 400, End = 8 * Long - 1;      // seconds of world time
        public static readonly string[] Names = { "שחר העולם", "ימי הדינוזאורים", "ימי האדם הקדמון", "העת העתיקה", "ימי הכפרים", "ימי הערים", "העתיד הרחוק", "אחרי כולם", "אחרי החורבן" };
        public static int At(float t, float end = float.MaxValue) => t > end ? Ruin : Mathf.Clamp((int)(t / Long), 0, After);
        public static float Start(int era) => era * Long + 160;
        public static int Mask(params int[] eras) { int m = 0; foreach (int e in eras) m |= 1 << e; return m; }
        public static int From(int a, int b) { int m = 0; for (int e = a; e <= b; e++) m |= 1 << e; return m; }
        public const int All = -1;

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
        public int Seed = 5, Biome, Folk, Land, Start = Era.Village;
        public float Peace = 0.5f, Tech, Life = 0.5f, Heat, Strange, Gravity = 1, Giant, Hue;
        public Dna Clone() => (Dna)MemberwiseClone();
        /// <summary>The numbers that taste can be measured on.</summary>
        public float[] Traits() => new[] { Peace, Tech, Life * 2 - 1, Heat, Strange, 1 - Gravity, Giant };
        /// <summary>How advanced the buildings of an age are here: people may stay behind, or run ahead.</summary>
        public int Style(int era) => era < Era.Stone || era > Era.Future ? era : Mathf.Clamp(era + Mathf.RoundToInt(Tech * 1.4f), Era.Stone, Era.Future);
    }

    /// <summary>One universe. It has its own world, its own clock, and it goes on when nobody is there.</summary>
    [Serializable] public class Universe
    {
        public int Id, Parent, Chapter = 1, Forks, Hits;
        public Dna Dna = new Dna();
        public string Name, Tale, Choice;      // Choice: the answer of the player that made this universe
        public float T, Flow = 1, End = float.MaxValue;      // Flow: how fast time runs here, and which way, while nobody is here
        public int Knot, Option = -1; public float Born; public Vector2 Door;      // the trouble here; the end that made this universe, and the time and the place where it and its parent were one
        public float[] Took = { -1, -1, -1 }; public List<Laid> Laid = new List<Laid>(); public List<string> Heard = new List<string>(); public string Friend;      // who heard the decision that made this universe, and is still here
        public bool Seen; public Vector3 Pos; [NonSerialized] public Level Made; public float Left;      // Left: the world time when it was left
        public bool Ruined => End < float.MaxValue;
        public int Age => Era.At(T, End);
        /// <summary>The end of time here: in a destroyed universe some time after the end.</summary>
        public float Last => Ruined ? Mathf.Min(Era.End, End + Level.Day * 2) : Era.End;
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
