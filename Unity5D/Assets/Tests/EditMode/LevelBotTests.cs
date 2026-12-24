using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>A bot plays both worlds through the real input, so these tests prove that they can be finished.</summary>
public class LevelBotTests
{
    const float Dt = 1f / 60;
    Simulation g;
    enum Look { Forward, Back, Side }

    void Play(int i) => g = new Simulation(Levels.All[i]);
    void Until(Func<int, MoveInput> input, Func<bool> done, int max = 3000)
    {
        for (int i = 0; i < max; i++) { if (done()) return; g.Step(Dt, input(i)); }
        Assert.Fail($"stuck at {g.Pos} hour={g.Hour} crystals={string.Join(",", g.Shards)}");
    }
    static Vector2 Facing(Vector2 d, Look look) => look == Look.Forward ? d : look == Look.Back ? -d : new Vector2(-d.y, d.x);
    Vector2 To(float x, float z) { var d = new Vector2(x - g.Pos.x, z - g.Pos.z); return d.normalized * Mathf.Clamp(d.magnitude / 0.6f, 0.15f, 1); }
    MoveInput Go(float x, float z, Look look) { var d = To(x, z); return new MoveInput { Dir = d, Face = Facing(d, look) }; }
    bool At(float x, float z, float near = 0.15f) => new Vector2(g.Pos.x - x, g.Pos.z - z).magnitude < near;
    void Walk(float x, float z, Look look = Look.Forward, bool phase = false, bool thin = false) =>
        Until(_ => { var m = Go(x, z, look); m.Phase = phase; m.Turn = thin ? 1 : 0; return m; }, () => g.Won || At(x, z));
    void Hop(float x, float z, Look look = Look.Side)
    {
        Until(_ => { var m = Go(x, z, look); m.Jump = true; return m; }, () => At(x, z, 0.3f) && g.Grounded, 240);
    }
    void Wait(int n, MoveInput input = default) { for (int i = 0; i < n; i++) g.Step(Dt, input); }
    /// <summary>Walk to and fro on one spot until the wanted hour.</summary>
    void WaitFor(float hour, bool back = false) => Until(i => { var d = new Vector2(0, i % 40 < 20 ? 1 : -1); return new MoveInput { Dir = d, Face = back ? -d : d }; },
        () => Mathf.Abs(Mathf.DeltaAngle(g.Hour * 15, hour * 15)) < 4);
    Timeline With(string id, int option) => g.Timelines.First(t => t.Choices.TryGetValue(id, out var d) && d.Option == option);

    [Test] public void Time_FollowsSpeedAndDirection()
    {
        Play(0); Wait(60); Assert.AreEqual(0, g.T, "standing still holds time");
        float Run(Vector2 face, bool fast) { Play(0); float t = g.T; Wait(60, new MoveInput { Dir = new Vector2(1, 0), Face = face, Run = fast }); return g.T - t; }
        float forward = Run(new Vector2(1, 0), false), back = Run(new Vector2(-1, 0), false), side = Run(new Vector2(0, 1), false), fast = Run(new Vector2(1, 0), true);
        Assert.Greater(forward, 0.8f); Assert.AreEqual(-forward, back, 0.01f); Assert.AreEqual(0, side, 0.01f); Assert.Greater(fast, forward * 2.2f);
    }

    [Test] public void Choice_SplitsTheTimeline()
    {
        Play(0); Assert.IsFalse(g.Choose(0), "no node here");
        var n = g.Level.Nodes[0].P; Walk(n.x + 1, n.z - 1.5f);
        Assert.IsTrue(g.Choose(0)); Assert.AreEqual(2, g.Timelines.Count); Assert.IsNull(g.NearNode());
        var bridge = g.Level.Boxes.First(b => b.When != null && b.Kind == Kind.Solid && b.S.x > 20);
        Assert.IsTrue(g.Exists(bridge)); var p = g.Pos; float t = g.T;
        Assert.IsTrue(g.Cycle()); Assert.IsFalse(g.Exists(bridge)); Assert.AreEqual(p, g.Pos); Assert.AreEqual(t, g.T);
        Assert.IsTrue(g.Cycle()); Assert.IsTrue(g.Exists(bridge));
    }

    [Test] public void Valley_CanBeFinished()
    {
        Play(0);
        // The roof, over the crates.
        Walk(-5.5f, 14.6f); Hop(-6.5f, 14.6f); Hop(-7.9f, 14); Hop(-8.2f, 11.7f); Hop(-10.5f, 11); Walk(-13, 9); Assert.IsTrue(g.Shards.Contains(0), "roof");
        Walk(-9, 6); Walk(-9, 3);
        // One choice, two timelines.
        Walk(-26, 3.5f); Assert.IsTrue(g.Choose(0)); Walk(-33, 4); Walk(-73, 4); Assert.IsTrue(g.Shards.Contains(4), "far bank"); Walk(-33, 4); Walk(-26, 3);
        Assert.IsTrue(g.ShiftTo(With("build", 1)));
        Walk(-18, 20); Walk(-18, 27); Hop(-21.5f, 27);
        for (int i = 1; i < 6; i++) { float a = i * Mathf.PI / 3; Hop(-24 + 2.6f * Mathf.Cos(a), 27 + 2.6f * Mathf.Sin(a)); }
        Hop(-24, 27); Assert.IsTrue(g.Shards.Contains(5), "tower");
        Walk(-18, 20); Walk(0, 28); Walk(8, 37);
        // The stones of the night.
        WaitFor(0); for (int i = 0; i < 5; i++) Hop(8, 41.2f + i * 2.6f);
        Hop(8, 55); Walk(8, 62, Look.Side); Assert.IsTrue(g.Shards.Contains(2), "cliff");
        Walk(8, 47); Walk(24, 22);
        // Low tide.
        WaitFor(4); Walk(52, 22, Look.Side); Assert.IsTrue(g.Shards.Contains(1), "island"); Walk(24, 22, Look.Back);
        // The crystal that runs with time.
        Walk(2, -26); Walk(4, -40);
        Until(_ => { var s = g.ShardAt(3); return Go(s.x, s.z, Look.Side); }, () => g.Shards.Contains(3));
        // The fort: each timeline opens one gate.
        Walk(18, -36); Walk(34, -40.5f); Assert.IsTrue(g.Choose(0)); Walk(36, -42); Walk(41.5f, -42); Walk(41.5f, -33.5f); Walk(50, -33.5f);
        Assert.IsTrue(g.ShiftTo(With("gate", 1))); Walk(50, -42); Assert.IsTrue(g.Shards.Contains(6), "fort");
        Walk(50, -33.5f); Assert.IsTrue(g.ShiftTo(With("gate", 0)));
        Walk(41.5f, -33.5f); Walk(41.5f, -42); Walk(34, -42); Walk(2, -26); Walk(0, -8); Walk(0, 14); Assert.IsTrue(g.Won);
    }

    [Test] public void Town_CanBeFinished()
    {
        Play(1);
        Walk(0, -34); Wait(60, new MoveInput { Dir = Vector2.up }); Assert.Less(g.Pos.z, -31, "the wall stops an ordinary body");
        Walk(0, -27, phase: true); Wait(20); Assert.IsFalse(g.Phased);
        Walk(-9, -14, phase: true); Walk(-14, -13, phase: true); Wait(20); Walk(-15.5f, -13); Assert.IsTrue(g.Shards.Contains(0), "closed house");
        Walk(0, -7, phase: true); Wait(20); Walk(7.4f, -7); Assert.IsFalse(g.Shards.Contains(1), "a closed chest"); Assert.IsTrue((g.UseHand() == HandAct.Crystal)); Assert.IsTrue(g.Shards.Contains(1));
        // The violet walls stop the phase; only the thin side fits.
        Walk(12, 13); Wait(90, new MoveInput { Dir = Vector2.right, Phase = true }); Assert.Less(g.Pos.x, 14.1f, "solid in W"); Wait(20);
        Wait(60, new MoveInput { Dir = Vector2.right }); Assert.Less(g.Pos.x, 14.1f, "too wide");
        Wait(40, new MoveInput { Turn = 1 }); Walk(17, 13, thin: true); Assert.IsTrue(g.Shards.Contains(2), "vault"); Walk(12, 13, thin: true); Wait(40);
        // The room in the rock.
        Walk(-40, 2, phase: true); Wait(20); Walk(-54, 2, phase: true); Wait(20); Assert.IsFalse(g.Phased); Assert.IsTrue(g.Shards.Contains(3), "rock");
        // The keep needs everything.
        Walk(-40, 2, phase: true); Walk(-14, 24.7f, phase: true); Walk(-1, 24.7f, phase: true); Wait(20); Assert.IsFalse(g.Phased); Assert.AreEqual(-1, g.ReachTarget());
        Wait(40, new MoveInput { Turn = 1 }); Walk(-1, 19.8f, thin: true); Assert.IsTrue((g.UseHand() == HandAct.Crystal), "keep"); Walk(-1, 24.7f, thin: true);
        Walk(-14, 24.7f, phase: true); Walk(-14, 0, phase: true); Assert.AreEqual(5, g.Shards.Count);
        // Flying: out of the 3D world nothing pulls down, and the closed room in the air can be entered.
        Walk(9, -20, phase: true); Walk(9, -25, phase: true); Until(_ => new MoveInput { Phase = true, Up = 1 }, () => g.Pos.y > 12.6f); Wait(20); Assert.IsFalse(g.Phased); Assert.IsTrue(g.Shards.Contains(5), "room in the air");
        Walk(9, -20, phase: true); Wait(90); Assert.Less(g.Pos.y, 0.1f);
        // Three closed buttons at once.
        Walk(-11, -8, phase: true); Assert.AreEqual(HandAct.None, g.Hand(out _)); Walk(-11, -3.5f, phase: true); Wait(20); Assert.AreEqual(HandAct.Press, g.UseHand());
        Walk(-9, -4.2f, phase: true); Wait(20); Walk(-6.5f, -4.5f); Assert.IsTrue(g.Shards.Contains(6), "buttons");
        // The mirror image.
        Walk(9, 8, phase: true); Walk(9, 21, phase: true); Walk(13, 21, phase: true); Wait(20); Assert.AreEqual(HandAct.Take, g.UseHand()); Walk(21, 21); Assert.AreEqual(HandAct.Wrong, g.UseHand()); Assert.AreEqual(0, g.Carried);
        Wait(60, new MoveInput { Turn = 2 }); Assert.IsTrue(g.Mirrored); Assert.AreEqual(HandAct.Fit, g.UseHand()); Walk(24, 21); Assert.IsTrue(g.Shards.Contains(7), "mirror"); Wait(60); Assert.IsFalse(g.Mirrored);
        // The giant, and the mouse.
        Walk(26, 9, phase: true); Walk(40, -4, phase: true); Walk(54, -14); Wait(60); Assert.IsFalse(g.Flags.Contains("plate"), "too light");
        Wait(90, new MoveInput { Size = Simulation.Big }); Assert.IsTrue(g.Flags.Contains("plate")); Wait(60); Walk(58.5f, -14); Assert.IsTrue(g.Shards.Contains(8), "giant");
        Walk(40, -4); Walk(0, 0, phase: true); Walk(-40, -10, phase: true); Walk(-40, -34); Wait(90, new MoveInput { Dir = Vector2.left, Phase = true, Turn = 1 }); Assert.Greater(g.Pos.x, -42.2f, "only a mouse fits"); Wait(60);
        Until(_ => { var m = Go(-47.5f, -34, Look.Forward); m.Size = Simulation.Small; return m; }, () => g.Shards.Contains(9)); Wait(60, new MoveInput { Size = Simulation.Small }); Until(_ => { var m = Go(-40, -34, Look.Forward); m.Size = Simulation.Small; return m; }, () => At(-40, -34)); Wait(60); Assert.AreEqual(1, g.Size);
        Walk(0, 0, phase: true); Wait(20); Walk(0, 0); Assert.IsTrue(g.Won);
    }

    [Test] public void Valley_HasNo4DPowers()
    {
        Play(0); Assert.IsFalse(g.Level.Boxes.Any(b => b.Kind == Kind.Wall4));
        Wait(120, new MoveInput { Phase = true, Turn = 1, Size = 3, Up = 1 }); Assert.AreEqual(0, g.W); Assert.AreEqual(0, g.Xw); Assert.AreEqual(1, g.Size); Assert.IsFalse((g.UseHand() == HandAct.Crystal));
        Play(1); Assert.AreEqual(0, g.Level.Nodes.Length, "timelines belong to the regular game");
    }

    [Test] public void Water_WashesBackToTheShore()
    {
        Play(0); Walk(20, 14); WaitFor(15); Until(_ => Go(45, 22, Look.Side), () => g.Events.Contains(GameEvent.Splash)); g.Step(Dt, default);
        Assert.Less(g.Pos.x, 32); Assert.Greater(g.Level.Ground.At(g.Pos.x, g.Pos.z), g.Level.HighWater);
    }

    /// <summary>Everywhere the hero could walk or make a running jump to, without bridges, towers and night stones.</summary>
    static HashSet<(int, int)> Reachable(Level l, float water)
    {
        const int R = 88, Far = 9; var land = l.Ground;
        bool Stand(int x, int z) => x * x + z * z < R * R && water - land[x, z] <= Simulation.Wade + 0.05f && land.Slope(x + 0.5f, z + 0.5f).magnitude < Simulation.MaxSlope + 0.05f;
        var start = ((int)l.Spawn.x, (int)l.Spawn.z); var seen = new HashSet<(int, int)> { start }; var todo = new Queue<(int, int)>(); todo.Enqueue(start);
        while (todo.Count > 0)
        {
            var (x, z) = todo.Dequeue(); float h = land[x, z];
            for (int dx = -Far; dx <= Far; dx++) for (int dz = -Far; dz <= Far; dz++)
            {
                var to = (x + dx, z + dz); if (dx * dx + dz * dz > Far * Far || seen.Contains(to) || !Stand(to.Item1, to.Item2)) continue;
                if (land[to.Item1, to.Item2] > h + 1.8f) continue;
                seen.Add(to); todo.Enqueue(to);
            }
        }
        return seen;
    }
    [Test] public void Valley_HasNoShortcuts()
    {
        var l = Levels.All[0]; var low = Reachable(l, -2.3f); var high = Reachable(l, l.HighWater);
        Assert.Greater(low.Count, 9000, "the world is open");
        Assert.IsFalse(low.Contains((-73, 4)), "far bank"); Assert.IsFalse(low.Contains((8, 62)), "cliff");
        Assert.IsTrue(low.Contains((52, 22)), "low tide opens the bar"); Assert.IsFalse(high.Contains((52, 22)), "high tide closes it");
    }

    [Test] public void Things_StandInFreePlaces()
    {
        foreach (var l in Levels.All)
        {
            var s = new Simulation(l); s.Step(Dt, default); Assert.Less(Vector3.Distance(s.Pos, l.Spawn), 0.1f, l.Name);
            Assert.Greater(l.Props.Count(p => p.Kind == PropKind.Tree), 100, l.Name);
            foreach (var p in l.Props) Assert.Greater(p.P.y, p.Kind == PropKind.Tree ? l.HighWater - 0.1f : -3, l.Name + " in water");
        }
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
}
