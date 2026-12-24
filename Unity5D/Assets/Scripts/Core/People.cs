using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Game5D
{
    /// <summary>What a hand can hold. Some things change when they are left in the world for ages.</summary>
    public enum Thing { None, Seed, Fruit, Coal, Diamond, Gear, Flower, Blue, Egg, Sword, Rust, Shell, Half, Heart }
    public static class Things
    {
        public static readonly string[] Names = { "", "זרע", "פרי", "פחם", "יהלום", "גלגל שיניים", "פרח אדום", "פרח כחול", "ביצה", "חרב", "חרב חלודה", "קונכייה", "חצי מטבע", "לב של אבן" };
        public static string Name(this Thing t) => Names[(int)t];
        /// <summary>What can be taken from a thing that was left in the ground this many ages ago.</summary>
        public static Thing Aged(Thing t, int ages) => t == Thing.Seed && ages >= 1 ? Thing.Fruit : t == Thing.Coal && ages >= 2 ? Thing.Diamond : t == Thing.Sword && ages >= 1 ? Thing.Rust : t == Thing.Egg && ages >= 1 ? Thing.None : t;
        /// <summary>A tree or a flower bed stays when something is picked from it.</summary>
        public static bool Lives(Thing t, int ages) => ages >= 1 && (t == Thing.Seed || t == Thing.Flower || t == Thing.Blue || t == Thing.Egg);
    }
    /// <summary>A thing that the hero left somewhere, at some moment. Before that moment it is not there.</summary>
    [Serializable] public class Laid { public Thing What; public Vector3 P; public float T; }

    /// <summary>One step of a solution. Only the tests follow it: the game never tells it to the player.</summary>
    public enum Act { Take, Lay, Dig, Go, Say, Beat, Twin }
    public struct Do { public Act A; public int I; public Vector2 P; }

    /// <summary>A decision. It splits the universe: here it did not happen, and in the new one it did.</summary>
    public class End { public int Id; public string Text, Tale; public int[] Wishes; public bool Solves; public Action<Dna> Also; public Do[] Plan; }
    public class Reply { public string Text; public Thing Needs; public End End; public Func<Simulation, bool> When; public Func<Simulation, string> Answer; public Thing Gives; }
    public class Person
    {
        public string Name, Model; public bool She; public float Size = 1; public Vector3 P; public int Eras = Era.All; public Func<Simulation, string> Say; public readonly List<Reply> Replies = new List<Reply>(); public bool Asks; public int Beast = -1;
        /// <summary>Words for him and for her are written as [him|her].</summary>
        public string Speak(string text) => Regex.Replace(text, @"\[([^\[\]|]*)\|([^\[\]|]*)\]", She ? "$2" : "$1");
        public string By(string he, string she) => She ? she : he;
        public string Give => "לתת ל" + Name + " ";
    }
    public enum KnotKind { Well, Machine, Cure, Lamp, Egg, Flood, Name, Sword, Twin, Giant }

    /// <summary>
    /// The trouble of one universe: people who live in different ages, things that lie in the land, and two or more ways to end it.
    /// There is always an easy end. The good one has to be worked out from what people of other ages know.
    /// </summary>
    public class Knot
    {
        public KnotKind Kind; public int Era; public Universe U; public readonly Thing[] Items = new Thing[3]; public readonly int[] When = { Game5D.Era.All, Game5D.Era.All, Game5D.Era.All };
        public readonly List<Person> People = new List<Person>(); public readonly List<End> Ends = new List<End>(); public readonly List<string> Rumors = new List<string>(); public BossDef Boss;
        public Person Asker => People[0];
        /// <summary>How many places must lie open in every age, because the thing there belongs to an age of its own.</summary>
        public bool Aged(int i) => When[i] != Game5D.Era.All;
    }

    public static class Knots
    {
        public static readonly Vector2 Asker = new Vector2(-4.2f, 3.6f), Second = new Vector2(4.4f, 3.4f), Third = new Vector2(4.3f, -4), Fourth = new Vector2(-4.3f, -4), Double = new Vector2(0, -6.2f);
        static readonly (string, bool)[] people = { ("תמר", true), ("יואב", false), ("נגה", true), ("אורי", false), ("מיכל", true), ("דוד", false), ("שירה", true), ("אסף", false), ("הדס", true), ("אלון", false), ("רחל", true), ("בועז", false) };
        static readonly (string, bool)[] robots = { ("זיק", false), ("ברגית", true), ("פיקסל", false), ("נורית", true), ("טיק", false), ("סלילה", true), ("בזלת", true), ("קליק", false) };
        static readonly (string, bool)[] dinos = { ("ראר", false), ("זנבנית", true), ("קרני", false), ("טופרה", true), ("גרגר", false), ("שיננית", true), ("אבנר הגדול", false), ("סלעית", true) };
        static readonly (string, bool)[] fungi = { ("כובען", false), ("נבגית", true), ("כמהין", false), ("פטרוזה", true), ("שמפין", false), ("לחלוחית", true), ("גזעון", false), ("קמצוצה", true) };

        /// <summary>Which trouble a universe has: not one of the last ones on the way here; two halves need another universe, and a giant needs a boss.</summary>
        public static int Pick(Universe from, int chapter, Dice dice, Taste taste, IEnumerable<int> recent)
        {
            if (chapter % 3 == 0) return (int)KnotKind.Giant;
            var used = recent.ToList(); used.Add((int)(from?.Knot ?? 0));
            var w = Enumerable.Range(0, 9).Select(k => used.Contains(k) ? 0 : k == (int)KnotKind.Twin && chapter < 3 ? 0 : k == (int)KnotKind.Sword && taste.Likes[0] < 0 ? 1.8f : k == (int)KnotKind.Machine && taste.Likes[1] > 0 ? 1.6f : 1).ToList();
            return dice.Weighted(w);
        }

        /// <summary>The first half: which things lie in the land, and in which ages. The places are built after that.</summary>
        public static Knot Plan(Universe u)
        {
            var k = new Knot { U = u, Kind = (KnotKind)Mathf.Clamp(u.Knot, 0, 9), Era = Mathf.Clamp(u.Dna.Start, Era.Ancient, Era.Future) }; var dice = new Dice(Dice.Mix(u.Dna.Seed, 501)); int s = k.Era, n = 0;
            if (k.Kind == KnotKind.Giant && u.Chapter % 3 != 0) k.Kind = KnotKind.Lamp; if (k.Kind == KnotKind.Twin && u.Parent == 0) k.Kind = KnotKind.Well;
            void Put(Thing t, int eras = Era.All) { k.Items[n] = t; k.When[n++] = eras; }
            switch (k.Kind)
            {
                case KnotKind.Well: Put(Thing.Seed); break;
                case KnotKind.Machine: Put(Thing.Flower, Era.From(Era.Beasts, s - 1)); Put(Thing.Gear, Era.From(s, Era.After)); break;
                case KnotKind.Cure: Put(Thing.Flower, Era.From(Era.Beasts, s - 2)); Put(Thing.Blue, Era.From(Era.Beasts, s - 2)); break;
                case KnotKind.Lamp: Put(Thing.Coal); break;
                case KnotKind.Egg: Put(Thing.Egg, 1 << Era.Beasts); break;
                case KnotKind.Flood: Put(Thing.Shell, Era.From(s + 1, Era.After)); break;
                case KnotKind.Sword: Put(Thing.Sword); break;
                case KnotKind.Giant: Put(Thing.Heart, Era.From(Era.Beasts, s - 1)); break;
            }
            var more = new List<Thing> { Thing.Seed, Thing.Coal, Thing.Gear, Thing.Flower, Thing.Shell, Thing.Egg, Thing.Sword }; more.RemoveAll(t => k.Items.Contains(t));
            while (n < 3) { var t = more[dice.Int(more.Count)]; more.Remove(t); Put(t); }
            return k;
        }

        // ---------- what people say about places ----------
        static string Place(Levels.Site s) => s.Kind switch
        {
            Levels.Trial.Climb => "בראש המגדל", Levels.Trial.Tide => "על האי שבאמצע האגם", Levels.Trial.Stones => "על הסלע הגבוה", Levels.Trial.Runner => "בשדה שבו הכול רץ במעגלים", Levels.Trial.Growth => s.A < 0 ? "בראש העץ הזקן" : "על עמוד הקרח",
            Levels.Trial.Wall => "מאחורי החומה העגולה", Levels.Trial.Past => "במעגל האבנים", Levels.Trial.Lift => "למעלה, ליד המעלית", Levels.Trial.Door => "בחדר עם הדלת", _ => "בין העמודים המסתובבים",
        };
        static string Way(Levels.Site s, int start) => s.Kind switch
        {
            Levels.Trial.Climb => "מי שמטפס לשם אומר שהשמש זזה איתו", Levels.Trial.Tide => "בלילה המים שם נסוגים, וביום רק דגים מגיעים", Levels.Trial.Runner => "כשהכול עומד, גם הוא עומד",
            Levels.Trial.Stones => s.A < 6 ? "האבנים שמובילות לשם יוצאות מהאדמה בלילה, וחוזרות לישון בזריחה" : "האבנים שמובילות לשם אוהבות שמש. בלילה הן מתחבאות", Levels.Trial.Growth => s.A < 0 ? $"לפני {Era.Names[start]} העץ הזה היה שתיל" : "הקרח הזה נמוך יותר בכל דור",
            Levels.Trial.Wall => s.A < 0 ? $"את החומה בנו רק ב{Era.Names[start]}" : $"שום חומה לא עומדת לנצח. גם זאת לא תעבור את {Era.Names[start]}", Levels.Trial.Past => "היום יש שם רק אבנים", Levels.Trial.Lift => "המעלית עייפה: היא זזה רק כשהזמן זז",
            Levels.Trial.Door => $"הדלת נפתחת פעם ביום, בסביבות {s.A:0}:00", _ => "העמודים שומרים עליו, אבל יש ביניהם רווח אחד",
        };
        static string Ages(int mask)
        {
            if (mask == Era.All) return ""; int a = 0, b = Era.After; while ((mask & 1 << a) == 0) a++; while ((mask & 1 << b) == 0) b--;
            return a == b ? $" רק ב{Era.Names[a]}" : b < Era.After ? $" רק עד {Era.Names[b]}" : $" רק מאז {Era.Names[a]}";
        }

        static (string, bool)[] Names(Universe u, Dice dice) => (u.Dna.Folk == Dna.Robots ? robots : u.Dna.Folk == Dna.Dinos ? dinos : u.Dna.Folk == Dna.Fungi ? fungi : people).OrderBy(_ => dice.Next()).ToArray().OrderBy(n => n.Item1 == u.Friend ? 0 : 1).ToArray();
        static string Model(Dna d) => Levels.Folk(d);
        static float Big(Dna d) => (d.Folk == Dna.Fungi ? 0.36f : d.Folk == Dna.Dinos ? 0.42f : 1) * (1 + d.Giant * 0.3f);
        /// <summary>The second half: the people and what they know.</summary>
        public static void Cast(Knot k, Levels.Site[] sites, int[] eras, Ground ground)
        {
            var u = k.U; var dna = u.Dna; var dice = new Dice(Dice.Mix(dna.Seed, 502)); int S = k.Era; bool wild = u.Chapter > 1; string year = Era.Names[S];
            var names = Names(u, dice); int used = 0; string model = Model(dna); float size = Big(dna);
            Person P(Vector2 at, int mask, Func<Simulation, string> say) { var (name, she) = names[used++ % names.Length]; var p = new Person { Name = name, She = she, Model = model, Size = size, P = ground.On(at.x, at.y), Eras = mask, Say = say }; k.People.Add(p); return p; }
            End Ending(string text, string tale, bool solves, int[] wishes, Action<Dna> also = null, params Do[] plan) { var e = new End { Id = k.Ends.Count, Text = text, Tale = tale, Solves = solves, Wishes = wishes, Also = also, Plan = plan }; k.Ends.Add(e); return e; }
            void Choice(Person p, string text, End e, Thing needs = Thing.None, Func<Simulation, bool> when = null) => p.Replies.Add(new Reply { Text = text, End = e, Needs = needs, When = when });
            void Ask(Person p, string text, string answer, Func<Simulation, bool> when = null) => p.Replies.Add(new Reply { Text = text, Answer = _ => answer, When = when });
            Do Take(int i) => new Do { A = Act.Take, I = i }; Do Go(int era) => new Do { A = Act.Go, I = era }; Do Say(int person) => new Do { A = Act.Say, I = person }; Do Lay(float x, float z) => new Do { A = Act.Lay, P = new Vector2(x, z) }; Do Dig() => new Do { A = Act.Dig };
            int at = 1 << S, before = 1 << (S - 1), after = 1 << (S + 1);

            for (int i = 0; i < 3; i++) k.Rumors.Add($"אומרים שיש {k.Items[i].Name()} {Place(sites[i])}{Ages(eras[i])}. {Way(sites[i], dna.Start)}.");

            switch (k.Kind)
            {
                case KnotKind.Well:
                {
                    bool Tree(Simulation s) => s.Planted(Thing.Seed, 18);
                    Person a = null, b = null;
                    a = P(Asker, at, s => Tree(s) ? "העץ הזה תמיד היה כאן. השורשים שלו מחזיקים מים לשני הצדדים. האמת? אני כבר לא [זוכר|זוכרת] על מה רבנו." : $"הבאר מתייבשת. נשארו בה מים לצד אחד, ואנחנו היינו כאן קודם. ש{b.Name} [יחפש|יחפש] באר אחרת.".Replace("יחפש", b.By("יחפש", "תחפש")));
                    b = P(Second, at, s => Tree(s) ? $"{a.Name} ואני? חברים טובים. מי רב ליד עץ כזה." : $"{a.Name} {a.By("אמר", "אמרה")} שהם היו כאן קודם? אנחנו חפרנו את הבאר הזאת. בידיים.");
                    P(Third, after, s => $"ב{year} רבו כאן על הבאר, עד שלא נשאר על מה לריב. סבא שלי תמיד אמר: איפה שעומד עץ זקן, יש מים לכולם. אבל עץ זקן צריך להתחיל מתישהו.");
                    Choice(a, $"המים של {a.Name}", Ending($"לתת את הבאר ל{a.Name}", $"הבאר נשארה אצל {a.Name}. {b.Name} {b.By("הלך", "הלכה")} משם, וכל השאר אחריו".Replace("אחריו", b.By("אחריו", "אחריה")), false, new[] { 40, 26, 13 }, d => d.Peace -= 0.4f, Go(S), Say(0)), when: s => !Tree(s));
                    Choice(b, $"המים של {b.Name}", Ending($"לתת את הבאר ל{b.Name}", $"{b.Name} {b.By("קיבל", "קיבלה")} את הבאר, והגדר הראשונה נבנתה עוד באותו יום", false, wild ? new[] { 39, 41, 40 } : new[] { 41, 26 }, d => d.Peace -= 0.5f, Go(S), Say(1)), when: s => !Tree(s));
                    var both = Ending("הבאר של כולם", "עץ אחד החזיק מים לשני הצדדים, ואיש לא זכר על מה רבו", true, new[] { 38, 22, 24 }, d => d.Peace += 0.4f, Take(0), Go(S - 1), Lay(7, -7), Go(S), Say(0));
                    Choice(a, "אז הבאר של כולם?", both, when: Tree); Choice(b, "אז הבאר של כולם?", both, when: Tree); break;
                }
                case KnotKind.Machine:
                {
                    var a = P(Asker, at, _ => "המכונה שלי כמעט גמורה. במרכז שלה נשאר חור, ואני לא [יודע|יודעת] מה צריך להיות שם. מה שאשים, זה מה שהיא תהיה.");
                    P(Third, after, _ => $"המכונה של {a.Name}? שמו בה גלגל שיניים, והיא עבדה. מאז היא לא מפסיקה, ואף אחד לא זוכר איך מכבים. בשרטוט הראשון היה במרכז בכלל משהו שגדל, אבל עד {year} כבר לא נשארו כאלה.");
                    P(Second, before, _ => "פרחים אדומים? יש כאן מלא. אף אחד לא שומר אותם, הם הרי תמיד יהיו.");
                    Choice(a, a.Give + "פרח אדום", Ending($"לשים פרח בלב המכונה", $"{a.Name} {a.By("שם", "שמה")} פרח בלב המכונה, והיא למדה לגדול במקום לטחון", true, new[] { 21, 27, 22 }, d => d.Tech += 0.2f, Go(S - 1), Take(0), Go(S), Say(0)), Thing.Flower);
                    Choice(a, a.Give + "גלגל שיניים", Ending($"לשים גלגל שיניים בלב המכונה", "המכונה עבדה, ולא הפסיקה", false, wild ? new[] { 20, 17, 6 } : new[] { 17, 6 }, d => d.Tech += 0.3f, Go(S), Take(1), Say(0)), Thing.Gear);
                    Choice(a, a.Give + "פחם", Ending("להאכיל את המכונה בפחם", "המכונה אכלה פחם, ונשפה עשן שלא נגמר", false, new[] { 2, 0 }, d => d.Heat += 0.3f), Thing.Coal);
                    Ask(a, "ואם יישאר חור?", "אז היא תהיה כיסא מאוד יקר."); break;
                }
                case KnotKind.Cure:
                {
                    bool red = dice.Chance(0.5f); string good = red ? "האדום" : "הכחול", bad = red ? "הכחול" : "האדום"; int right = red ? 0 : 1;
                    var a = P(Asker, at, _ => "כולם כאן חולמים אותו חלום, ולא מתעוררים. בספר הישן כתוב שפעם ריפאו את זה בפרח. הדף עם הצבע נקרע, והפרחים עצמם נעלמו מזמן.");
                    P(Second, before, _ => $"סבתא שלי ריפאה ככה חצי כפר, עם {good}. {bad} יפה יותר, אבל מי ששתה ממנו התחיל לדבר עם הרהיטים. חבל שהאחרונים נבלו עוד לפני שנולדתי.");
                    P(Third, after, _ => $"אומרים שב{year} כולם נרדמו כאן. {a.Name} {a.By("ניסה", "ניסתה")} לנחש איזה פרח. לנחש זה לא לרפא.");
                    End E(bool ok) => ok ? Ending($"לרפא עם הפרח {good}", $"{a.Name} {a.By("ריפא", "ריפאה")} את כולם, והם התעוררו לעולם רגוע יותר", true, new[] { 38, 30, 24 }, d => d.Life += 0.3f, Go(S - 2), Take(right), Go(S), Say(0))
                        : Ending($"לרפא עם הפרח {bad}", "כולם התעוררו, אבל חלק מהחלום יצא איתם החוצה", false, new[] { 9, 15, 11 }, d => d.Strange += 0.4f, Go(S - 2), Take(1 - right), Go(S), Say(0));
                    Choice(a, a.Give + "פרח אדום", E(red), Thing.Flower); Choice(a, a.Give + "פרח כחול", E(!red), Thing.Blue);
                    Choice(a, "להניח להם לישון", Ending("להניח להם לישון", "הם המשיכו לחלום, והעולם המשיך בלעדיהם", false, new[] { 7, 23 }, null, Go(S), Say(0))); break;
                }
                case KnotKind.Lamp:
                {
                    var a = P(Asker, at, _ => "האור במגדלור כבה. הוא צריך לב שקוף וקשה, כזה שאור עובר דרכו ולא שובר אותו. בכל הארץ אין. יש רק פחם, ופחם הוא ההפך מאור.");
                    P(Third, after, _ => "מתחת לבית שלי מצאתי יהלום. במקום הזה, מספרים, מישהי קברה פעם פחם ושכחה ממנו. כמה זמן? לא דור ולא שניים. עידנים.");
                    P(Second, before, _ => "פחם הוא עצלן, אבל הוא סבלן. ככה אמא שלי תמיד אמרה עליי.");
                    Choice(a, a.Give + "יהלום", Ending("להדליק את המגדלור ביהלום", "פחם אחד חיכה עידנים, והאור שלו נראה עכשיו מכל מקום", true, new[] { 19, 24, 38 }, d => d.Peace += 0.2f, Take(0), Go(S - 2), Lay(7, -7), Go(S), Dig(), Say(0)), Thing.Diamond);
                    Choice(a, a.Give + "פחם", Ending("להדליק את המגדלור בפחם", "הפחם נתן אור לילה אחד, וחום להרבה שנים", false, new[] { 0, 2, 13 }, d => d.Heat += 0.3f, Go(S), Take(0), Go(S), Say(0)), Thing.Coal);
                    Choice(a, "אפשר לחיות גם בחושך", Ending("להשאיר את המגדלור כבוי", "בלי המגדלור הספינות הפסיקו לבוא, והלילה נעשה עמוק", false, new[] { 32, 14 }, null, Go(S), Say(0))); break;
                }
                case KnotKind.Egg:
                {
                    var a = P(Asker, at, _ => "פעם היו כאן חיות ענק. עכשיו יש רק ציורים שלהן. אני [מצייר|מציירת] אותן כל יום, כדי שלפחות מישהו יחכה להן.");
                    P(Third, after, _ => "במוזיאון יש ביצה אחת, ריקה. מצאו אותה שלמה, אבל אלפי דורות מאוחר מדי. מי שראה אותה חמה כבר לא יכול לספר.");
                    Choice(a, a.Give + "ביצה", Ending($"לתת את הביצה ל{a.Name}", $"{a.Name} {a.By("חימם", "חיממה")} ביצה אחת, והענקים חזרו", true, new[] { 25, 27, 10 }, d => d.Life += 0.3f, Go(Era.Beasts), Take(0), Go(S), Say(0)), Thing.Egg);
                    Choice(a, "הן לא יחזרו", Ending($"להגיד ל{a.Name} את האמת", $"{a.Name} {a.By("הפסיק", "הפסיקה")} לצייר, {a.By("והתחיל", "והתחילה")} לבנות", false, new[] { 26, 18, 6 }, null, Go(S), Say(0)));
                    if (S > Era.Ancient)
                    {
                        var b = P(Second, 1 << Era.Stone, _ => "ביצה כזאת? לשבט שלי זאת ארוחה. לי זה חבר, אם יש סבלנות. בלילות אני [שומע|שומעת] אותן קוראות מרחוק.");
                        Choice(b, b.Give + "ביצה", Ending($"לתת את הביצה ל{b.Name}", $"{b.Name} {b.By("גידל", "גידלה")} אותה ליד המדורה. מאז הם אף פעם לא היו לבד", true, new[] { 5, 10, 35 }, d => d.Life += 0.2f, Go(Era.Beasts), Take(0), Go(Era.Stone), Say(2)), Thing.Egg);
                    }
                    break;
                }
                case KnotKind.Flood:
                {
                    var a = P(Asker, at, _ => "כל שנה מישהו רץ לכאן וצועק מבול. השמיים כחולים. אני לא [מזיז|מזיזה] עיר שלמה בגלל סיפור.");
                    P(Third, after, _ => $"המים עלו עד ראש ההר, וכשירדו נשארו שם רק קונכיות. הזהירו את {a.Name}, ו{a.By("הוא ביקש", "היא ביקשה")} לראות. אבל דברים כאלה אפשר לראות רק אחרי.");
                    Ask(a, "באמת יבוא מבול", "גם זה שהיה כאן אתמול אמר באמת. במילה הזאת אי אפשר לגעת.");
                    Choice(a, a.Give + "קונכייה", Ending("להראות קונכייה מהמבול שעוד לא היה", $"{a.Name} {a.By("החזיק", "החזיקה")} ביד ים שעוד לא בא, והסירות היו מוכנות בזמן", true, new[] { 38, 30, 42 }, d => d.Peace += 0.2f, Go(S + 1), Take(0), Go(S), Say(0)), Thing.Shell);
                    Choice(a, "אולי זה באמת רק סיפור", Ending("לשתוק על המבול", "המים באו. מה שנשאר מתחתם למד לחיות אחרת", false, new[] { 28, 7 }, d => d.Peace -= 0.2f, Go(S), Say(0))); break;
                }
                case KnotKind.Name:
                {
                    int old = Mathf.Max(Era.Stone, S - 2) == S - 1 ? S - 1 : S - 2; var a = P(Asker, at, _ => "אני [שומר|שומרת] כאן על דבר אחד: על מי ששתל את העץ הראשון בעמק. מי שיגיד לי את השם הנכון, אקשיב לו. מי שיגיד שם אחר, אקשיב לו גם. וזאת הבעיה.");
                    Person b = null; b = P(Second, 1 << old, _ => $"[שתלתי|שתלתי] היום עץ. הראשון כאן, נראה לי. קוראים לי {b.Name}. אף אחד לא יזכור, אבל לעץ לא אכפת."); int her = 1;
                    var other = names[used++]; var third = names[used++]; string liar = other.Item1;
                    P(Third, after, _ => $"העץ הראשון? יש שלט: שתל אותו {liar}. כל ילד יודע. נכון, את השלט {liar} {(other.Item2 ? "כתבה" : "כתב")} בעצמ{(other.Item2 ? "ה" : "ו")}, אבל שלט זה שלט.".Replace("שתל אותו", other.Item2 ? "שתלה אותו" : "שתל אותו"));
                    var ends = new List<(string, End)> {
                        (b.Name, Ending($"לזכור את {b.Name}", $"השם של {b.Name} נשמר, ומאז שותלים כאן עץ על כל מי שנשכח", true, new[] { 22, 24, 38 }, d => d.Life += 0.2f, Go(S), Say(0))),
                        (liar, Ending($"להאמין לשלט של {liar}", $"{liar} {(other.Item2 ? "נכנסה" : "נכנס")} לספרים, וכל שלט נעשה חשוב יותר ממה שקרה", false, wild ? new[] { 37, 40 } : new[] { 40, 26 }, d => d.Strange += 0.2f, Go(S), Say(0))),
                        (third.Item1, Ending($"לנחש: {third.Item1}", $"שם אחד לא נכון, וההיסטוריה פנתה ברחוב אחר", false, new[] { 15, 11, 9 }, d => d.Strange += 0.3f, Go(S), Say(0))) };
                    foreach (var (name, e) in ends.OrderBy(_ => dice.Next())) Choice(a, name, e); _ = her; break;
                }
                case KnotKind.Sword:
                {
                    var a = P(Asker, at, _ => "מחר יוצאים לקרב, וינצחו אותנו רק אם נפחד. חסרה לי חרב אחת. הכי חדה שיש. שיזכרו אותנו לנצח.");
                    P(Third, after, _ => $"הקרב של {year}? נגמר בלי מנצחים. את החרבות אכלה החלודה, ואת השמות שכחו. אילו {a.Name} {a.By("היה מחזיק", "הייתה מחזיקה")} ביד את הלנצח הזה, אולי {a.By("היה מבין", "הייתה מבינה")}.");
                    P(Second, before, _ => "חרב שנשארת באדמה דור אחד כבר לא חותכת כלום. אפילו לא גבינה, בדקתי.");
                    Ask(a, "אולי לא לצאת?", "מילים עוד לא עצרו אף קרב.");
                    Choice(a, a.Give + "חרב חלודה", Ending("להראות חרב שהזמן אכל", $"{a.Name} {a.By("הסתכל", "הסתכלה")} על החלודה הרבה זמן. למחרת איש לא יצא לקרב", true, new[] { 38, 42, 30 }, d => d.Peace += 0.5f, Take(0), Go(S - 1), Lay(7, -7), Go(S), Dig(), Say(0)), Thing.Rust);
                    Choice(a, a.Give + "חרב", Ending("לתת חרב חדה", $"{a.Name} {a.By("יצא", "יצאה")} לקרב עם החרב הכי חדה בעמק", false, wild ? new[] { 39, 16, 31 } : new[] { 40, 26 }, d => d.Peace -= 0.6f, Go(S), Take(0), Go(S), Say(0)), Thing.Sword); break;
                }
                case KnotKind.Twin:
                {
                    string choice = string.IsNullOrEmpty(u.Choice) ? "הבחירה שלך" : u.Choice; Person a = null;
                    a = P(Asker, at, _ => $"אני [חולם|חולמת] על עצמי. שם אף אחד לא {(choice == "הבחירה שלך" ? "בחר" : "בחר „" + choice + "”")}, והכול נשאר כמו שהיה. גם שם אני [מחזיק|מחזיקה] חצי מטבע. החצי השני שלי.");
                    P(Third, after, _ => $"{a.Name} {a.By("חיפש", "חיפשה")} כל החיים את החצי השני. בעולם הזה הוא לא היה אף פעם. יש רגע אחד שבו שני עולמות עוד היו אחד, ושם הם עדיין נוגעים.");
                    Ask(a, "איפה החצי השני?", "אצלי. לא כאן.");
                    Choice(a, a.Give + "חצי מטבע", Ending("לחבר את שני החצאים", "שני חצאים משני עולמות נסגרו למטבע אחד, ומאז חולמים כאן בזוגות", true, new[] { 42, 11, 24 }, d => { d.Strange += 0.2f; d.Peace += 0.3f; }, new Do { A = Act.Twin }, Go(S), Say(0)), Thing.Half);
                    Choice(a, "חצי זה גם משהו", Ending("להישאר עם חצי", $"{a.Name} {a.By("זרק", "זרקה")} את החצי לבאר, והפסיק[ ] לחלום".Replace("הפסיק[ ]", a.By("הפסיק", "הפסיקה")), false, new[] { 18, 32 }, null, Go(S), Say(0))); break;
                }
                case KnotKind.Giant:
                {
                    string him = k.Boss.Name; bool Down(Simulation s) => !s.BossAlive;
                    var a = P(Asker, at, s => Down(s) ? $"השקט הזה... {him} באמת לא יקום יותר? אנשים כבר שואלים מה עושים עם כל המקום שהתפנה." : $"{him} מתעורר בכל פעם שמישהו מתקרב, ואז הכול כאן רועד. יש מי שרוצה להילחם בו. אני רק [חושב|חושבת] שככה נשמע מישהו שמחפש משהו.");
                    P(Second, before, _ => $"הלב? [לקחתי|לקחתי] אותו מ{him} כשהוא ישן. זה היה בהתערבות. עכשיו הוא {Place(sites[0])}, ואני לא [ישן|ישנה] טוב.");
                    P(Third, after, _ => $"אחרי ש{him} נעלם נשאר כאן בור, ואף אחד לא שמח כמו שחשבו.");
                    Choice(a, "להחזיר לו את הלב", Ending($"להחזיר את הלב ל{him}", $"{him} קיבל את הלב בחזרה, והתיישב לשמור על העמק", true, new[] { 38, 10, 30 }, d => { d.Giant += 0.2f; d.Peace += 0.3f; }, Go(S - 1), Take(0), Go(S), Say(0)), Thing.Heart);
                    Choice(a, "עכשיו המקום הזה פנוי", Ending($"לנצח את {him}", $"{him} הובס, ועל המקום שלו בנו מהר מאוד", true, new[] { 26, 40, 29 }, d => d.Tech += 0.2f, new Do { A = Act.Beat }, Go(S), Say(0)), when: Down);
                    Choice(a, "לברוח מכאן", Ending($"להשאיר את העמק ל{him}", $"כולם עזבו, ו{him} נשאר לבד עם הבתים", false, wild ? new[] { 31, 41, 7 } : new[] { 41, 7 }, null, Go(S), Say(0)), when: s => !Down(s)); break;
                }
            }
            var ask = k.Asker; ask.Asks = true;
            // Everything else that the hero may bring also changes the world, in its own way.
            void Gift(Thing t, string tale, params int[] wishes)
            {
                if (ask.Replies.Any(r => r.Needs == t)) return;
                ask.Replies.Insert(0, new Reply { Text = ask.Give + t.Name(), Needs = t, End = new End { Id = 100 + (int)t, Text = ask.Give + t.Name(), Tale = $"{ask.Name} {ask.By("קיבל", "קיבלה")} {t.Name()} במקום תשובה. {tale}", Wishes = wishes } });
            }
            Gift(Thing.Seed, "מישהו שתל אותו", 22, 25); Gift(Thing.Fruit, "הוא היה מתוק", 24, 27); Gift(Thing.Coal, "מישהו הדליק אותו", 0, 2); Gift(Thing.Diamond, "כולם התחילו לחפור", 29, 19); Gift(Thing.Gear, "הוא התחיל להסתובב", 6, 17); Gift(Thing.Flower, "הוא לא נבל", 27, 30); Gift(Thing.Blue, "מישהו שתה ממנו", 15, 9);
            Gift(Thing.Egg, "היא בקעה", 5, 10); Gift(Thing.Sword, "מישהו השתמש בה", 40, 26); Gift(Thing.Rust, "איש לא הבין למה היא יפה", 18, 38); Gift(Thing.Shell, "מי שהקשיב לה שמע ים", 28, 32); Gift(Thing.Heart, "הוא המשיך לפעום", 10, 11); Gift(Thing.Half, "הוא קנה חצי מהדברים", 42, 11);

            // Every other age remembers in its own way.
            int busy = k.People.Aggregate(0, (m, p) => m | p.Eras); string tale0 = string.IsNullOrEmpty(u.Tale) ? "כאן הכול מתחיל" : u.Tale;
            for (int e = Era.Stone; e <= Era.After; e++)
                if ((busy & 1 << e) == 0)
                {
                    int age = e; P(Fourth, 1 << e, _ => age > S ? $"אצלנו מספרים: {tale0}. וב{year} {(ask.She ? "חיה" : "חי")} כאן {ask.Name}, עם שאלה אחת גדולה. התשובה? תלוי את מי שואלים." : $"אצלנו מספרים: {tale0}. סבתא שלי חלמה על מישהו בשם {ask.Name}, ב{year}. {(ask.She ? "היא תחכה" : "הוא יחכה")} שם למישהו.");
                }
            var lost = new Person { Name = "רובוט אבוד", Model = "Robot", Size = 1, P = ground.On(Fourth.x, Fourth.y), Eras = Era.Mask(Era.Dawn, Era.Beasts), Say = _ => $"הגעתי מוקדם מדי. עוד אין כאן מי שיגיד שלום. ב{year} דווקא הייתה תקופה מעניינת, עם אחד{(ask.She ? "ת" : "")} בשם {ask.Name}." }; k.People.Add(lost);
            if (ask.Name == u.Friend) Ask(ask, "מה קרה מאז שהחלטנו?", $"אני עוד [זוכר|זוכרת]. {tale0.Replace(ask.Name + ask.By(" קיבל ", " קיבלה "), "קיבלתי ")}. ועכשיו יש כאן שאלה חדשה.");
            int turn = dice.Int(3);
            foreach (var p in k.People) { int from = turn++; p.Replies.Add(new Reply { Text = "מה מספרים כאן?", Answer = s => k.Rumors[(from + s.Asked++) % k.Rumors.Count] }); }
        }

        /// <summary>The same person in a universe where the choice was not made: the other half of the coin is there.</summary>
        public static Person Other(Universe twin, Ground ground)
        {
            var dna = twin.Dna; if (Plan(twin).Kind != KnotKind.Twin) return null; var (name, she) = Names(twin, new Dice(Dice.Mix(dna.Seed, 502)))[0];
            var p = new Person { Name = name, She = she, Model = Model(dna), Size = Big(dna), P = ground.On(Double.x, Double.y), Say = s => s.Holding == Thing.Half ? "עכשיו שני החצאים בדרך. מוזר, אני כבר [מרגיש|מרגישה] פחות לבד." : "חלמתי שאבוא לכאן, רק מעולם אחר. אצלי נשאר חצי מטבע, ואצלך נשארה הבחירה." };
            p.Replies.Add(new Reply { Text = "אפשר לקחת את החצי שלך?", Gives = Thing.Half, When = s => s.Holding != Thing.Half, Answer = _ => "[חיכיתי|חיכיתי] שמישהו ישאל." }); return p;
        }

        /// <summary>Someone who just walks by: a rumour, a memory, or what they think of the weather.</summary>
        public static Person Walker(Level level, int i, int era)
        {
            var b = level.Beasts[i]; var k = level.Knot; var dice = new Dice(Dice.Mix(level.Dna.Seed, i * 31 + era)); var d = level.Dna; string tale = string.IsNullOrEmpty(k.U.Tale) ? "כאן הכול מתחיל" : k.U.Tale; int pick = dice.Int(5);
            string land = d.Gravity < 0.8f ? "אתמול קפצתי וירדתי רק היום." : d.Biome == Dna.Volcano ? "ריח של עשן זה ריח של בית." : d.Biome == Dna.Ice ? "קיץ? שמעתי על זה." : d.Biome == Dna.Desert ? "מים? תלוי מתי שואלים." : d.Strange > 0.6f ? "הצבעים היום קצת אחרת מאתמול, לא?" : d.Peace < -0.3f ? "אחרי הכול, מנסים לדבר בשקט." : "כשאני הולך, הזמן הולך איתי. גם אצלך?";
            string say = pick < 2 ? k.Rumors[(i + era) % k.Rumors.Count] : pick == 2 ? $"פעם סיפרו לי: {tale}." : pick == 3 && era != k.Era ? $"ב{Era.Names[k.Era]} קרה כאן משהו. שואלים את {k.Asker.Name}, לא אותי." : land;
            return new Person { Beast = i, Name = "עובר אורח", Model = b.Model, Size = b.Size, P = level.Ground.On(b.At(0).x, b.At(0).y), Say = _ => say };
        }
    }
}
