using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    public enum DeedKind { Stone, Pillar, Seed, Giant, Press, Plate, Take, Put, Fit, Crystal }      // from Press on: deeds of the visitor
    /// <summary>Everything that can happen. It begins with the deeds, in the order of DeedKind.</summary>
    public enum Fact { Stone, Pillar, Seed, Giant, Press, Plate, Take, Put, Fit, Crystal,
        Dry, Full, Green, Bare, Frost, Thaw, Village, Nobody, Left, Tower, Bridge, Colony, Ruin, Saved, Asleep, Tree, TreeDead, Lost, Renew,      // what the world does by itself, or because of a deed
        Began, Branch, Same, Back, Pick, Light, Talk, Cross, Door, Pass, Prune, Cage, Win }
    /// <summary>Something that happens in one round of one land, and the thing that caused it.</summary>
    public class Happen
    {
        public Fact Kind; public float T; public int Arg; public Vector2 P; public Happen Why;
        /// <summary>A deed of the player stands at the beginning of its causes.</summary>
        public bool Mine => Why == null ? Kind <= Fact.Giant : Why.Mine;
    }
    /// <summary>One thing the player did to the world, at one moment of world time. Dir: Stone -1 west or 1 east; Pillar 0 north, 1 east, 2 south, 3 west.</summary>
    [Serializable] public class Deed
    {
        public DeedKind Kind; public int Land, Dir, Round; public float T, Y; public Vector2 P; public bool Mirrored;      // Y, Mirrored: only for things that the visitor carries; there Dir is the thing
        public double At => Era.Sum(Round, T);
        public bool Same(Deed d) => Kind == d.Kind && Land == d.Land && Dir == d.Dir && Mirrored == d.Mirrored && Math.Abs(At - d.At) < 6 && (P - d.P).magnitude < 1;
    }

    /// <summary>The state of one land at one moment: a point in the space of all possible worlds. Two such points can be measured and mixed.</summary>
    public class Snap
    {
        const int N = 14; public const float High = 13; public const int Rows = 9;      // the first Rows numbers are computed step by step, the others directly
        public float T; public readonly float[] V = new float[N]; public float[] Trees = Array.Empty<float>();
        public ref float WaterW => ref V[0]; public ref float WaterE => ref V[1]; public ref float LifeW => ref V[2]; public ref float LifeE => ref V[3];
        public ref float Town => ref V[4]; public ref float Tech => ref V[5]; public ref float Tower => ref V[6]; public ref float Colony => ref V[7]; public ref float Ruin => ref V[8];
        public ref float Old => ref V[9]; public ref float Stone => ref V[10]; public ref float FallX => ref V[11]; public ref float FallZ => ref V[12]; public ref float Giant => ref V[13];
        public float Ice => History.Ice(T); public int Style => Mathf.Clamp((int)Tech, Era.Stone, Era.Future);
        public float Life(float x, int near) => Mathf.Lerp(LifeW, LifeE, Levels.Side(x, near));

        /// <summary>The point between two worlds.</summary>
        public static Snap Lerp(Snap a, Snap b, float k)
        {
            var s = new Snap { T = Era.Blend(a.T, b.T, k), Trees = new float[a.Trees.Length] };
            for (int i = 0; i < N; i++) s.V[i] = Mathf.Lerp(a.V[i], b.V[i], k); for (int i = 0; i < s.Trees.Length; i++) s.Trees[i] = Mathf.Lerp(a.Trees[i], b.Trees[i], k); return s;
        }
        //                                 waterW waterE lifeW lifeE town tech  tower colony ruin old stone  fall      giant
        static readonly float[] weight = { 0.25f, 0.25f, 0.6f, 0.6f, 0.9f, 0.2f, 0.04f, 0.3f, 0.7f, 0.2f, 0.15f, 0.12f, 0.12f, 0.1f };
        /// <summary>How different two worlds are. This is the distance along the fifth dimension.</summary>
        public static float Apart(Snap a, Snap b)
        {
            float d = 0; for (int i = 0; i < N; i++) d += weight[i] * Mathf.Abs(a.V[i] - b.V[i]); for (int i = 0; i < a.Trees.Length; i++) d += 0.12f * Mathf.Abs(a.Trees[i] - b.Trees[i]) / High; return d;
        }
    }

    /// <summary>One round of the history of one land, from the first day to the last, computed from causes: where the water goes, what grows there, who comes to live there.
    /// The deeds of the player change the causes, and everything after them comes out different.</summary>
    public class History
    {
        const float Dt = 4; const int Steps = (int)(Era.Round / Dt) + 1;
        public const float WaterMid = -0.9f, WaterHigh = -0.3f, WaterDry = -3.4f, Come = 980, Doom = 2650, Leave = 2950, Melt = Era.Round - 40, Roll = 5, Topple = 3;
        static readonly float[] first = { WaterMid, WaterMid, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0 };      // what every round begins with
        readonly float[,] row = new float[Steps, Snap.Rows]; readonly float[] old = new float[Steps]; readonly float[][] trees; readonly Deed[] deeds, seeds; readonly Dna dna; List<Happen> facts;

        /// <summary>A cold age: the rivers freeze.</summary>
        public static float Ice(float t) => Soft(800, 850, t) * (1 - Soft(930, 975, t));
        static float Soft(float a, float b, float x) { float k = Mathf.Clamp01((x - a) / (b - a)); return k * k * (3 - 2 * k); }

        public History(Dna dna, IEnumerable<Deed> list)
        {
            this.dna = dna; deeds = list.OrderBy(d => d.T).ToArray(); seeds = deeds.Where(d => d.Kind == DeedKind.Seed).ToArray(); trees = seeds.Select(_ => new float[Steps]).ToArray();
            var stone = deeds.FirstOrDefault(d => d.Kind == DeedKind.Stone); var pillar = deeds.FirstOrDefault(d => d.Kind == DeedKind.Pillar); var giant = deeds.FirstOrDefault(d => d.Kind == DeedKind.Giant);
            float ww = WaterMid, we = WaterMid, lw = 0, le = 0, town = 0, tech = 2, tower = 0, colony = 0, ruin = 0, left = 0; bool doomed = false;
            for (int i = 0; i < Steps; i++)
            {
                float t = i * Dt, cold = Ice(t); float To(float x, float target, float time) => Mathf.Lerp(x, target, 1 - Mathf.Exp(-Dt / time));
                // 1. Water. The river has two arms. A stone in one of them sends all the water into the other.
                bool shut = stone != null && t > stone.T + Roll; ww = To(ww, shut ? stone.Dir < 0 ? WaterDry : WaterHigh : WaterMid, 10); we = To(we, shut ? stone.Dir > 0 ? WaterDry : WaterHigh : WaterMid, 10);
                // 2. Life follows the water of its own side.
                float Green(float water) => Mathf.Lerp(0, 0.75f, (water - WaterDry) / (WaterMid - WaterDry) * 1.6f - 0.6f) + 0.25f * Mathf.Clamp01((water - WaterMid) / (WaterHigh - WaterMid));
                float grow = (0.1f + 0.9f * Soft(250, 420, t)) * (1 - 0.6f * cold) * (1 - 0.6f * ruin); lw = To(lw, Green(ww) * grow, 60); le = To(le, Green(we) * grow, 60);
                // 3. People come after the cold age to the arm that feeds the town, and more of them learn faster.
                float food = dna.Near > 0 ? le : lw, far = dna.Near > 0 ? lw : le; bool home = t > Come && t < Leave && ruin < 0.1f && dna.Folk != Dna.Nobody;
                float was = town; town = To(town, home && food > 0.3f ? Mathf.Clamp01(food) : 0, home && food > 0.3f ? 110 : 60); if (ruin > 0.1f) town = To(was, 0, 5);
                if (home) tech = Mathf.Min(6.5f, tech + Dt / 370 * (1 + 0.15f * dna.Tech) * Mathf.Max(0, town / 0.72f - 0.1f) * (town > 0.85f ? 1.35f : 1.1f));
                if (tech > 4 && home) tower += Dt * 0.042f * Mathf.Max(0, town - 0.56f); if (ruin > 0.1f) tower = To(tower, Mathf.Min(tower, 2.4f), 5); tower = Mathf.Min(tower, 20);
                left = ruin > 0.1f ? 0 : Mathf.Max(left, town);
                // 4. A bridge, or a dry bed, opens the far bank to them.
                bool bridge = pillar != null && t > pillar.T + Topple && pillar.Dir == (dna.Near > 0 ? 3 : 1); colony = To(colony, bridge && town > 0.3f && far > 0.3f ? 1 : 0, 90);
                // 5. The giant wakes up and walks to the town, if there is one and if nobody stopped it.
                if (!doomed && t >= Doom && town > 0.35f && (giant == null || giant.T > Doom)) doomed = true; if (doomed) ruin = To(ruin, 1, 6);
                for (int k = 0; k < seeds.Length; k++)
                {
                    var d = seeds[k]; if (t < d.T) continue; float h = i > 0 ? trees[k][i - 1] : 0, life = Mathf.Lerp(lw, le, Levels.Side(d.P.x, dna.Near));
                    trees[k][i] = life > 0.3f && ruin < 0.1f ? Mathf.Min(Snap.High, h + Dt * Snap.High / 260 * life / 0.75f * (1 - cold)) : Mathf.Max(0, h - Dt * Snap.High / 200 * (1 - cold));
                }
                float[] now = { ww, we, lw, le, town, tech, tower, colony, ruin }; for (int k = 0; k < now.Length; k++) row[i, k] = now[k]; old[i] = Mathf.Clamp01(left - town) * (1 - ruin);
            }
        }

        /// <summary>What happens in this round, in the order of time, and what caused what.</summary>
        public List<Happen> Facts => facts ??= Tell();

        List<Happen> Tell()
        {
            var all = new List<Happen>(); int near = dna.Near;
            Happen Add(Fact kind, float t, Happen why = null, int arg = 0, Vector2 p = default) { var h = new Happen { Kind = kind, T = t, Why = why, Arg = arg, P = p }; all.Add(h); return h; }
            Happen Did(DeedKind kind) { var d = deeds.FirstOrDefault(x => x.Kind == kind); return d == null ? null : Add((Fact)kind, d.T, null, d.Dir, d.P); }
            Happen Last(Fact kind, float t, int arg) => all.LastOrDefault(h => h.Kind == kind && h.T <= t && h.Arg == arg);
            Happen Dead(float t, int side) => Last(Fact.Bare, t, side) ?? Last(Fact.Dry, t, side);      // why nothing lives on this side
            float First(int k, float line, bool up, float from = 0) { for (int i = (int)(from / Dt); i < Steps; i++) if (up ? row[i, k] > line : row[i, k] < line) return i * Dt; return -1; }

            Happen stone = Did(DeedKind.Stone), pillar = Did(DeedKind.Pillar), giant = Did(DeedKind.Giant), village = null, end = null, ruin = null;
            if (stone != null)
            {
                float t = First(stone.Arg < 0 ? 0 : 1, -2.15f, false); if (t >= 0) Add(Fact.Dry, t, stone, stone.Arg);
                t = First(stone.Arg < 0 ? 1 : 0, -0.6f, true); if (t >= 0) Add(Fact.Full, t, stone, -stone.Arg);
            }
            for (int k = 2; k < 4; k++)
            {
                int side = k == 2 ? -1 : 1; float t = First(k, 0.4f, true); if (t < 0) continue;
                Add(Fact.Green, t, Last(Fact.Full, t, side), side); t = First(k, 0.15f, false, t); if (t >= 0) Add(Fact.Bare, t, Last(Fact.Dry, t, side), side);
            }
            Add(Fact.Frost, 825); Add(Fact.Thaw, 955); float came = First(4, 0.2f, true), fell = First(8, 0.05f, true), late = Come + 120;
            if (came >= 0) village = Add(Fact.Village, came, Last(Fact.Green, came, near));
            else Add(Fact.Nobody, late, dna.Folk == Dna.Nobody ? null : Dead(late, near), dna.Folk == Dna.Nobody ? 1 : 0);
            if (fell >= 0) ruin = Add(Fact.Ruin, fell, village);
            if (village != null)
            {
                float t = First(4, 0.1f, false, came + Dt); if (t >= 0) end = Add(Fact.Left, t, ruin != null && ruin.T <= t ? ruin : t < Leave ? Dead(t, near) : null);
                t = First(6, 2, true); if (t >= 0) Add(Fact.Tower, t, village);
            }
            if (pillar != null && pillar.Arg == (near > 0 ? 3 : 1))
            {
                var bridge = Add(Fact.Bridge, Mathf.Min(Era.Round - 1, pillar.T + Topple), pillar); float t = First(7, 0.5f, true); if (t >= 0) Add(Fact.Colony, t, bridge);
            }
            if (ruin == null)
            {
                bool town = row[(int)(Doom / Dt), 4] > 0.35f;
                if (town && giant != null && giant.T <= Doom) Add(Fact.Saved, Doom + 5, giant); else if (!town && dna.Folk != Dna.Nobody) Add(Fact.Asleep, Doom + 5, end ?? all.FirstOrDefault(h => h.Kind == Fact.Nobody));
            }
            for (int k = 0; k < seeds.Length; k++)
            {
                var d = seeds[k]; var seed = Add(Fact.Seed, d.T, null, k, d.P); float top = 0; bool grown = false; int side = Levels.Side(d.P.x, near) > 0.5f ? 1 : -1;
                for (int i = 0; i < Steps; i++)
                {
                    float h = trees[k][i], t = i * Dt; top = Mathf.Max(top, h); if (!grown && h > Snap.High * 0.6f) { grown = true; Add(Fact.Tree, t, seed, k, d.P); }
                    if (t > d.T + 60 && h < 0.1f) { Add(top > 1 ? Fact.TreeDead : Fact.Lost, t, ruin != null && ruin.T <= t ? ruin : Dead(t, side) ?? seed, k, d.P); break; }
                }
            }
            Add(Fact.Renew, Era.Round - 1); return all.OrderBy(h => h.T).ToList();
        }

        public Snap At(float t, IList<Vector2> spots)
        {
            float f = Mathf.Clamp(t / Dt, 0, Steps - 1.001f); int i = (int)f; f -= i; var s = new Snap { T = t, Trees = new float[spots.Count] };
            for (int k = 0; k < Snap.Rows; k++) s.V[k] = Mathf.Lerp(row[i, k], row[i + 1, k], f); s.Old = Mathf.Lerp(old[i], old[i + 1], f); s.Giant = 1;
            foreach (var d in deeds)
            {   // What moves is computed exactly: with time running back, the stone rolls up again.
                if (t < d.T) continue;
                if (d.Kind == DeedKind.Stone && s.Stone == 0) { float k = Mathf.Clamp01((t - d.T) / Roll); s.Stone = d.Dir * k * k * (1.6f - 0.6f * k); }
                else if (d.Kind == DeedKind.Pillar && s.FallX == 0 && s.FallZ == 0) { float k = Mathf.Pow(Mathf.Clamp01((t - d.T) / Topple), 2.5f); if (d.Dir % 2 == 0) s.FallZ = 1 - d.Dir; else s.FallX = 2 - d.Dir; s.FallX *= k; s.FallZ *= k; }
                else if (d.Kind == DeedKind.Giant) s.Giant = 0;
            }
            for (int k = 0; k < seeds.Length; k++) if (t >= seeds[k].T) { int at = spots.IndexOf(seeds[k].P); if (at >= 0) s.Trees[at] = Mathf.Lerp(trees[k][i], trees[k][i + 1], f); }
            // The end of a round: everything goes back to its place, and the next round begins from there.
            float over = Soft(Melt, Era.Round - 1, t); if (over > 0) { for (int k = 0; k < first.Length; k++) s.V[k] = Mathf.Lerp(s.V[k], first[k], over); for (int k = 0; k < s.Trees.Length; k++) s.Trees[k] *= 1 - over; }
            return s;
        }
    }
}
