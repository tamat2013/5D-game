using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>One line of the chronicle: what happened, in which world, where, when, and the line that caused it (0: nothing did).</summary>
    [Serializable] public class Note
    {
        public int Id, Cause, Verse, Land, Round, Arg, How; public Fact Kind; public float T; public Vector3 P; public long Real;      // Real: when it was written down, by the clock of the player
        public double At => Era.Sum(Round, T);
        /// <summary>The world did it, not the player.</summary>
        public bool Natural => Kind >= Fact.Dry && Kind <= Fact.Renew;
    }

    /// <summary>The chronicle. All the time it writes down who did what, where, how and why, and which thing was the cause of which.
    /// The player is written down at once. The world is written down when its time passes: everything in the land where the player is, and in all other lands and worlds what came of the player's deeds.</summary>
    public partial class Simulation
    {
        public List<Note> Notes; public int Fresh;      // Fresh goes up with every new line
        const int Room = 4000;
        readonly Dictionary<int, Note> byId = new Dictionary<int, Note>(); readonly Dictionary<(int, int, int, Fact, int), Note> known = new Dictionary<(int, int, int, Fact, int), Note>();
        static (int, int, int, Fact, int) Key(Note n) => (n.Verse, n.Land, n.Round, n.Kind, n.Arg);

        void Remember()
        {
            foreach (var n in Notes) { byId[n.Id] = n; if (n.Natural || n.Kind <= Fact.Giant) known[Key(n)] = n; }
            if (Notes.Count > 0) return; Write(Fact.Began); if (Level.FourD) return;
            foreach (var u in Verses.OrderBy(v => v.Id).ToList()) foreach (int id in u.Deeds.Select(d => d.Land).Distinct()) Passed(u, u.Birth - 1, u.At, Lands[id], false);      // a game that was saved before there was a chronicle
        }
        Note Add(Note n)
        {
            n.Id = Notes.Count == 0 ? 1 : Notes[Notes.Count - 1].Id + 1; n.Real = DateTime.UtcNow.Ticks; Notes.Add(n); byId[n.Id] = n; Fresh++;
            if (Notes.Count > Room && Notes.Count % 100 == 0) Forget(); return n;
        }
        Note Write(Fact kind, int arg = 0, int how = 0, Note why = null) => Add(new Note { Kind = kind, Arg = arg, How = how, Cause = why?.Id ?? 0, Verse = Here.Id, Land = Land?.Id ?? 0, Round = Round, T = T, P = Pos });

        /// <summary>Time went from a to b in this land of this world: writes down what happened on the way. Without "all" only what came of my deeds.</summary>
        void Passed(Universe u, double a, double b, Land land, bool all)
        {
            if (a > b) (a, b) = (b, a); Era.Wrap(a, out int first); Era.Wrap(b, out int last);
            for (int r = first; r <= last; r++)
            {
                if (!all && !u.Deeds.Any(d => d.Land == land.Id && d.Round == r)) continue;
                foreach (var h in u.In(land, r).Facts) { double at = Era.Sum(r, h.T); if (at > a && at <= b && (all || h.Mine)) Tell(u, land, r, h); }
            }
        }
        /// <summary>Writes down one thing that the world did, and before it everything that led to it. Nothing is written twice.</summary>
        Note Tell(Universe u, Land land, int round, Happen h)
        {
            double at = Era.Sum(round, h.T); while (at < u.Birth && Verse(u.Parent) is Universe up) u = up;      // before the split it happened in the world this one came from
            var n = new Note { Kind = h.Kind, Arg = h.Arg, Verse = u.Id, Land = land.Id, Round = round, T = h.T, P = new Vector3(h.P.x, 0, h.P.y) };
            if (known.TryGetValue(Key(n), out var old)) return old; if (h.Why != null) n.Cause = Tell(u, land, round, h.Why).Id; return known[Key(n)] = Add(n);
        }
        /// <summary>My deeds go on working in the lands and the worlds where I am not.</summary>
        void Far(Universe u, double now)
        {
            if (Math.Abs(now - u.Seen) < 4) return;
            foreach (int id in u.Deeds.Select(d => d.Land).Distinct().ToList()) if (u != Here || id != Land.Id) Passed(u, u.Seen, now, Lands[id], false); u.Seen = now;
        }
        /// <summary>Nature fills the list by itself, so its oldest lines go first. What I did, and what came of it, always stays.</summary>
        void Forget()
        {
            bool Mine(Note n) { for (; n != null; n = Cause(n)) if (!n.Natural) return true; return false; }
            var old = new HashSet<Note>(Notes.Where(n => !Mine(n)).Take(Room / 8)); Notes.RemoveAll(old.Contains); foreach (var n in old) { byId.Remove(n.Id); known.Remove(Key(n)); }
        }

        /// <summary>The line that caused this one.</summary>
        public Note Cause(Note n) => n.Cause != 0 && byId.TryGetValue(n.Cause, out var c) ? c : null;
        /// <summary>Everything that happened in one world, in the order of its time, with the past that it shares with the worlds it came from.</summary>
        public List<Note> Story(Universe u)
        {
            var all = new List<Note>(); double until = double.MaxValue;
            for (var v = u; v != null; v = Verse(v.Parent)) { all.AddRange(Notes.Where(n => n.Verse == v.Id && n.At < until)); until = Math.Min(until, v.Birth); }
            return all.OrderBy(n => n.At).ThenBy(n => n.Id).ToList();
        }

        // ---------- in words ----------
        static readonly string[] folk = { "האנשים", "הרובוטים", "הדינוזאורים", "אף אחד", "אנשי הפטריות" }, winds = { "צפונה", "מזרחה", "דרומה", "מערבה" };
        public static string World(int id) => "עולם " + id;
        static string Bank(int side) => side < 0 ? "הצד המערבי של הנהר" : "הצד המזרחי של הנהר";
        static string Arm5(int side) => side < 0 ? "הזרוע המערבית של הנהר" : "הזרוע המזרחית של הנהר";
        static string Times(int n) => n == 1 ? "פעם אחת" : n == 2 ? "פעמיים" : n + " פעמים";
        public static string Span(double seconds) => seconds < 90 ? $"{seconds:0} שניות" : seconds < 150 ? "שתי דקות" : seconds < 5400 ? $"{seconds / 60:0} דקות" : seconds < 9000 ? "שעתיים" : $"{seconds / 3600:0} שעות";

        public string Who(Note n) => n.Kind switch
        {
            Fact.Dry or Fact.Full => "הנהר", Fact.Green or Fact.Bare or Fact.Frost or Fact.Thaw or Fact.Tree or Fact.TreeDead or Fact.Lost => "הטבע",
            Fact.Village or Fact.Nobody or Fact.Left or Fact.Tower or Fact.Colony or Fact.Saved => folk[Lands[n.Land].Dna.Folk], Fact.Bridge => "עמוד האבן", Fact.Ruin or Fact.Asleep => "הענק", Fact.Renew => "הזמן", Fact.Cage => "הכלוב", _ => "אני"
        };
        public string What(Note n) => n.Kind switch
        {
            Fact.Same => "עשיתי שוב בדיוק אותו דבר: " + Told((Fact)n.Arg, n.How), Fact.Branch => "נולד עולם חדש: " + World(n.Arg), Fact.Prune => "גזמתי את " + World(n.Arg), Fact.Cross or Fact.Door => $"עברתי מ{World(n.Arg)} ל{World(n.Verse)}",
            Fact.Back => Level.FourD ? $"חזרתי {Span(n.Arg)} אחורה" : n.How != n.Round ? $"חזרתי {(n.How - n.Round == 1 ? "גלגול אחד" : n.How - n.Round + " גלגולים")} אחורה" : $"חזרתי {Era.Amount(Era.Year(n.Arg) - Era.Year(n.T))} אחורה",
            _ => Told(n.Kind, n.Arg)
        };
        static string Told(Fact kind, int arg) => kind switch
        {
            Fact.Stone => "גלגלתי את הסלע " + (arg < 0 ? "מערבה" : "מזרחה"), Fact.Pillar => "הפלתי את עמוד האבן " + winds[arg & 3], Fact.Seed => "שתלתי זרע", Fact.Giant => "ניצחתי את הענק",
            Fact.Press => "לחצתי על שלושת הכפתורים", Fact.Plate => "הורדתי את האבן הכבדה", Fact.Take => "לקחתי את הכפפה", Fact.Put => "הנחתי את הכפפה", Fact.Fit => "הכנסתי את הכפפה למקום שלה", Fact.Crystal => "לקחתי גביש",
            Fact.Dry => Arm5(arg) + " התייבשה", Fact.Full => Arm5(arg) + " התמלאה מים", Fact.Green => Bank(arg) + " הוריק", Fact.Bare => Bank(arg) + " התייבש", Fact.Frost => "הנהר קפא", Fact.Thaw => "הקרח נמס",
            Fact.Village => "קם כפר", Fact.Nobody => "אף אחד לא בא לגור כאן", Fact.Left => "העיר התרוקנה", Fact.Tower => "בעיר עלה מגדל", Fact.Bridge => "עמוד האבן נהיה גשר", Fact.Colony => "קם כפר גם בצד השני של הנהר",
            Fact.Ruin => "הענק קם והחריב את העיר", Fact.Saved => "העיר ניצלה", Fact.Asleep => "הענק המשיך לישון", Fact.Tree => "מהזרע צמח עץ", Fact.TreeDead => "העץ נבל", Fact.Lost => "הזרע לא נבט", Fact.Renew => "הכול נגמר, והכול התחיל מחדש",
            Fact.Began => "הגעתי לכאן", Fact.Pick => "לקחתי זרע מהעץ הזקן", Fact.Light => "מצאתי אור", Fact.Talk => "דיברתי עם מי שגר כאן", Fact.Pass => "עברתי לארץ אחרת", Fact.Cage => "הכלוב הסגול נפתח", Fact.Win => "חזרתי הביתה", _ => ""
        };
        public string How(Note n) => n.Kind switch
        {
            Fact.Stone => "דחפתי אותו מצד " + (n.Arg < 0 ? "מזרח" : "מערב"), Fact.Pillar => "נשענתי עליו עד שנפל", Fact.Seed => "טמנתי אותו באדמה", Fact.Giant => n.How == 0 ? "" : $"פגעתי לו בלב {Times(n.How)}",
            Fact.Press => "אצבע אחת לכל כפתור, כולן יחד", Fact.Plate => "נעמדתי עליה בגודל של ענק", Fact.Take => "הושטתי יד", Fact.Put => "פתחתי את היד", Fact.Fit => "הפכתי אותה לתמונת הראי שלה", Fact.Crystal => Level.Shards[n.Arg].How,
            Fact.Dry => "הסלע סתם אותה, וכל המים הלכו לצד השני", Fact.Full => "כל המים של הנהר באו לכאן", Fact.Green => "הצמחים שתו מהנהר", Fact.Bare => "בלי מים הצמחים מתו", Fact.Frost => "נהיה קר מאוד", Fact.Thaw => "נהיה חם יותר",
            Fact.Village => "בנו בתים ליד המים", Fact.Tower => "בנו קומה אחרי קומה", Fact.Bridge => "הוא נפל בדיוק מעל המים", Fact.Colony => "עברו את הנהר על הגשר", Fact.Ruin => "התעורר והלך ישר אל העיר", Fact.Saved => "הענק כבר לא היה שם",
            Fact.Branch => "התפצל מ" + World(n.How), Fact.Same => "לכן לא נולד עולם חדש", Fact.Back => Level.FourD ? "גלגלתי את הזמן אחורה" : "הלכתי אחורה", Fact.Light => n.How == 1 ? "נגעתי בו בדרך בין שני עולמות" : "נגעתי בו",
            Fact.Cross => $"הלכתי {n.How} מטרים בממד החמישי", Fact.Door => "דרך דלת הזמן", Fact.Pass => "דרך מעבר בהרים", _ => ""
        };
        public string Why(Note n)
        {
            if (Cause(n) is Note c) return c.Kind == Fact.Back ? "חזרתי אחורה כדי לעשות משהו אחר" : "כי " + What(c);
            return n.Kind switch
            {
                Fact.Stone or Fact.Pillar or Fact.Seed or Fact.Giant => "זאת הייתה הבחירה שלי", Fact.Press or Fact.Plate or Fact.Fit => "כדי לפתוח את הכלוב", Fact.Take => "היא מתאימה למקום אחר", Fact.Crystal => "כדי לפתוח את הדרך הביתה",
                Fact.Frost => "בכל גלגול מגיעה תקופה קרה", Fact.Thaw => "התקופה הקרה נגמרה", Fact.Green => "איפה שיש מים יש חיים", Fact.Village => "כאן יש מים ואוכל", Fact.Nobody => "בארץ הזאת אין מי שיגור", Fact.Left => "הזמן שלהם כאן נגמר",
                Fact.Renew => "לזמן אין התחלה ואין סוף", Fact.Light => "כל אור נותן עוד כוח", Fact.Pass => "רציתי לראות מה יש מעבר להרים", Fact.Cross or Fact.Door => "רציתי לראות מה קורה שם", Fact.Prune => "הענף הזה כבר לא נחוץ", Fact.Win => "כל הגבישים אצלי", _ => ""
            };
        }
        public string Where(Note n)
        {
            if (Level.FourD)
            {
                if (n.Kind == Fact.Crystal || n.Kind == Fact.Cage) return Level.Shards[n.Arg].Place; if ((n.P - Level.Portal).magnitude < 8) return "ליד השער הביתה";
                var s = Level.Shards.OrderBy(d => (d.P - n.P).sqrMagnitude).First(); return (s.P - n.P).magnitude < 14 && s.Place != "" ? s.Place : "בשדה";
            }
            var dna = Lands[n.Land].Dna; string at = n.Kind switch
            {
                Fact.Stone => "במקום שבו הנהר מתפצל", Fact.Dry or Fact.Full or Fact.Green or Fact.Bare => "ב" + Bank(n.Arg)[1..], Fact.Frost or Fact.Thaw => "בנהר", Fact.Colony => "ב" + Bank(-dna.Near)[1..],
                Fact.Village or Fact.Nobody or Fact.Left or Fact.Tower or Fact.Ruin or Fact.Saved => "ב" + Bank(dna.Near)[1..], Fact.Giant or Fact.Asleep => "במקום שבו הענק ישן", Fact.Renew or Fact.Branch => "בכל מקום", Fact.Pillar or Fact.Bridge => "על שפת הנהר",
                _ => n.P.z > 45 ? "בצפון העמק" : n.P.z < -70 ? "בדרום העמק" : Mathf.Abs(n.P.x) < 12 ? "באמצע העמק" : "ב" + Bank(n.P.x < 0 ? -1 : 1)[1..]
            };
            return at + ", " + Levels.Names[dna.Biome];
        }
        public string When(Note n)
        {
            if (Level.FourD) return Clock4(n.T);
            return Era.Say(Era.Year(n.T)) + (n.Round == 0 ? "" : " · " + Era.Turn(n.Round));
        }
        /// <summary>The clock of the visitor: minutes and seconds since coming here, also before that.</summary>
        public static string Clock4(double t) { int s = (int)Math.Abs(t); return $"{(t <= -1 ? "\u200E-" : "")}{s / 60}:{s % 60:00}"; }
    }
}
