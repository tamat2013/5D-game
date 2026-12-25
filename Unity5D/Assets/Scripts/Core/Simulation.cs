using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    public struct Box { public BoxDef Def; public Vector3 P, H; }
    /// <summary>Dir is world (x, z). Face is where the hero looks: it decides which way time runs.</summary>
    public struct MoveInput { public Vector2 Dir, Face; public bool Jump, Hold, Flip, Run, Phase; public float Up, Size, Cross; public int Turn; public bool Fifth; public float Wind; }      // Fifth: walk along the fifth dimension, Cross -1 or 1; Wind: the visitor winds time back (-1) or on (1)
    public enum GameEvent { Jump, Fork, Shift, Splash, Shard, Win, Reach, Phase, Press, Flip, Hit, Hurt, BossDown, Doom, Power, Talk, Take, Put, Round, Door, Cut, Open }

    /// <summary>All game rules, without rendering. The world is a pure function of world time and of the Dna of the universe.</summary>
    public partial class Simulation
    {
        public const float Speed = 6, RunSpeed = 10.2f, JumpSpeed = 8.5f, G = 22, PhaseW = 0.7f, MaxW = 1.4f,
            ReachRange = 2.4f, StepUp = 0.42f, MaxSlope = 1.15f, Wade = 0.4f, TouchRange = 1.4f;
        public static readonly Vector4 Body = new Vector4(0.4f, 0.9f, 0.25f, 0.1f);    // half sizes
        const float Eps = 1e-3f;

        public Level Level { get; private set; }
        public Vector3 Pos, Vel;
        public float T, Rate, Xw, W; public int Round;      // T: world time inside this round
        public bool Grounded, Started, Won;
        public readonly HashSet<int> Shards = new HashSet<int>();
        public readonly Queue<GameEvent> Events = new Queue<GameEvent>();

        readonly List<Box> near = new List<Box>();
        BoxDef floor; Vector3 lastSafe;

        public bool Phased => W > PhaseW;
        public float Hour => To == null ? Level.Hour(T) : Mathf.LerpAngle(Level.Hour(from.T) * 15, Level.Hour(to.T) * 15, K) / 15;
        public float Water => WaterAt(Pos.x, Pos.z);
        public bool PortalOpen => Level.FourD && Shards.Count == Level.Shards.Length;
        /// <summary>The age of this universe right now, as a bit.</summary>
        public int Age => Level.FourD ? Era.All : S.Ruin > 0.5f ? 1 << Era.Ruin : 1 << Era.At(T);
        public Vector3 ShardAt(int i) => Level.Shards[i].At(T);

        // ---------- body ----------
        public float Radius => RadiusAt(Xw) * Size;
        float Step1 => StepUp * Mathf.Max(Size, 0.5f);
        public const float Height = 1.8f;
        // While turning, the slice is for a moment wider than the body: without the limit a wall beside the hero would stop the turn.
        static float RadiusAt(float xw) => Mathf.Min(Math4D.SliceExtent(Body, new Vector4(1, 0, 0, 0), 0, 0), Math4D.SliceExtent(Body, new Vector4(1, 0, 0, 0), xw, 0));

        // ---------- the world as a function of (time, universe) ----------
        public WorldState State() => new WorldState { T = T, Flags = Flags };
        public bool Exists(BoxDef d) => (d.Eras & Age) != 0 && (d.Lot == null || d.Lot.Now > 0.02f) && (d.When == null || d.When(State()));
        public Vector3 Center(BoxDef d) { var p = d.P; if (d.Move != null) p += d.Move(T); if (d.Lot != null) p += d.Lot.Drop; if (d.Live != null) p += d.Live(S); return p; }

        /// <summary>Every box that exists now and is close to p.</summary>
        public List<Box> Near(Vector3 p, float reach = 3)
        {
            near.Clear(); int age = Age;
            foreach (var d in Level.Extra.Count == 0 ? Level.Boxes : Level.Boxes.Concat(Level.Extra))
            {
                if (d.Kind == Kind.Decor || (d.Eras & age) == 0) continue;
                var c = Center(d); var h = d.S / 2;
                if (Mathf.Abs(c.x - p.x) < h.x + reach && Mathf.Abs(c.z - p.z) < h.z + reach && Exists(d)) near.Add(new Box { Def = d, P = c, H = h });
            }
            return near;
        }
        static bool Overlaps(in Box b, Vector3 p, float r, float h) =>
            Mathf.Abs(p.x - b.P.x) < b.H.x + r - Eps && Mathf.Abs(p.z - b.P.z) < b.H.z + r - Eps &&
            p.y < b.P.y + b.H.y - Eps && p.y + h > b.P.y - b.H.y + Eps;

        /// <summary>Outside the w = 0 slice only walls that also extend along W can stop us.</summary>
        bool Blocks(in Box b) => !Phased || b.Def.Kind == Kind.Wall4;
        bool Colliding(Vector3 p, float r, List<Box> boxes) => Colliding(p, r, Tall, boxes);
        bool Colliding(Vector3 p, float r, float tall, List<Box> boxes)
        {
            foreach (var b in boxes) if (Blocks(b) && Overlaps(b, p, r, tall)) return true;
            return false;
        }

        /// <summary>Something appeared around us: step out to the nearest free place.</summary>
        void Eject()
        {
            var boxes = Near(Pos, 8);
            if (!Colliding(Pos, Radius, boxes)) return;
            for (float r = 0.25f; r <= 4; r += 0.25f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8; var p = Pos + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    float g = FloorAt(p.x, p.z);
                    if (g > Pos.y + 1) continue;
                    p.y = Mathf.Max(p.y, g);
                    if (!Colliding(p, Radius, boxes)) { Pos = p; return; }
                }
            Pos = lastSafe; Vel = Vector3.zero;
            if (Colliding(Pos, Radius, Near(Pos))) Pos = Level.Spawn;
        }

        // ---------- simulation ----------
        /// <summary>The time rule: forward runs time forward, backward runs it back, sideways holds it. Faster is faster.</summary>
        public static float RateOf(Vector2 v, Vector2 face)
        {
            float rate = Vector2.Dot(v, face.normalized) * v.magnitude / (Speed * Speed);
            return Mathf.Abs(rate) < 0.02f ? 0 : rate;
        }

        public void Step(float dt, MoveInput input)
        {
            if (Won || dt <= 0) return;
            if (input.Dir != Vector2.zero || input.Jump || input.Phase || input.Wind != 0) Started = true; if (input.Face != Vector2.zero) ahead = input.Face.normalized;
            var boxes = Near(Pos);
            if (Level.FourD) Visit(dt, input, boxes); else if (input.Fifth && input.Cross != 0 || To != null) { Beyond(dt, input); return; }
            Pulled = false;
            if (stun > 0) { stun -= dt; input.Dir = Vector2.zero; input.Jump = false; }

            var want = Vector2.ClampMagnitude(input.Dir, 1) * (Level.FourD ? Speed * Mathf.Pow(Size, 0.45f) : input.Run ? RunSpeed * Legs : Speed * Mathf.Sqrt(Legs));
            var flat = Vector2.MoveTowards(new Vector2(Vel.x, Vel.z), want, (stun > 0 ? 6 : Grounded || Phased ? 70 : 35) * dt);
            Vel.x = flat.x; Vel.z = flat.y;
            bool jumped = false, stood = Grounded;
            if (Phased) Vel.y = Pos.y > Ceiling ? -2 : Mathf.Clamp(input.Up, -1, 1) * Speed * Mathf.Pow(Size, 0.45f);     // above the drawing there is nothing to fall in
            else
            {
                if (input.Jump && Grounded) { Vel.y = JumpSpeed * Leap * Mathf.Sqrt(Size); jumped = true; Events.Enqueue(GameEvent.Jump); }
                Vel.y = Mathf.Max(input.Hold && Has(Power.Glide) ? -2.4f : -30, Vel.y - Pull * dt);
            }

            var before = Pos;
            floor = null; Grounded = false;
            MoveFlat(0, Vel.x * dt, boxes, stood); MoveFlat(2, Vel.z * dt, boxes, stood);
            MoveUp(Vel.y * dt, boxes);
            LandOn(dt, stood && !jumped);

            var moved = new Vector2(Pos.x - before.x, Pos.z - before.z) / dt;
            float oldT = T; var stand = floor == null ? Vector3.zero : Center(floor);
            if (Level.FourD) Wind(dt, input.Wind); else RunTime(dt, moved, input);
            if (T != oldT) Settle();
            if (!Phased)
            {
                if (T != oldT) FollowWorld(stand);
                if (!Level.FourD) { Touch5(); Fight(dt, Mathf.Abs(T - oldT) > 1e-5f); if (Said != null && Listener() != Teller) Said = null; Leave(); } else if (wound == 0) { Touch(); PressPlate(); }
            }

            Sink(); DoorNow(dt);
        }
        /// <summary>On the way between two worlds the body stands still, and the land around it rises, sinks and flows.</summary>
        void Beyond(float dt, MoveInput input)
        {
            var stand = floor == null ? Vector3.zero : Center(floor); var under = floor; Vel = Vector3.zero; Rate = 0; Said = null; Cross(dt, input.Fifth ? input.Cross : 0); Settle();
            if (floor != null && !Exists(floor)) floor = null; FollowWorld(stand); if (under == null && Grounded) Pos.y = FloorAt(Pos.x, Pos.z); if (Pos.y > FloorAt(Pos.x, Pos.z) + 0.3f && floor == null) Grounded = false; Touch5(); BossNow(); Sink();
        }
        /// <summary>Out through a pass in the mountains.</summary>
        void Leave() { if (new Vector2(Pos.x, Pos.z).magnitude > 101) Pass(Pos.z < -60 ? 2 : Pos.x > 0 ? 1 : 3); }
        bool Outside(float x, float z) => new Vector2(x, z).magnitude > Level.Radius && (Level.Pass == null || !Level.Pass(x, z));

        void Sink() { if (Ice < 0.5f && Water - Level.Ground.At(Pos.x, Pos.z) > Wade && Pos.y < Water - Wade) { Pos = lastSafe; Vel = Vector3.zero; Grounded = false; floor = null; Events.Enqueue(GameEvent.Splash); } }
        bool TooSteep(float x, float z) => Ice > 0.5f && WaterAt(x, z) > Level.Ground.At(x, z) ? false : Level.Ground.Slope(x, z).magnitude > MaxSlope;

        void MoveFlat(int axis, float delta, List<Box> boxes, bool stood)
        {
            if (delta == 0) return;
            var from = Pos; Pos[axis] += delta; float r = Radius;
            float g = FloorAt(Pos.x, Pos.z);
            if (Outside(Pos.x, Pos.z) || (g > Pos.y + Eps && TooSteep(Pos.x, Pos.z) && g > FloorAt(from.x, from.z)))
            { Pos = from; Vel[axis] = 0; return; }
            foreach (var b in boxes)
            {
                if (!Blocks(b) || !Overlaps(b, Pos, r, Tall)) continue;
                float top = b.P.y + b.H.y; var up = new Vector3(Pos.x, top, Pos.z);
                if (stood && !Phased && top - Pos.y <= Step1 && !Colliding(up, r, boxes)) { Pos = up; continue; }
                Pos[axis] = b.P[axis] - Mathf.Sign(delta) * (b.H[axis] + r); Vel[axis] = 0;
            }
        }

        void MoveUp(float delta, List<Box> boxes)
        {
            if (delta == 0) return;
            Pos.y += delta;
            foreach (var b in boxes)
            {
                if (!Blocks(b) || !Overlaps(b, Pos, Radius, Tall)) continue;
                if (delta < 0) { Pos.y = b.P.y + b.H.y; Grounded = true; floor = b.Def; }
                else Pos.y = b.P.y - b.H.y - Tall;
                Vel.y = 0;
            }
        }

        void LandOn(float dt, bool stick)
        {
            float g = FloorAt(Pos.x, Pos.z);
            if (Phased) { Pos.y = Mathf.Max(Pos.y, g); return; }
            if (floor != null && Pos.y > g) return;
            if (Pos.y > g + (stick ? 0.35f : 0)) return;
            bool steep = TooSteep(Pos.x, Pos.z);
            if (Pos.y > g && steep) return;
            Pos.y = g; Vel.y = Mathf.Max(Vel.y, 0);
            if (steep)
            {
                var down = -Level.Ground.Slope(Pos.x, Pos.z).normalized * (7 * dt); var p = Pos + new Vector3(down.x, 0, down.y);
                if (!Colliding(p, Radius, Near(Pos))) { p.y = FloorAt(p.x, p.z); Pos = p; }
                return;
            }
            Grounded = true;
            if (g > Level.HighWater + 0.1f) lastSafe = Pos;
        }

        /// <summary>World time moved: things that move carry the hero or push them aside.</summary>
        void FollowWorld(Vector3 stand)
        {
            if (floor != null) { var d = Center(floor) - stand; if (d.y > -50) Pos += d; else { floor = null; Grounded = false; } }
            var boxes = Near(Pos); float r = Radius;
            foreach (var b in boxes)
            {
                if (b.Def.Static || !Overlaps(b, Pos, r, Tall)) continue;
                int axis = 0; float best = float.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    float lo = b.P[i] - b.H[i] - (i == 1 ? Tall : r) - Pos[i], hi = b.P[i] + b.H[i] + (i == 1 ? 0 : r) - Pos[i];
                    if (Mathf.Abs(lo) < Mathf.Abs(best)) { best = lo; axis = i; }
                    if (Mathf.Abs(hi) < Mathf.Abs(best)) { best = hi; axis = i; }
                }
                Pos[axis] += best;
            }
            Pos.y = Mathf.Max(Pos.y, FloorAt(Pos.x, Pos.z));
            Eject();
        }

        void Touch()
        {
            for (int i = 0; i < Level.Shards.Length; i++)
            {
                if (Shards.Contains(i) || (Level.Shards[i].Eras & Age) == 0 || Vector3.Distance(Pos + Vector3.up * (0.39f * Tall), ShardAt(i)) > TouchRange * Mathf.Max(1, Size * 0.8f) || Closed(ShardAt(i))) continue;
                Got(i);
            }
            if (PortalOpen && Vector3.Distance(Pos, Level.Portal) < 1.5f) { Won = true; Write(Fact.Win); Events.Enqueue(GameEvent.Win); }
        }
        /// <summary>A crystal inside a closed box, or on the other side of a wall, cannot be touched.</summary>
        bool Closed(Vector3 p)
        {
            var from = Pos + Vector3.up * (0.39f * Tall);
            foreach (var b in Near(Pos, 5)) for (float k = 0.1f; k <= 1; k += 0.1f) if (Overlaps(b, Vector3.Lerp(from, p, k), 0, 0.01f)) return true;
            return false;
        }
    }
}
