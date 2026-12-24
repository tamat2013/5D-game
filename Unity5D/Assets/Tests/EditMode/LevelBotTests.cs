using System;
using System.Collections.Generic;
using System.Linq;
using Game5D;
using NUnit.Framework;
using UnityEngine;

/// <summary>A bot plays through the real input, so these tests prove that the game can be finished.</summary>
public partial class LevelBotTests
{
    const float Dt = 1f / 60;
    Simulation g;
    enum Look { Forward, Back, Side }

    void Play(Level l) => g = new Simulation(l);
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

    [Test] public void Town_CanBeFinished()
    {
        Play(Levels.Special);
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
