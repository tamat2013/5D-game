using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    [Serializable] public class SaveData { public int Version = 3, Current = 1, At, Stars; public bool Seed; public Vector3 Pos; public List<Land> Lands = new List<Land>(); public List<Universe> Verses = new List<Universe>(); public List<int> Lit = new List<int>();
        public string Id = "", Name = ""; public int Mode; public long Made; public float Played; public bool Done; public Plan Plan = new Plan(); public List<Note> Notes = new List<Note>(); }      // Mode: 0 the endless game, 1 the visitor; Plan: how the world of the visitor is built; Notes: the chronicle
    public enum Power { Flip, Fast, Glide, Spring, Eons, Run }
    /// <summary>What the player could do right here.</summary>
    public enum Act { None, Push, Topple, Pick, Plant, Talk }

    /// <summary>The endless game. Time is the fourth dimension: moving through space moves through time. The fifth is the row of all the worlds that could be:
    /// every deed splits the world in two, and the distance between two worlds is how different they are.</summary>
    public partial class Simulation
    {
        public const float HeightSpeed = 0.08f, FlipTime = Level.Day / 2, WalkSpeed = 3.4f, Closest = 1.6f, Scale = 4.2f;      // extra speed of time for each metre of height; half a day; metres a second along the fifth dimension; the smallest gap; metres for one unit of difference
        /// <summary>All the worlds, in their order along the fifth dimension.</summary>
        public List<Universe> Verses; public Universe Here; public List<Land> Lands; public Land Land; public HashSet<int> Lit; public int Stars; public bool Seed;
        public Snap S; public List<Vector2> Spots = new List<Vector2>();      // the state of the land right now; every place in this land where a seed was planted in some world
        public float Gear = 1, Flow = 1;        // Flow: the last direction and speed of time; a world that is left goes on like that
        public Universe To; public float K, Gap; public bool Pulled;      // on the way to another world: which, how far along (0..1), the whole distance, and whether it is too far
        public readonly List<Part> Boss = new List<Part>(); public int Hits;
        float strafe, stun, safe; Snap from, to;

        /// <summary>What this game was loaded from, and what it is saved to.</summary>
        public readonly SaveData Kept;
        public Simulation(SaveData save = null) : this(save ?? New(), null) { }
        public Simulation(Level level) : this(Visit(null), level) { }
        Simulation(SaveData save, Level level)
        {
            Kept = save; Lands = save.Lands; Verses = save.Verses; Notes = save.Notes; Lit = new HashSet<int>(save.Lit); Stars = save.Stars; Seed = save.Seed; Here = Verse(save.Current);
            foreach (var v in Verses) { v.Edge = Math.Max(v.Edge, v.At); v.Seen = v.At; }
            if (save.Mode == 1) { Level = level ?? Levels.Visit(save.Plan); Pos = lastSafe = Level.Spawn; Shards.UnionWith(Lit); Take(); StartVisitor(); Replay(); } else { Arrive(Lands[save.At]); Take(); Settle(); StartVisitor(); }
            if (save.Pos != Vector3.zero) Pos = save.Pos; if (Level.FourD) { Pos.y = Mathf.Max(Pos.y, FloorAt(Pos.x, Pos.z)); Eject(); } else Place(); Remember();
        }
        /// <summary>A new world for the visitor.</summary>
        public static SaveData Visit(Plan plan) => new SaveData { Mode = 1, Plan = plan ?? new Plan(), Verses = { new Universe { Id = 1 } } };
        public static SaveData New(int seed = 5) => New(new Dna { Seed = seed });
        /// <summary>A new endless world that begins in this land.</summary>
        public static SaveData New(Dna first) => new SaveData { Lands = { new Land { Dna = first } }, Verses = { new Universe { Id = 1, T = 4 * Era.Long + 160 } } };
        public SaveData Save() { Keep(); Kept.Current = Here.Id; Kept.At = Land?.Id ?? 0; Kept.Stars = Stars; Kept.Seed = Seed; Kept.Pos = Pos; Kept.Lit = (Level.FourD ? Shards : Lit).ToList(); Kept.Done |= Won; return Kept; }
        public Universe Verse(int id) => Verses.FirstOrDefault(v => v.Id == id);
        public Snap Look(Universe u, double at) { float t = Era.Wrap(at, out int round); return u.In(Land, round).At(t, Spots); }
        /// <summary>This moment, counted from round 0.</summary>
        public double Now => Era.Sum(Round, T);
        void Keep() { if (To != null) return; Here.T = T; Here.Round = Round; Here.Flow = Flow; }
        void Take() { T = Here.T; Round = Here.Round; }

        // ---------- powers ----------
        /// <summary>How many lights open every power.</summary>
        public static readonly int[] Price = { 0, 0, 1, 2, 4, 6 };
        public bool Has(Power p) => !Level.FourD && Stars >= Price[(int)p];
        public float Cap => Has(Power.Eons) ? 40 : 12;
        /// <summary>How far the player can walk along the fifth dimension before being pulled back.</summary>
        public float Reach => 9 + Stars;
        float Leap => Has(Power.Spring) ? 1.2f : 1;
        float Legs => Has(Power.Run) ? 1.25f + 0.03f * Mathf.Min(10, (Stars - 6) / 2) : 1;
        float Pull => Level.Dna == null ? G : G * Level.Dna.Gravity;

        // ---------- places ----------
        void Arrive(Land land)
        {
            Land = land; Level = Levels.Make(land); Spots.Clear(); Level.Extra.Clear(); foreach (var d in Verses.SelectMany(v => v.Deeds)) if (d.Land == land.Id && d.Kind == DeedKind.Seed) Spot(d.P);
            Shards.Clear(); for (int i = 0; i < Level.Shards.Length; i++) if (Lit.Contains(land.Id * 16 + i)) Shards.Add(i);
            Pos = lastSafe = Level.Spawn; Vel = Vector3.zero; Rate = 0; Grounded = false; floor = null; stun = 0; safe = 1; Hits = 0; Said = null;
        }
        void Place() { if (Water - Level.Ground.At(Pos.x, Pos.z) > Wade && Ice < 0.5f) Pos = Level.Spawn; Pos.y = Mathf.Max(Pos.y, FloorAt(Pos.x, Pos.z)); Eject(); }
        void Spot(Vector2 p) { if (Spots.Contains(p)) return; int i = Spots.Count; Spots.Add(p); Levels.Climb(Level, p, () => i < S.Trees.Length ? S.Trees[i] : 0); }

        /// <summary>Through a pass in the mountains. The south pass goes back to where the player came from, the others lead to new land.</summary>
        void Pass(int side)
        {
            bool back = side == 2 && Land.From >= 0; int left = Land.Side; var next = back ? Lands[Land.From] : Lands.FirstOrDefault(l => l.From == Land.Id && l.Side == side);
            if (next == null) Lands.Add(next = new Land { Id = Lands.Count, From = Land.Id, Side = side, Dna = Levels.Grow(Land.Dna, S, Dice.Mix(Land.Dna.Seed, Lands.Count * 4 + side)) });
            Passed(Here, Here.Seen, Now, next, false); Write(Fact.Pass, next.Id); Arrive(next); int gate = back ? left : 2; var o = Levels.Gate(gate, 93); Pos = lastSafe = Level.Ground.On(o.x, o.y); Level.SpawnYaw = gate == 2 ? 0 : gate == 1 ? -90 : 90; Settle(); Place(); Events.Enqueue(GameEvent.Shift);
        }

        // ---------- the state of the world ----------
        /// <summary>Computes the land again for this moment of this world, or for the point between two worlds.</summary>
        void Settle()
        {
            if (Level.FourD) return;
            S = To == null ? Look(Here, Now) : Snap.Lerp(from, to, K); foreach (var l in Level.Lots) l.Now = Mathf.Clamp01(l.Much(S));
        }
        public float Ice => Level.FourD ? 0 : S.Ice;
        /// <summary>The height of the water at a place: the two arms of the river have levels of their own.</summary>
        public float WaterAt(float x, float z) => Level.FourD ? Level.Water(T) : Mathf.Lerp(x < 0 ? S.WaterW : S.WaterE, History.WaterMid, Mathf.InverseLerp(Levels.Fork0, Levels.Fork1, z));
        /// <summary>What one can stand on: the ground, or the ice on the river.</summary>
        public float FloorAt(float x, float z) { float g = Level.Ground.At(x, z); return Ice > 0.5f ? Mathf.Max(g, WaterAt(x, z)) : g; }
        /// <summary>The time that people and animals follow. On the way between two worlds it stands still, or they would all be a blur.</summary>
        public float Clock => To == null ? T : K < 0.5f ? from.T : to.T;
        public string Place3 => Levels.Names[Land.Dna.Biome];

        // ---------- the fifth dimension ----------
        /// <summary>The distance between two worlds as they are now: the one I am in at my time, any other at its own.</summary>
        public float Between(Universe a, Universe b) => Closest + Scale * Snap.Apart(Look(a, a == Here ? Now : a.At), Look(b, b == Here ? Now : b.At));
        /// <summary>The distance between two histories at one moment.</summary>
        public float Between(Universe a, Universe b, double at) => Scale * Snap.Apart(Look(a, at), Look(b, at));

        /// <summary>The next world on this side, or null. Pruned ones are not there any more.</summary>
        public Universe Beside(int dir) { for (int i = Verses.IndexOf(Here) + dir; i >= 0 && i < Verses.Count; i += dir) if (!Verses[i].Cut) return Verses[i]; return null; }
        void Go(Universe u) { Keep(); from = Look(Here, Now); To = u; K = 0; swing = 0; to = Look(To, To.At); Gap = Closest + Scale * Snap.Apart(from, to); }
        /// <summary>One step along the fifth dimension. Time stands still, and the land goes from what it is here to what it is there.</summary>
        void Cross(float dt, float dir)
        {
            Pulled = false;
            if (To == null) { var next = dir == 0 ? null : Beside((int)Mathf.Sign(dir)); if (next == null) { Pulled = dir != 0; return; } Go(next); }
            float side = Mathf.Sign(Verses.IndexOf(To) - Verses.IndexOf(Here)), v = dir != 0 ? dir * side : K > 0.5f && Gap <= Reach ? 1.6f : -1.6f, most = Mathf.Min(1, Reach / Gap);
            if (through) K += dt / 1.6f; else { K += v * WalkSpeed * dt / Gap; if (K > most) { K = most; Pulled = most < 1; } }
            if (K >= 1)
            {
                int was = Here.Id; Here = To; To = null; Take(); Flow = Here.Flow; Gear = Mathf.Clamp(Mathf.Abs(Flow), 0.25f, Cap); Hits = 0; Events.Enqueue(GameEvent.Reach); Here.Edge = Math.Max(Here.Edge, Now);
                Write(through ? Fact.Door : Fact.Cross, was, Mathf.RoundToInt(Gap)); through = false; Passed(Here, Here.Seen, Now, Land, false); Here.Seen = Now;
            }
            else if (K <= 0) { To = null; Take(); } else { T = Era.Blend(Here.T, To.T, K); Round = K < 0.5f ? Here.Round : To.Round; }
        }
        /// <summary>Real time passes: all the other worlds go on the way they were left.</summary>
        public void Background(float dt) { if (Level.FourD || To != null) return; foreach (var v in Verses) if (v != Here && !v.Cut) { v.At += v.Flow * dt; Far(v, v.At); } }

        // ---------- doors and branches ----------
        /// <summary>A door of time to another world. It stands in front of me for a short while, and whoever walks into it is there.</summary>
        public Universe Door; public Vector3 DoorAt; public float DoorYaw, DoorLeft; public const float DoorTime = 30;
        bool through;
        public bool CanOpen(Universe u) => u != null && u != Here && !u.Cut && To == null && !Won && (Level.FourD || Between(Here, u) <= Reach);
        public bool Open(Universe u)
        {
            if (!CanOpen(u)) return false; Door = u; DoorLeft = DoorTime; float yaw = Mathf.Atan2(ahead.x, ahead.y); DoorAt = Pos + new Vector3(ahead.x, 0, ahead.y) * 2.4f;
            foreach (float turn in new[] { 0, 0.6f, -0.6f, 1.2f, -1.2f, 2, -2, Mathf.PI })
            {
                var p = Pos + new Vector3(Mathf.Sin(yaw + turn), 0, Mathf.Cos(yaw + turn)) * 2.4f; float g = FloorAt(p.x, p.z); if (floor == null && Grounded) p.y = g;
                if (Outside(p.x, p.z) || Mathf.Abs(p.y - Pos.y) > 1 || p.y < g - 0.3f || WaterAt(p.x, p.z) - g > Wade && Ice < 0.5f || Colliding(p + Vector3.up * 0.1f, 0.5f, 2, Near(p))) continue;
                DoorAt = p; yaw += turn; break;
            }
            DoorYaw = yaw * Mathf.Rad2Deg; Events.Enqueue(GameEvent.Open); return true;
        }
        void DoorNow(float dt)
        {
            if (Door == null) return; if ((DoorLeft -= dt) <= 0 || Door.Cut || Door == Here) { Door = null; return; }
            var d = DoorAt - Pos; if (new Vector2(d.x, d.z).magnitude > 0.7f || Mathf.Abs(d.y) > 1.5f) return; var u = Door; Door = null; Events.Enqueue(GameEvent.Door);
            if (!Level.FourD) { through = true; Go(u); return; }
            int was = Here.Id; Keep(); Here = u; Take(); Replay(); Write(Fact.Door, was); Eject();
        }
        /// <summary>A pruned branch is not among the worlds any more. Its past stays in the chronicle, and doing the same thing again makes it grow back.</summary>
        public bool CanPrune(Universe u) => u != null && u != Here && u != To && u.Parent != 0 && !u.Cut;
        public bool Prune(Universe u) { if (!CanPrune(u)) return false; u.Cut = true; if (Door == u) Door = null; Write(Fact.Prune, u.Id); Events.Enqueue(GameEvent.Cut); return true; }

        // ---------- deeds ----------
        /// <summary>A deed splits the world. In the old one it never happened; in the new one everything after it is still open.</summary>
        void Do(Deed d, int side, int how = 0)
        {
            var why = Here.Edge - Now > 6 ? Write(Fact.Back, (int)Era.Wrap(Here.Edge, out int last), last) : null; int was = Here.Id;
            d.Land = Land.Id; d.T = T; d.Round = Round; var list = Here.Deeds.Where(x => x.At <= Now).Append(d).ToList(); Keep();
            if (d.Kind == DeedKind.Seed) { var old = Spots.FindIndex(p => (p - d.P).magnitude < 1); if (old >= 0) d.P = Spots[old]; else Spot(d.P); }
            var twin = Verses.FirstOrDefault(v => v.Deeds.Count == list.Count && !v.Deeds.Where((x, i) => !x.Same(list[i])).Any()); bool born = twin == null;
            if (born)
            {
                twin = new Universe { Id = Verses.Max(v => v.Id) + 1, Parent = Here.Id, Deeds = list, Born = T, BornRound = Round, Flow = Flow, Edge = Now, Seen = Now }; Verses.Insert(Verses.IndexOf(Here) + (side < 0 ? 0 : 1), twin); Events.Enqueue(GameEvent.Fork);
            }
            twin.T = T; twin.Round = Round; twin.Edge = Math.Max(twin.Edge, Now); twin.Cut = false; Here = twin; swing = d.Kind == DeedKind.Stone ? History.Roll + 1 : d.Kind == DeedKind.Pillar ? History.Topple + 1 : 0; Settle();
            if (!born) { Write(Fact.Same, (int)d.Kind, d.Dir); return; }
            var note = Write((Fact)d.Kind, d.Kind == DeedKind.Seed ? list.Count(x => x.Kind == DeedKind.Seed && x.Land == d.Land && x.Round == d.Round) - 1 : d.Dir, how, why); note.P = d.P == Vector2.zero ? Pos : new Vector3(d.P.x, Pos.y, d.P.y); known[Key(note)] = note;
            Write(Fact.Branch, twin.Id, was, note);
        }
        public Vector3 StoneAt => Levels.Boulder(Level, S.Stone);
        /// <summary>What E does here, if anything.</summary>
        public Act Can(out Deed deed)
        {
            deed = null; if (Level.FourD || To != null || !Grounded) return Act.None;
            if (S.Stone == 0) { var d = StoneAt - Pos; if (new Vector2(d.x, d.z).magnitude < Levels.StoneR + 1.8f && Pos.y > 1.2f) { deed = new Deed { Kind = DeedKind.Stone, Dir = d.x < 0 ? -1 : 1 }; return Act.Push; } }
            if (S.FallX == 0 && S.FallZ == 0) { var d = Level.Pillar - new Vector2(Pos.x, Pos.z); if (d.magnitude < 3.2f) { deed = new Deed { Kind = DeedKind.Pillar, Dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? d.x > 0 ? 1 : 3 : d.y > 0 ? 0 : 2 }; return Act.Topple; } }
            if (Listener() != null) return Act.Talk; var here = new Vector2(Pos.x, Pos.z);
            if (!Seed) return (Level.Mother - here).magnitude < 4.5f ? Act.Pick : Act.None;
            float g = Level.Ground.At(Pos.x, Pos.z); if (floor != null || g < -0.2f || Pos.y > g + 0.3f || Ice > 0.5f) return Act.None;
            for (int i = 0; i < Spots.Count; i++) if (S.Trees[i] > 0.1f && (Spots[i] - here).magnitude < 5) return Act.None;
            deed = new Deed { Kind = DeedKind.Seed, P = here }; return Act.Plant;
        }
        public Act Use()
        {
            var act = Can(out var d);
            if (act == Act.Push) Do(d, d.Dir); else if (act == Act.Topple) Do(d, d.Dir == 3 ? -1 : 1); else if (act == Act.Pick) { Seed = true; Write(Fact.Pick); Events.Enqueue(GameEvent.Take); }
            else if (act == Act.Plant) { Seed = false; Do(d, Pos.x < 0 ? -1 : 1); Events.Enqueue(GameEvent.Put); } else if (act == Act.Talk)
            {
                Said = Voice(); Teller = Listener(); Events.Enqueue(GameEvent.Talk); var last = Notes[Notes.Count - 1]; if (last.Kind != Fact.Talk || last.Verse != Here.Id || Math.Abs(last.At - Now) > 60) Write(Fact.Talk);
            }
            return act;
        }

        // ---------- lights ----------
        /// <summary>A light belongs to all the worlds. The one between them can be touched only on the way from one world to another.</summary>
        public bool Solid(ShardDef d) => !d.Between || To != null && Mathf.Min(K, 1 - K) * Gap > 0.7f;
        void Touch5()
        {
            for (int i = 0; i < Level.Shards.Length; i++)
            {
                if (Shards.Contains(i) || !Solid(Level.Shards[i]) || Vector3.Distance(Pos + Vector3.up * 0.7f, ShardAt(i)) > TouchRange || Closed(ShardAt(i))) continue;
                Shards.Add(i); Lit.Add(Land.Id * 16 + i); Star(); Write(Fact.Light, i, Level.Shards[i].Between ? 1 : 0); Events.Enqueue(GameEvent.Shard);
            }
        }
        void Star() { Stars++; if (Array.IndexOf(Price, Stars) >= 0) Events.Enqueue(GameEvent.Power); }

        // ---------- time ----------
        /// <summary>What a push set in motion carries time with it, also when I stand and look.</summary>
        float swing;
        /// <summary>Forward and backward move time, right and left change how fast it runs, height makes it faster.</summary>
        void RunTime(float dt, Vector2 moved, in MoveInput input)
        {
            var right = new Vector2(input.Face.y, -input.Face.x).normalized; float side = Vector2.Dot(Vector2.ClampMagnitude(moved / Speed, 1), right);
            strafe = Mathf.Abs(side) > 0.35f ? strafe + dt : 0;
            if (strafe > 0.35f) Gear *= Mathf.Pow(2, side * dt / 0.9f);
            Gear = Mathf.Clamp(Gear, 0.25f, Cap);
            // Only W (towards where I look) moves time on and only S moves it back; a slope or a push never turns it. Higher up it runs faster.
            float want = Vector2.Dot(input.Dir, input.Face.normalized), went = RateOf(Vector2.ClampMagnitude(moved, RunSpeed), input.Face);
            went = want > 0.1f ? Mathf.Max(0, went) : want < -0.1f ? Mathf.Min(0, went) : 0;
            Rate = went * Gear * (1 + Mathf.Max(0, Pos.y) * HeightSpeed); if (Rate != 0) Flow = Mathf.Sign(Rate) * Gear;
            if (swing > 0) { swing -= dt; if (Mathf.Abs(Rate) < 0.05f) Rate = 1; }
            double before = Now, next = before + Rate * dt; int was = Round;
            if (input.Flip && !Grounded) { next += FlipTime; Events.Enqueue(GameEvent.Flip); }
            T = Era.Wrap(next, out Round); if (Round != was) Events.Enqueue(GameEvent.Round);      // there is no first day and no last one: after the end everything begins again
            Passed(Here, before, Now, Land, true); Far(Here, Now); Here.Edge = Math.Max(Here.Edge, Now);
        }

        // ---------- the giant ----------
        /// <summary>It sleeps under the earth until people come. In a world where it was beaten it is gone, but only from that moment on.</summary>
        public bool BossAlive => !Level.FourD && To == null && S.Giant > 0.5f && T > History.Come && Hits < Level.Boss.Hits;
        void BossNow() { Boss.Clear(); if (BossAlive) Level.Boss.Parts(T, Hits, Boss); }
        void Fight(float dt, bool moving)
        {
            safe -= dt; var d = new Vector2(Pos.x - Level.Boss.P.x, Pos.z - Level.Boss.P.z); if (d.magnitude > 34) Hits = 0; BossNow(); if (!BossAlive || d.magnitude > 30) return;
            foreach (var p in Boss)
            {
                // The hero is a line from the knees to the shoulders.
                var near = new Vector3(Pos.x, Mathf.Clamp(p.P.y, Pos.y + 0.4f, Pos.y + 1.4f), Pos.z); float far = Vector3.Distance(near, p.P);
                bool hit = p.Role == Role.Heart && moving && far < p.R + 0.7f, hurt = p.Role == Role.Hurts && safe <= 0 && far < p.R + 0.3f; if (!hit && !hurt) continue;
                var away = d.normalized; if (away == Vector2.zero) away = Vector2.up;
                Vel = new Vector3(away.x * 11, 7, away.y * 11); stun = 0.4f; safe = 1.3f; Grounded = false;
                if (!hit) { Events.Enqueue(GameEvent.Hurt); return; }
                Hits++; bool down = !BossAlive; Events.Enqueue(down ? GameEvent.BossDown : GameEvent.Hit);
                if (down) { Do(new Deed { Kind = DeedKind.Giant }, 1, Hits); if (Lit.Add(Land.Id * 16 + 15)) Star(); Hits = 0; } BossNow(); return;
            }
        }
    }
}
