using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    public enum Aim { None, Person, Item, Laid, Touch, Put }
    /// <summary>A place and a moment that two universes share: there one of them split from the other.</summary>
    public struct Seam { public Universe To; public float T; public Vector2 P; }

    /// <summary>What the hero does with others: talks, takes and leaves things, decides, and steps into the universe where it was decided otherwise.</summary>
    public partial class Simulation
    {
        public const float TalkRange = 2.6f, ItemRange = 1.6f, SeamRange = 2, SeamTime = 16;
        public Thing Holding; public Person Talk; public string Line; public int Asked;
        public readonly List<Person> People = new List<Person>();

        /// <summary>The people of this universe; and if a universe that was born here misses someone, that one is here too.</summary>
        void Gather(Universe u)
        {
            People.Clear(); People.AddRange(Level.Knot.People); var twin = Verses.FirstOrDefault(v => v.Parent == u.Id && v.Knot == (int)KnotKind.Twin);
            var other = twin == null ? null : Knots.Other(twin, Level.Ground); if (other != null) People.Add(other);
        }
        public bool Lives(Person p) => ((p.Beast < 0 ? p.Eras : Level.Beasts[p.Beast].Eras) & Age) != 0;
        public Vector3 Where(Person p) { if (p.Beast < 0) return p.P; var c = Level.Beasts[p.Beast].At(T); return Level.Ground.On(c.x, c.y); }
        bool Hears(Person p, float range) => Lives(p) && Vector3.Distance(Where(p), Pos) < range + p.Size * 0.3f;
        /// <summary>Nobody walks through people.</summary>
        void Aside()
        {
            foreach (var p in People)
            {
                var d = new Vector2(Pos.x - p.P.x, Pos.z - p.P.z); float r = 0.75f; if (!Lives(p) || d.magnitude >= r || Mathf.Abs(Pos.y - p.P.y) > 1.7f) continue;
                if (d == Vector2.zero) d = Vector2.up; d = d.normalized * r; Pos.x = p.P.x + d.x; Pos.z = p.P.z + d.y; Pos.y = Mathf.Max(Pos.y, Level.Ground.At(Pos.x, Pos.z));
            }
        }

        // ---------- things ----------
        /// <summary>A thing is gone from the moment it was taken, and before that moment it still lies there.</summary>
        public bool ItemHere(int i)
        {
            var s = Level.Shards[i]; if ((s.Eras & Age) == 0) return false; float took = Here.Took[i]; if (took < 0 || T < took) return true;
            // Taken in its very first moments: there is no earlier time to go back to, so another one comes the next day.
            int e = 0; while (e < Era.After && (s.Eras & 1 << e) == 0) e++; return took - e * Era.Long < 30 && T > took + Level.Day;
        }
        public static int Ages(Laid l, float t) => t < l.T ? -1 : Era.At(t) - Era.At(l.T);
        public Thing Now(Laid l) => T < l.T ? Thing.None : Things.Aged(l.What, Ages(l, T));
        /// <summary>Something that was left in the ground close to the square has grown by now.</summary>
        public bool Planted(Thing what, float r) => Here.Laid.Any(l => l.What == what && Ages(l, T) >= 1 && new Vector2(l.P.x, l.P.z).magnitude < r);
        void Take(Thing t) { if (Holding != Thing.None) Put(); Holding = t; Events.Enqueue(GameEvent.Take); }
        void Put() { Here.Laid.Add(new Laid { What = Holding, P = Pos, T = T }); if (Here.Laid.Count > 24) Here.Laid.RemoveAt(0); Holding = Thing.None; }

        // ---------- where universes touch ----------
        public IEnumerable<Seam> Seams()
        {
            var up = Verses.FirstOrDefault(v => v.Id == Here.Parent); if (up != null) yield return new Seam { To = up, T = Here.Born, P = Here.Door };
            foreach (var v in Verses) if (v.Parent == Here.Id) yield return new Seam { To = v, T = v.Born, P = v.Door };
        }

        // ---------- one key ----------
        /// <summary>What the key would do now, and with what.</summary>
        public Aim Reach(out Person person, out int index, out Universe to)
        {
            person = null; index = -1; to = null; if (Verses == null) return Aim.None; float best = float.MaxValue;
            foreach (var p in People) { float d = Vector3.Distance(Where(p), Pos); if (d < best && Hears(p, TalkRange)) { best = d; person = p; } }
            float seam = float.MaxValue; foreach (var s in Seams()) { float d = new Vector2(Pos.x - s.P.x, Pos.z - s.P.y).magnitude, dt = Mathf.Abs(T - s.T); if (d < SeamRange && dt < SeamTime && d + dt * 0.1f < seam) { seam = d + dt * 0.1f; to = s.To; } }
            if (to != null && (person == null || new Vector2(Pos.x - Where(person).x, Pos.z - Where(person).z).magnitude > seam)) { person = null; return Aim.Touch; }
            to = null; if (person != null) return Aim.Person;
            var chest = Pos + Vector3.up * 0.7f;
            for (int i = 0; i < Level.Shards.Length; i++) if (ItemHere(i) && Vector3.Distance(chest, ShardAt(i)) < ItemRange && !Closed(ShardAt(i))) { index = i; return Aim.Item; }
            float near = 2; for (int i = 0; i < Here.Laid.Count; i++) { float d = Vector3.Distance(Here.Laid[i].P, Pos); if (Now(Here.Laid[i]) != Thing.None && d < near) { near = d; index = i; } }
            if (index >= 0) return Aim.Laid;
            if (Level.Dna.Folk != Dna.Nobody)
            {
                string folk = Levels.Folk(Level.Dna); int walker = -1; best = TalkRange;
                for (int i = 0; i < Level.Beasts.Length; i++) { var b = Level.Beasts[i]; if (b.Model != folk || b.Fly > 0 || (b.Eras & Age) == 0) continue; var c = b.At(T); float d = Vector2.Distance(c, new Vector2(Pos.x, Pos.z)); if (d < best) { best = d; walker = i; } }
                if (walker >= 0) { person = Knots.Walker(Level, walker, Era.At(T, Here.End)); return Aim.Person; }
            }
            return Holding != Thing.None && Grounded ? Aim.Put : Aim.None;
        }
        /// <summary>The one key of the regular game: talk, take, step over, or leave what the hand holds.</summary>
        public Aim Use()
        {
            if (Verses == null) return Aim.None; if (Talk != null) { Talk = null; return Aim.None; }
            var act = Reach(out var person, out int i, out var to);
            switch (act)
            {
                case Aim.Person: Talk = person; Say(person.Say(this)); Events.Enqueue(GameEvent.Talk); break;
                case Aim.Item: Take(Level.Shards[i].Thing); Here.Took[i] = T; break;
                case Aim.Laid: { var l = Here.Laid[i]; var t = Now(l); if (!Things.Lives(l.What, Ages(l, T))) Here.Laid.RemoveAt(i); Take(t); break; }
                case Aim.Touch: Keep(); to.Pos = Pos; Enter(to.Id); break;
                case Aim.Put: Put(); Events.Enqueue(GameEvent.Put); break;
            }
            return act;
        }

        // ---------- talk ----------
        void Say(string text)
        {
            Line = Talk.Speak(text); string note = $"{Talk.Name}, {Era.Names[Era.At(T, Here.End)]}: {Line}"; Here.Heard.Remove(note); Here.Heard.Add(note); if (Here.Heard.Count > 14) Here.Heard.RemoveAt(0);
        }
        /// <summary>What can be said now. Giving a thing is there only while the hand holds it.</summary>
        public List<Reply> Replies() => Talk == null ? new List<Reply>() : Talk.Replies.Where(r => (r.Needs == Thing.None || r.Needs == Holding) && (r.When == null || r.When(this))).ToList();
        /// <summary>This was already decided here once, and the universe that came out of it goes on.</summary>
        public Universe Decided(End e) => e == null ? null : Verses.FirstOrDefault(v => v.Parent == Here.Id && v.Option == e.Id);
        public bool Answer(int option)
        {
            var all = Replies(); if (option < 0 || option >= all.Count) return false; var r = all[option];
            if (r.End != null) return Decide(Talk, r);
            Say(r.Answer(this)); if (r.Gives != Thing.None) Take(r.Gives); else Events.Enqueue(GameEvent.Talk); return true;
        }

        /// <summary>A decision, and only a decision, makes a new universe. Here it was not made; there it was, and the hero goes with it.</summary>
        bool Decide(Person by, Reply r)
        {
            var e = r.End; var old = Decided(e); if (old != null) { Say($"את זה כבר החלטנו פעם, ומאז יש עולם כזה: {old.Name}. כאן זה עדיין פתוח."); Events.Enqueue(GameEvent.Talk); return false; }
            var wish = Story.Pick(Here, e, Taste); var others = Level.Knot.Ends.Where(x => x != e).Select(x => Story.Pick(Here, x, Taste)).ToList(); int id = Verses.Max(v => v.Id) + 1;
            var recent = new List<int>(); for (var a = Here; a != null && recent.Count < 4; a = Verses.FirstOrDefault(v => v.Id == a.Parent)) recent.Add(a.Knot);
            Keep(); var child = Story.Child(Here, e, wish, id, Taste, recent); Story.Learn(Taste, Here.Dna, wish, others);
            // The two universes touch behind the one who heard the answer; if another universe touches there already, a little to the side.
            var p = Where(by); var doors = Seams().Select(s => s.P).ToList();
            for (int i = 0; i < 9; i++) { float turn = Mathf.Atan2(p.z, p.x) + (i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * 0.5f; child.Door = new Vector2(p.x, p.z) + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 3.2f; if (doors.All(d => Vector2.Distance(d, child.Door) > 1.4f)) break; }
            if (child.Dna.Folk == Here.Dna.Folk && Mathf.Clamp(child.Dna.Start, Era.Ancient, Era.Future) == Level.Knot.Era) child.Friend = by.Name;
            child.Pos = Pos; Verses.Add(child); Here.Forks++; if (r.Needs != Thing.None) Holding = Thing.None;
            if (wish.Destroy && !Here.Ruined) { Here.End = T; Flow = 1; }
            var had = Has6(); if (e.Solves) Stars++; Enter(id); Events.Enqueue(wish.Destroy ? GameEvent.Doom : GameEvent.Fork); if (Has6() != had) Events.Enqueue(GameEvent.Power); return true;
        }
        int Has6() { int n = 0; for (int i = 0; i < Price.Length; i++) if (Has((Power)i)) n++; return n; }
    }
}
