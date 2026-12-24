using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>Recording of one visit to a timeline: position as a function of world time.</summary>
    public class Track
    {
        const float Bin = 0.05f;
        readonly Dictionary<int, Vector3> bins;
        int start, end;

        public Track(float t, Vector3 p) { bins = new Dictionary<int, Vector3>(); start = end = Idx(t); bins[start] = p; }
        public Track(Track o) { bins = new Dictionary<int, Vector3>(o.bins); start = o.start; end = o.end; }
        static int Idx(float t) => Mathf.FloorToInt(t / Bin);
        public int Length => end - start;
        public Vector3 Last => bins[end];

        public void Put(float t, Vector3 p)
        {
            int b = Idx(t);
            for (int i = end + 1; i < b; i++) bins[i] = bins[end];
            for (int i = b + 1; i < start; i++) bins[i] = bins[start];
            bins[b] = p; start = Math.Min(start, b); end = Math.Max(end, b);
        }
        public bool TryAt(float t, out Vector3 p)
        {
            int b = Idx(t); p = default;
            if (b < start) return false;
            p = b >= end ? bins[end] : Vector3.Lerp(bins[b], bins[b + 1], t / Bin - b);
            return true;
        }
    }

    public struct Decision { public int Option; public float T; }

    public class Timeline
    {
        public int Id; public int Parent; public float ForkT;      // Parent 0 = root
        public Dictionary<string, Decision> Choices = new Dictionary<string, Decision>();
        public List<Track> Echoes = new List<Track>();
        public string Key => string.Join(",", Choices.OrderBy(c => c.Key).Select(c => c.Key + c.Value.Option));
    }

    public struct Box { public BoxDef Def; public Vector3 P, H; public bool On; }
    public struct MoveInput { public Vector2 Dir; public bool Jump, Phase; public float RotX, RotY; }   // Dir is world (x, z)
    public enum GameEvent { Jump, Fork, Shift, Rewind, Death, Shard, Win, Ejected, Reach }

    /// <summary>All game rules, without rendering: 3D space, time, timelines and the 4D body.</summary>
    public class Simulation
    {
        public const float Speed = 6, JumpSpeed = 8.5f, G = 22, PhaseW = 0.7f, MaxW = 1.4f, MaxEnergy = 1.2f, ReachRange = 3.6f, ReachCost = 0.4f;
        public const int MaxTimelines = 24, MaxEchoes = 4;
        public static readonly Vector4 Body = new Vector4(0.4f, 0.9f, 0.25f, 0.1f);    // half sizes
        const float Eps = 1e-3f;

        public readonly Level Level;
        public Vector3 Pos, Vel;
        public float T, Rate, Xw, Yw, W, Energy;
        public TimeLaw Law;
        public bool Grounded, Started, Won;
        public int Deaths;
        public readonly HashSet<int> Shards = new HashSet<int>();
        public readonly List<Timeline> Timelines = new List<Timeline>();
        public Timeline Current;
        public readonly Queue<GameEvent> Events = new Queue<GameEvent>();

        readonly HashSet<string> plates = new HashSet<string>();
        BoxDef ground; Vector3 lastSafe; Track track; bool exhausted, crushed; int nextId = 1;

        public Simulation(Level level)
        {
            Level = level; Pos = lastSafe = level.Spawn; Law = level.Law; Energy = MaxEnergy;
            Current = Add(new Timeline());
            track = new Track(0, Pos);
            UpdatePlates();
        }

        public bool Can(Ability a) => (Level.Abilities & a) != 0;
        public bool Phased => W > PhaseW;
        public bool PlateDown(string id) => plates.Contains(id);

        // ---------- body ----------
        public float Radius => RadiusAt(Xw, Yw);
        public float Height => HeightAt(Xw, Yw);
        static float RadiusAt(float xw, float yw) => Math4D.SliceExtent(Body, new Vector4(1, 0, 0, 0), xw, yw);
        static float HeightAt(float xw, float yw) => 2 * Math4D.SliceExtent(Body, new Vector4(0, 1, 0, 0), xw, yw);

        // ---------- world as a function of (time, timeline) ----------
        public WorldState State(Timeline tl, float t) => new WorldState {
            T = t, Choice = id => tl.Choices.TryGetValue(id, out var d) ? d.Option : -1, Plate = plates.Contains };
        public WorldState State() => State(Current, T);

        public static Box BoxAt(BoxDef d, WorldState s) => new Box {
            Def = d, P = d.P + (d.Move != null ? d.Move(s.T) : Vector3.zero), H = d.S / 2, On = d.When == null || d.When(s) };
        public List<Box> Boxes() { var s = State(); return Level.Boxes.Select(d => BoxAt(d, s)).ToList(); }

        void UpdatePlates()
        {
            plates.Clear();
            foreach (var pl in Level.Plates)
                if ((!Phased && OnPlate(pl, Pos)) || Current.Echoes.Any(e => e.TryAt(T, out var p) && OnPlate(pl, p))) plates.Add(pl.Id);
        }
        static bool OnPlate(PlateDef pl, Vector3 b) => Mathf.Abs(b.x - pl.P.x) < 1.2f && Mathf.Abs(b.z - pl.P.z) < 1.2f && Mathf.Abs(b.y - pl.P.y) < 0.6f;

        static bool Overlaps(in Box b, Vector3 p, float r, float h) => b.On &&
            Mathf.Abs(p.x - b.P.x) < b.H.x + r - Eps && Mathf.Abs(p.z - b.P.z) < b.H.z + r - Eps &&
            p.y < b.P.y + b.H.y - Eps && p.y + h > b.P.y - b.H.y + Eps;

        /// <summary>Outside the w = 0 slice only walls that also extend along W can stop us.</summary>
        bool Blocks(in Box b) => b.On && b.Def.Kind != Kind.Laser && (!Phased || b.Def.Kind == Kind.Wall4);
        bool Colliding(Vector3 p, float r, float h, List<Box> boxes)
        {
            foreach (var b in boxes) if (Blocks(b) && Overlaps(b, p, r, h)) return true;
            return false;
        }
        bool Colliding(Vector3 p) => Colliding(p, Radius, Height, Boxes());

        // ---------- fifth dimension ----------
        Timeline Add(Timeline tl)
        {
            tl.Id = nextId++; Timelines.Add(tl);
            if (Timelines.Count > MaxTimelines)
            {
                var old = Timelines.Where(x => x != Current && x != tl).ToList();
                var drop = old.FirstOrDefault(x => Timelines.Any(y => y != x && y.Key == x.Key)) ?? old[0];
                Timelines.Remove(drop);
                foreach (var x in Timelines) if (x.Parent == drop.Id) x.Parent = drop.Parent;
            }
            return tl;
        }

        List<Track> WithEcho(List<Track> echoes)
        {
            bool Holds(Track tr) => Level.Plates.Any(pl => OnPlate(pl, tr.Last));
            var list = new List<Track>(echoes);
            if (track.Length > 5 || Holds(track)) list.Add(new Track(track));
            while (list.Count > MaxEchoes) list.RemoveAt(Math.Max(0, list.FindIndex(e => !Holds(e))));
            return list;
        }

        public NodeDef NearNode() => Phased ? null : Level.Nodes.FirstOrDefault(n =>
            new Vector2(Pos.x - n.P.x, Pos.z - n.P.z).magnitude < 2.5f && Mathf.Abs(Pos.y - n.P.y) < 2);

        /// <summary>Many worlds: the choice is made here, and every other option happens in its own new timeline.</summary>
        public bool Choose(int option)
        {
            var node = NearNode();
            if (node == null || Won || Current.Choices.ContainsKey(node.Id) || option < 0 || option >= node.Options.Length) return false;
            var here = Current; var echoes = WithEcho(here.Echoes);
            for (int i = 0; i < node.Options.Length; i++)
            {
                if (i == option) continue;
                var choices = new Dictionary<string, Decision>(here.Choices) { [node.Id] = new Decision { Option = i, T = T } };
                Add(new Timeline { Parent = here.Id, ForkT = T, Choices = choices, Echoes = new List<Track>(echoes) });
            }
            here.Choices[node.Id] = new Decision { Option = option, T = T };
            AfterJump(); Events.Enqueue(GameEvent.Fork);
            return true;
        }

        /// <summary>Move along the fifth dimension: same place, same time, another timeline.</summary>
        public bool ShiftTo(Timeline target)
        {
            if (target == null || target == Current || Won || !Can(Ability.Shift)) return false;
            Current.Echoes = WithEcho(Current.Echoes);
            Current = target; track = new Track(T, Pos);
            AfterJump(); Events.Enqueue(GameEvent.Shift);
            return true;
        }
        public bool Cycle() => ShiftTo(Timelines[(Timelines.IndexOf(Current) + 1) % Timelines.Count]);

        /// <summary>Back to t = 0 in a NEW timeline, where the earlier you still walks around as an echo.</summary>
        public bool Rewind()
        {
            if (!Can(Ability.Rewind) || Won) return false;
            var tl = new Timeline { Parent = Current.Id, Echoes = WithEcho(Current.Echoes) };
            Current = Add(tl); T = 0; track = new Track(0, Pos);
            AfterJump(); Events.Enqueue(GameEvent.Rewind);
            return true;
        }

        /// <summary>The nearest shard a 4D arm can take: ordinary walls have no thickness along W, Wall4 does.</summary>
        public int ReachTarget()
        {
            if (!Can(Ability.Reach) || Won || Energy < ReachCost) return -1;
            int best = -1; float near = ReachRange;
            for (int i = 0; i < Level.Shards.Length; i++)
            {
                float d = Vector3.Distance(Pos, Level.Shards[i]);
                if (Shards.Contains(i) || d >= near || BehindWall4(Level.Shards[i])) continue;
                near = d; best = i;
            }
            return best;
        }
        bool BehindWall4(Vector3 to)
        {
            var solid = Boxes().Where(b => b.Def.Kind == Kind.Wall4).ToList();
            for (float k = 0; k <= 1; k += 0.05f)
                foreach (var b in solid) if (Overlaps(b, Vector3.Lerp(Pos, to, k) + Vector3.up * 0.5f, 0.05f, 0.1f)) return true;
            return false;
        }
        public bool Reach()
        {
            int i = ReachTarget(); if (i < 0) return false;
            Energy -= ReachCost; Started = true; Shards.Add(i); Events.Enqueue(GameEvent.Reach);
            return true;
        }

        void AfterJump() { ground = null; UpdatePlates(); if (Colliding(Pos)) Eject(); }

        void Eject()
        {
            for (float dy = 0.25f; dy <= 3; dy += 0.25f)
                if (!Colliding(Pos + Vector3.up * dy)) { Pos += Vector3.up * dy; return; }
            Pos = Colliding(lastSafe) ? Level.Spawn : lastSafe;
            Vel = Vector3.zero;
        }

        void Die()
        {
            Deaths++; Pos = lastSafe = Level.Spawn; Vel = Vector3.zero;
            Xw = Yw = W = T = Rate = 0; Energy = MaxEnergy; exhausted = Started = false;
            track = new Track(0, Pos); ground = null;
            UpdatePlates(); Events.Enqueue(GameEvent.Death);
        }

        // ---------- simulation ----------
        /// <summary>Time laws: how fast world time runs, given the hero's real velocity in space.</summary>
        public static float RateOf(TimeLaw law, Vector3 v)
        {
            switch (law)
            {
                case TimeLaw.Axis: return Mathf.Clamp(v.x / Speed, -1, 1);
                case TimeLaw.Relativity:
                    float beta = Mathf.Min(0.95f, 0.95f * new Vector2(v.x, v.z).magnitude / Speed);
                    return Mathf.Sqrt(1 - beta * beta);
                default: return Mathf.Min(1, v.magnitude / Speed);
            }
        }

        public void Step(float dt, MoveInput input)
        {
            if (Won || dt <= 0) return;
            if (input.Dir != Vector2.zero || input.Jump || input.Phase) Started = true;
            RotateBody(dt, input);
            UpdatePhase(dt, input);

            var dir = Vector2.ClampMagnitude(input.Dir, 1) * (Speed * (Phased ? 0.75f : 1));
            Vel.x = dir.x; Vel.z = dir.y;
            if (Phased) Vel.y = 0;                       // no 3D world around us: nothing to fall in
            else
            {
                if (input.Jump && Grounded) { Vel.y = JumpSpeed; Events.Enqueue(GameEvent.Jump); }
                Vel.y = Mathf.Max(-30, Vel.y - (Level.Gravity != null ? Level.Gravity(State()) : G) * dt);
            }

            var before = Pos; var boxes = Boxes();
            ground = null; Grounded = false;
            MoveAxis(0, Vel.x * dt, boxes); MoveAxis(2, Vel.z * dt, boxes); MoveAxis(1, Vel.y * dt, boxes);

            Rate = Phased || !Started ? 0 : RateOf(Law, Denoise((Pos - before) / dt));
            float oldT = T;
            T = Mathf.Max(0, T + Rate * dt);
            UpdatePlates();
            if (!Phased) ApplyWorldMotion(oldT);
            if (crushed) { crushed = false; Die(); return; }

            if (Grounded && !Phased) lastSafe = Pos;
            track.Put(T, Pos);
            if (Pos.y < -4) { Die(); return; }
            if (!Phased) Touch();
        }

        // Float rounding must not make time creep while standing still.
        static Vector3 Denoise(Vector3 v) => v.magnitude < 0.02f ? Vector3.zero : v;

        void RotateBody(float dt, MoveInput input)
        {
            if (!Can(Ability.Rotate)) return;
            float nx = Mathf.Clamp(Xw + input.RotX * 2.4f * dt, 0, Mathf.PI / 2), ny = Mathf.Clamp(Yw + input.RotY * 2.4f * dt, 0, Mathf.PI / 2);
            if (nx == Xw && ny == Yw) return;
            // A narrow gap can stop the body from turning back to its wide shape.
            if (!Colliding(Pos, RadiusAt(nx, ny), HeightAt(nx, ny), Boxes()) || Colliding(Pos)) { Xw = nx; Yw = ny; }
        }

        void UpdatePhase(float dt, MoveInput input)
        {
            if (input.Phase && Can(Ability.Phase) && Energy > 0 && !exhausted) W = Mathf.Min(MaxW, W + 6 * dt);
            else if (W > 0)
            {
                float next = Mathf.Max(0, W - 6 * dt);
                bool inside = Phased && next <= PhaseW && Boxes().Any(b => b.Def.Kind != Kind.Laser && Overlaps(b, Pos, Radius, Height));
                if (!inside) W = next;
                else if (Energy <= 0) { W = 0; Eject(); Events.Enqueue(GameEvent.Ejected); }
            }
            if (Phased)
            {
                Energy = Mathf.Max(0, Energy - dt);
                if (Energy == 0) exhausted = true;
            }
            else if (Grounded)
            {
                Energy = Mathf.Min(MaxEnergy, Energy + dt * 0.6f);
                if (Energy > MaxEnergy * 0.5f && !input.Phase) exhausted = false;
            }
        }

        void MoveAxis(int axis, float delta, List<Box> boxes)
        {
            if (delta == 0) return;
            float r = Radius, h = Height;
            var from = Pos; Pos[axis] += delta;
            if (axis != 1)
            {
                // The hedge around the course: solid at every height and in every W.
                var edge = Pos; edge[axis] += Mathf.Sign(delta) * r;
                if (Level.IsLand(edge.x, edge.z) && !Level.IsLand(from.x, from.z)) Pos = from;
            }
            foreach (var b in boxes)
            {
                if (!Blocks(b) || !Overlaps(b, Pos, r, h)) continue;
                if (axis != 1) { Pos[axis] = b.P[axis] - Mathf.Sign(delta) * (b.H[axis] + r); continue; }
                if (delta < 0) { Pos.y = b.P.y + b.H.y; Grounded = true; ground = b.Def; }
                else Pos.y = b.P.y - b.H.y - h;
                Vel.y = 0;
            }
        }

        void ApplyWorldMotion(float oldT)
        {
            if (ground?.Move != null) Pos += ground.Move(T) - ground.Move(oldT);
            var boxes = Boxes(); float r = Radius, h = Height;
            foreach (var b in boxes)
            {
                if (!Blocks(b) || !Overlaps(b, Pos, r, h)) continue;
                int axis = 0; float best = float.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    float lo = b.P[i] - b.H[i] - (i == 1 ? h : r) - Pos[i], hi = b.P[i] + b.H[i] + (i == 1 ? 0 : r) - Pos[i];
                    if (Mathf.Abs(lo) < Mathf.Abs(best)) { best = lo; axis = i; }
                    if (Mathf.Abs(hi) < Mathf.Abs(best)) { best = hi; axis = i; }
                }
                Pos[axis] += best;
            }
            crushed = Colliding(Pos, r, h, boxes);
        }

        void Touch()
        {
            foreach (var b in Boxes()) if (b.Def.Kind == Kind.Laser && Overlaps(b, Pos, Radius, Height)) { Die(); return; }
            for (int i = 0; i < Level.Shards.Length; i++)
                if (Vector3.Distance(Pos, Level.Shards[i]) < 1.3f && Shards.Add(i)) Events.Enqueue(GameEvent.Shard);
            if (Shards.Count == Level.Shards.Length && Vector3.Distance(Pos, Level.Portal) < 1.3f) { Won = true; Events.Enqueue(GameEvent.Win); }
        }
    }
}
