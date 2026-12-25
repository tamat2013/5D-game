using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>What the 4D hand would do now. Wrong: the thing is the mirror image of its place.</summary>
    public enum HandAct { None, Crystal, Press, Fit, Wrong, Take, Put }

    /// <summary>
    /// The powers of the visitor. All of them are what we can do to a flat drawing: lift off it, look into closed shapes, take a thing out
    /// of one and put it into another, turn over into a mirror image, touch it in several places at once, and change the size of our cross-section.
    /// </summary>
    public partial class Simulation
    {
        public const float Small = 0.35f, Big = 3, FingerRange = 3.6f, Ceiling = 45;

        public float Size = 1;                       // of the slice of the body that is inside the 3D world
        public bool NoRoom { get; private set; }     // something is in the way of coming back or of growing
        public int Carried = -1;                     // index in Level.Items
        public readonly HashSet<string> Flags = new HashSet<string>();     // what was solved: item ids, "buttons", "plate"
        public Vector3[] ItemAt; public bool[] ItemMirrored;
        bool gripMirrored; Vector2 ahead = Vector2.up;

        /// <summary>After half a turn through the fourth dimension, left and right have changed places.</summary>
        public bool Mirrored => Mathf.Cos(Xw) < -0.01f;
        public float Tall => Height * Size;

        void StartVisitor()
        {
            ItemAt = Level.Items.Select(i => i.P).ToArray(); ItemMirrored = new bool[ItemAt.Length];
        }
        void Visit(float dt, MoveInput input, List<Box> boxes)
        {
            NoRoom = false; Turn(dt, input.Turn, boxes); Grow(dt, input.Size <= 0 ? 1 : input.Size, boxes); Phase(dt, input.Phase, boxes);
        }

        /// <summary>Each quarter turn moves the wide side of the body into W; after two of them the body is its own mirror image.</summary>
        void Turn(float dt, int quarters, List<Box> boxes)
        {
            float next = Mathf.MoveTowards(Xw, quarters * Mathf.PI / 2, 5 * dt); if (next == Xw) return;
            if (RadiusAt(next) <= RadiusAt(Xw) || !Colliding(Pos, RadiusAt(next) * Size, Tall, boxes)) Xw = next; else NoRoom = true;
        }

        void Grow(float dt, float size, List<Box> boxes)
        {
            float next = Mathf.MoveTowards(Size, size, Mathf.Max(1, Size) * 3 * dt); if (next == Size) return;
            if (next < Size || !Colliding(Pos, RadiusAt(Xw) * next, Height * next, boxes)) Size = next; else NoRoom = true;
        }

        void Phase(float dt, bool on, List<Box> boxes)
        {
            bool was = Phased;
            if (on) W = Mathf.Min(MaxW, W + 7 * dt);
            else if (W > 0)
            {
                float next = Mathf.Max(0, W - 7 * dt);
                bool inside = false;
                if (Phased && next <= PhaseW)
                {
                    float floorTop = Pos.y;     // a floor under the feet is not a wall: stand on it
                    foreach (var b in boxes) if (Overlaps(b, Pos, Radius, Tall)) { inside = true; floorTop = Mathf.Max(floorTop, b.P.y + b.H.y); }
                    if (inside && floorTop - Pos.y <= Step1)
                    {
                        var up = new Vector3(Pos.x, floorTop, Pos.z); inside = false;
                        foreach (var b in boxes) inside |= Overlaps(b, up, Radius, Tall);
                        if (!inside) Pos = up;
                    }
                }
                if (!inside) W = next; else NoRoom = true;
            }
            if (Phased && !was) Events.Enqueue(GameEvent.Phase);
        }

        // ---------- the hand ----------
        float Arm => ReachRange * Mathf.Clamp(Size, 0.5f, 2);

        /// <summary>Ordinary walls have no thickness along W, so the hand goes around them. Violet walls (Wall4) stop it.</summary>
        bool Behind(Vector3 to)
        {
            foreach (var b in Near(Pos, 6))
                if (b.Def.Kind == Kind.Wall4)
                    for (float k = 0; k <= 1; k += 0.04f) if (Overlaps(b, Vector3.Lerp(Pos + Vector3.up * (Tall / 3), to, k), 0.05f, 0.1f)) return true;
            return false;
        }
        /// <summary>The nearest crystal the hand can take, or -1.</summary>
        public int ReachTarget()
        {
            if (!Level.FourD || Won || wound > 0) return -1;
            int best = -1; float dist = Arm;
            for (int i = 0; i < Level.Shards.Length; i++)
            {
                float d = Vector3.Distance(Pos, ShardAt(i));
                if (Shards.Contains(i) || d >= dist || Behind(ShardAt(i))) continue;
                dist = d; best = i;
            }
            return best;
        }
        public bool CarriedMirrored => gripMirrored ^ Mirrored;
        public HandAct Hand(out int index)
        {
            index = -1; if (!Level.FourD || Won || wound > 0) return HandAct.None;
            if ((index = ReachTarget()) >= 0) return HandAct.Crystal;
            if (Level.Buttons.Length > 0 && !Flags.Contains("buttons") && Level.Buttons.All(p => Vector3.Distance(Pos + Vector3.up * (Tall / 3), p) < FingerRange && !Behind(p))) return HandAct.Press;
            if (Carried >= 0)
            {
                for (int i = 0; i < Level.Slots.Length; i++)
                    if (Level.Slots[i].Item == Level.Items[Carried].Id && Vector3.Distance(Pos, Level.Slots[i].P) < Arm && !Behind(Level.Slots[i].P))
                    { index = i; return CarriedMirrored == Level.Slots[i].Mirrored ? HandAct.Fit : HandAct.Wrong; }
                return HandAct.Put;
            }
            float best = Arm;
            for (int i = 0; i < ItemAt.Length; i++)
            {
                float d = Vector3.Distance(Pos, ItemAt[i]); if (Flags.Contains(Level.Items[i].Id) || d >= best || Behind(ItemAt[i])) continue;
                best = d; index = i;
            }
            return index >= 0 ? HandAct.Take : HandAct.None;
        }
        public HandAct UseHand()
        {
            var act = Hand(out int i); if (act == HandAct.None) return act;
            Started = true;
            switch (act)
            {
                case HandAct.Crystal: Got(i); break;
                case HandAct.Press: Opened(Did(DeedKind.Press), "buttons"); Events.Enqueue(GameEvent.Press); break;
                case HandAct.Fit: Opened(Did(DeedKind.Fit, Carried, Level.Slots[i].P, Level.Slots[i].Mirrored), Level.Slots[i].Item); Events.Enqueue(GameEvent.Press); break;
                case HandAct.Take: Did(DeedKind.Take, i, ItemAt[i], ItemMirrored[i] ^ Mirrored); break;
                case HandAct.Put:
                    var to = Pos + new Vector3(ahead.x, 0, ahead.y) * Mathf.Max(0.8f, Radius + 0.5f); if (Behind(to)) to = Pos;
                    Did(DeedKind.Put, Carried, Rest(to), CarriedMirrored); break;
            }
            Events.Enqueue(GameEvent.Reach); return act;
        }
        /// <summary>Where a thing that was let go comes to rest: inside a solid it stays, in the air it falls.</summary>
        Vector3 Rest(Vector3 p)
        {
            float y = Level.Ground.At(p.x, p.z);
            foreach (var b in Near(p, 0))
            {
                if (Overlaps(b, p, 0.05f, 0.1f)) return p;
                if (Mathf.Abs(p.x - b.P.x) < b.H.x && Mathf.Abs(p.z - b.P.z) < b.H.z && b.P.y + b.H.y <= p.y + 0.1f) y = Mathf.Max(y, b.P.y + b.H.y);
            }
            return new Vector3(p.x, y + 0.45f, p.z);
        }

        /// <summary>The heavy stone goes down only under a giant.</summary>
        void PressPlate()
        {
            if (Level.Plate is not Vector3 p || !Grounded || Size < Big * 0.9f || Flags.Contains("plate") || new Vector2(Pos.x - p.x, Pos.z - p.z).magnitude > 1.8f) return;
            Opened(Did(DeedKind.Plate, 0, p), "plate"); Events.Enqueue(GameEvent.Press);
        }

        // ---------- time ----------
        // Here too time has no first and no last moment. The visitor can wind it back: what was done is undone, and goes on to happen again by itself.
        // Doing something else in the past splits the world, and the old one stays as it was. Only the crystals stay with the visitor in all of them.
        const double Beat = 0.5; const int Cells = 5, Longest = 2400;      // the track: one point every half second, five numbers each, at most twenty minutes
        float wound; bool stopped; double left;
        /// <summary>Seconds of the past that are still ahead: how long until the last moment that was lived here.</summary>
        public double Lag => Math.Max(0, Here.Edge - Now);

        void Wind(float dt, float way)
        {
            if (way == 0) { if (wound > 0 && left - Now > 1) Write(Fact.Back, (int)(left - Now)); wound = 0; stopped = false; Rate = Started ? 1 : 0; }
            else { if (wound == 0) left = Now; wound += dt; Rate = stopped ? 0 : Mathf.Sign(way) * Mathf.Min(60, 4 + 14 * wound); }
            double was = Now, next = was + Rate * dt; if (way > 0 && was < Here.Edge && next >= Here.Edge) { next = Here.Edge; stopped = true; }      // it stops where the past ends; pressing again goes on
            T = (float)next; double a = Math.Min(was, Now), b = Math.Max(was, Now); if (Here.Deeds.Any(d => d.At > a && d.At <= b)) Replay(); Trace();
        }
        /// <summary>Puts everything where it was at this moment of this world.</summary>
        void Replay()
        {
            for (int i = 0; i < ItemAt.Length; i++) { ItemAt[i] = Level.Items[i].P; ItemMirrored[i] = false; } Flags.Clear(); Carried = -1;
            foreach (var d in Here.Deeds)
            {
                if (d.At > Now) break; int i = d.Dir;
                if (d.Kind == DeedKind.Press) Flags.Add("buttons"); else if (d.Kind == DeedKind.Plate) Flags.Add("plate"); else if (d.Kind == DeedKind.Take) { Carried = i; gripMirrored = d.Mirrored; }
                else if (d.Kind == DeedKind.Put || d.Kind == DeedKind.Fit) { Carried = -1; ItemAt[i] = new Vector3(d.P.x, d.Y, d.P.y); ItemMirrored[i] = d.Mirrored; if (d.Kind == DeedKind.Fit) Flags.Add(Level.Items[i].Id); }
            }
        }
        static List<Deed> Acts(IEnumerable<Deed> all) => all.Where(d => d.Kind != DeedKind.Crystal).ToList();      // a crystal is taken only once in all the worlds, so worlds are not compared by it

        /// <summary>The visitor did something. In the present it is simply written down; in the past it splits the world, unless it is exactly what was done then.</summary>
        Note Did(DeedKind kind, int dir = 0, Vector3 p = default, bool mirrored = false, Note why = null)
        {
            var d = new Deed { Kind = kind, Dir = dir, T = T, Round = Round, P = new Vector2(p.x, p.z), Y = p.y, Mirrored = mirrored }; var next = Here.Deeds.FirstOrDefault(x => x.At > Now && x.Kind != DeedKind.Crystal); Note note;
            if (next != null && next.Same(d)) { T = next.T; note = Write(Fact.Same, (int)kind, dir); }
            else if (Now >= Here.Edge - 0.1) { Here.Deeds.Add(d); note = Write((Fact)kind, dir, 0, why); }
            else
            {
                var list = Here.Deeds.Where(x => x.At <= Now).Append(d).ToList(); var acts = Acts(list); int was = Here.Id; Keep();
                var twin = kind == DeedKind.Crystal ? null : Verses.FirstOrDefault(v => { var a = Acts(v.Deeds); return a.Count >= acts.Count && !acts.Where((x, i) => !x.Same(a[i])).Any(); });
                if (twin != null) { twin.Cut = false; Here = twin; T = Acts(twin.Deeds)[acts.Count - 1].T; note = Write(Fact.Same, (int)kind, dir); }
                else
                {
                    Here = new Universe { Id = Verses.Max(v => v.Id) + 1, Parent = was, Deeds = list, T = T, Round = Round, Born = T, BornRound = Round, Edge = Now }; Verses.Insert(Verses.FindIndex(v => v.Id == was) + 1, Here);
                    note = Write((Fact)kind, dir, 0, why ?? Notes.LastOrDefault(n => n.Kind == Fact.Back && n.Verse == was)); Write(Fact.Branch, Here.Id, was, note); Events.Enqueue(GameEvent.Fork);
                }
            }
            Replay(); return note;
        }
        void Got(int i) { Shards.Add(i); Did(DeedKind.Crystal, i, ShardAt(i), false, Notes.LastOrDefault(n => n.Kind == Fact.Cage && n.Arg == i)); Events.Enqueue(GameEvent.Shard); }
        /// <summary>A cage opened because of this. Its line names the crystal that was inside.</summary>
        void Opened(Note why, string flag)
        {
            if (why.Kind == Fact.Same) return; foreach (var c in Level.Cages) if (c.Flag == flag) { int k = 0; for (int i = 1; i < Level.Shards.Length; i++) if ((Level.Shards[i].P - c.P).sqrMagnitude < (Level.Shards[k].P - c.P).sqrMagnitude) k = i; Write(Fact.Cage, k, 0, why); }
        }

        /// <summary>Remembers where I am, for the me that will come back here: x, y, z in centimetres, the way I look in degrees, the size in percent.</summary>
        void Trace()
        {
            var u = Here; if (Now < u.Edge) return; u.Edge = Now; if (u.Track.Count == 0) u.TrackAt = Now;
            while (u.TrackAt + u.Track.Count / Cells * Beat <= Now) { u.Track.Add((int)(Pos.x * 100)); u.Track.Add((int)(Pos.y * 100)); u.Track.Add((int)(Pos.z * 100)); u.Track.Add((int)(Mathf.Atan2(ahead.x, ahead.y) * Mathf.Rad2Deg)); u.Track.Add((int)(Size * 100)); }
            if (u.Track.Count > Longest * Cells) { u.Track.RemoveRange(0, Longest / 4 * Cells); u.TrackAt += Longest / 4 * Beat; }
        }
        /// <summary>Another me at this moment. In the past it is the one I was then (mine). In a new branch it is the one who chose otherwise and lives on in the world this one came from.</summary>
        public bool Other(out Vector3 p, out float yaw, out float size, out bool mine)
        {
            p = default; yaw = 0; size = 1; mine = Lag > 1; if (!Level.FourD) return false;
            var u = mine ? Here : Verse(Here.Parent); while (u != null && Now < u.Birth) u = Verse(u.Parent); if (u == null) return false;
            double k = (Now - u.TrackAt) / Beat; int i = (int)Math.Floor(k); if (i < 0 || (i + 2) * Cells > u.Track.Count) return false;
            float f = (float)(k - i); int a = i * Cells, b = a + Cells; var t = u.Track; Vector3 At(int j) => new Vector3(t[j], t[j + 1], t[j + 2]) / 100;
            p = Vector3.Lerp(At(a), At(b), f); yaw = Mathf.LerpAngle(t[a + 3], t[b + 3], f); size = Mathf.Lerp(t[a + 4], t[b + 4], f) / 100; return true;
        }
    }
}
