using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>The endless game: causes and effects through time, the walk along the fifth dimension, and a bot that finds every light with the real input.</summary>
public partial class LevelBotTests
{
    static Vector2 Turn(Vector2 d) => new Vector2(-d.y, d.x);
    string Where => $"land {g.Land.Id} world {g.Here.Id} of {g.Verses.Count} [{string.Join(" ", g.Here.Deeds.Select(d => d.Kind + "" + d.Dir + "@" + d.T.ToString("0")))}] at {g.Pos} T {g.T:0} gear {g.Gear:0.0} K {g.K:0.00} gap {g.Gap:0.0} lights {string.Join(",", g.Shards)} water {g.S.WaterW:0.0}/{g.S.WaterE:0.0} life {g.S.LifeW:0.0}/{g.S.LifeE:0.0} town {g.S.Town:0.00} tech {g.S.Tech:0.0} tower {g.S.Tower:0.0} ruin {g.S.Ruin:0.0}";
    void Fail(string what) => Assert.Fail(what + ": " + Where);
    static readonly Vector2[] none = new Vector2[0];
    static Snap At5(Dna d, float t, params Deed[] deeds) => new History(d, deeds).At(t, deeds.Where(x => x.Kind == DeedKind.Seed).Select(x => x.P).ToArray());
    static Deed Stone(int dir, float t) => new Deed { Kind = DeedKind.Stone, Dir = dir, T = t };
    static Deed Pillar(int dir, float t) => new Deed { Kind = DeedKind.Pillar, Dir = dir, T = t };

    /// <summary>Walk without moving time, around whatever stands in the way. The side is chosen so that the gear stays low.</summary>
    void Travel(Vector2 to, string what, float near = 0.4f, Func<bool> done = null)
    {
        float best = float.MaxValue; int still = 0, side = 1, detour = 0;
        for (int i = 0; i < 4000; i++)
        {
            var d = to - new Vector2(g.Pos.x, g.Pos.z); if (d.magnitude < near || done != null && done()) return;
            if (d.magnitude < best - 0.05f) { best = d.magnitude; still = 0; } else still++;
            if (still > 25 && detour == 0) { detour = 45; side = -side; }
            var go = d.normalized * Mathf.Clamp(d.magnitude / 0.6f, 0.15f, 1); if (detour > 0) { detour--; best = float.MaxValue; still = 0; go = (Turn(d.normalized) * side + d.normalized * (i % 90 < 45 ? 0.3f : -0.3f)).normalized; }
            g.Step(Dt, new MoveInput { Dir = go, Face = g.Gear > 1 ? -Turn(go) : Turn(go), Jump = still > 12 || detour > 0 });
        }
        Fail("cannot reach " + what + " " + to + " near " + string.Join(" ", g.Near(g.Pos, 1.5f).Select(b => b.Def.Skin + b.P + b.H)) + " slope " + g.Level.Ground.Slope(g.Pos.x, g.Pos.z));
    }
    /// <summary>Run to and fro until the wanted moment; the gear goes up for a long way and down near its end.</summary>
    void TimeTo(Func<float> left, string what, float exact = 1)
    {
        var axis = new Vector2(Mathf.Cos(1), Mathf.Sin(1)); bool shift = false;
        for (int i = 0; i < 9000; i++)
        {
            float d = left(); if (Mathf.Abs(d) < exact) return;
            float want = Mathf.Clamp(Mathf.Abs(d) / 3, 0.25f, g.Cap); if (i % 80 == 0) shift = g.Gear < want * 0.6f || g.Gear > want * 1.7f;
            var dir = axis * (i % 80 < 40 ? 1 : -1);
            g.Step(Dt, new MoveInput { Dir = dir * (Mathf.Abs(d) < 2 && !shift ? 0.4f : 1), Face = shift ? (g.Gear < want ? Turn(dir) : -Turn(dir)) : dir * Mathf.Sign(d), Run = !shift && Mathf.Abs(d) > 5 });
        }
        Fail("time does not get to " + what);
    }
    float ToHour(float hour) { float a = Mathf.Repeat(hour - g.Hour, 24) * Level.Day / 24; return a > Level.Day / 2 && g.T + a - Level.Day > 0 || g.T + a > Era.Round ? a - Level.Day : a; }
    void Leap(Vector2 to, string what)
    {
        for (int i = 0; i < 260; i++)
        {
            var d = to - new Vector2(g.Pos.x, g.Pos.z); if (d.magnitude < 0.35f && g.Grounded) return;
            g.Step(Dt, new MoveInput { Dir = d.normalized * Mathf.Clamp01(d.magnitude / 0.5f), Face = g.Gear > 0.5f ? -Turn(d) : Turn(d), Jump = true });
        }
        Fail("cannot jump to " + what);
    }
    void Time5(float t) => TimeTo(() => t - g.T, "second " + t, 2);
    /// <summary>Hold Q and walk along the fifth dimension until something is true.</summary>
    void Fifth(int dir, Func<bool> done, string what) { for (int i = 0; i < 1500; i++) { if (done()) return; g.Step(Dt, new MoveInput { Fifth = true, Cross = dir }); } Fail("the fifth dimension: " + what); }
    void GoTo(Universe u) { for (int i = 0; i < 9 && g.Here != u; i++) { var was = g.Here; Fifth(g.Verses.IndexOf(u) > g.Verses.IndexOf(g.Here) ? 1 : -1, () => g.Here != was, "to world " + u.Id); } Assert.AreSame(u, g.Here, Where); }
    void E(Act want) { Wait(20); Assert.AreEqual(want, g.Can(out _), Where); Assert.AreEqual(want, g.Use(), Where); }
    void Push(int dir) { Travel(new Vector2(0, 30), "the hill", 2); if (dir < 0) { Travel(new Vector2(7, 42), "the hill side", 1); Travel(new Vector2(4.1f, 48), "the stone", 0.4f, () => g.Can(out var d) == Act.Push && d.Dir == dir); } else { Travel(new Vector2(-7, 42), "the hill side", 1); Travel(new Vector2(-4.1f, 48), "the stone", 0.4f, () => g.Can(out var d) == Act.Push && d.Dir == dir); } E(Act.Push); }

    // ---------- the fourth dimension: causes and what follows from them ----------
    [Test] public void History_TheRiverDecidesWhoLivesWhere()
    {
        for (int seed = 1; seed < 40; seed++)
        {
            var d = new Dna { Seed = seed, Near = seed % 2 * 2 - 1, Tech = (seed % 5 - 2) * 0.4f }; int near = d.Near; float Food(Snap s) => near > 0 ? s.LifeE : s.LifeW;
            Snap calm = At5(d, 2400), fed = At5(d, 2400, Stone(-near, 900)), dry = At5(d, 2400, Stone(near, 900));
            Assert.AreEqual(calm.WaterW, calm.WaterE); Assert.Less(near > 0 ? dry.WaterE : dry.WaterW, -3); Assert.Greater(near > 0 ? fed.WaterE : fed.WaterW, -0.4f);
            Assert.Greater(Food(fed), Food(calm) + 0.1f); Assert.Less(Food(dry), 0.1f, "no water, no life"); Assert.Less(dry.Town, 0.05f, "no food, no town"); Assert.Greater(calm.Town, 0.5f); Assert.Greater(fed.Town, calm.Town + 0.1f);
            Assert.Greater(At5(d, 2620, Stone(-near, 900)).Tower, 14.4f, "a strong town finishes its tower"); Assert.Less(At5(d, 2620).Tower, 10, "a plain town does not");
            // The same stone, but later: the town was there and is gone.
            var late = At5(d, 2400, Stone(near, 1900)); Assert.Less(late.Town, 0.1f); Assert.Greater(late.Old, 0.4f, "empty houses stay");
        }
    }
    [Test] public void History_BridgeGiantAndTrees()
    {
        foreach (int near in new[] { -1, 1 })
        {
            var d = new Dna { Seed = 3, Near = near }; int over = near > 0 ? 3 : 1;
            Assert.AreEqual(0, At5(d, 2300).Colony, 0.01f); for (int i = 0; i < 4; i++) { float c = At5(d, 2300, Pillar(i, 1500)).Colony; if (i == over) Assert.Greater(c, 0.8f); else Assert.AreEqual(0, c, 0.01f); }
            Assert.Greater(At5(d, 2720).Ruin, 0.95f, "the giant comes"); Assert.Less(At5(d, 2640).Ruin, 0.01f); Assert.Less(At5(d, 2720, new Deed { Kind = DeedKind.Giant, T = 2000 }).Ruin, 0.01f, "somebody stopped it");
            Assert.Less(At5(d, 2720, Stone(near, 900)).Ruin, 0.01f, "nobody lives here, so it sleeps on");
            var seed = new Deed { Kind = DeedKind.Seed, T = 1300, P = new Vector2(near * 30, 0) }; Assert.Less(At5(d, 1310, seed).Trees[0], 1.5f); Assert.Greater(At5(d, 2000, seed).Trees[0], 12.5f); Assert.Less(At5(d, 2300, Stone(near, 1290), seed).Trees[0], 1, "no water, no tree");
        }
    }
    [Test] public void Time_RunsBackExactly()
    {
        g = new Simulation(); Push(1); float t0 = g.T; var seen = new List<(float, float[])>(); Travel(new Vector2(0, 20), "a flat place", 1);
        while (g.T < t0 + 60) { g.Step(Dt, new MoveInput { Dir = (int)(g.T / 2) % 2 == 0 ? Vector2.up : Vector2.down, Face = (int)(g.T / 2) % 2 == 0 ? Vector2.up : Vector2.down }); seen.Add((g.T, (float[])g.S.V.Clone())); }
        foreach (var (t, v) in seen) { var s = g.Look(g.Here, t); for (int i = 0; i < v.Length; i++) Assert.AreEqual(v[i], s.V[i], 1e-4f); }
        Assert.AreEqual(1, g.S.Stone, 0.01f); Assert.Less(g.S.WaterE, -3); Time5(t0 + 2.4f); Assert.Less(g.S.Stone, 0.95f, "it rolls up the hill again"); Assert.Greater(g.S.WaterE, -1.5f, "and the water is back");
    }

    // ---------- the fifth dimension: all the worlds that could be ----------
    [Test] public void Fifth_WorldsAreBornOnlyFromDeeds()
    {
        g = new Simulation(); Travel(new Vector2(4, 20), "a walk"); Wait(200, new MoveInput { Jump = true }); Wait(30, new MoveInput { Fifth = true, Cross = 1 }); Assert.IsTrue(g.Pulled, "nothing is there yet"); Assert.IsNull(g.To); Assert.AreEqual(1, g.Verses.Count, "no deed, no new world");
        Push(-1); Assert.AreEqual(2, g.Verses.Count); Assert.AreEqual(2, g.Here.Id); Assert.AreEqual(0, g.Verses.IndexOf(g.Here), "a push to the west: the new world lies on the west side"); float born = g.Here.Born; Assert.AreEqual(born, g.Verse(1).T, 0.01f, "the old world stays at the moment of the choice");
        Travel(new Vector2(4, 40), "beside the hill", 1); Time5(born + 60); GoTo(g.Verse(1)); Assert.AreEqual(0, g.S.Stone, "here it was never pushed");
        // The same choice at the same moment is the same world, the other one is not.
        Time5(born); Push(-1); Assert.Less(Mathf.Abs(g.T - born), 60); int count = g.Verses.Count; GoTo(g.Verse(1)); Push(1); Assert.AreEqual(count + 1, g.Verses.Count); Assert.Greater(g.Verses.IndexOf(g.Here), g.Verses.IndexOf(g.Verse(1)), "a push to the east lies on the east side");
    }
    [Test] public void Time_APushCarriesTimeUntilItIsOver()
    {
        g = new Simulation(); Push(1); float t = g.T; Wait(400); Assert.AreEqual(1, g.S.Stone, 0.01f, "I stand and see it roll"); float end = g.T; Assert.Greater(end, t + History.Roll); Wait(60); Assert.AreEqual(end, g.T, 0.001f, "then time stands again");
    }
    [Test] public void Fifth_TheFirstWorldHasNoParent()
    {
        g = new Simulation(); Push(1); Assert.AreEqual(2, g.Verses.Count); Assert.IsNull(g.Verse(g.Verse(1).Parent), "the diagram walks up to the first world and stops there"); Assert.AreEqual(1, g.Here.Parent);
    }
    [Test] public void Fifth_IsAWalkAndNotAJump()
    {
        g = new Simulation(); Push(-1); Travel(new Vector2(4, 40), "beside the hill", 1); Time5(g.T + 80); var here = g.Here; float t = g.T, other = g.Verse(1).T; var pos = g.Pos; var last = (float[])g.S.V.Clone(); int steps = 0; float seen = 0;
        while (g.Here == here && steps++ < 900)
        {
            float k = g.K; g.Step(Dt, new MoveInput { Fifth = true, Cross = 1 }); for (int i = 0; i < last.Length; i++) { Assert.Less(Mathf.Abs(g.S.V[i] - last[i]), 0.15f, "no jumps, number " + i + " " + Where); } last = (float[])g.S.V.Clone(); if (g.To != null) { Assert.Greater(g.K, k); seen = g.K; }
            Assert.Less(new Vector2(g.Pos.x - pos.x, g.Pos.z - pos.z).magnitude, 0.5f, "the body stays where it is");
        }
        Assert.AreEqual(1, g.Here.Id, Where); Assert.Greater(seen, 0.9f); Assert.Greater(steps, 25, "it takes a while"); Assert.AreEqual(other, g.T, 0.1f); Assert.AreEqual(t, here.T, 0.1f, "no time passed there");
        // Letting go in the first half slides back.
        Fifth(-1, () => g.To != null && g.K > 0.3f, "a start"); for (int i = 0; i < 400 && g.To != null; i++) g.Step(Dt, default); Assert.AreEqual(1, g.Here.Id); Assert.IsNull(g.To); Assert.AreEqual(other, g.T, 0.1f);
        Fifth(-1, () => g.To != null && g.K > 0.7f, "most of the way"); for (int i = 0; i < 400 && g.To != null; i++) g.Step(Dt, default); Assert.AreSame(here, g.Here, "in the second half it slides on");
    }
    [Test] public void Fifth_WorldsDriftApartAndTooFarPullsBack()
    {
        g = new Simulation(); Push(-1); var a = g.Here; var b = g.Verse(1); float born = a.Born; Assert.AreEqual(Simulation.Closest, g.Between(a, b), 0.2f, "just parted: very close"); float was = 0; foreach (float t in new[] { 5f, 20, 80, 300, 700 }) { float d = g.Between(a, b, born + t); Assert.Greater(d, was, "they drift apart, " + t); was = d; }
        GoTo(b); Push(1); var dry = g.Here; Travel(new Vector2(0, 20), "a flat place", 1); Time5(2500); Assert.Less(g.S.Town, 0.1f, Where); float gap = g.Between(dry, b); Assert.Greater(gap, g.Reach, "a dead land is far from a living one " + Where);
        Wait(400, new MoveInput { Fifth = true, Cross = -1 }); Assert.IsTrue(g.Pulled); Assert.Less(g.K, 1); Assert.Greater(g.K, 0.2f); Wait(600); Assert.AreSame(dry, g.Here); Assert.IsNull(g.To, "pulled back");
        // The way there is through time: at the moment they parted the two worlds are the same.
        Time5(dry.Born + 3); Assert.Less(g.Between(dry, b), g.Reach); GoTo(b);
    }
    [Test] public void Universes_GoOnTheWayTheyWereLeft()
    {
        g = new Simulation(); Push(-1); var a = g.Here; Travel(new Vector2(4, 36), "beside the hill", 1); Wait(120, new MoveInput { Dir = Vector2.right, Face = Vector2.right }); Assert.Greater(g.Flow, 0); GoTo(g.Verse(1)); float t = a.T; g.Background(60); Assert.Greater(a.T, t + 20, "it went on"); t = g.T; Wait(30); Assert.AreEqual(t, g.T, "here time waits for me");
        while (a.At < 2800) g.Background(20); Assert.Greater(g.Look(a, a.At).Ruin, 0.9f, "nobody stopped the giant there"); Assert.Less(g.S.Ruin, 0.01f, "and this world is in peace");
        g.Background(9000); Assert.Greater(a.Round, 1, "time there has no end"); Assert.That(a.T, Is.InRange(0, Era.Round)); a.Flow = -3; g.Background(9000); Assert.Less(a.Round, -1, "and no beginning");
    }

    // ---------- time without a first day and without a last one ----------
    [Test] public void Endless_TheEndFlowsIntoTheBeginning()
    {
        foreach (int dir in new[] { -1, 0, 1 })
        {
            var u = new Universe { Id = 1 }; if (dir != 0) { u.Deeds.Add(Stone(dir, 1500)); u.Deeds.Add(Pillar(dir + 2, 1600)); u.Deeds.Add(new Deed { Kind = DeedKind.Seed, T = 1300, P = new Vector2(30, 0) }); }
            var land = new Land(); var spots = new[] { new Vector2(30, 0) }; Snap At(double at) { float t = Era.Wrap(at, out int round); return u.In(land, round).At(t, spots); }
            foreach (int round in new[] { -2, -1, 0, 1 })
            {
                var last = At(round * (double)Era.Round + 3100); if (round == 0 && dir != 0) Assert.AreEqual(dir, last.Stone, 0.01f, "the stone lies where it was pushed to"); else Assert.AreEqual(0, last.Stone, "in another round nobody pushed it");
                for (float t = 3100; t < 3300; t += 0.25f) { var s = At(round * (double)Era.Round + t); for (int i = 0; i < 13; i++) Assert.Less(Mathf.Abs(s.V[i] - last.V[i]), i == 6 ? 0.4f : 0.12f, $"no jump, number {i}, round {round}, second {t}"); Assert.Less(Mathf.Abs(s.Trees[0] - last.Trees[0]), 0.4f); last = s; }
                Assert.AreEqual(0, last.Stone, 1e-5f); Assert.AreEqual(0, last.Town, 1e-5f, "a new world");
            }
        }
    }
    [Test] public void Endless_TimeCanBeWalkedPastTheEndAndBeforeTheBeginning()
    {
        foreach (int way in new[] { -1, 1 })
        {
            var save = Simulation.New(); save.Verses[0].T = way > 0 ? Era.Round - 8 : 8; save.Verses[0].Deeds.Add(Stone(1, 900)); g = new Simulation(save); Assert.AreEqual(way > 0 ? 1 : 0, Mathf.Abs(g.S.Stone) > 0.01f ? 1 : 0); var land = g.Land; double was = g.Now; bool told = false;
            for (int i = 0; i < 3000 && Mathf.Abs((float)(g.Now - was)) < 40; i++)
            {
                double now = g.Now; var d = i % 80 < 40 ? Vector2.right : Vector2.left; g.Step(Dt, new MoveInput { Dir = d, Face = d * way }); while (g.Events.Count > 0) told |= g.Events.Dequeue() == GameEvent.Round;
                Assert.GreaterOrEqual((g.Now - now) * way, 0, "time never jumps back"); Assert.Less(Mathf.Abs((float)(g.Now - now)), 1); Assert.That(g.T, Is.InRange(0, Era.Round));
            }
            Assert.AreEqual(way > 0 ? 1 : -1, g.Round, Where); Assert.IsTrue(told); Assert.AreSame(land, g.Land); Assert.AreEqual(0, g.S.Stone, "there the stone was never pushed"); Assert.AreEqual(1, g.Verses.Count, "walking through time alone makes no new world");
        }
    }
    [Test] public void Endless_ADeedInAnotherRoundIsRememberedThere()
    {
        var save = Simulation.New(); save.Verses[0].Round = 5; g = new Simulation(save); Assert.AreEqual(5, g.Round); Push(-1); var u = g.Here; Assert.AreEqual(5, u.BornRound); Assert.AreEqual(5, u.Cause.Round); Assert.AreEqual(u.Birth, u.Cause.At, 0.01);
        Travel(new Vector2(4, 40), "beside the hill", 1); Time5(g.T + 60); Assert.AreEqual(-1, g.S.Stone, 0.01f); Assert.AreEqual(0, g.Look(u, 4 * (double)Era.Round + g.T).Stone, "not in the round before"); Assert.AreEqual(-1, g.Look(u, g.Now).Stone, 0.01f);
        g = new Simulation(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Save()))); Assert.AreEqual(5, g.Round); Assert.AreEqual(-1, g.S.Stone, 0.01f, "and it is saved");
        GoTo(g.Verse(1)); Assert.AreEqual(5, g.Round); Assert.AreEqual(0, g.S.Stone);
    }
    [Test] public void Endless_TimesAreBlendedByTheShortWay()
    {
        Assert.AreEqual(5, Era.Blend(Era.Round - 5, 15, 0.5f), 0.01f); Assert.AreEqual(Era.Round - 5, Era.Blend(5, Era.Round - 15, 0.5f), 0.01f); Assert.AreEqual(1500, Era.Blend(1000, 2000, 0.5f), 0.01f);
        foreach (double at in new[] { -1e-9, -0.001, 0, 3199.99999, 3200, -3200, 1e6, -1e6 }) { float t = Era.Wrap(at, out int round); Assert.That(t >= 0 && t < Era.Round, at + " " + t); Assert.AreEqual(at, Era.Sum(round, t), 0.001); }
    }

    // ---------- the whole land ----------
    [Test] public void Lights_AllOfThemCanBeFound()
    {
        g = new Simulation(); int n = g.Land.Dna.Near, f = -n; void Got(int i) { if (!g.Shards.Contains(i)) Fail("light " + i); }
        // 4: only on the way between two worlds.
        Push(-n); var fed = g.Here; var one = g.Verse(1); Travel(new Vector2(n * 4, 36), "beside the hill", 1); Time5(g.T + 60); Travel(new Vector2(n * 20, 33), "the ring", 1, () => new Vector2(g.Pos.x - n * 20, g.Pos.z - 33).magnitude < 0.8f); Wait(20); Assert.IsFalse(g.Shards.Contains(4)); Fifth(n > 0 ? 1 : -1, () => g.Shards.Contains(4) || g.To == null && g.Here == one, "the light between"); Got(4); Wait(300); GoTo(fed);
        // 0: over the dry bed to the far bank.
        Travel(new Vector2(f * 20, 0), "west", 2); Travel(new Vector2(f * 66, -14), "the far bank", 0.6f, () => g.Shards.Contains(0)); Got(0); Travel(new Vector2(f * 20, 0), "back", 2);
        // 1: on the bed of the arm that feeds the town, so in a world where that arm is dry.
        GoTo(one); Push(n); Travel(new Vector2(n * 4, 36), "beside the hill", 1); Time5(g.T + 60); Travel(new Vector2(n * 30, 8), "the bank", 2); Travel(new Vector2(n * 47, 8), "the bed", 0.6f, () => g.Shards.Contains(1)); Got(1); Travel(new Vector2(n * 30, 8), "out of the bed", 2); Time5(g.Here.Born + 2); GoTo(one);
        // 2: on the tower that only a strong town finishes. The stone has to fall long before.
        Travel(new Vector2(0, 30), "the hill", 2); Time5(1000); Push(-n); Travel(new Vector2(0, 30), "the hill", 2); Time5(2560); Assert.Greater(g.S.Tower, 14.4f, Where); Travel(new Vector2(0, 8), "the square", 1); Stairs(36, 0.36f, 1.9f, Vector2.zero, "the tower", () => g.Shards.Contains(2)); if (!g.Shards.Contains(2)) Leap(Vector2.zero, "the top of the tower"); Wait(10); Got(2);
    }
    /// <summary>Up a spiral of steps.</summary>
    void Stairs(int n, float turn, float r, Vector2 c, string what, Func<bool> done)
    {
        Travel(c + new Vector2(r + 2.4f, 0), what, 0.4f); for (int i = 0; i < n && !done(); i++) { var to = c + new Vector2(Mathf.Cos(i * turn), Mathf.Sin(i * turn)) * (r + 0.15f); Leap(to, what + " step " + i); }
    }
    [Test] public void Lights_ATreePlantedLongAgoIsALadder()
    {
        g = new Simulation(); int f = -g.Land.Dna.Near; var spire = new Vector2(f * 20, -52); Travel(g.Level.Mother - new Vector2(f * 3, 2), "the old tree", 0.8f, () => g.Can(out _) == Act.Pick); E(Act.Pick); Assert.IsTrue(g.Seed);
        var at = spire + new Vector2(-f * 6.4f, 0); Travel(new Vector2(f * 8, -20), "south", 2); Travel(at, "beside the rock", 0.3f); Time5(1300); Travel(at, "beside the rock", 0.3f); E(Act.Plant); Assert.AreEqual(2, g.Verses.Count); Travel(at + new Vector2(-f * 5, 3), "aside", 1); Time5(2300); Assert.Greater(g.S.Trees[0], 12, Where);
        Stairs(28, 0.42f, 1.75f, at, "the tree", () => g.Pos.y > g.S.Trees[0] * 0.88f - 0.6f); Leap(at + new Vector2(f * 1.2f, 0), "the crown"); Leap(spire, "the rock"); Wait(20); if (!g.Shards.Contains(3)) Fail("light 3");
    }
    [Test] public void Pillar_BecomesABridge()
    {
        g = new Simulation(); int f = -g.Land.Dna.Near; var p = g.Level.Pillar; Travel(new Vector2(f * 20, -8), "the pillar", 2); Travel(p - new Vector2(f * 2.6f, 0), "the pillar", 0.4f, () => g.Can(out var d) == Act.Topple && d.Dir == (f > 0 ? 1 : 3)); E(Act.Topple); Time5(g.T + 5); Assert.AreEqual(f, g.S.FallX, 0.01f);
        Travel(p - new Vector2(f * 1, 0), "the end of the bridge", 0.5f); for (int i = 1; i < 19; i++) { Leap(p + new Vector2(f * i, 0), "the bridge " + i); if (i > 4 && i < 15) Assert.Greater(g.Pos.y, 0, Where); }
        Travel(new Vector2(f * 66, -14), "the far light", 0.6f, () => g.Shards.Contains(0)); Assert.IsTrue(g.Shards.Contains(0), Where);
    }
    [Test] public void Giant_CanBeBeatenAndTheTownLives()
    {
        g = new Simulation(); Beat(); Assert.AreEqual(2, g.Verses.Count); Assert.AreEqual(1, g.Stars); Travel(new Vector2(0, -8), "home", 2); Time5(2760); Assert.Less(g.S.Ruin, 0.01f, Where); Assert.Greater(g.Look(g.Verse(1), 2760).Ruin, 0.9f, "in the other world nobody stopped it");
    }
    [TestCase(1)] [TestCase(2)] [TestCase(3)] public void Giants_OfOtherLandsCanBeBeaten(int part)
    {
        var bad = new List<string>(); var kinds = new HashSet<int>(); for (int seed = part * 10; seed < part * 10 + 4; seed++) { g = Elsewhere(seed, part); kinds.Add(g.Level.Boss.Kind); try { Beat(); } catch (AssertionException e) { bad.Add(e.Message); } } Assert.IsEmpty(bad, string.Join("\n", bad));
    }
    /// <summary>A game that already is a few lands away.</summary>
    static Simulation Elsewhere(int seed, int far)
    {
        var save = Simulation.New(seed); var dice = new Dice(seed); var d = save.Lands[0].Dna; for (int i = 1; i <= far; i++) { var s = At5(d, dice.Range(200, 3100), dice.Chance(0.6f) ? new[] { Stone(dice.Of(-1, 1), 900) } : new Deed[0]); d = Levels.Grow(d, s, Dice.Mix(seed, i)); save.Lands.Add(new Land { Id = i, From = i - 1, Side = 1, Dna = d }); } save.At = far; return new Simulation(save);
    }
    [Test] public void Lands_NeverEndAndAreAllDifferent()
    {
        g = new Simulation(); Travel(new Vector2(0, -60), "south", 2); Travel(new Vector2(0, -106), "the pass", 2, () => g.Land.Id == 1); Assert.AreEqual(1, g.Land.Id, Where); Assert.AreEqual(1, g.Verses.Count, "a walk makes no new world"); Wait(30); Assert.Less(g.Pos.magnitude, 100); Travel(new Vector2(g.Pos.x * 0.8f, g.Pos.z * 0.8f), "inside", 2); var out1 = new Vector2(0, -106); Travel(out1, "back", 2, () => g.Land.Id == 0); Assert.AreEqual(0, g.Land.Id, Where);
        var biomes = new HashSet<int>(); var folk = new HashSet<int>(); for (int seed = 0; seed < 14; seed++)
        {
            g = Elsewhere(seed, 1 + seed % 4); var l = g.Level; biomes.Add(l.Dna.Biome); folk.Add(l.Dna.Folk); g.Step(Dt, default); Assert.Less(Vector3.Distance(g.Pos, l.Spawn), 0.6f, Where); Assert.IsFalse(l.Boxes.Any(b => b.Kind == Kind.Wall4));
            Wait(30, new MoveInput { Phase = true, Turn = 1, Size = 3, Up = 1 }); Assert.AreEqual(0, g.W); Assert.AreEqual(0, g.Xw); Assert.AreEqual(1, g.Size); Travel(new Vector2(0, 30), "the hill", 2);
        }
        Assert.Greater(biomes.Count, 4); Assert.Greater(folk.Count, 2);
    }
    [Test] public void People_TellWhatHappenedAndAskNothing()
    {
        var said = new HashSet<string>(); foreach (int dir in new[] { 0, -1, 1 }) foreach (float t in new[] { 1500f, 2200, 2600 })
        {
            var save = Simulation.New(); if (dir != 0) save.Verses[0].Deeds.Add(Stone(dir, dir > 0 ? t - 40 : 900)); save.Verses[0].T = t; g = new Simulation(save); var b = g.Level.Beasts.FirstOrDefault(x => x.Talks && x.Lot.Now > 0.9f); if (b == null) continue; var at = b.At(g.T); g.Pos = g.Level.Ground.On(at.x + 1, at.y);
            for (int i = 0; i < 12; i++) if (g.Can(out _) == Act.Talk) { g.Use(); Assert.IsFalse(g.Said.Contains("?") && g.Said.EndsWith("?")); said.Add(g.Said); } else g.Step(Dt, default);
        }
        Assert.Greater(said.Count, 6);
    }

    void Beat()
    {
        var b = g.Level.Boss; var c = new Vector2(b.P.x, b.P.z); var f = c.normalized; Travel(f * 9, "square", 2); Travel(f * 24, "arena trail", 2); Travel(c - f * 15, "arena", 1);
        var mark = g.Pos; int lost = 0; var dice = new Dice(1); var away = Vector2.zero;
        for (int i = 0; i < 30000 && g.BossAlive; i++)
        {
            int k = g.Boss.FindIndex(p => p.Shape == Shape.Heart); var part = g.Boss[k]; var here = new Vector2(g.Pos.x, g.Pos.z); var heart = new Vector2(part.P.x, part.P.z); var d = heart - here; bool open = part.Role == Role.Heart;
            var m = new MoveInput { Dir = d.normalized, Face = Turn(d) };
            if (b.Kind == 2)
            {   // Wait on the way behind the tail and turn time back.
                m.Face = d.magnitude < 5 ? -d : Turn(d);
            }
            else if (!open && b.Kind == 1) { Travel(c + (here - c).normalized * 14, "a safe place", 2); TimeTo(() => ToHour(g.Hits % 2 == 0 ? 0 : 12), "the open shield", 3); continue; }
            else if (!open) { var around = here - c; m.Dir = around.normalized * (i % 80 < 40 ? 1 : -1); m.Face = m.Dir; }
            else if (d.magnitude < 1.7f) { m.Face = d; m.Jump = true; }
            // Around the giant, not through it.
            if (b.Kind == 0 && open && lost == 0) { float along = Mathf.Clamp01(Vector2.Dot(c - here, d) / d.sqrMagnitude); if ((here + d * along - c).magnitude < 3.6f) { var o = here - c; m.Dir = (Turn(o).normalized * Mathf.Sign(Vector2.Dot(Turn(o), d)) + o.normalized * (6 - o.magnitude) * 0.5f).normalized; m.Face = Turn(m.Dir); m.Jump = false; } }
            if (i % 90 == 0) { if (Vector3.Distance(mark, g.Pos) < 0.4f) { lost = 40; float a = dice.Range(0, 6.28f); away = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } mark = g.Pos; }
            if (lost > 0) { lost--; m.Dir = away; m.Face = Turn(away); m.Jump = true; }
            if (g.Gear > 1.2f && Mathf.Abs(Vector2.Dot(m.Face.normalized, m.Dir.normalized)) < 0.1f) m.Face = -m.Face;
            g.Step(Dt, m);
        }
        if (g.BossAlive) Fail("the boss wins, kind " + b.Kind + " centre " + c + " speed " + b.Speed + " parts " + string.Join(" ", g.Boss.Where(p => p.Role != Role.Calm || p.Shape == Shape.Heart).Select(p => p.Shape + "" + p.P + p.Role)) + string.Join(" ", g.Near(g.Pos, 1.5f).Select(q => q.Def.Skin + q.P + q.H)));
        Travel(c - f * 15, "out of the arena", 2); Travel(f * 24, "town", 2); Travel(f * 9, "square", 2);
    }


    // ---------- movement, time and saving ----------
    [Test] public void Time_OnlyForwardAndBackwardTurnIt()
    {
        // Walk up and down the whole valley: with W the time never goes back, with S never on.
        foreach (var way in new[] { 1, -1 })
        {
            g = new Simulation(); Wait(5); if (way < 0) Wait(900, new MoveInput { Dir = Vector2.up, Face = Vector2.up });
            for (int i = 0; i < 2400; i++)
            {
                var face = new Vector2(Mathf.Sin(i / 190f), Mathf.Cos(i / 190f)); float t = g.T;
                g.Step(Dt, new MoveInput { Dir = face * way, Face = face, Jump = i % 90 < 4 });
                if (g.K == 0) Assert.GreaterOrEqual((g.T - t) * way, -1e-4f, "step " + i);
            }
        }
    }
    [Test] public void Time_EveryDirectionHasItsOwnEffect()
    {
        float Run(Vector2 face, bool fast = false) { g = new Simulation(); Wait(5); float t = g.T; Wait(60, new MoveInput { Dir = new Vector2(1, 0), Face = face, Run = fast }); return g.T - t; }
        float forward = Run(new Vector2(1, 0)), back = Run(new Vector2(-1, 0)), fast = Run(new Vector2(1, 0), true);
        Assert.Greater(forward, 0.7f); Assert.AreEqual(-forward, back, 0.02f); Assert.Greater(fast, forward * 2.2f);
        Assert.AreEqual(0, Run(new Vector2(0, 1)), 0.05f, "right does not move time"); Assert.Greater(g.Gear, 1.2f, "right makes it faster"); Run(new Vector2(0, -1)); Assert.Less(g.Gear, 0.8f, "left makes it slower");
        g = new Simulation(); Wait(10); float was = g.T; g.Step(Dt, new MoveInput { Jump = true }); Wait(90);
        Assert.AreEqual(was, g.T, 0.05f, "a jump does not move time");
    }
    [Test] public void Space_InTheAirChangesDayAndNight()
    {
        g = new Simulation(); void Flip() { g.Step(Dt, new MoveInput { Jump = true }); Wait(8); g.Step(Dt, new MoveInput { Flip = true }); Wait(90); }
        Wait(40); float hour = g.Hour, t = g.T; Assert.IsFalse(g.Has(Power.Glide), "other powers are still closed"); Flip(); Assert.AreEqual(12, Mathf.Abs(g.Hour - hour), 0.1f); Flip(); Assert.AreEqual(t + Level.Day, g.T, 0.1f, "always forward, never back"); t = g.T;
        g.Step(Dt, new MoveInput { Flip = true }); Assert.AreEqual(t, g.T, 0.1f, "not from the ground");
    }
    [Test] public void Save_KeepsEverything()
    {
        g = new Simulation(); Push(-1); Travel(new Vector2(0, 30), "the hill", 1); Time5(g.T + 50); var s = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Save())); var old = g; g = new Simulation(s);
        Assert.AreEqual(old.T, g.T, 0.01f); Assert.AreEqual(old.Here.Id, g.Here.Id); Assert.AreEqual(2, g.Verses.Count); Assert.Less(Vector3.Distance(old.Pos, g.Pos), 0.5f); for (int i = 0; i < g.S.V.Length; i++) Assert.AreEqual(old.S.V[i], g.S.V[i], 0.01f); GoTo(g.Verse(1));
    }
}
