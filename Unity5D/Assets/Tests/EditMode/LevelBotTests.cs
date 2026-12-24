using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>A bot plays every level through the real input, so these tests prove the levels can be finished.</summary>
public class LevelBotTests
{
    const float Dt = 1f / 60;
    Simulation g;

    void Play(int i) => g = new Simulation(Levels.All[i]);
    void Until(Func<int, MoveInput> input, Func<bool> done, int max = 1500)
    {
        for (int i = 0; i < max; i++) { if (done()) return; g.Step(Dt, input(i)); }
        Assert.Fail($"stuck at {g.Pos} t={g.T} deaths={g.Deaths}");
    }
    Vector2 Dir(float x, float z) { var d = new Vector2(x - g.Pos.x, z - g.Pos.z); return d.normalized * Mathf.Min(1, d.magnitude / 0.1f); }
    void Walk(float x, float z, bool phase = false) => Until(_ => new MoveInput { Dir = Dir(x, z), Phase = phase },
        () => g.Won || new Vector2(g.Pos.x - x, g.Pos.z - z).magnitude < 0.05f);
    void Wait(int n, MoveInput input = default) { for (int i = 0; i < n; i++) g.Step(Dt, input); }
    /// <summary>Move in place, so that time flows.</summary>
    void Jog(Func<bool> done) => Until(i => new MoveInput { Dir = new Vector2(0, i % 20 < 10 ? 1 : -1) }, done);
    void Narrow() => Wait(60, new MoveInput { RotX = 1 });
    void Wide() => Wait(60, new MoveInput { RotX = -1 });
    void Flat() => Wait(60, new MoveInput { RotY = 1 });
    void Tall() => Wait(60, new MoveInput { RotY = -1 });
    float LaserZ(float x) => g.Boxes().First(b => b.Def.Kind == Kind.Laser && Mathf.Abs(b.P.x - x) < 0.1f).P.z;
    void Dodge(float x, float z) { Walk(x - 1.2f, z); Jog(() => Mathf.Abs(LaserZ(x) - z) > 3.5f); Walk(x + 1.2f, z); }
    void Ride(float edge, float far)
    {
        float X() => g.Boxes().First(b => b.Def.Move != null && b.Def.Kind == Kind.Floor).P.x;
        Walk(edge - 0.6f, 0); Jog(() => X() - 2 < edge + 0.6f);
        Walk(edge + 1.2f, 0); Jog(() => X() + 2 > far - 0.6f);
        Walk(far + 1, 0);
    }
    void Finish() { Walk(g.Level.Portal.x, g.Level.Portal.z); Assert.IsTrue(g.Won, "won"); Assert.AreEqual(0, g.Deaths, "deaths"); }
    Timeline With(string id, int option) => g.Timelines.First(t => t.Choices.TryGetValue(id, out var d) && d.Option == option);

    [Test] public void Level1_TimeMovesOnlyWithMovement()
    {
        Play(0);
        Wait(60); Assert.AreEqual(0, g.T);
        Walk(2, 0); float t = g.T; Assert.Greater(t, 0.2f);
        Wait(60); Assert.AreEqual(t, g.T, 0.01f);
        Dodge(5, 3); Dodge(10, -3); Ride(14, 26);
        Walk(31, 2.5f); Walk(34.8f, 0);
        Until(_ => new MoveInput { Dir = Vector2.right, Jump = true }, () => g.Pos.x > 38);
        Finish();
    }

    [Test] public void Level2_EveryOptionHasItsTimeline()
    {
        Play(1);
        Walk(1.5f, 0); Assert.IsTrue(g.Choose(0)); Assert.AreEqual(3, g.Timelines.Count);
        var goals = new[] { new Vector2(27, 0), new Vector2(0, 27), new Vector2(0, -27) };
        for (int i = 0; i < 3; i++) { if (i > 0) Assert.IsTrue(g.ShiftTo(With("bridge", i))); Walk(goals[i].x, goals[i].y); Walk(0, 0); }
        Finish();
    }

    [Test] public void Level3_EchoesHoldTheDoors()
    {
        Play(2);
        Walk(4, 3); Assert.IsTrue(g.PlateDown("a"));
        Assert.IsTrue(g.Rewind()); Assert.AreEqual(0, g.T); Assert.IsTrue(g.Timelines.Count == 2);
        Walk(8, 0); Jog(() => g.PlateDown("a")); Walk(20, -3); Assert.IsTrue(g.PlateDown("b"));
        Assert.IsTrue(g.Rewind()); Walk(22, 0); Jog(() => g.PlateDown("b")); Walk(30, 2); Finish();
    }

    [Test] public void Level4_PositionDrivesTimeBackwardsToo()
    {
        Play(3);
        Walk(6, 0); Assert.AreEqual(1, g.T, 0.05f); Walk(0, 0); Assert.Less(g.T, 0.05f);
        Wait(300, new MoveInput { Dir = Vector2.right }); Assert.Less(g.Pos.x, 18, "the direct way is closed");
        Walk(-14, 0); Finish();
    }

    [Test] public void Level5_RunningSlowsTheWorld()
    {
        var lanes = new[] { -4f, -2, 0, 2, 4 };
        bool Try(float a, float b, float c)
        {
            Play(4);
            var path = new[] { (8f, a), (12, a), (16, 3.5f), (22, b), (26, b), (30, -3.5f), (41, c), (45, c), (51, 0) };
            foreach (var (x, z) in path)
                for (int i = 0; !g.Won && new Vector2(g.Pos.x - x, g.Pos.z - z).magnitude > 0.05f; i++)
                { if (i > 400 || g.Deaths > 0) return false; g.Step(Dt, new MoveInput { Dir = Dir(x, z) }); }
            return g.Won;
        }
        Assert.IsTrue(lanes.Any(a => lanes.Any(b => lanes.Any(c => Try(a, b, c)))), "some lane works");
        Play(4);
        Wait(60); Assert.AreEqual(0, g.T, "time waits for the first move");
        Walk(1, 0); Wait(300); Assert.Greater(g.T, 4.9f, "standing still lets time run at full speed");
    }

    [Test] public void Level6_FiveDimensionsWith3DHero()
    {
        Play(5);
        Walk(-3, 4); Assert.IsTrue(g.Rewind()); Walk(0.5f, 0); Assert.IsTrue(g.Choose(0));
        Walk(2, 26); Walk(2, 0); Assert.IsTrue(g.ShiftTo(With("wing", 1))); Walk(2, -26); Walk(2, 0); Assert.AreEqual(2, g.Shards.Count);
        Walk(17.8f, -5); Jog(() => LaserZ(19) > -1.5f); Walk(20.5f, -5); Ride(24, 34); Walk(38.8f, 0);
        Until(_ => new MoveInput { Dir = Vector2.right, Jump = true }, () => g.Pos.x > 42);
        Walk(45, 3); Finish();
    }

    [Test] public void Level7_GravityIsAChoice()
    {
        Play(6);
        Walk(1, -5); Assert.IsTrue(g.Choose(1)); Walk(12, -2.5f);
        Until(_ => new MoveInput { Dir = new Vector2(0, g.Pos.y > 4 ? -1 : 0), Jump = true }, () => g.Shards.Contains(0));
        Walk(8, -6); Walk(1, 5); Assert.IsTrue(g.Choose(0)); Assert.AreEqual(4, g.Timelines.Count);
        Until(_ => new MoveInput { Dir = Dir(20, 6), Jump = true }, () => g.Shards.Contains(1));
        Walk(20, 0); Walk(0, 0); Walk(-6, -6); Walk(-2.5f, -6);
        Walk(8, -9); Walk(18, -9); Finish();
    }

    [Test] public void Special1_FourDimensionalBody()
    {
        Play(7);
        Wait(200, new MoveInput { Dir = Vector2.right }); Assert.Less(g.Pos.x, 8, "wide body is blocked");
        Walk(6, 0); Narrow(); Walk(8, 0); Wide(); Assert.Less(g.Radius, 0.31f, "cannot widen inside the gap");
        Narrow(); Walk(10, 0); Wide(); Walk(12, -3); Assert.AreEqual(1, g.Shards.Count);
        Walk(14, 0); Flat(); Walk(18, 0); Tall();
        void Through(float x) { Wait(200); Walk(x, 0, true); Wait(60); }
        Walk(22.5f, 0); Through(25.5f); Walk(30, 0); Through(33); Assert.AreEqual(2, g.Shards.Count);
        Through(36); Walk(39, 3); Narrow(); Walk(43, 3); Finish();
    }

    [Test] public void Special2_AllPowersTogether()
    {
        Play(8);
        Walk(-3, 4); Assert.IsTrue(g.Rewind()); Walk(0.5f, 0); Assert.IsTrue(g.Choose(0));
        Walk(2, 22.5f); Wait(200); Walk(2, 26, true); Wait(200); Assert.IsTrue(g.Shards.Contains(0));
        Walk(2, 22.5f, true); Wait(200); Walk(2, 0);
        Assert.IsTrue(g.ShiftTo(With("wing", 1))); Walk(2, -26); Walk(2, 0); Assert.AreEqual(2, g.Shards.Count);
        Assert.IsTrue(g.PlateDown("a"), "the echo exists in both branches");
        Walk(12, -2); Narrow(); Walk(16, -2); Wide();
        Walk(17.8f, -5); Jog(() => LaserZ(19) > -1.5f); Walk(20.5f, -5); Ride(24, 34);
        Walk(38, 0); Flat(); Walk(42, 0); Tall(); Walk(45, 3); Finish();
    }

    [Test] public void Special3_Sandbox()
    {
        Play(9);
        Walk(1, -5); Assert.IsTrue(g.Choose(1)); Walk(12, -2.5f);
        Until(_ => new MoveInput { Dir = new Vector2(0, g.Pos.y > 4 ? -1 : 0), Jump = true }, () => g.Shards.Contains(0));
        Walk(8, -6); Walk(1, 5); Assert.IsTrue(g.Choose(0)); Assert.AreEqual(4, g.Timelines.Count);
        Until(_ => new MoveInput { Dir = Dir(20, 6), Jump = true }, () => g.Shards.Contains(1));
        Walk(20, 0); Walk(0, 0); Walk(-3, -6); Wait(200); Assert.IsTrue(g.Reach(), "take the shard through W");
        Walk(8, -9); Walk(18, -9); Finish();
    }

    [Test] public void RegularGameHasNo4DPowers()
    {
        Assert.AreEqual(7, Levels.All.Count(l => !l.FourD)); Assert.AreEqual(3, Levels.All.Count(l => l.FourD));
        Assert.IsTrue(Levels.All.Where(l => l.FourD).All(l => l.Abilities == Ability.All), "the special mode has every power");
        for (int i = 0; i < Levels.All.Length; i++)
        {
            Play(i); if (g.Level.FourD) continue;
            Wait(30, new MoveInput { RotX = 1, RotY = 1, Phase = true });
            Assert.AreEqual((0f, 0f, 0f), (g.Xw, g.Yw, g.W)); Assert.IsFalse(g.Reach());
            Assert.IsFalse(g.Level.Boxes.Any(b => b.Kind == Kind.Wall), "no wall that only a 4D body can cross");
        }
    }

    [Test] public void Reach_IgnoresNormalWallsButNotWall4()
    {
        Play(7); g.Pos = new Vector3(33, 0, 3.3f); Assert.IsTrue(g.Reach()); Assert.IsTrue(g.Shards.Contains(1));
        var level = new Level { Abilities = Ability.All, Shards = new[] { new Vector3(3, 0, 0) },
            Boxes = new[] { new BoxDef { Kind = Kind.Wall4, P = new Vector3(1.5f, 2, 0), S = new Vector3(0.4f, 4, 4) } } };
        g = new Simulation(level); Assert.IsFalse(g.Reach());
    }

    [Test] public void DeathKeepsShards_AndRewindsStayBounded()
    {
        Play(1);
        g.Shards.Add(0);
        // The nearest water east of the spawn: a bridge that nobody has chosen yet.
        float gap = g.Pos.x; while (g.Level.Boxes.Any(b => b.When == null && Mathf.Abs(gap - b.P.x) <= b.S.x / 2 + 0.5f && b.P.y < 0.5f)) gap += 0.25f;
        Assert.IsFalse(g.Level.IsLand(gap, 0)); g.Pos = new Vector3(gap, 0, 0); Wait(400); Assert.GreaterOrEqual(g.Deaths, 1); Assert.AreEqual(1, g.Shards.Count);
        for (int i = 0; i < 60; i++) { Wait(30, new MoveInput { Dir = i % 2 == 0 ? Vector2.right : Vector2.left }); g.Rewind(); }
        Assert.LessOrEqual(g.Timelines.Count, 24); Assert.LessOrEqual(g.Current.Echoes.Count, 4);
    }

    [Test] public void Geometry_SlicesAndHullsAreCorrect()
    {
        Assert.AreEqual((16, 32), (Polytope4.Tesseract.Verts.Length, Polytope4.Tesseract.Edges.Length));
        Assert.AreEqual((8, 24), (Polytope4.Cell16.Verts.Length, Polytope4.Cell16.Edges.Length));
        Assert.AreEqual((24, 96), (Polytope4.Cell24.Verts.Length, Polytope4.Cell24.Edges.Length));
        var pts = new List<Vector3>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
        Math4D.Slice(Polytope4.Tesseract.Verts, Polytope4.Tesseract.Edges, pts);
        Assert.AreEqual(8, pts.Count); Assert.AreEqual(6, Math4D.Hull(pts, v, n, tri)); Assert.AreEqual(36, tri.Count);
        for (int i = 0; i < tri.Count; i += 3)
            Assert.Greater(Vector3.Dot(Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]), n[tri[i]]), 0, "winding");
        var far = Polytope4.Tesseract.Verts.Select(p => p + new Vector4(0, 0, 0, 1.5f)).ToArray();
        Math4D.Slice(far, Polytope4.Tesseract.Edges, pts); Assert.AreEqual(0, pts.Count);
        Assert.AreEqual(0.1f, Math4D.SliceExtent(Simulation.Body, new Vector4(1, 0, 0, 0), Mathf.PI / 2, 0), 1e-4f);
        Assert.AreEqual(0.1f, Math4D.SliceExtent(Simulation.Body, new Vector4(0, 1, 0, 0), 0, Mathf.PI / 2), 1e-4f);
    }

    [Test]
    public void MeadowIsNoShortcut()
    {
        foreach (var level in Levels.All)
        {
            Assert.IsFalse(level.IsLand(level.Spawn.x, level.Spawn.z), level.Name); Assert.IsFalse(level.IsLand(level.Portal.x, level.Portal.z), level.Name);
            foreach (var s in level.Shards) Assert.IsFalse(level.IsLand(s.x, s.z), level.Name);
            for (int a = 0; a < 360; a += 15)
            {
                var sim = new Simulation(level); var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                for (int i = 0; i < 600 && !sim.Won; i++)
                {
                    sim.Step(1 / 60f, new MoveInput { Dir = dir, Jump = i % 40 == 0, Phase = level.FourD && i % 200 < 60 });
                    Assert.IsFalse(level.IsLand(sim.Pos.x, sim.Pos.z), $"{level.Name}, {a} degrees, step {i}");
                }
            }
        }
    }
}
