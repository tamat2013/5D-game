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
            if (input.Face != Vector2.zero) ahead = input.Face.normalized;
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
            if (!Level.FourD || Won) return -1;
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
            index = -1; if (!Level.FourD || Won) return HandAct.None;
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
                case HandAct.Crystal: Shards.Add(i); Events.Enqueue(GameEvent.Shard); break;
                case HandAct.Press: Flags.Add("buttons"); Events.Enqueue(GameEvent.Press); break;
                case HandAct.Fit: ItemAt[Carried] = Level.Slots[i].P; ItemMirrored[Carried] = Level.Slots[i].Mirrored; Flags.Add(Level.Items[Carried].Id); Carried = -1; Events.Enqueue(GameEvent.Press); break;
                case HandAct.Take: Carried = i; gripMirrored = ItemMirrored[i] ^ Mirrored; break;
                case HandAct.Put:
                    var to = Pos + new Vector3(ahead.x, 0, ahead.y) * Mathf.Max(0.8f, Radius + 0.5f); if (Behind(to)) to = Pos;
                    ItemAt[Carried] = Rest(to); ItemMirrored[Carried] = CarriedMirrored; Carried = -1; break;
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
            Flags.Add("plate"); Events.Enqueue(GameEvent.Press);
        }
    }
}
