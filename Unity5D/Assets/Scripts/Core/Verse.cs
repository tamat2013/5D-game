using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    [Serializable] public class SaveData { public List<Universe> Verses = new List<Universe>(); public int Current = 1, Stars, Bosses; public Taste Taste = new Taste(); }
    public enum Power { Flip, Fast, Glide, Spring, Eons, Run }

    /// <summary>The endless game: many universes, each with its own clock, a gate that makes new ones, bosses, and powers that open on the way.</summary>
    public partial class Simulation
    {
        public const float Rise = 1.5f, FlipTime = Level.Day / 2, Away = 4;      // seconds per metre of height; half a day; how fast time runs in the other universes
        public List<Universe> Verses; public Universe Here; public Taste Taste; public int Stars, Bosses;
        public float Gear = 1, Flow = 1;        // Flow: the last direction and speed of time; a universe that is left goes on like that
        public Offer Offer; public readonly List<Part> Boss = new List<Part>();
        float strafe, stun, safe; int flip = 1, offered = -1;

        public Simulation(SaveData save = null)
        {
            save ??= new SaveData { Verses = { Story.First() } };
            Verses = save.Verses; Taste = save.Taste; Stars = save.Stars; Bosses = save.Bosses; Open(Verse(save.Current)); StartVisitor();
        }
        public SaveData Save() { Keep(); return new SaveData { Verses = Verses, Current = Here.Id, Stars = Stars, Bosses = Bosses, Taste = Taste }; }
        public Universe Verse(int id) => Verses.First(v => v.Id == id);

        // ---------- powers ----------
        /// <summary>How many crystals open every power; the power of ages comes from the first boss.</summary>
        public static readonly int[] Price = { 1, 4, 7, 10, -1, 14 };
        public bool Has(Power p) => !Level.FourD && (Price[(int)p] < 0 ? Bosses > 0 : Stars >= Price[(int)p]);
        public float Cap => Has(Power.Eons) ? 32 : Has(Power.Fast) ? 8 : 2;
        float Leap => Has(Power.Spring) ? 1.2f : 1;
        float Legs => Has(Power.Run) ? 1.25f + 0.03f * Mathf.Min(10, (Stars - 14) / 6) : 1;
        float Pull => Level.Dna == null ? G : G * Level.Dna.Gravity;

        // ---------- moving between universes ----------
        void Keep() { Here.T = T; Here.Pos = Pos; Here.Flow = Flow; Here.Left = T; Here.Seen = true; }
        void Open(Universe u)
        {
            Here = u; Level = u.Made ??= Levels.Make(u); T = Mathf.Clamp(u.T, 0, u.Last); Shards.Clear(); Shards.UnionWith(u.Found);
            Pos = u.Pos == Vector3.zero ? Level.Spawn : u.Pos; Vel = Vector3.zero; Rate = 0; Grounded = false; floor = null; lastSafe = Level.Spawn; offered = -1; Offer = null; stun = 0; safe = 1; flip = 1;
            float g = Level.Ground.At(Pos.x, Pos.z); if (Pos.y < g || Water - g > Wade) Pos = Level.Spawn; Eject(); BossNow();
        }
        /// <summary>Step into another universe. The one that is left goes on, the way it was left.</summary>
        public bool Enter(int id)
        {
            var to = Verses.FirstOrDefault(v => v.Id == id); if (to == null || to == Here || Won) return false;
            Keep(); foreach (var v in Verses) if (v != to) v.Made = null;      // a world is built again from its Dna when it is needed
            Open(to); to.Seen = true; Events.Enqueue(GameEvent.Shift); return true;
        }
        /// <summary>Real time passes: all the other universes go on.</summary>
        public void Background(float dt) { if (Verses != null) foreach (var v in Verses) if (v != Here) v.T = Mathf.Clamp(v.T + v.Flow * Away * dt, 0, v.Last); }

        // ---------- the gate ----------
        public bool AtGate => Verses != null && PortalOpen && new Vector2(Pos.x - Level.Portal.x, Pos.z - Level.Portal.z).magnitude < 3.2f && Pos.y < 3;
        void Gate() { if (offered == Here.Forks) return; offered = Here.Forks; Offer = Story.Ask(Here, Taste); }
        /// <summary>The chosen answer, and only it, makes a new universe, and the hero goes there. Nothing else ever makes a universe.</summary>
        public bool Choose(int option)
        {
            if (!AtGate) return false; Gate(); if (option < 0 || option >= Offer.Wishes.Length) return false;
            var offer = Offer; int id = Verses.Max(v => v.Id) + 1;
            Keep(); Verses.Add(Story.Child(Here, offer, option, id));
            Story.Learn(Taste, Here.Dna, offer, option); Here.Forks++;
            if (offer.Wishes[option].Destroy && !Here.Ruined) { Here.End = T; Here.Flow = 1; }
            bool doom = offer.Wishes[option].Destroy; Pos = Level.Spawn; float flow = Here.Flow; Enter(id); Verse(Here.Parent).Flow = flow;
            Events.Enqueue(doom ? GameEvent.Doom : GameEvent.Fork); return true;
        }

        // ---------- time ----------
        /// <summary>Forward and backward move time, right and left change how fast it runs, up and down push it a little.</summary>
        void RunTime(float dt, Vector2 moved, float climbed, in MoveInput input)
        {
            var right = new Vector2(input.Face.y, -input.Face.x).normalized; float side = Vector2.Dot(Vector2.ClampMagnitude(moved / Speed, 1), right);
            strafe = Mathf.Abs(side) > 0.35f ? strafe + dt : 0;
            if (strafe > 0.35f) Gear *= Mathf.Pow(2, side * dt / 0.9f);
            Gear = Mathf.Clamp(Gear, 0.25f, Cap);
            Rate = RateOf(Vector2.ClampMagnitude(moved, RunSpeed), input.Face) * Gear; if (Rate != 0) { Flow = Mathf.Sign(Rate) * Gear; if (Rate > 0) Taste.Forward += dt; else Taste.Back += dt; }
            float to = T + Rate * dt + climbed * Rise;
            if (input.Flip && Has(Power.Flip) && !Grounded) { if (T + flip * FlipTime < 0 || T + flip * FlipTime > Here.Last) flip = -flip; to += flip * FlipTime; flip = -flip; Events.Enqueue(GameEvent.Flip); }
            if (to < 0 || to > Here.Last) Rate = 0; T = Mathf.Clamp(to, 0, Here.Last);
        }

        // ---------- the boss ----------
        public bool BossAlive => Level.Boss != null && Here.Hits < Level.Boss.Hits;
        void BossNow() { Boss.Clear(); if (Level.Boss != null) Level.Boss.Parts(T, Here.Hits, Boss); }
        void Fight(float dt, bool moving)
        {
            safe -= dt; BossNow(); if (!BossAlive) return;
            foreach (var p in Boss)
            {
                // The hero is a line from the knees to the shoulders.
                var near = new Vector3(Pos.x, Mathf.Clamp(p.P.y, Pos.y + 0.4f, Pos.y + 1.4f), Pos.z); float d = Vector3.Distance(near, p.P);
                bool hit = p.Role == Role.Heart && moving && d < p.R + 0.7f, hurt = p.Role == Role.Hurts && safe <= 0 && d < p.R + 0.3f; if (!hit && !hurt) continue;
                var from = new Vector2(Pos.x - Level.Boss.P.x, Pos.z - Level.Boss.P.z).normalized; if (from == Vector2.zero) from = Vector2.up;
                Vel = new Vector3(from.x * 11, 7, from.y * 11); stun = 0.4f; safe = 1.3f; Grounded = false;
                if (hit) { Here.Hits++; Events.Enqueue(BossAlive ? GameEvent.Hit : GameEvent.BossDown); if (!BossAlive) { Bosses++; Gear = Mathf.Min(Gear, Cap); } BossNow(); } else Events.Enqueue(GameEvent.Hurt);
                return;
            }
        }
    }
}
