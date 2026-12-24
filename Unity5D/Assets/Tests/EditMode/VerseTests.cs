using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>The endless game: the bot goes through many universes, solves every challenge, beats the bosses and chooses at the gates.</summary>
public partial class LevelBotTests
{
    static Vector2 Turn(Vector2 d) => new Vector2(-d.y, d.x);
    string Where => $"universe {g.Here.Id} ({g.Here.Chapter}, {string.Join("/", g.Level.Sites.Select(s => s.Kind))}, seed {g.Here.Dna.Seed}) at {g.Pos} hour {g.Hour:0.0} era {Era.At(g.T, g.Here.End)} T {g.T:0} gear {g.Gear:0.0} crystals {string.Join(",", g.Shards)} hits {g.Here.Hits}";
    void Fail(string what) => Assert.Fail(what + ": " + Where);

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
    float ToHour(float hour) { float a = Mathf.Repeat(hour - g.Hour, 24) * Level.Day / 24; return a > Level.Day / 2 && g.T + a - Level.Day > 0 || g.T + a > g.Here.Last ? a - Level.Day : a; }
    void Leap(Vector2 to, string what)
    {
        for (int i = 0; i < 260; i++)
        {
            var d = to - new Vector2(g.Pos.x, g.Pos.z); if (d.magnitude < 0.35f && g.Grounded) return;
            g.Step(Dt, new MoveInput { Dir = d.normalized * Mathf.Clamp01(d.magnitude / 0.5f), Face = g.Gear > 0.5f ? -Turn(d) : Turn(d), Jump = true });
        }
        Fail("cannot jump to " + what);
    }

    void Solve(int i)
    {
        var s = g.Level.Sites[i]; var f = s.F; string name = s.Kind.ToString(); bool Got() => g.Shards.Contains(i);
        Travel(f.Out * 9, name + " square", 2); Travel(f.Out * 24, name + " trail", 2); Travel(f.At(s.Kind == Levels.Trial.Tide ? -26 : -13), name, 1);
        void In(float u = 0, float v = 0) { Travel(f.At(u, v), name + " crystal", 0.1f, Got); for (int k = 0; k < 60 && !Got() && !g.Grounded; k++) g.Step(Dt, default(MoveInput)); }
        int start = g.Here.Dna.Start; float begin = start * Era.Long, end = begin + Era.Long;
        switch (s.Kind)
        {
            case Levels.Trial.Climb:
                for (int k = 0; k < (int)s.A; k++) { float a = k * Mathf.PI / 3; if (k == 0) { Travel(f.At(6, 3), "first step", 0.6f); Travel(f.At(4.4f, 0), "first step", 0.4f); } Leap(f.At(2.5f * Mathf.Cos(a), 2.5f * Mathf.Sin(a)), "step " + k); }
                Leap(f.At(0), "top"); break;
            case Levels.Trial.Tide: TimeTo(() => ToHour(4), "low tide"); In(); break;
            case Levels.Trial.Stones: TimeTo(() => ToHour(s.A), "stones"); for (int k = 0; k < 5; k++) Leap(f.At(-9 + k * 2.6f), "stone " + k); Leap(f.At(4.5f), "cliff"); In(5.3f); break;
            case Levels.Trial.Runner:
                for (int k = 0; k < 3000 && !Got(); k++) { var p = g.ShardAt(i); var d = new Vector2(p.x - g.Pos.x, p.z - g.Pos.z); g.Step(Dt, new MoveInput { Dir = d.normalized, Face = Turn(d) }); } break;
            case Levels.Trial.Growth: case Levels.Trial.Wall: { float goal = s.Kind == Levels.Trial.Growth ? Era.Start(start) + s.A * 275 : s.A < 0 ? begin - 20 : end + 20; TimeTo(() => goal - g.T, name, 5); In(-3.4f); if (s.Kind == Levels.Trial.Growth) Leap(f.At(0), "the low pole"); In(); break; }
            case Levels.Trial.Past: { float goal = s.A < 0 ? begin - 60 : end + 60; TimeTo(() => goal - g.T, name, 20); In(); break; }
            case Levels.Trial.Lift:
                TimeTo(() => { float k = Mathf.Repeat(0.02f - g.T / 26, 1) * 26; return k > 13 ? k - 26 : k; }, "lift", 0.8f); Travel(f.At(-6.5f), "lift", 0.5f); Travel(f.At(-1.6f), "lift", 0.3f);
                for (int k = 0; k < 4000 && g.Pos.y < 6.6f; k++) { var d = f.Right * (k % 24 < 12 ? 1 : -1); g.Step(Dt, new MoveInput { Dir = d, Face = d }); }
                In(2.2f); break;
            case Levels.Trial.Door: TimeTo(() => ToHour(s.A + 1.5f), "door", 2); In(-8); In(); break;
            case Levels.Trial.Carousel:
                float front = Mathf.Atan2(-f.Out.y, -f.Out.x) * Mathf.Rad2Deg; TimeTo(() => { float turn = Mathf.DeltaAngle(292.5f + g.T * s.A * Mathf.Rad2Deg, front) * Mathf.Deg2Rad / s.A; return turn; }, "gap", 0.4f); In(-7); In(); break;
        }
        if (!Got()) Fail("no crystal from " + name);
        // Down and out of the place, to the open side.
        Travel(f.At(s.Kind == Levels.Trial.Tide ? -26 : -14), "the way back from " + name, 2); Travel(f.Out * 24, "town", 2); Travel(f.Out * 9, "square", 2);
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
            else if (!open && b.Kind == 1) { Travel(c + (here - c).normalized * 14, "a safe place", 2); TimeTo(() => ToHour(g.Here.Hits % 2 == 0 ? 0 : 12), "the open shield", 3); continue; }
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

    void Chapter(Func<Offer, int> choose)
    {
        for (int i = 0; i < 3; i++) if (!g.Shards.Contains(i)) Solve(i);
        if (g.BossAlive) Beat();
        Travel(Vector2.zero, "gate", 2.5f); g.Step(Dt, default); Assert.IsTrue(g.AtGate, Where); Assert.IsNotNull(g.Offer, Where);
        int before = g.Verses.Count, option = choose(g.Offer); string text = g.Offer.Wishes[option].Text; Assert.IsTrue(g.Choose(option)); Assert.AreEqual(before + 1, g.Verses.Count); Assert.AreEqual(text, g.Here.Choice);
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void Story_CanBePlayed(int seed)
    {
        g = new Simulation(); var dice = new Dice(seed); for (int k = 0; k < 7; k++) Chapter(o => dice.Int(o.Wishes.Length));
        Assert.AreEqual(8, g.Here.Chapter); Assert.AreEqual(21, g.Stars); Assert.AreEqual(2, g.Bosses);
    }

    static Simulation Skip(int chapters, int seed)
    {   // Straight to a later universe, with the powers the player would have there.
        var dice = new Dice(seed); var taste = new Taste(); var save = new SaveData { Taste = taste }; var u = Story.First(); save.Verses.Add(u);
        for (int c = 1; c < chapters; c++) { var o = Story.Ask(u, taste); int k = dice.Int(o.Wishes.Length); var next = Story.Child(u, o, k, c + 1); Story.Learn(taste, u.Dna, o, k); save.Verses.Add(next); u = next; }
        save.Current = u.Id; save.Stars = 3 * (chapters - 1); save.Bosses = (chapters - 1) / 3; return new Simulation(save);
    }
    [TestCase(2)] [TestCase(4)] [TestCase(5)] [TestCase(8)]
    public void Trials_CanBeSolvedInManyUniverses(int chapter)
    {
        var bad = new List<string>(); var kinds = new HashSet<Levels.Trial>();
        for (int seed = 10; seed < 16; seed++)
            for (int i = 0; i < 3; i++) { g = Skip(chapter, seed); kinds.Add(g.Level.Sites[i].Kind); try { Solve(i); } catch (AssertionException e) { bad.Add(e.Message); } }
        Assert.IsEmpty(bad, string.Join("\n", bad)); Assert.Greater(kinds.Count, 2);
    }
    [TestCase(3)] [TestCase(6)] [TestCase(15)]
    public void Bosses_CanBeBeaten(int chapter)
    {
        var bad = new List<string>(); var kinds = new HashSet<int>();
        for (int seed = 20; seed < 26; seed++) { g = Skip(chapter, seed); kinds.Add(g.Level.Boss.Kind); try { Beat(); } catch (AssertionException e) { bad.Add(e.Message); } }
        Assert.IsEmpty(bad, string.Join("\n", bad)); if (chapter > 3) Assert.Greater(kinds.Count, 1);
    }

    [Test] public void Time_EveryDirectionHasItsOwnEffect()
    {
        float Run(Vector2 face, bool fast = false) { g = new Simulation(); Wait(5); float t = g.T; Wait(60, new MoveInput { Dir = new Vector2(1, 0), Face = face, Run = fast }); return g.T - t; }
        float forward = Run(new Vector2(1, 0)), back = Run(new Vector2(-1, 0)), fast = Run(new Vector2(1, 0), true);
        Assert.Greater(forward, 0.7f); Assert.AreEqual(-forward, back, 0.02f); Assert.Greater(fast, forward * 2.2f);
        Assert.AreEqual(0, Run(new Vector2(0, 1)), 0.05f, "right does not move time"); Assert.Greater(g.Gear, 1.2f, "right makes it faster"); Run(new Vector2(0, -1)); Assert.Less(g.Gear, 0.8f, "left makes it slower");
        g = new Simulation(); Wait(10); float was = g.T, top = was; g.Step(Dt, new MoveInput { Jump = true }); for (int i = 0; i < 90; i++) { g.Step(Dt, default); top = Mathf.Max(top, g.T); }
        Assert.Greater(top - was, 1.5f, "up moves time on"); Assert.AreEqual(was, g.T, 0.05f, "down moves it back"); Wait(60); Assert.AreEqual(was, g.T, 0.05f, "standing still holds time");
    }
    [Test] public void Space_InTheAirChangesDayAndNight()
    {
        g = new Simulation(); void Flip() { g.Step(Dt, new MoveInput { Jump = true }); Wait(8); g.Step(Dt, new MoveInput { Flip = true }); Wait(90); }
        Wait(40); float hour = g.Hour, t = g.T; Flip(); Assert.AreEqual(hour, g.Hour, 0.1f, "the power is still closed");
        g.Stars = 1; Flip(); Assert.AreEqual(12, Mathf.Abs(g.Hour - hour), 0.1f); Flip(); Assert.AreEqual(t, g.T, 0.1f, "and back");
        g.Step(Dt, new MoveInput { Flip = true }); Assert.AreEqual(t, g.T, 0.1f, "not from the ground");
    }
    [Test] public void Universes_GoOnTheWayTheyWereLeft()
    {
        g = Skip(3, 1); int me = g.Here.Id; Wait(5); Wait(60, new MoveInput { Dir = Vector2.right, Face = Vector2.left }); float t = g.T; Assert.Less(g.Flow, 0);
        Assert.IsTrue(g.Enter(1)); g.Background(60); Assert.Less(g.Verse(me).T, t - 100, "it ran back"); int era = g.Verse(me).Age;
        g.Background(3000); Assert.AreEqual(0, g.Verse(me).T); Assert.AreEqual(Era.Dawn, g.Verse(me).Age); Assert.AreNotEqual(Era.Dawn, era);
        Assert.IsTrue(g.Enter(me)); g.Step(Dt, default); Assert.AreEqual(0, g.T, 0.1f);
    }
    [Test] public void Destroying_LeavesTheOtherUniversesInPeace()
    {
        for (int seed = 0; seed < 400; seed++)
        {
            g = Skip(3, seed); var o = Story.Ask(g.Here, g.Taste); int k = Array.FindIndex(o.Wishes, w => w.Destroy); if (k < 0) continue;
            for (int i = 0; i < 3; i++) g.Shards.Add(i); g.Here.Hits = 99; g.Pos = Vector3.zero; g.Step(Dt, default); var lost = g.Here; Assert.IsTrue(g.Choose(k));
            Assert.IsTrue(lost.Ruined); Assert.IsFalse(g.Verses.Where(v => v != lost).Any(v => v.Ruined)); g.Background(20); Assert.AreEqual(Era.Ruin, lost.Age);
            g.Enter(lost.Id); g.Step(Dt, default); Assert.IsTrue(g.Level.Boxes.Any(b => (b.Eras & g.Age) != 0 && (b.Eras & 1 << Era.Village) == 0), "a ruined world looks different"); return;
        }
        Assert.Fail("no way to destroy a universe");
    }
    [Test] public void Story_IsEndlessVariedAndRemembersTheWay()
    {
        var names = new HashSet<string>(); var biomes = new HashSet<int>(); var folk = new HashSet<int>(); int same = 0, all = 0;
        for (int seed = 0; seed < 12; seed++)
        {
            var dice = new Dice(seed); var taste = new Taste(); var u = Story.First(); int recent = -1;
            for (int c = 0; c < 60; c++)
            {
                var o = Story.Ask(u, taste); Assert.GreaterOrEqual(o.Wishes.Length, 2); Assert.AreEqual(o.Wishes.Length, o.Wishes.Select(w => w.Id).Distinct().Count()); Assert.IsNotEmpty(o.Scene);
                int k = dice.Int(o.Wishes.Length); var next = Story.Child(u, o, k, 2); var again = Story.Child(u, o, k, 2); Assert.AreEqual(JsonUtility.ToJson(next), JsonUtility.ToJson(again)); Assert.AreEqual(u.Chapter + 1, next.Chapter);
                Story.Learn(taste, u.Dna, o, k); all++; if (next.Dna.Biome == recent) same++; recent = next.Dna.Biome; u = next; names.Add(u.Name); biomes.Add(u.Dna.Biome); folk.Add(u.Dna.Folk);
            }
        }
        Assert.AreEqual(Dna.Biomes, biomes.Count); Assert.AreEqual(5, folk.Count); Assert.Greater(names.Count, 200); Assert.Less(same, all / 5, "the land changes nearly every time");
        // Two players with opposite answers are asked different things.
        var war = new Taste(); war.Likes[0] = -2; war.Likes[7] = 2; var calm = new Taste(); calm.Likes[0] = 2; calm.Likes[7] = -2; float W(Taste t) { int n = 0; for (int s = 0; s < 200; s++) { var u = Story.First(); u.Chapter = 4; u.Dna.Seed = s + 1; if (Story.Ask(u, t).Wishes[0].Destroy) n++; } return n; }
        Assert.Greater(W(war), W(calm) + 5);
    }
    [Test] public void Save_KeepsEverything()
    {
        g = Skip(5, 3); Wait(5); Wait(30, new MoveInput { Dir = Vector2.right, Face = Vector2.right }); g.Here.Found.Add(1); g.Verse(2).End = 1700;
        var again = new Simulation(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Save())));
        Assert.AreEqual(g.T, again.T, 0.01f); Assert.AreEqual(g.Here.Id, again.Here.Id); Assert.IsTrue(again.Shards.Contains(1)); Assert.AreEqual(5, again.Verses.Count); Assert.IsTrue(again.Verse(2).Ruined); Assert.IsFalse(again.Here.Ruined); Assert.AreEqual(g.Level.Name, again.Level.Name);
    }
    [Test] public void Worlds_AreOpenAndFreeOf4D()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            g = Skip(1 + seed % 7, seed); var l = g.Level; g.Step(Dt, default); Assert.Less(Vector3.Distance(g.Pos, l.Spawn), 0.6f, Where); Assert.IsFalse(l.Boxes.Any(b => b.Kind == Kind.Wall4));
            Wait(30, new MoveInput { Phase = true, Turn = 1, Size = 3, Up = 1 }); Assert.AreEqual(0, g.W); Assert.AreEqual(0, g.Xw); Assert.AreEqual(1, g.Size);
        }
    }
}
