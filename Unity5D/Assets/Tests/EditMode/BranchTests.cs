using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>The chronicle, the time of the visitor, the doors, the pruned branches, and the worlds that the player makes.</summary>
public partial class LevelBotTests
{
    Note Line(Fact kind, int verse = 0) => g.Notes.LastOrDefault(n => n.Kind == kind && n.Verse == (verse == 0 ? g.Here.Id : verse));
    static Simulation Again(Simulation s) => new Simulation(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(s.Save())));
    void Words() { foreach (var n in g.Notes) { Assert.IsNotEmpty(g.What(n), n.Kind + ""); Assert.IsNotEmpty(g.Who(n), n.Kind + ""); Assert.IsNotEmpty(g.Where(n), n.Kind + ""); Assert.IsNotEmpty(g.When(n), n.Kind + ""); g.How(n); g.Why(n); } }

    // ---------- the chronicle ----------
    [Test] public void Chronicle_KnowsWhatCausedWhat()
    {
        g = new Simulation(); int near = g.Land.Dna.Near; Assert.AreEqual(Fact.Began, g.Notes[0].Kind); Push(near); Travel(new Vector2(0, 20), "a flat place", 1); Time5(2700);
        Note stone = Line(Fact.Stone), dry = Line(Fact.Dry), bare = Line(Fact.Bare), left = Line(Fact.Left), asleep = Line(Fact.Asleep), full = Line(Fact.Full), branch = Line(Fact.Branch);
        Assert.IsNotNull(stone); Assert.AreEqual(near, stone.Arg); Assert.AreEqual(near, dry.Arg); Assert.AreEqual(-near, full.Arg); Assert.AreEqual((1, 2), (branch.How, branch.Arg)); Assert.AreSame(stone, g.Cause(branch));
        Assert.AreSame(stone, g.Cause(dry)); Assert.AreSame(stone, g.Cause(full)); Assert.AreSame(dry, g.Cause(bare)); Assert.AreSame(bare, g.Cause(left)); Assert.AreSame(left, g.Cause(asleep)); Assert.IsNull(g.Cause(stone), "it was my choice");
        Assert.That(stone.At < dry.At && dry.At < bare.At && bare.At < left.At); Assert.AreEqual("כי " + g.What(dry), g.Why(bare)); Words();
        // Nothing is written twice, also when time runs to and fro over it.
        int count = g.Notes.Count; Time5(1900); Time5(2700); Assert.AreEqual(count, g.Notes.Count, string.Join(" ", g.Notes.Skip(count).Select(n => n.Kind)));
        Assert.AreEqual(g.Notes.Count, g.Notes.Select(n => (n.Verse, n.Kind, n.Arg, n.Round, n.Land)).Distinct().Count());
    }
    [Test] public void Chronicle_IsSavedAndGoesOn()
    {
        g = new Simulation(); Push(1); Travel(new Vector2(0, 20), "a flat place", 1); Time5(g.T + 90); var old = g; g = Again(g); Assert.AreEqual(old.Notes.Count, g.Notes.Count);
        for (int i = 0; i < g.Notes.Count; i++) { Assert.AreEqual(old.What(old.Notes[i]), g.What(g.Notes[i])); Assert.AreEqual(old.Why(old.Notes[i]), g.Why(g.Notes[i])); Assert.AreEqual(old.When(old.Notes[i]), g.When(g.Notes[i])); Assert.AreEqual(old.Notes[i].Real, g.Notes[i].Real); }
        int count = g.Notes.Count; Wait(30); Time5(g.T - 60); Time5(g.T + 60); Assert.AreEqual(count, g.Notes.Count, "a loaded game does not write the same things again"); Time5(2700); Assert.Greater(g.Notes.Count, count); Assert.AreEqual(g.Notes.Count, g.Notes.Select(n => n.Id).Distinct().Count());
    }
    [Test] public void Chronicle_AWorldSharesItsPastWithTheWorldItCameFrom()
    {
        var save = Simulation.New(); save.Verses[0].T = 1000; g = new Simulation(save); Travel(new Vector2(0, 30), "the hill", 1); Time5(1300); Push(-1); var a = g.Here; Travel(new Vector2(4, 36), "beside the hill", 1); Time5(g.T + 30); GoTo(g.Verse(1)); Time5(1500); Push(1); var b = g.Here; Assert.AreEqual(3, g.Verses.Count);
        var village = Line(Fact.Village, 1); Assert.IsNotNull(village); List<Note> one = g.Story(a), two = g.Story(b);
        Assert.IsTrue(one.Contains(village) && two.Contains(village), "before the split"); Assert.IsTrue(one.Any(n => n.Kind == Fact.Stone && n.Arg < 0)); Assert.IsFalse(two.Any(n => n.Kind == Fact.Stone && n.Arg < 0), "that happened only in the other world"); Assert.AreEqual(1, two.Count(n => n.Kind == Fact.Stone));
        for (int i = 1; i < one.Count; i++) Assert.LessOrEqual(one[i - 1].At, one[i].At); Assert.IsFalse(one.Any(n => n.Verse == 3)); Assert.IsFalse(g.Story(g.Verse(1)).Any(n => n.Verse != 1));
    }
    [Test] public void Chronicle_AlsoKnowsWhatHappensWhereIAmNot()
    {
        g = new Simulation(); int near = g.Land.Dna.Near; Push(near); var u = g.Here; Travel(new Vector2(near * 4, 36), "beside the hill", 1); Wait(120, new MoveInput { Dir = Vector2.right, Face = Vector2.right }); Assert.Greater(g.Flow, 0); GoTo(g.Verse(1)); Assert.IsNull(Line(Fact.Left, u.Id));
        while (u.At < 2700) { g.Background(1); g.Step(Dt, default); } var left = Line(Fact.Left, u.Id); Assert.IsNotNull(left, "the town over there is empty now"); Note first = left; while (g.Cause(first) != null) first = g.Cause(first); Assert.AreEqual(Fact.Stone, first.Kind, "and I am the reason");
    }
    [Test] public void Chronicle_ForgetsNatureFirst()
    {
        g = new Simulation(); Push(1); Travel(new Vector2(0, 20), "a flat place", 1); Time5(g.T + 60); int mine = g.Notes.Count(n => !n.Natural); Assert.Greater(mine, 2); var save = g.Save();
        while (save.Notes.Count < 4199) save.Notes.Add(new Note { Id = save.Notes[save.Notes.Count - 1].Id + 1, Kind = Fact.Frost, Verse = 1, Round = save.Notes.Count, T = 825 });
        g = new Simulation(save); Time5(800); Assert.Less(g.Notes.Count, 3800, "the oldest lines of nature are gone"); Assert.GreaterOrEqual(g.Notes.Count(n => !n.Natural), mine, "what I did stays"); Assert.IsNotNull(g.Cause(Line(Fact.Dry, 2)), "and what came of it"); Assert.IsNotNull(Line(Fact.Frost, 1));
    }

    // ---------- the visitor: time runs back, and another choice is another world ----------
    void Stand(float x, float z) { g.Pos = g.Level.Ground.On(x, z); g.Vel = Vector3.zero; Wait(20); }
    void Back(double to) => Until(_ => new MoveInput { Wind = -1 }, () => g.Now <= to, 2000);
    void Button() { Stand(-11, -3.5f); Assert.AreEqual(HandAct.Press, g.UseHand()); Assert.IsTrue(g.Flags.Contains("buttons")); }
    void Glove() { Stand(13, 21); Assert.AreEqual(HandAct.Take, g.UseHand()); Assert.AreEqual(0, g.Carried); }

    [Test] public void Visitor_WhatWasDoneIsUndoneAndHappensAgain()
    {
        Play(Levels.Special); Wait(480, new MoveInput { Dir = Vector2.right }); Button(); double press = g.Now; Wait(300); double edge = g.Now; Assert.AreEqual(0, g.Lag, 0.01); Assert.AreEqual(1, g.Rate);
        Back(press - 4); Wait(1); Assert.IsFalse(g.Flags.Contains("buttons"), "the cage is closed again"); Assert.AreEqual(edge - g.Now, g.Lag, 0.1); Assert.IsTrue(g.Notes.Any(n => n.Kind == Fact.Back));
        Assert.IsTrue(g.Other(out var p, out _, out float size, out bool mine)); Assert.IsTrue(mine, "that is the one I was"); Assert.AreEqual(1, size, 0.02f); Assert.Less(p.x, 40);
        Wait(290); Assert.IsTrue(g.Flags.Contains("buttons"), "it happens again by itself"); Assert.AreEqual(1, g.Verses.Count, "looking at the past changes nothing");
        // Winding on stops at the last moment that was lived.
        Back(press - 4); Wait(1); Until(_ => new MoveInput { Wind = 1 }, () => g.Lag < 0.01); Wait(60, new MoveInput { Wind = 1 }); Assert.Less(g.Now - edge, 6); Assert.IsTrue(g.Flags.Contains("buttons")); Wait(1); double end = g.Now; Wait(60, new MoveInput { Wind = 1 }); Assert.Greater(g.Now, end + 3, "pressing again goes on");
        // And there is no first moment.
        Wait(1); Back(-500); Assert.AreEqual(1, g.Verses.Count); Assert.IsFalse(g.Other(out _, out _, out _, out _), "I was not here yet"); Words();
    }
    [Test] public void Visitor_AnotherChoiceInThePastIsAnotherWorld()
    {
        Play(Levels.Special); Wait(300, new MoveInput { Dir = Vector2.right }); Button(); double press = g.Now; Wait(600); double edge = g.Now; Back(press - 3); Wait(1); double split = g.Now; Glove(); split = g.Here.Birth;
        Assert.AreEqual(2, g.Verses.Count); Assert.AreEqual((2, 1), (g.Here.Id, g.Here.Parent)); Note take = Line(Fact.Take), branch = Line(Fact.Branch); Assert.AreSame(take, g.Cause(branch)); Assert.AreEqual(Fact.Back, g.Cause(take).Kind, "because I went back"); Assert.Greater(edge, split);
        Assert.IsTrue(g.Other(out _, out _, out _, out bool mine)); Assert.IsFalse(mine, "the one who chose otherwise lives on in the other world"); Wait(400); Assert.IsFalse(g.Flags.Contains("buttons"), "here nobody pressed them"); Assert.AreEqual(0, g.Carried); Assert.AreEqual(edge, g.Verse(1).Edge, 0.1);
        // A door of time leads to the other world, as it was when I left it.
        var one = g.Verse(1); Assert.IsFalse(g.CanOpen(g.Here)); Assert.IsTrue(g.Open(one)); double there = one.At; Until(_ => new MoveInput { Dir = new Vector2(g.DoorAt.x - g.Pos.x, g.DoorAt.z - g.Pos.z).normalized }, () => g.Here == one, 300); Assert.AreEqual(there, g.Now, 0.1); Assert.AreEqual(-1, g.Carried); Assert.AreEqual(Fact.Door, g.Notes.Last().Kind);
        Until(_ => new MoveInput { Wind = 1 }, () => g.Lag < 0.01); Assert.IsTrue(g.Flags.Contains("buttons")); Words();
        // A pruned branch is gone, and grows back when the same thing is done again.
        var two = g.Verse(2); Assert.IsFalse(g.CanPrune(one)); Assert.IsTrue(g.Prune(two)); Assert.IsFalse(g.CanOpen(two)); Wait(1); Back(split - 0.4); Wait(1); Glove(); Assert.AreEqual(2, g.Verses.Count); Assert.AreSame(two, g.Here); Assert.IsFalse(two.Cut); Assert.AreEqual(Fact.Same, g.Notes.Last().Kind);
    }
    [Test] public void Visitor_ExactlyTheSameThingMakesNoNewWorld()
    {
        Play(Levels.Special); Wait(200); Button(); double press = g.Now; Wait(400); Back(press - 0.5); Wait(1); Assert.AreEqual(HandAct.Press, g.UseHand()); Assert.AreEqual(1, g.Verses.Count); Assert.AreEqual(Fact.Same, g.Notes.Last().Kind); Assert.AreEqual(press, g.Now, 0.1); Assert.IsTrue(g.Flags.Contains("buttons")); Assert.AreEqual(1, g.Here.Deeds.Count(d => d.Kind == DeedKind.Press));
    }
    [Test] public void Visitor_CrystalsStayInAllTheWorlds()
    {
        Play(Levels.Special); Wait(100); Stand(-14, -13); Walk(-15.5f, -13); Assert.IsTrue(g.Shards.Contains(0)); double got = g.Now; Wait(300); Back(got - 1); Wait(1); Assert.IsTrue(g.Shards.Contains(0)); Glove(); Assert.AreEqual(2, g.Verses.Count); Assert.IsTrue(g.Shards.Contains(0)); Assert.AreEqual(1, g.Notes.Count(n => n.Kind == Fact.Crystal));
        var old = g; g = new Simulation(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(g.Save()))); Assert.IsTrue(g.Level.FourD); Assert.AreEqual(old.Here.Id, g.Here.Id); Assert.AreEqual(old.T, g.T, 0.01f); Assert.IsTrue(g.Shards.SetEquals(old.Shards)); Assert.AreEqual(0, g.Carried, "the glove is still in the hand"); Assert.AreEqual(old.Notes.Count, g.Notes.Count); Assert.Less(Vector3.Distance(old.Pos, g.Pos), 0.2f); Assert.AreEqual(old.Lag, g.Lag, 0.1);
        Assert.IsTrue(g.Other(out var p, out _, out _, out _) == old.Other(out var q, out _, out _, out _) && Vector3.Distance(p, q) < 0.1f);
    }

    // ---------- the doors and the branches of the endless game ----------
    [Test] public void Door_LeadsToAWorldThatIsNotTooDifferent()
    {
        g = new Simulation(); Push(-1); var two = g.Here; var one = g.Verse(1); Travel(new Vector2(4, 36), "beside the hill", 1); Assert.IsTrue(g.Open(one), Where); Until(_ => new MoveInput { Dir = new Vector2(g.DoorAt.x - g.Pos.x, g.DoorAt.z - g.Pos.z).normalized, Face = Vector2.up }, () => g.Here == one, 900); Assert.IsNull(g.To); Assert.IsNull(g.Door); Assert.AreEqual(Fact.Door, g.Notes.Last(n => !n.Natural).Kind); Assert.AreEqual(0, g.S.Stone);
        Assert.IsTrue(g.Open(two)); Wait((int)(Simulation.DoorTime * 60) + 5); Assert.IsNull(g.Door, "a door closes by itself"); Assert.AreSame(one, g.Here);
        Assert.IsFalse(g.CanPrune(one), "the first world is the root of the tree"); Assert.IsTrue(g.Prune(two)); Assert.IsNull(g.Beside(-1)); Wait(30, new MoveInput { Fifth = true, Cross = -1 }); Assert.IsTrue(g.Pulled); Assert.IsNull(g.To); Assert.IsFalse(g.CanOpen(two));
        g = Again(g); Assert.IsTrue(g.Verse(2).Cut, "it is saved"); Time5(g.Verse(2).Born); int count = g.Verses.Count; Push(-1); if (g.Verses.Count == count) Assert.IsFalse(g.Verse(2).Cut, "the same choice makes it grow back");
    }

    // ---------- worlds that the player makes ----------
    [Test] public void Made_EveryEndlessWorldCanBeginAnywhere()
    {
        for (int i = 0; i < 20; i++)
        {
            int biome = i % 10, folk = (i + i / 10) % 5, land = (i * 3 + i / 5) % 5; g = new Simulation(Simulation.New(Levels.Born(900 + i, biome, folk, land))); var d = g.Land.Dna; Assert.AreEqual((biome, folk, land), (d.Biome, d.Folk, d.Land)); Assert.IsNotEmpty(Levels.NameOf(0, biome, i));
            g.Step(Dt, default); Assert.Less(Vector3.Distance(g.Pos, g.Level.Spawn), 0.6f, Where); Travel(new Vector2(0, 30), "the hill", 2); if (folk == Dna.Nobody) Assert.Less(g.S.Town, 0.01f);
        }
    }
    [Test] public void Made_TheSamePlanIsTheSameWorld()
    {
        var names = new HashSet<string>(); for (int seed = 1; seed < 25; seed++)
        {
            var plan = new Plan { Seed = seed, Size = seed % 3, Theme = seed % 4 }; var a = Levels.Visit(plan); Assert.AreEqual(Levels.Crystals[plan.Size], a.Shards.Length); names.Add(a.Name); if (seed % 6 == 0) { var b = Levels.Visit(plan); Assert.AreEqual(a.Boxes.Length, b.Boxes.Length); for (int i = 0; i < a.Shards.Length; i++) Assert.AreEqual(a.Shards[i].P, b.Shards[i].P); }
            Assert.AreEqual(a.Shards.Length, a.Shards.Select(s => s.Riddle).Distinct().Count()); for (int i = 0; i < a.Shards.Length; i++) for (int k = 0; k < i; k++) Assert.Greater(Vector3.Distance(a.Shards[i].HintAt, a.Shards[k].HintAt), 9, "seed " + seed);
        }
        Assert.Greater(names.Count, 14);
    }

    // ---------- the shelf ----------
    static void OnShelf(Action<Shelf, string> act) { string dir = Path.Combine(Path.GetTempPath(), "game5d-" + Guid.NewGuid().ToString("N")); try { act(new Shelf(dir), dir); } finally { Directory.Delete(dir, true); } }
    [Test] public void Shelf_KeepsManyWorlds() => OnShelf((shelf, dir) =>
    {
        var made = Simulation.New(Levels.Born(7, Dna.Ice, Dna.Robots, Dna.Ridges)); made.Name = "הקרח \"שלי\"\nשורה"; g = new Simulation(made); Push(1); Travel(new Vector2(0, 20), "a flat place", 1); Time5(g.T + 90);
        Assert.IsTrue(shelf.Save(g)); string id = g.Kept.Id; Assert.IsNotEmpty(id); var plan = new Plan { Seed = 11, Theme = 1 }; var town = new Simulation(Simulation.Visit(plan)); shelf.Save(town); Assert.AreNotEqual(id, town.Kept.Id);
        CollectionAssert.AreEqual(new[] { town.Kept.Id, id }, shelf.All().Select(x => x.Id)); var c = shelf.All(0).Single(); Assert.AreEqual((id, made.Name, 2, g.Notes.Count, Dna.Ice, Dna.Robots), (c.Id, c.Name, c.Worlds, c.Lines, c.Biome, c.Folk));
        var t = shelf.All(1).Single(); Assert.IsTrue(t.Plan.Same(plan)); Assert.AreEqual((0, town.Level.Shards.Length, false), (t.Got, t.All, t.Done));
        shelf.Save(g); CollectionAssert.AreEqual(new[] { id, town.Kept.Id }, shelf.All().Select(x => x.Id), "the same world stays in the same file"); var old = g; g = new Simulation(shelf.Load(id));
        Assert.AreEqual((id, old.Notes.Count, old.Verses.Count, old.Here.Id), (g.Kept.Id, g.Notes.Count, g.Verses.Count, g.Here.Id)); Assert.Less(Vector3.Distance(old.Pos, g.Pos), 0.1f);
        File.WriteAllText(Path.Combine(dir, "bad.json"), "{ half a wor"); Assert.AreEqual(2, shelf.All().Count); Assert.IsNull(shelf.Load("bad")); shelf.Delete(id); Assert.AreEqual(town.Kept.Id, shelf.All().Single().Id); Assert.IsNull(shelf.Load(id));
    });
    [Test] public void Shelf_RepairsASaveThatWasCutOff() => OnShelf((shelf, dir) =>
    {
        g = new Simulation(); Push(1); shelf.Save(g); string id = g.Kept.Id, f = Path.Combine(dir, id + ".json"), whole = File.ReadAllText(f), half = whole.Substring(0, whole.Length / 2);
        File.WriteAllText(f, half); File.WriteAllText(f + ".new", whole); Assert.AreEqual(g.Notes.Count, new Shelf(dir).Load(id)?.Notes.Count, "the new file was whole");
        File.WriteAllText(f + ".new", half); Assert.AreEqual(g.Notes.Count, new Shelf(dir).Load(id)?.Notes.Count, "the old file was whole"); Assert.AreEqual(1, Directory.GetFiles(dir).Length);
    });
    [Test] public void Shelf_TakesTheOldSaveFile() => OnShelf((shelf, dir) =>
    {
        g = new Simulation(); Push(1); string old = Path.Combine(dir, "old", "worlds.json"); Directory.CreateDirectory(Path.Combine(dir, "old")); shelf.Adopt(old); Assert.IsEmpty(shelf.All());
        for (int i = 0; i < 2; i++) { File.WriteAllText(old, JsonUtility.ToJson(g.Save())); shelf.Adopt(old); Assert.IsFalse(File.Exists(old)); }
        Assert.AreEqual(2, shelf.All(0).Count); Assert.AreEqual(2, Directory.GetFiles(Path.GetDirectoryName(old)).Length, "the old files stay"); Assert.AreEqual(g.Verses.Count, new Simulation(shelf.Load(shelf.All()[0].Id)).Verses.Count);
        File.WriteAllText(old, "{ half"); shelf.Adopt(old); Assert.IsTrue(File.Exists(old)); Assert.AreEqual(2, shelf.All().Count);
    });

    /// <summary>Flies over everything to a place and comes down there, still outside the 3D world.</summary>
    void Fly(float x, float z, float y = -99)
    {
        Until(_ => new MoveInput { Phase = true, Up = 1 }, () => g.Pos.y > 25); Until(_ => { var m = Go(x, z, Look.Forward); m.Phase = true; return m; }, () => At(x, z, 0.1f)); Until(_ => new MoveInput { Phase = true, Up = -1 }, () => g.Pos.y < Mathf.Max(y, g.FloorAt(g.Pos.x, g.Pos.z)) + 0.05f);
    }
    void Come(float x, float z, float y = -99) { Fly(x, z, y); Wait(20); Assert.IsFalse(g.Phased, $"no room at {x} {z}"); }
    void Solve(int i)
    {
        var d = g.Level.Shards[i]; float x = d.HintAt.x, z = d.HintAt.z;
        switch (d.Riddle)
        {
            case Riddle.Chest: Come(x - 1.7f, z); Assert.AreEqual(HandAct.Crystal, g.UseHand()); break;
            case Riddle.Vault: Come(x - 6, z); Wait(40, new MoveInput { Turn = 1 }); Walk(x - 1, z, thin: true); Walk(x - 6, z, thin: true); Wait(40); break;
            case Riddle.Keep: Come(x, z + 5.7f); Wait(40, new MoveInput { Turn = 1 }); Walk(x, z + 0.8f, thin: true); Assert.AreEqual(HandAct.Crystal, g.UseHand()); Walk(x, z + 5.7f, thin: true); Wait(40); break;
            case Riddle.Sky: Come(x, z, 12.4f); break;
            case Riddle.Buttons: Come(x, z); Assert.AreEqual(HandAct.Press, g.UseHand()); Come(x + 3.6f, z - 1); Walk(x + 4.4f, z - 1); break;
            case Riddle.Mirror: Come(x - 4, z - 2); Assert.AreEqual(HandAct.Take, g.UseHand()); Come(x + 4, z - 2); Wait(60, new MoveInput { Turn = 2 }); Assert.AreEqual(HandAct.Fit, g.UseHand()); Walk(x + 7, z - 2); Wait(60); break;
            case Riddle.Giant: Come(x, z); Wait(90, new MoveInput { Size = Simulation.Big }); Assert.IsTrue(g.Flags.Contains("plate")); Wait(60); Walk(x + 4.4f, z); break;
            case Riddle.Mouse: Come(x + 6, z); Until(_ => { var m = Go(x - 1.4f, z, Look.Forward); m.Size = Simulation.Small; return m; }, () => g.Shards.Contains(i)); Until(_ => { var m = Go(x + 6, z, Look.Forward); m.Size = Simulation.Small; return m; }, () => At(x + 6, z)); Wait(60); break;
            default: Come(x, z); break;
        }
        Assert.IsTrue(g.Shards.Contains(i), $"{d.Riddle} at {x} {z}, I am at {g.Pos}");
    }
    [TestCase(11, 1, 1)] [TestCase(23, 0, 2)] [TestCase(42, 2, 3)] [TestCase(101, 2, 0)] [TestCase(102, 2, 1)] [TestCase(103, 2, 2)] [TestCase(104, 2, 3)] [TestCase(105, 1, 0)] public void Made_WorldsOfTheVisitorCanBeFinished(int seed, int size, int theme)
    {
        Play(Levels.Visit(new Plan { Seed = seed, Size = size, Theme = theme })); Wait(30); Assert.Less(Vector3.Distance(g.Pos, g.Level.Spawn), 0.5f); for (int i = 0; i < g.Level.Shards.Length; i++) if (!g.Shards.Contains(i)) Solve(i);
        Assert.IsTrue(g.PortalOpen); Assert.AreEqual(1, g.Verses.Count); Fly(0, 0); Wait(20); Assert.IsTrue(g.Won); Assert.AreEqual(g.Level.Shards.Length, g.Notes.Count(n => n.Kind == Fact.Crystal)); Assert.AreEqual(Fact.Win, g.Notes.Last().Kind); Words();
    }
}
