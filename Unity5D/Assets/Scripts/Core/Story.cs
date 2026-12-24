using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>What the storyteller has learned about the player. It is saved with the game.</summary>
    [Serializable] public class Taste
    {
        public float[] Likes = new float[8];      // the traits of Dna, and then: destruction
        public List<int> Used = new List<int>();  // the last wishes that were offered
        public float Forward = 1, Back = 1;       // how the player moves through time
    }

    /// <summary>An offer at the gate: what happened, and what can be done about it. Every answer makes a universe.</summary>
    public class Offer { public string Scene; public Wish[] Wishes; }
    public class Wish
    {
        public int Id; public Topic Topic; public string Text, Tale; public bool Destroy;
        public Action<Dna> Do; public Func<Dna, bool> When;
    }
    public enum Topic { Fire, Folk, Sky, Machine, Nature, Deep, Time, War }

    /// <summary>
    /// The storyteller: a small learning engine that runs inside the game. It picks a scene that fits this universe, gives two or three answers
    /// (one that fits what the player liked until now, one that is the opposite), and builds the next universe from the answer and from all the earlier ones.
    /// The same path always leads to the same universes.
    /// </summary>
    public static class Story
    {
        static int count;
        static Wish W(Topic topic, string text, string tale, Action<Dna> make, Func<Dna, bool> when = null, bool destroy = false) =>
            new Wish { Id = count++, Topic = topic, Text = text, Tale = tale, Do = make, When = when, Destroy = destroy };

        public static readonly Wish[] Wishes =
        {
            W(Topic.Fire, "לתת להר הגעש להתפרץ", "ההר התפרץ, והחיים למדו לגור בין נהרות של אש", d => { d.Biome = Dna.Volcano; d.Heat += 0.6f; d.Life -= 0.2f; }, d => d.Biome != Dna.Volcano),
            W(Topic.Fire, "לכבות את האש בשלג", "השלג כיבה את האש, ולא הפסיק לרדת מאז", d => { d.Biome = Dna.Ice; d.Heat -= 0.8f; }, d => d.Biome != Dna.Ice),
            W(Topic.Fire, "ללמד את כולם להשתמש באש", "האש הגיעה מוקדם מדי, וכל המצאה באה אחריה מהר", d => { d.Tech += 0.6f; d.Heat += 0.2f; }),
            W(Topic.Fire, "להדליק את השמיים", "השמיים בערו שבעה ימים. את היקום ההוא כבר אי אפשר להציל, אבל כאן נשאר ניצוץ", d => { d.Heat += 0.5f; d.Peace -= 0.5f; d.Hue += 0.4f; }, null, true),
            W(Topic.Fire, "לשמור על הלהבה קטנה", "להבה קטנה אחת חיממה את כולם, ואיש לא רצה יותר ממנה", d => { d.Peace += 0.4f; d.Tech -= 0.4f; }),

            W(Topic.Folk, "לתת לדינוזאורים לחיות", "האסטרואיד החטיא. הדינוזאורים מעולם לא נעלמו", d => { d.Folk = Dna.Dinos; d.Life += 0.2f; d.Giant += 0.3f; d.Start = Era.Beasts; }, d => d.Folk != Dna.Dinos),
            W(Topic.Folk, "לתת לרובוטים את העיר", "הרובוטים קיבלו את המפתחות, ובנו הכול מחדש ממתכת", d => { d.Folk = Dna.Robots; d.Tech += 0.8f; d.Life -= 0.2f; }, d => d.Folk != Dna.Robots),
            W(Topic.Folk, "להשאיר את העולם ריק", "איש לא נולד כאן אף פעם. רק הרוח מדברת", d => { d.Folk = Dna.Nobody; d.Peace += 0.3f; d.Life += 0.2f; }, d => d.Folk != Dna.Nobody),
            W(Topic.Folk, "להזמין אנשים לגור כאן", "אנשים הגיעו, הדליקו אור בחלונות ונשארו", d => { d.Folk = Dna.People; d.Peace += 0.2f; }, d => d.Folk != Dna.People),
            W(Topic.Folk, "ללמד את הפטריות לדבר", "הפטריות התחילו לדבר, ואחר כך גם לבנות בתים", d => { d.Folk = Dna.Fungi; d.Biome = Dna.Mushroom; d.Strange += 0.5f; }, d => d.Folk != Dna.Fungi),
            W(Topic.Folk, "להפוך את כולם לענקים", "הכול גדל כאן פי שלושה, ורק הגביש נשאר קטן", d => { d.Giant += 0.6f; }, d => d.Giant < 0.7f),

            W(Topic.Sky, "להחליש את כוח המשיכה", "הכול קל כאן. קפיצה אחת מספיקה כדי לראות רחוק", d => { d.Gravity *= 0.62f; d.Strange += 0.2f; }, d => d.Gravity > 0.6f),
            W(Topic.Sky, "להחזיר את כוח המשיכה", "העולם שוב מחזיק את כולם חזק", d => { d.Gravity = 1; }, d => d.Gravity < 0.9f),
            W(Topic.Sky, "לקרב את השמש", "השמש התקרבה, והים הפך לחול", d => { d.Biome = Dna.Desert; d.Heat += 0.7f; }, d => d.Biome != Dna.Desert),
            W(Topic.Sky, "להרחיק את השמש", "השמש התרחקה. הקיץ הוא כאן רק סיפור", d => { d.Biome = Dna.Ice; d.Heat -= 0.7f; }, d => d.Biome != Dna.Ice),
            W(Topic.Sky, "לצבוע את האור מחדש", "מישהו החליף את צבע האור, והעלים הסכימו", d => { d.Hue += 0.33f; d.Strange += 0.3f; }),
            W(Topic.Sky, "להפיל את הירח", "הירח נפל. שם הכול נגמר, וכאן נשארו רק המכתשים", d => { d.Land = Dna.Craters; d.Peace -= 0.6f; d.Strange += 0.2f; }, null, true),

            W(Topic.Machine, "להפעיל את המכונה", "המכונה עבדה. העתיד הגיע לפני הזמן", d => { d.Tech += 0.8f; d.Start = Era.Future; }),
            W(Topic.Machine, "לפרק את המכונה לחלקים", "בלי המכונה, הדברים כאן נעשים לאט ובידיים", d => { d.Tech -= 0.8f; d.Peace += 0.2f; }),
            W(Topic.Machine, "לבקש מהמכונה גבישים", "המכונה לא ידעה מתי להפסיק, והעולם התגבש", d => { d.Biome = Dna.Crystal; d.Strange += 0.4f; d.Tech += 0.2f; }, d => d.Biome != Dna.Crystal),
            W(Topic.Machine, "להפעיל את המכונה בעוצמה מלאה", "היא קרעה את היקום ההוא. אנחנו קפצנו לכאן ברגע האחרון", d => { d.Tech += 0.4f; d.Strange += 0.6f; d.Peace -= 0.3f; }, null, true),
            W(Topic.Machine, "ללמד את המכונה לגנן", "המכונה גידלה גן, והגן גידל עולם", d => { d.Biome = Dna.Jungle; d.Life += 0.4f; d.Folk = Dna.Robots; }, d => d.Biome != Dna.Jungle),

            W(Topic.Nature, "לשתול את הזרע", "מזרע אחד צמח יער שאין לו סוף", d => { d.Biome = Dna.Forest; d.Life += 0.4f; d.Peace += 0.2f; }, d => d.Biome != Dna.Forest),
            W(Topic.Nature, "לבלוע את הזרע", "הזרע צמח במקום אחר לגמרי: מתחת לאדמה, ואז הכול עלה למעלה", d => { d.Biome = Dna.Mushroom; d.Strange += 0.4f; }, d => d.Biome != Dna.Mushroom),
            W(Topic.Nature, "לעצור את הסתיו באמצע", "הסתיו נעצר באמצע, והעלים מוזהבים כבר אלף שנה", d => { d.Biome = Dna.Gold; d.Peace += 0.3f; }, d => d.Biome != Dna.Gold),
            W(Topic.Nature, "לתת לג'ונגל לנצח", "הג'ונגל ניצח. כל קיר כאן הוא כבר עץ", d => { d.Biome = Dna.Jungle; d.Life += 0.6f; d.Tech -= 0.3f; }, d => d.Biome != Dna.Jungle),
            W(Topic.Nature, "לכרות דרך ישרה", "הדרך הישרה הגיעה לכל מקום, ואחריה הגיעו הערים", d => { d.Life -= 0.4f; d.Tech += 0.5f; d.Land = Dna.Terraces; }),
            W(Topic.Nature, "לגדל את הפרחים לגובה של עצים", "הפרחים לא ידעו מתי לעצור", d => { d.Giant += 0.5f; d.Life += 0.3f; d.Biome = Dna.Meadow; d.Hue += 0.2f; }),

            W(Topic.Deep, "לייבש את הים", "הים נעלם, ומה שהיה בקרקעית עומד עכשיו באוויר", d => { d.Biome = Dna.Coral; d.Strange += 0.3f; }, d => d.Biome != Dna.Coral),
            W(Topic.Deep, "לחפור עוד קצת", "למטה חיכו גבישים, ועכשיו הם גם למעלה", d => { d.Biome = Dna.Crystal; d.Land = Dna.Ridges; }, d => d.Biome != Dna.Crystal),
            W(Topic.Deep, "לסתום את הבור", "מה שישן בבור ממשיך לישון, והדשא מעליו רך", d => { d.Peace += 0.5f; d.Biome = Dna.Meadow; }, d => d.Biome != Dna.Meadow),
            W(Topic.Deep, "להעיר את מה שישן למטה", "הוא התעורר. מהיקום ההוא לא נשאר הרבה, וכאן עוד רועדת האדמה", d => { d.Biome = Dna.Volcano; d.Peace -= 0.6f; d.Land = Dna.Ridges; }, null, true),
            W(Topic.Deep, "לרדת לשם עם פנס", "מי שירד עם פנס חזר עם סודות, וכולם נעשו מוזרים יותר", d => { d.Strange += 0.5f; d.Hue += 0.15f; }),

            W(Topic.Time, "להתחיל הכול מההתחלה", "כאן הכול עוד לפנינו", d => { d.Start = Era.Beasts; d.Life += 0.2f; }, d => d.Start != Era.Beasts),
            W(Topic.Time, "לדלג לסוף", "כולם כבר הלכו. הבתים נשארו, והעצים נכנסו לגור בהם", d => { d.Start = Era.After; d.Life += 0.2f; }, d => d.Start != Era.After),
            W(Topic.Time, "לגור עם האדם הקדמון", "המדורה הראשונה דולקת, והממותות עוברות ליד", d => { d.Start = Era.Stone; d.Folk = Dna.People; d.Tech -= 0.3f; }, d => d.Start != Era.Stone),
            W(Topic.Time, "להאריך את ימי המקדשים", "המקדשים מעולם לא נפלו", d => { d.Start = Era.Ancient; d.Tech -= 0.2f; d.Biome = d.Heat > 0 ? Dna.Desert : d.Biome; }, d => d.Start != Era.Ancient),
            W(Topic.Time, "למחוק את אתמול", "אתמול נמחק, ואיתו היקום שהיה מחובר אליו", d => { d.Strange += 0.6f; d.Hue += 0.5f; }, null, true),

            W(Topic.War, "לעשות שלום", "השלום החזיק. אפילו החומות נשארו פתוחות", d => { d.Peace = 1; d.Life += 0.2f; }, d => d.Peace < 0.9f),
            W(Topic.War, "להילחם עד הסוף", "הקרב נגמר בלי מנצחים. היקום ההוא נשרף, וכאן עוד זוכרים", d => { d.Peace = -1; d.Heat += 0.2f; }, null, true),
            W(Topic.War, "לבנות חומה גבוהה", "מאחורי החומה המשיכו לבנות, קומה על קומה", d => { d.Peace -= 0.3f; d.Tech += 0.4f; d.Land = Dna.Terraces; }),
            W(Topic.War, "להתפזר לכל הכיוונים", "כולם התפזרו, והחול כיסה את השבילים", d => { d.Biome = Dna.Desert; d.Land = Dna.Dunes; d.Folk = Dna.Nobody; }, d => d.Biome != Dna.Desert),
            W(Topic.War, "להחליף את החרבות בכלי נגינה", "הצבאות הפכו לתזמורות, והעולם נעשה קצת פחות הגיוני", d => { d.Peace += 0.7f; d.Strange += 0.4f; }),
        };

        static readonly (Topic Topic, string Text, Func<Dna, bool> When)[] scenes =
        {
            (Topic.Fire, "מתחת לשער הקרקע חמה, ועשן דק עולה ממנה.", null), (Topic.Fire, "ניצוץ אחד נשאר מהלילה שעבר, והוא לא נכבה.", null), (Topic.Fire, "ההר מאחורי השער נוהם, ואבנים מתגלגלות ממנו.", null),
            (Topic.Folk, "ליד השער מחכה ביצה גדולה מאוד, והיא זזה.", null), (Topic.Folk, "מישהו השאיר ליד השער מפתח של עיר שלמה.", d => d.Folk != Dna.Nobody), (Topic.Folk, "שקט מדי כאן. עקבות קטנות מקיפות את השער.", null),
            (Topic.Sky, "ירח שני עלה היום, קרוב מדי.", null), (Topic.Sky, "ליד השער עומד מנוף, ועליו כתוב: שמיים.", null), (Topic.Sky, "האבנים ליד השער מרחפות קצת מעל האדמה.", null),
            (Topic.Machine, "בין העמודים עומדת מכונה ישנה, וכפתור אחד בה מהבהב.", null), (Topic.Machine, "המכונה שואלת שאלה, ומחכה לתשובה.", d => d.Tech > 0), (Topic.Machine, "מצאנו מכונה שהגיעה לכאן מיקום אחר.", null),
            (Topic.Nature, "על סף השער מונח זרע זוהר.", null), (Topic.Nature, "הענפים סגרו על השער, והם ממשיכים לגדול.", d => d.Life > 0.3f), (Topic.Nature, "עלה אחד נושר מול השער, ולא מגיע לקרקע.", null),
            (Topic.Deep, "ליד השער נפתח בור, ומשהו נושם בתוכו.", null), (Topic.Deep, "המים ליד השער יורדים לתוך סדק באדמה.", null), (Topic.Deep, "מתחת לשער יש דלת נוספת, והיא פונה למטה.", null),
            (Topic.Time, "השעון שעל השער עצר, ומחכה שמישהו יכוון אותו.", null), (Topic.Time, "בצד השני של השער רואים את אותו המקום, לפני אלפי שנים.", null), (Topic.Time, "מישהו כתב על השער: כבר היית כאן.", null),
            (Topic.War, "שני צבאות עומדים משני צידי השער.", d => d.Folk != Dna.Nobody), (Topic.War, "חרב תקועה באבן שליד השער.", null), (Topic.War, "מעבר לשער נשמעים תופים, והם מתקרבים.", null),
        };

        static float Fit(Taste taste, float[] v) { float s = 0; for (int i = 0; i < v.Length; i++) s += taste.Likes[i] * v[i]; return s; }
        /// <summary>What a wish would change here, as numbers.</summary>
        static float[] Change(Dna d, Wish w)
        {
            var after = d.Clone(); w.Do(after); var a = d.Traits(); var b = after.Traits(); var v = new float[8];
            for (int i = 0; i < 7; i++) v[i] = Mathf.Clamp(b[i] - a[i], -1, 1);
            v[7] = w.Destroy ? 1 : -0.1f; return v;
        }

        public static Offer Ask(Universe u, Taste taste)
        {
            var dice = new Dice(Dice.Mix(u.Dna.Seed, 77 + u.Forks)); var d = u.Dna;
            var fit = scenes.Where(s => s.When == null || s.When(d)).ToList();
            bool past = taste.Back > taste.Forward * 1.3f;      // someone who likes to go back gets more questions about time
            var scene = fit[dice.Weighted(fit.Select(s => s.Topic == Topic.Time && past ? 2.5f : s.Topic == Topic.War && d.Peace < 0 ? 2 : 1f).ToList())];
            // Every universe but the first offers a way to lose it from time to time; the first two gates stay gentle.
            var open = Wishes.Where(w => (w.When == null || w.When(d)) && !(w.Destroy && (u.Chapter < 2 || u.Ruined))).ToList();
            float Fresh(Wish w) => taste.Used.Contains(w.Id) ? 0.06f : 1;
            var got = new List<Wish>(); int wanted = u.Chapter >= 3 && dice.Chance(0.5f) ? 3 : 2;
            for (int k = 0; k < wanted; k++)
            {
                // First what suits the player, then the opposite, then anything at all.
                float sign = k == 0 ? 1.2f : k == 1 ? -0.8f : 0;
                var weights = open.Select(w => got.Contains(w) || got.Any(g => Same(d, g, w)) ? 0 : Fresh(w) * (w.Topic == scene.Topic ? 1 : k == 2 ? 0.05f : 0.004f) * Mathf.Exp(sign * Mathf.Clamp(Fit(taste, Change(d, w)), -2, 2))).ToList();
                got.Add(open[dice.Weighted(weights)]);
            }
            return new Offer { Scene = scene.Text, Wishes = got.ToArray() };
        }
        /// <summary>Two answers must not lead to the same land.</summary>
        static bool Same(Dna d, Wish a, Wish b) { var x = d.Clone(); a.Do(x); var y = d.Clone(); b.Do(y); return x.Biome != d.Biome && x.Biome == y.Biome; }

        /// <summary>The player chose: move the taste towards the answer, away from the others.</summary>
        public static void Learn(Taste taste, Dna d, Offer offer, int option)
        {
            var mine = Change(d, offer.Wishes[option]);
            foreach (var w in offer.Wishes)
            {
                var other = Change(d, w); for (int i = 0; i < 8; i++) taste.Likes[i] = Mathf.Clamp(taste.Likes[i] + 0.35f * (mine[i] - other[i]) / (offer.Wishes.Length - 1), -2, 2);
                taste.Used.Remove(w.Id); taste.Used.Add(w.Id);
            }
            while (taste.Used.Count > 16) taste.Used.RemoveAt(0);
        }

        // ---------- the next universe ----------
        // Where every land feels at home: heat, life, strangeness.
        static readonly Vector3[] home = { new Vector3(0, 0.6f, 0), new Vector3(-0.2f, 1, 0.1f), new Vector3(0.9f, 0.1f, 0.1f), new Vector3(-0.9f, 0.2f, 0.1f), new Vector3(-0.1f, 0.7f, 0.8f), new Vector3(-0.4f, 0, 1), new Vector3(1, -0.1f, 0.3f), new Vector3(0.6f, 1.1f, 0.2f), new Vector3(0.3f, 0.7f, 1), new Vector3(0, 0.6f, 0.4f) };

        public static Universe First()
        {
            var u = new Universe { Id = 1, Tale = "כאן הכול מתחיל. כל בחירה בשער תיצור מכאן יקום חדש", Seen = true };
            u.Name = "העמק הראשון"; u.T = Era.Start(u.Dna.Start); return u;
        }

        public static Universe Child(Universe from, Offer offer, int option, int id)
        {
            var w = offer.Wishes[option]; var d = from.Dna.Clone(); var dice = new Dice(Dice.Mix(Dice.Mix(from.Dna.Seed, w.Id + 1), from.Forks * 7 + option));
            int start = d.Start; int now = from.Age; d.Start = -1; w.Do(d);
            if (d.Start < 0) d.Start = now >= Era.After ? start : Mathf.Clamp(now, Era.Beasts, Era.Future);
            d.Seed = dice.Int(int.MaxValue / 2) + 1;
            d.Peace = Mathf.Clamp(d.Peace, -1, 1); d.Tech = Mathf.Clamp(d.Tech, -1, 1); d.Life = Mathf.Clamp(d.Life, 0.05f, 1); d.Heat = Mathf.Clamp(d.Heat * 0.85f, -1, 1);
            d.Strange = Mathf.Clamp(d.Strange * 0.92f, 0, 1); d.Gravity = Mathf.Clamp(d.Gravity, 0.42f, 1); d.Giant = Mathf.Clamp01(d.Giant * 0.9f);
            d.Hue = Mathf.Repeat(d.Hue + dice.Range(-0.08f, 0.08f) * (1 + 2 * d.Strange), 1);
            // The answer did not name a land: the new world drifts to one that suits it, but not to the old one.
            if (d.Biome == from.Dna.Biome)
            {
                var me = new Vector3(d.Heat, d.Life, d.Strange); int old = from.Dna.Biome;
                d.Biome = dice.Weighted(home.Select((h, i) => i == old ? 0.02f : Mathf.Exp(-2.2f * (h - me).sqrMagnitude)).ToList());
            }
            if (d.Land == from.Dna.Land) d.Land = d.Biome == Dna.Desert ? Dna.Dunes : d.Biome == Dna.Volcano ? dice.Of(Dna.Craters, Dna.Ridges) : dice.Int(5);
            return new Universe { Id = id, Parent = from.Id, Chapter = from.Chapter + 1, Dna = d, Tale = w.Tale, Choice = w.Text, Name = Name(d, dice), T = Era.Start(d.Start) };
        }

        static readonly string[][] lands =
        {
            new[] { "עמק הדשא", "ארץ הגבעות", "שדות הרוח" }, new[] { "היער העמוק", "ארץ האורנים", "יער הצללים" }, new[] { "ים החול", "ארץ הדיונות", "המדבר הלבן" }, new[] { "ארץ הקרח", "עמק השלג", "החורף הארוך" },
            new[] { "יער הפטריות", "עמק הנבגים", "ארץ הכובעים" }, new[] { "ארץ הגבישים", "עמק הזכוכית", "שדות הקוורץ" }, new[] { "ארץ האפר", "עמק הלבה", "ההרים הבוערים" }, new[] { "הג'ונגל הגדול", "ארץ השורשים", "יער הגשם" },
            new[] { "הים היבש", "עמק האלמוגים", "ארץ הקונכיות" }, new[] { "ארץ השלכת", "עמק הזהב", "הסתיו הנצחי" },
        };
        static string Name(Dna d, Dice dice)
        {
            var more = new List<string>();
            if (d.Folk == Dna.Robots) more.Add("של הרובוטים"); if (d.Folk == Dna.Dinos) more.Add("של הדינוזאורים"); if (d.Folk == Dna.Fungi) more.Add("של עם הפטריות"); if (d.Folk == Dna.Nobody) more.Add("בלי אף אחד");
            if (d.Gravity < 0.7f) more.Add("בלי משקל"); if (d.Giant > 0.5f) more.Add("של הענקים"); if (d.Peace < -0.4f) more.Add("אחרי המלחמה"); if (d.Peace > 0.8f) more.Add("בזמן שלום");
            if (d.Strange > 0.7f) more.Add("מהצד השני של החלום"); if (d.Tech > 0.7f) more.Add("ממחר"); if (d.Tech < -0.6f) more.Add("בלי מכונות");
            more.AddRange(new[] { "שמעבר לשער", "בין שתי שניות", "ליד סוף המפה", "עם שני ירחים", "בלי שעונים", "של יום אתמול" });
            return dice.Of(lands[d.Biome]) + " " + more[dice.Int(Mathf.Min(more.Count, more.Count > 6 ? more.Count - 5 : more.Count))];
        }
    }
}
