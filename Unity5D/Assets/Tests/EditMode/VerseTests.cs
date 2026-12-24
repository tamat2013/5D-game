using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>The endless game: the bot goes through many universes, gets every thing, beats the bosses, and follows the hidden solution of every story to its end.</summary>
public partial class LevelBotTests
{
    static Vector2 Turn(Vector2 d) => new Vector2(-d.y, d.x);
    string Where => $"universe {g.Here.Id} ({g.Here.Chapter}, {string.Join("/", g.Level.Sites.Select(s => s.Kind))}, seed {g.Here.Dna.Seed}) at {g.Pos} hour {g.Hour:0.0} era {Era.At(g.T, g.Here.End)} T {g.T:0} gear {g.Gear:0.0} story {g.Level.Knot.Kind} holding {g.Holding} hits {g.Here.Hits}";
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
        var s = g.Level.Sites[i]; var f = s.F; string name = s.Kind.ToString(); bool Got() => g.Reach(out _, out int at, out _) == Aim.Item && at == i;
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
        if (!Got()) Fail("nothing to take from " + name); g.Use(); Assert.AreEqual(g.Level.Shards[i].Thing, g.Holding, Where);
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

    // ---------- stories ----------
    /// <summary>Use the key when it would do the wanted thing; small steps let passers-by go away.</summary>
    void Key(Aim aim, Func<Person, int, bool> right, string what)
    {
        for (int i = 0; i < 900; i++)
        {
            if (g.Reach(out var p, out int k, out _) == aim && right(p, k)) { Assert.AreEqual(aim, g.Use()); return; }
            var d = Vector2.right * (i % 40 < 20 ? 1 : -1); g.Step(Dt, new MoveInput { Dir = d, Face = i / 200 % 2 == 0 ? d : -d });
        }
        Fail("the key does not " + what);
    }
    int Age => Era.At(g.T, g.Here.End);
    void ToEra(int era) { if (Age == era) return; TimeTo(() => Era.Start(era) - g.T, "era " + era, 8); Assert.AreEqual(era, Age, Where); }
    void TalkTo(Person p)
    {
        Assert.IsTrue(g.Lives(p), p.Name + " is not here now: " + Where); if (p.Eras != Era.All && Mathf.Abs(g.T - Era.Start(Age)) > 100) ToMiddle();
        for (int k = 0; k < 5 && g.Talk != p; k++) { var w = g.Where(p); Travel(new Vector2(w.x, w.z), p.Name, 1, () => g.Reach(out var q, out _, out _) == Aim.Person && q == p); if (g.Reach(out var r, out _, out _) == Aim.Person && r == p) g.Use(); else Wait(20, new MoveInput { Dir = Vector2.right, Face = Vector2.up }); }
        Assert.AreEqual(p, g.Talk, p.Name + " does not answer: " + Where); Assert.IsNotEmpty(g.Line); Assert.LessOrEqual(g.Replies().Count, 6, "too many answers: " + Where);
    }
    void ToMiddle() { int era = Age; TimeTo(() => Era.Start(era) - g.T, "the middle of the age", 8); }
    void Cross(Universe to)
    {
        var s = g.Seams().First(x => x.To == to); Travel(s.P * 2.2f, "the touching place", 1.2f); TimeTo(() => s.T - g.T, "the moment they touch", 4); Travel(s.P, "the touching place", 1);
        int from = g.Here.Id; float t = g.T; Assert.AreEqual(Aim.Touch, g.Reach(out _, out _, out var it), Where); Assert.AreEqual(to, it); g.Use(); Assert.AreEqual(to.Id, g.Here.Id); Assert.IsTrue(g.Seams().Any(x => x.To.Id == from), "there is a way back");
    }
    /// <summary>Follow the solution of an end, the way a player who understood it would.</summary>
    Universe Reach(End end)
    {
        var people = g.Level.Knot.People; var home = g.Here; Laid left = null;
        foreach (var d in end.Plan)
            switch (d.A)
            {
                case Act.Go: ToEra(d.I); break;
                case Act.Take: Solve(d.I); break;
                case Act.Lay: Travel(d.P, "a free place", 1); Key(Aim.Put, (_, __) => true, "lay"); left = g.Here.Laid.Last(); Assert.AreEqual(Thing.None, g.Holding); break;
                case Act.Dig: Travel(new Vector2(left.P.x, left.P.z), "what was left", 1); Key(Aim.Laid, (_, k) => g.Here.Laid[k] == left, "dig"); break;
                case Act.Beat: Beat(); break;
                case Act.Twin:
                    Cross(g.Verse(home.Parent)); var other = g.People.Last(); TalkTo(other); int give = g.Replies().FindIndex(r => r.Gives == Thing.Half); Assert.GreaterOrEqual(give, 0); g.Answer(give); Assert.AreEqual(Thing.Half, g.Holding); g.Use(); Assert.IsNull(g.Talk);
                    Cross(home); Assert.AreEqual(Thing.Half, g.Holding); people = g.Level.Knot.People; end = g.Level.Knot.Ends[end.Id]; break;
                case Act.Say:
                    TalkTo(people[d.I]); int option = g.Replies().FindIndex(r => r.End == end); if (option < 0) Fail($"{people[d.I].Name} cannot be told \"{end.Text}\"");
                    int before = g.Verses.Count, stars = g.Stars; Assert.IsTrue(g.Answer(option)); Assert.AreEqual(before + 1, g.Verses.Count); Assert.AreEqual(end.Text, g.Here.Choice); if (!string.IsNullOrEmpty(g.Here.Friend)) { Assert.AreEqual(g.Here.Friend, g.Level.Knot.Asker.Name); Assert.AreEqual(1, g.People.Count(q => q.Name == g.Here.Friend)); } Assert.AreEqual(stars + (end.Solves ? 1 : 0), g.Stars); return g.Here;
            }
        Fail("the plan has no answer"); return null;
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
    public void Story_CanBePlayed(int seed)
    {
        g = new Simulation(); var dice = new Dice(seed); int good = 0;
        for (int k = 0; k < 6; k++) { var ends = g.Level.Knot.Ends.Where(e => e.Plan.Length > 0).ToList(); var end = ends[dice.Int(ends.Count)]; if (end.Solves) good++; Reach(end); Wait(10); }
        Assert.AreEqual(7, g.Here.Chapter); Assert.AreEqual(good, g.Stars);
    }
    /// <summary>Every trouble, every way out of it, in different lands.</summary>
    [TestCase(KnotKind.Well)] [TestCase(KnotKind.Machine)] [TestCase(KnotKind.Cure)] [TestCase(KnotKind.Lamp)] [TestCase(KnotKind.Egg)] [TestCase(KnotKind.Flood)] [TestCase(KnotKind.Name)] [TestCase(KnotKind.Sword)] [TestCase(KnotKind.Twin)] [TestCase(KnotKind.Giant)]
    public void Knots_HaveSolutions(KnotKind kind)
    {
        var bad = new List<string>(); var eras = new HashSet<int>();
        for (int seed = 0; seed < 5; seed++)
        {
            int chapter = kind == KnotKind.Giant ? 3 + 3 * (seed % 2) : new[] { 2, 4, 5, 7, 8 }[seed], ends = 1;
            for (int i = 0; i < ends; i++)
            {
                g = Skip(chapter, 30 + seed, (int)kind); var knot = g.Level.Knot; ends = knot.Ends.Count; eras.Add(knot.Era); if (knot.Kind != kind) { bad.Add($"{knot.Kind} instead of {kind}"); continue; } if (knot.Ends[i].Plan.Length == 0) continue;
                Assert.IsTrue(knot.Ends.Any(e => e.Solves)); Assert.IsTrue(knot.Ends.Any(e => !e.Solves)); try { Reach(knot.Ends[i]); } catch (AssertionException e) { bad.Add(knot.Ends[i].Text + ": " + e.Message); }
            }
        }
        Assert.IsEmpty(bad, string.Join("\n", bad)); Assert.Greater(eras.Count, 1);
    }
    /// <summary>Tell someone a decision without the way to it.</summary>
    bool Force(End end)
    {
        var p = g.Level.Knot.People.First(x => x.Replies.Any(r => r.End == end)); g.Talk = p; g.Holding = p.Replies.First(r => r.End == end).Needs; int k = g.Replies().FindIndex(r => r.End == end); if (k < 0) { g.Talk = null; return false; } g.Pos = p.P + Vector3.right; return g.Answer(k);
    }
    [Test] public void Decisions_AreTheOnlyWayToNewUniversesAndSeamsTheOnlyWayBack()
    {
        g = new Simulation(); Wait(5); var first = g.Here; TalkTo(g.Level.Knot.Asker); foreach (int i in Enumerable.Range(0, g.Replies().Count).Where(i => g.Replies()[i].End == null).ToList()) g.Answer(i); Assert.AreEqual(1, g.Verses.Count, "words alone make nothing"); Assert.Greater(first.Heard.Count, 1, "but they are remembered");
        var end = g.Replies().First(r => r.End != null).End; Assert.IsTrue(Force(end)); var second = g.Here; Assert.AreNotEqual(first, second); Wait(5);
        ToEra(Age + (Age > Era.Ancient ? -1 : 1)); Travel(second.Door, "the place", 0.6f); Assert.AreNotEqual(Aim.Touch, g.Reach(out _, out _, out _), "closed at another time");
        Cross(first); Assert.IsNull(first.Choice); Wait(5); ToMiddle(); TalkTo(g.Level.Knot.People.First(p => p.Replies.Any(r => r.End?.Id == end.Id))); int again = g.Replies().FindIndex(r => r.End?.Id == end.Id); Assert.IsFalse(g.Answer(again), "the same decision does not make the same world twice"); Assert.AreEqual(2, g.Verses.Count);
        Assert.IsTrue(Force(g.Level.Knot.Ends.First(e => e.Id != end.Id && Force2(e)))); Assert.AreEqual(3, g.Verses.Count); Assert.Greater(Vector2.Distance(g.Here.Door, second.Door), 1.3f, "every decision has its own place"); var third = g.Here; Assert.IsTrue(Force(g.Level.Knot.Ends.First(Force2))); Assert.Greater(Vector2.Distance(g.Here.Door, third.Door), 1.3f, "also when the next one comes at once");
    }
    bool Force2(End e) => g.Level.Knot.People.SelectMany(p => p.Replies).First(r => r.End == e).When?.Invoke(g) ?? true;
    [Test] public void Things_GrowAndRustWithTheAges()
    {
        g = new Simulation(); Wait(5); ToEra(Era.Ancient); Travel(new Vector2(7, -7), "a free place", 1);
        foreach (var (what, later) in new[] { (Thing.Seed, Thing.Fruit), (Thing.Sword, Thing.Rust), (Thing.Egg, Thing.None) })
        {
            g.Holding = what; Key(Aim.Put, (_, __) => true, "lay"); var l = g.Here.Laid.Last(); Assert.AreEqual(what, g.Now(l)); float t = g.T; g.T += Era.Long; if (later != Thing.None) Assert.AreEqual(later, g.Now(l)); else Assert.AreNotEqual(what, g.Now(l)); g.T = t - 5; Assert.AreEqual(Thing.None, g.Now(l), "not there before it was left"); g.T = t; g.Here.Laid.Clear();
        }
    }

    static Simulation Skip(int chapters, int seed, int knot = -1)
    {   // Straight to a later universe, with the powers the player would have there.
        var dice = new Dice(seed); var taste = new Taste(); var save = new SaveData { Taste = taste }; var u = Story.First(); save.Verses.Add(u);
        for (int c = 1; c < chapters; c++) { var next = Next(u, dice, taste, c + 1); save.Verses.Add(next); u = next; }
        if (knot >= 0) { u.Knot = knot; u.Made = null; } save.Current = u.Id; save.Stars = chapters - 1; save.Bosses = (chapters - 1) / 3; return new Simulation(save);
    }
    static Universe Next(Universe u, Dice dice, Taste taste, int id)
    {
        var ends = Levels.Make(u).Knot.Ends; var e = ends[dice.Int(ends.Count)]; var w = Story.Pick(u, e, taste); var next = Story.Child(u, e, w, id, taste, new[] { u.Knot }); next.Door = Knots.Asker + Knots.Asker.normalized * 3.2f + Turn(Knots.Asker.normalized) * (id % 3 - 1) * 2;
        Story.Learn(taste, u.Dna, w, ends.Where(x => x != e).Select(x => Story.Pick(u, x, taste)).ToList()); return next;
    }
    [TestCase(2)] [TestCase(4)] [TestCase(5)] [TestCase(8)]
    public void Trials_CanBeSolvedInManyUniverses(int chapter)
    {
        var bad = new List<string>(); var kinds = new HashSet<Levels.Trial>();
        for (int seed = 10; seed < 16; seed++)
            for (int i = 0; i < 3; i++) { g = Skip(chapter, seed, (int)KnotKind.Well); kinds.Add(g.Level.Sites[i].Kind); try { Solve(i); } catch (AssertionException e) { bad.Add(e.Message); } }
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
        Wait(40); float hour = g.Hour, t = g.T; Assert.IsFalse(g.Has(Power.Glide), "other powers are still closed"); Flip(); Assert.AreEqual(12, Mathf.Abs(g.Hour - hour), 0.1f); Flip(); Assert.AreEqual(t, g.T, 0.1f, "and back");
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
        for (int seed = 0; seed < 60; seed++)
        {
            g = Skip(3, seed); var end = g.Level.Knot.Ends.FirstOrDefault(e => Story.Pick(g.Here, e, g.Taste).Destroy); if (end == null) continue;
            var lost = g.Here; g.Step(Dt, default); if (!Force(end)) continue;
            Assert.IsTrue(lost.Ruined); Assert.IsFalse(g.Verses.Where(v => v != lost).Any(v => v.Ruined)); g.Background(20); Assert.AreEqual(Era.Ruin, lost.Age);
            g.Enter(lost.Id); g.Step(Dt, default); Assert.IsTrue(g.Level.Boxes.Any(b => (b.Eras & g.Age) != 0 && (b.Eras & 1 << Era.Village) == 0), "a ruined world looks different"); return;
        }
        Assert.Fail("no way to destroy a universe");
    }
    [Test] public void Story_IsEndlessVariedAndRemembersTheWay()
    {
        var names = new HashSet<string>(); var biomes = new HashSet<int>(); var folk = new HashSet<int>(); int same = 0, all = 0;
        var knots = new HashSet<int>(); var tales = new HashSet<string>();
        for (int seed = 0; seed < 6; seed++)
        {
            var dice = new Dice(seed); var taste = new Taste(); var u = Story.First(); int recent = -1;
            for (int c = 0; c < 26; c++)
            {
                var knot = Levels.Make(u).Knot; Assert.GreaterOrEqual(knot.Ends.Count, 2); Assert.IsNotEmpty(knot.Rumors); foreach (var p in knot.People) Assert.IsNotEmpty(p.Replies);
                var e = knot.Ends[dice.Int(knot.Ends.Count)]; var w = Story.Pick(u, e, taste); var next = Story.Child(u, e, w, 2, taste, new[] { u.Knot }); Assert.AreEqual(JsonUtility.ToJson(next), JsonUtility.ToJson(Story.Child(u, e, w, 2, taste, new[] { u.Knot }))); Assert.AreEqual(u.Chapter + 1, next.Chapter);
                Story.Learn(taste, u.Dna, w, knot.Ends.Where(x => x != e).Select(x => Story.Pick(u, x, taste)).ToList()); all++; if (next.Dna.Biome == recent) same++; if (next.Chapter % 3 != 0) Assert.AreNotEqual(u.Knot, next.Knot, "not the same trouble twice"); recent = next.Dna.Biome; u = next; names.Add(u.Name); biomes.Add(u.Dna.Biome); folk.Add(u.Dna.Folk); knots.Add(u.Knot); tales.Add(u.Tale);
            }
        }
        Assert.AreEqual(10, knots.Count); Assert.Greater(tales.Count, 60);
        Assert.AreEqual(Dna.Biomes, biomes.Count); Assert.AreEqual(5, folk.Count); Assert.Greater(names.Count, 70); Assert.Less(same, all / 5, "the land changes nearly every time");
        // Two players with opposite answers get different worlds from the same decision.
        var war = new Taste(); war.Likes[0] = -2; war.Likes[7] = 2; var calm = new Taste(); calm.Likes[0] = 2; calm.Likes[7] = -2; int differ = 0; for (int s = 0; s < 100; s++) { var u = Story.First(); u.Chapter = 4; u.Dna.Seed = s + 1; var e = new End { Id = 0, Wishes = new[] { 40, 38, 24, 2 } }; if (Story.Pick(u, e, war).Id != Story.Pick(u, e, calm).Id) differ++; }
        Assert.Greater(differ, 20);
    }
    [Test] public void Save_KeepsEverything()
    {
        g = Skip(5, 3); Wait(5); Wait(30, new MoveInput { Dir = Vector2.right, Face = Vector2.right }); g.Here.Took[1] = 900; g.Here.Heard.Add("a"); g.Here.Laid.Add(new Laid { What = Thing.Seed, P = Vector3.one, T = 700 }); g.Holding = Thing.Egg; g.Verse(2).End = 1700;
        var again = new Simulation(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Save())));
        Assert.AreEqual(g.T, again.T, 0.01f); Assert.AreEqual(g.Here.Id, again.Here.Id); Assert.AreEqual(900, again.Here.Took[1]); Assert.AreEqual(Thing.Egg, again.Holding); Assert.AreEqual("a", again.Here.Heard.Last()); Assert.AreEqual(700, again.Here.Laid.Last().T); Assert.AreEqual(g.Here.Door, again.Here.Door); Assert.AreEqual(5, again.Verses.Count); Assert.IsTrue(again.Verse(2).Ruined); Assert.IsFalse(again.Here.Ruined); Assert.AreEqual(g.Level.Name, again.Level.Name);
    }
    [Test] public void Save_FromBeforeThereWerePeopleStillOpens()
    {
        g = Skip(6, 3); var json = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(g.Save()), "\"(Knot|Option|Born)\":[-0-9.e]+,|\"Door\":\\{[^}]*\\},|\"(Took|Laid|Heard)\":\\[[^\\]]*\\],", ""); StringAssert.DoesNotContain("Knot", json); StringAssert.DoesNotContain("Door", json);
        g = new Simulation(JsonUtility.FromJson<SaveData>(json)); Assert.AreEqual(6, g.Verses.Count); foreach (int id in g.Verses.Select(v => v.Id).ToList()) { if (g.Here.Id != id) Assert.IsTrue(g.Enter(id)); g.Step(Dt, default); Assert.IsNotEmpty(g.Level.Knot.People); }
        g.Enter(2); Wait(5); Cross(g.Verse(1)); Reach(g.Level.Knot.Ends.First(e => e.Plan.Length > 0 && e.Plan.Length < 3));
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
