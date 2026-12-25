using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>What people say. No questions and no quizzes: they tell what happened to their world, and why.</summary>
    public partial class Simulation
    {
        public string Said; public BeastDef Teller; int told;
        /// <summary>The person next to the player, if there is one.</summary>
        public BeastDef Listener()
        {
            BeastDef best = null; float near = 3; var me = new Vector2(Pos.x, Pos.z);
            foreach (var b in Level.Beasts) if (b.Talks && (b.Lot == null || b.Lot.Now > 0.9f) && (b.Eras & Age) != 0) { float d = (b.At(Clock) - me).magnitude; if (d < near) { near = d; best = b; } }
            return best;
        }
        string Voice()
        {
            bool east = Land.Dna.Near > 0; float ours = east ? S.WaterE : S.WaterW, theirs = east ? S.WaterW : S.WaterE; string across = east ? "המערבית" : "המזרחית";
            var all = new System.Collections.Generic.List<string>();
            if (ours < -2) all.Add("הנהר שלנו יבש. סלע ענק התגלגל וחסם אותו. בלי מים כולם עוזבים.");
            if (ours > -0.5f) all.Add("הסלע חסם את הזרוע השנייה, וכל המים באים אלינו. העיר גדלה והמגדל עולה כל שנה!");
            if (S.Giant > 0.5f && T < History.Doom) all.Add(T > 2090 ? "האדמה בדרום רועדת. מתחתיה ישן ענק, ויום אחד הוא יקום ויבוא לכאן." : "בסיפורים הישנים יש ענק שישן מתחת לאדמה בדרום.");
            if (S.Giant < 0.5f) all.Add("הענק שבדרום איננו! עכשיו אין מה שיהרוס את העיר.");
            if (theirs > -2 && Mathf.Abs(S.FallX) < 0.9f) all.Add("אנחנו לא מגיעים לגדה " + across + ". אם עמוד האבן היה נופל על הנהר, הוא היה גשר.");
            if (S.Colony > 0.3f) all.Add("עמוד האבן נפל בדיוק על הנהר, ועברנו על גביו. עכשיו יש כפר גם מעבר למים.");
            if (theirs < -2) all.Add("הזרוע " + across + " יבשה. אפשר ללכת על הקרקעית, אבל שם כבר לא גדל כלום.");
            if (S.Trees.Any(h => h > 6)) all.Add("העץ הגבוה הזה? מישהו שתל אותו לפני דורות. הילדים מטפסים עליו עד למעלה.");
            if (ours > -2 && ours < -0.5f) all.Add("בראש הגבעה בצפון עומד סלע על קצהו, בדיוק מעל המקום שבו הנהר מתפצל. דחיפה אחת, וזרוע שלמה תיחסם.");
            all.Add("פעם, בתקופה הקרה, הנהר קפא ואבותינו הלכו עליו."); return all[told++ % all.Count];
        }
    }
}
