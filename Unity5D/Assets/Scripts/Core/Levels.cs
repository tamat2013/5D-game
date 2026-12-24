using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    /// <summary>Every object is a pure function of world time and of the choices in the current timeline.</summary>
    public static class Levels
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Sin(float a) => Mathf.Sin(a);
        static float Cos(float a) => Mathf.Cos(a);

        static BoxDef Floor(float x0, float x1, float z0, float z1, Func<WorldState, bool> when = null) =>
            new BoxDef { Kind = Kind.Floor, P = V((x0 + x1) / 2, -0.5f, (z0 + z1) / 2), S = V(x1 - x0, 1, z1 - z0), When = when };
        static BoxDef Lift(Vector3 p, Vector3 s, Func<float, Vector3> move, Func<WorldState, bool> when = null) =>
            new BoxDef { Kind = Kind.Floor, P = p, S = s, Move = move, When = when };
        static BoxDef Wall(Kind kind, float x, float z0, float z1, float y0 = 0, float y1 = 5) =>
            new BoxDef { Kind = kind, P = V(x, (y0 + y1) / 2, (z0 + z1) / 2), S = V(1, y1 - y0, z1 - z0) };
        static BoxDef Door(float x, float half, Func<WorldState, bool> closed) =>
            new BoxDef { Kind = Kind.Wall4, P = V(x, 3.5f, 0), S = V(1, 7, 2 * half), When = closed, Door = true };
        static BoxDef Laser(Vector3 p, Vector3 s, Func<float, Vector3> move = null) => new BoxDef { Kind = Kind.Laser, P = p, S = s, Move = move };
        static BoxDef[] Slot(float x, float z, float half = 0.3f, float w = 7) =>
            new[] { Wall(Kind.Wall4, x, -w, z - half), Wall(Kind.Wall4, x, z + half, w) };
        /// <summary>Closed room of ordinary 3D walls: only a 4D being can get in.</summary>
        static BoxDef[] Vault(float x, float z)
        {
            BoxDef W(Vector3 p, Vector3 s) => new BoxDef { Kind = Kind.Wall, P = p, S = s };
            return new[] {
                W(V(x - 2, 1.5f, z), V(0.4f, 3, 4.4f)), W(V(x + 2, 1.5f, z), V(0.4f, 3, 4.4f)),
                W(V(x, 1.5f, z - 2), V(3.6f, 3, 0.4f)), W(V(x, 1.5f, z + 2), V(3.6f, 3, 0.4f)),
                W(V(x, 3.2f, z), V(4.4f, 0.4f, 4.4f)) };
        }
        static BoxDef[] Join(params object[] parts) =>
            parts.SelectMany(p => p is BoxDef b ? new[] { b } : (IEnumerable<BoxDef>)p).ToArray();

        public static readonly Level[] All =
        {
            // The regular game: 3 dimensions of space, time and timelines, with a normal 3D hero.
            new Level {
                Name = "תנועה היא זמן", Dim = "מימד 4: זמן", Law = TimeLaw.Flow, Abilities = Ability.None,
                Hint = "העולם זז רק כשאתה זז. עמדת? הזמן עצר. תכנן את הצעד הבא בנחת. על הרציף הנע המשך לזוז במקום, כדי שהזמן יזרום והוא יסיע אותך.",
                Boxes = Join(
                    Floor(-5, 14, -4, 4),
                    Laser(V(5, 1, 0), V(0.3f, 2, 3), t => V(0, 0, 2.5f * Sin(t * 1.5f))),
                    Laser(V(10, 1, 0), V(0.3f, 2, 3), t => V(0, 0, -2.5f * Sin(t * 2))),
                    Lift(V(20, -0.25f, 0), V(4, 0.5f, 5), t => V(-4 * Cos(t * 0.8f), 0, 0)),
                    Floor(26, 44, -4, 4),
                    Laser(V(36, 0.35f, 0), V(0.3f, 0.3f, 8))),
                Shards = new[] { V(31, 0, 2.5f) }, Portal = V(41, 0, 0),
            },
            new Level {
                Name = "כל האפשרויות", Dim = "מימד 5: קווי זמן", Law = TimeLaw.Flow, Abilities = Ability.Timelines, Spawn = V(-1, 0, 0),
                Hint = "ליד הצומת בחר 1, 2 או 3. הבחירות האחרות לא נעלמות: כל אחת קורית בקו זמן משלה. T עובר ביניהם, Tab פותח את המפה. הרסיסים נשארים איתך.",
                Nodes = new[] { new NodeDef { Id = "bridge", P = V(3, 0, 0), Label = "לאן ייבנה הגשר?", Options = new[] { "קדימה", "שמאלה", "ימינה" } } },
                Boxes = Join(
                    Floor(-7, 7, -7, 7),
                    Floor(7, 23, -1.5f, 1.5f, s => s.Choice("bridge") == 0), Floor(23, 31, -4, 4),
                    Floor(-1.5f, 1.5f, 7, 23, s => s.Choice("bridge") == 1), Floor(-4, 4, 23, 31),
                    Floor(-1.5f, 1.5f, -23, -7, s => s.Choice("bridge") == 2), Floor(-4, 4, -31, -23)),
                Shards = new[] { V(27, 0, 0), V(0, 0, 27), V(0, 0, -27) }, Portal = V(-5, 0, 0),
            },
            new Level {
                Name = "ההד שלך", Dim = "מימד 4 + 5", Law = TimeLaw.Flow, Abilities = Ability.Timelines,
                Hint = "הדלת פתוחה רק כשמישהו עומד על הלוח. עמוד עליו ולחץ R: תחזור לתחילת הזמן בקו חדש, וההד שלך יחזור על מה שעשית.",
                Plates = new[] { new PlateDef { Id = "a", P = V(4, 0, 3) }, new PlateDef { Id = "b", P = V(20, 0, -3) } },
                Boxes = Join(Floor(-6, 38, -5, 5), Door(13, 9, s => !s.Plate("a")), Door(26, 9, s => !s.Plate("b"))),
                Shards = new[] { V(30, 0, 2) }, Portal = V(35, 0, 0),
            },
            new Level {
                Name = "הזמן הוא מקום", Dim = "חוק: ציר", Law = TimeLaw.Axis, Abilities = Ability.Rewind | Ability.Shift,
                Hint = "הליכה קדימה מקדמת את הזמן, והליכה אחורה מחזירה אותו (אבל לא לפני 0). השער נפתח בזמן 5 והגשר מתפורר בזמן 10. מאיפה כדאי להתחיל?",
                Boxes = Join(Floor(-26, 30, -4, 4), Door(18, 8, s => s.T < 5), Floor(30, 42, -1.5f, 1.5f, s => s.T < 10), Floor(42, 52, -4, 4)),
                Shards = new[] { V(-14, 0, 0) }, Portal = V(48, 0, 0),
            },
            new Level {
                Name = "יחסות", Dim = "חוק: יחסות", Law = TimeLaw.Relativity, Abilities = Ability.None,
                Hint = "ככל שאתה מהיר יותר, הזמן בעולם איטי יותר. השער נסגר בזמן 3, אז אל תעצור! פספסת? Backspace מתחיל מחדש.",
                Boxes = Join(
                    Floor(-5, 56, -5, 5),
                    Laser(V(10, 1, 0), V(0.3f, 2, 3), t => V(0, 0, 3.4f * Sin(t * 5))),
                    Laser(V(24, 1, 0), V(0.3f, 2, 3), t => V(0, 0, 3.4f * Cos(t * 5))),
                    Door(36, 8, s => s.T > 3),
                    Laser(V(43, 1, 0), V(0.3f, 2, 4), t => V(0, 0, 3 * Sin(t * 6)))),
                Shards = new[] { V(16, 0, 3.5f), V(30, 0, -3.5f) }, Portal = V(51, 0, 0),
            },
            new Level {
                Name = "חמישה מימדים", Dim = "הכול ביחד", Law = TimeLaw.Flow, Abilities = Ability.Timelines, Spawn = V(-3, 0, 0),
                Hint = "הד על הלוח, בחירה בצומת, וזמן שזז רק איתך. כל מה שלמדת, ביחד.",
                Plates = new[] { new PlateDef { Id = "a", P = V(-3, 0, 4) } },
                Nodes = new[] { new NodeDef { Id = "wing", P = V(2, 0, 0), Label = "איזה אגף קיים?", Options = new[] { "שמאלי", "ימני" } } },
                Boxes = Join(
                    Floor(-6, 24, -6, 6),
                    Floor(0.5f, 3.5f, 6, 21, s => s.Choice("wing") == 0), Floor(-3, 7, 21, 31),
                    Floor(0.5f, 3.5f, -21, -6, s => s.Choice("wing") == 1), Floor(-3, 7, -31, -21),
                    Door(9, 9, s => !s.Plate("a")),
                    Laser(V(19, 1, 0), V(0.3f, 2, 5), t => V(0, 0, 3.5f * Sin(t * 1.3f))),
                    Lift(V(29, -0.25f, 0), V(4, 0.5f, 5), t => V(-3 * Cos(t * 0.8f), 0, 0)),
                    Floor(34, 52, -5, 5), Laser(V(40, 0.35f, 0), V(0.3f, 0.3f, 10))),
                Shards = new[] { V(2, 0, 26), V(2, 0, -26), V(45, 0, 3) }, Portal = V(49, 0, 0),
            },
            new Level {
                Name = "ארגז חול", Dim = "כל האפשרויות", Law = TimeLaw.Flow, Abilities = Ability.Timelines, Spawn = V(-2, 0, 0), Sandbox = true,
                Hint = "מגרש ניסויים: L מחליף את חוק הזמן. שני צמתים, שש מציאויות אפשריות, וכוח המשיכה הוא רק עוד בחירה.",
                Gravity = s => s.Choice("grav") == 1 ? 8 : s.Choice("grav") == 2 ? 40 : 22,
                Nodes = new[] {
                    new NodeDef { Id = "grav", P = V(3, 0, -5), Label = "מה כוח המשיכה?", Options = new[] { "רגיל", "חלש", "חזק" } },
                    new NodeDef { Id = "form", P = V(3, 0, 5), Label = "מה ייבנה?", Options = new[] { "מדרגות", "מעלית" } } },
                Boxes = Join(
                    Floor(-10, 24, -10, 10),
                    new BoxDef { Kind = Kind.Floor, P = V(12, 2, -6), S = V(4, 4, 4) },
                    Enumerable.Range(0, 4).Select(i => new BoxDef { Kind = Kind.Floor, P = V(10 + i * 2, 0.5f + i * 0.5f, 6), S = V(2, 1 + i, 4), When = s => s.Choice("form") == 0 }),
                    Lift(V(15, 0, 6), V(4, 0.5f, 4), t => V(0, 2.2f - 2.1f * Cos(t * 0.8f), 0), s => s.Choice("form") == 1),
                    new BoxDef { Kind = Kind.Floor, P = V(20, 2, 6), S = V(4, 4, 4) },
                    Laser(V(20, 1, -2), V(0.3f, 2, 3), t => V(0, 0, 4 * Sin(t)))),
                Shards = new[] { V(12, 4, -6), V(20, 4, 6), V(-6, 0, -6) }, Portal = V(22, 0, -7),
            },

            // Special mode: a geometric 4D hero in the 3D world, with every power.
            new Level {
                Name = "גוף ארבע־מימדי", Dim = "לומדים את הכוחות", Law = TimeLaw.Flow, Abilities = Ability.All,
                Hint = "הגוף שלך הוא צורה גאומטרית ב־4 מימדי מרחב (X,Y,Z,W), והעולם רואה רק חתך תלת־מימדי שלו. E מסובב אותך לצר, C לשטוח (Q ו־Z חזרה). Shift יוצא לציר W דרך קירות תכלת. F מושיט יד דרך W לתוך חדר סגור. קירות סגולים קיימים גם ב־W.",
                Boxes = Join(
                    Floor(-5, 50, -6, 6), Slot(8, 0), Wall(Kind.Wall4, 16, -7, 7, 0.5f, 5.5f),
                    Wall(Kind.Wall, 24, -9, 9, 0, 6), Vault(33, 0), Slot(41, 3)),
                Shards = new[] { V(12, 0, -3), V(33, 0, 0) }, Portal = V(46, 0, 0),
            },
            new Level {
                Name = "כל הכוחות", Dim = "גוף 4D + קווי זמן", Law = TimeLaw.Flow, Abilities = Ability.All, Spawn = V(-3, 0, 0),
                Hint = "גוף צר, גוף שטוח, יציאה ל־W, יד דרך W, הדים וקווי זמן. כל הכוחות, ביחד.",
                Plates = new[] { new PlateDef { Id = "a", P = V(-3, 0, 4) } },
                Nodes = new[] { new NodeDef { Id = "wing", P = V(2, 0, 0), Label = "איזה אגף קיים?", Options = new[] { "שמאלי", "ימני" } } },
                Boxes = Join(
                    Floor(-6, 24, -6, 6),
                    Floor(0.5f, 3.5f, 6, 21, s => s.Choice("wing") == 0), Floor(-3, 7, 21, 31), Vault(2, 26),
                    Floor(0.5f, 3.5f, -21, -6, s => s.Choice("wing") == 1), Floor(-3, 7, -31, -21),
                    Door(9, 9, s => !s.Plate("a")), Slot(14, -2, 0.3f, 9),
                    Laser(V(19, 1, 0), V(0.3f, 2, 5), t => V(0, 0, 3.5f * Sin(t * 1.3f))),
                    Lift(V(29, -0.25f, 0), V(4, 0.5f, 5), t => V(-3 * Cos(t * 0.8f), 0, 0)),
                    Floor(34, 52, -5, 5), Wall(Kind.Wall4, 40, -8, 8, 0.5f, 6)),
                Shards = new[] { V(2, 0, 26), V(2, 0, -26), V(45, 0, 3) }, Portal = V(49, 0, 0),
            },
            new Level {
                Name = "ארגז חול 4D", Dim = "כל הכוחות, בלי מטרה", Law = TimeLaw.Flow, Abilities = Ability.All, Spawn = V(-2, 0, 0), Sandbox = true,
                Hint = "מגרש ניסויים לגוף 4D: E/Q, C/Z, Shift ו־F. L מחליף את חוק הזמן, ושני צמתים בוחרים את המציאות.",
                Gravity = s => s.Choice("grav") == 1 ? 8 : s.Choice("grav") == 2 ? 40 : 22,
                Nodes = new[] {
                    new NodeDef { Id = "grav", P = V(3, 0, -5), Label = "מה כוח המשיכה?", Options = new[] { "רגיל", "חלש", "חזק" } },
                    new NodeDef { Id = "form", P = V(3, 0, 5), Label = "מה ייבנה?", Options = new[] { "מדרגות", "מעלית" } } },
                Boxes = Join(
                    Floor(-10, 24, -10, 10),
                    new BoxDef { Kind = Kind.Floor, P = V(12, 2, -6), S = V(4, 4, 4) },
                    Enumerable.Range(0, 4).Select(i => new BoxDef { Kind = Kind.Floor, P = V(10 + i * 2, 0.5f + i * 0.5f, 6), S = V(2, 1 + i, 4), When = s => s.Choice("form") == 0 }),
                    Lift(V(15, 0, 6), V(4, 0.5f, 4), t => V(0, 2.2f - 2.1f * Cos(t * 0.8f), 0), s => s.Choice("form") == 1),
                    new BoxDef { Kind = Kind.Floor, P = V(20, 2, 6), S = V(4, 4, 4) },
                    Vault(-6, -6), Vault(-6, 6),
                    Laser(V(20, 1, -2), V(0.3f, 2, 3), t => V(0, 0, 4 * Sin(t)))),
                Shards = new[] { V(12, 4, -6), V(20, 4, 6), V(-6, 0, -6) }, Portal = V(22, 0, -7),
            },
        };
    }
}
