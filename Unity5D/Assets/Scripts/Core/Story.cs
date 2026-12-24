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

    public class Wish
    {
        public int Id; public Topic Topic; public string Text, Tale; public bool Destroy;
        public Action<Dna> Do; public Func<Dna, bool> When;
    }
    public enum Topic { Fire, Folk, Sky, Machine, Nature, Deep, Time, War }

    /// <summary>
    /// The storyteller: a small learning engine that runs inside the game. Every decision has a few ways to change the world; it picks the one that fits this
    /// universe and what the player liked until now, and builds the next universe from it and from all the earlier ones.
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

        static float Fit(Taste taste, float[] v) { float s = 0; for (int i = 0; i < v.Length; i++) s += taste.Likes[i] * v[i]; return s; }
        /// <summary>What a wish would change here, as numbers.</summary>
        static float[] Change(Dna d, Wish w)
        {
            var after = d.Clone(); w.Do(after); var a = d.Traits(); var b = after.Traits(); var v = new float[8];
            for (int i = 0; i < 7; i++) v[i] = Mathf.Clamp(b[i] - a[i], -1, 1);
            v[7] = w.Destroy ? 1 : -0.1f; return v;
        }

        /// <summary>What a decision does to the world: one of its wishes, the one that suits this universe and this player.</summary>
        public static Wish Pick(Universe u, End end, Taste taste)
        {
            var dice = new Dice(Dice.Mix(u.Dna.Seed, 77 + end.Id)); var d = u.Dna; var all = end.Wishes.Select(i => Wishes[i]).ToList();
            // The first universe is gentle, and a universe can end only once.
            var open = all.Where(w => (w.When == null || w.When(d)) && !(w.Destroy && (u.Chapter < 2 || u.Ruined))).ToList();
            if (open.Count == 0) open = all.Where(w => !w.Destroy).ToList(); if (open.Count == 0) open.Add(Wishes[24]);
            return open[dice.Weighted(open.Select(w => (taste.Used.Contains(w.Id) ? 0.1f : 1) * (w.Destroy ? 1.6f : 1) * Mathf.Exp(Mathf.Clamp(Fit(taste, Change(d, w)), -2, 2))).ToList())];
        }

        /// <summary>The player decided: move the taste towards this wish, away from the ones that were left.</summary>
        public static void Learn(Taste taste, Dna d, Wish wish, IList<Wish> others)
        {
            var mine = Change(d, wish);
            foreach (var w in others) { var other = Change(d, w); for (int i = 0; i < 8; i++) taste.Likes[i] = Mathf.Clamp(taste.Likes[i] + 0.35f * (mine[i] - other[i]) / others.Count, -2, 2); }
            taste.Used.Remove(wish.Id); taste.Used.Add(wish.Id); while (taste.Used.Count > 12) taste.Used.RemoveAt(0);
        }

        // ---------- the next universe ----------
        // Where every land feels at home: heat, life, strangeness.
        static readonly Vector3[] home = { new Vector3(0, 0.6f, 0), new Vector3(-0.2f, 1, 0.1f), new Vector3(0.9f, 0.1f, 0.1f), new Vector3(-0.9f, 0.2f, 0.1f), new Vector3(-0.1f, 0.7f, 0.8f), new Vector3(-0.4f, 0, 1), new Vector3(1, -0.1f, 0.3f), new Vector3(0.6f, 1.1f, 0.2f), new Vector3(0.3f, 0.7f, 1), new Vector3(0, 0.6f, 0.4f) };

        public static Universe First()
        {
            var u = new Universe { Id = 1, Tale = "כאן הכול מתחיל", Seen = true };
            u.Name = "העמק הראשון"; u.T = Era.Start(u.Dna.Start); return u;
        }

        public static Universe Child(Universe from, End end, Wish w, int id, Taste taste, IEnumerable<int> recent)
        {
            var d = from.Dna.Clone(); var dice = new Dice(Dice.Mix(Dice.Mix(from.Dna.Seed, w.Id + 1), end.Id * 7 + from.Id));
            int now = Mathf.Clamp(from.Age, Era.Beasts, Era.Future); d.Start = -1; w.Do(d); end.Also?.Invoke(d); bool leap = d.Start >= 0; if (!leap) d.Start = now;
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
            return new Universe
            {
                Id = id, Parent = from.Id, Chapter = from.Chapter + 1, Dna = d, Tale = end.Tale + ". " + w.Tale, Choice = end.Text, Name = Name(d, dice), Option = end.Id, Born = Mathf.Max(1, from.T),
                T = leap ? Era.Start(d.Start) : from.T, Knot = Knots.Pick(from, from.Chapter + 1, dice, taste, recent),
            };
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
            more.AddRange(new[] { "שמעבר לבחירה", "בין שתי שניות", "ליד סוף המפה", "עם שני ירחים", "בלי שעונים", "של יום אתמול" });
            return dice.Of(lands[d.Biome]) + " " + more[dice.Int(Mathf.Min(more.Count, more.Count > 6 ? more.Count - 5 : more.Count))];
        }
    }
}
