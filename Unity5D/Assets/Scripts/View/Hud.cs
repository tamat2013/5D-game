using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>All UI, built in code with UI Toolkit. Texts are Hebrew, right to left. Only what is needed now is on the screen.</summary>
    public class Hud
    {
        static readonly Color Panel = new Color(1, 1, 1, 0.8f), Line = Color.white, Ink = new Color(0.13f, 0.14f, 0.32f), Dim = new Color(0.36f, 0.4f, 0.58f),
            Blue = new Color(0.13f, 0.5f, 0.95f), Violet = new Color(0.55f, 0.3f, 0.92f), Red = new Color(1, 0.36f, 0.28f), Night = new Color(0.17f, 0.2f, 0.45f);
        const float RowH = 26;

        readonly GameView game;
        readonly VisualElement play, flash, clock, dial, lines, rows, draw, powers, menu, win, settings, aim;
        readonly Label crystals, goal, rate, prompt, toast, winText;
        readonly Label[] chips = new Label[4]; readonly Button[] modes = new Button[2]; readonly Button resume, toy, real, first, third, view;
        bool mirrored; float toastLeft, flashA, practice; int lesson; string mapKey = "";

        public Hud(VisualElement root, GameView game)
        {
            this.game = game;
            root.languageDirection = LanguageDirection.RTL;
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.style.color = Ink; root.style.fontSize = 18; root.style.flexGrow = 1;

            play = Fill(root); play.pickingMode = PickingMode.Ignore;
            flash = Fill(root); flash.pickingMode = PickingMode.Ignore;

            var info = Box(play, 24, null, 24, null, 290);
            crystals = Text(info, 26, true); goal = Text(info, 16); goal.style.color = Dim;

            // The clock: the hand shows the hour, the arc shows where time is going and how fast.
            clock = Box(play, 24, 24, null, null, 176); clock.style.alignItems = Align.Center;
            dial = new VisualElement { pickingMode = PickingMode.Ignore }; dial.style.width = dial.style.height = 124; dial.style.flexShrink = 0; dial.generateVisualContent += DrawClock; clock.Add(dial);
            rate = Text(clock, 17, true); rate.style.unityTextAlign = TextAnchor.MiddleCenter;

            lines = Box(play, 236, 24, null, null, 250);
            var lt = Text(lines, 15, true); lt.text = "קווי הזמן: T עובר ביניהם";
            rows = new VisualElement(); lines.Add(rows); draw = new VisualElement { pickingMode = PickingMode.Ignore }; draw.generateVisualContent += DrawLines;

            powers = new VisualElement { pickingMode = PickingMode.Ignore }; var ps = powers.style; ps.position = Position.Absolute; ps.right = 24; ps.bottom = 24; play.Add(powers);
            var names = new[] { "Shift   לצאת מהעולם: לעבור קירות ולעוף", "F   להושיט יד לתוך דבר סגור", "E   להסתובב", "Q   לשנות גודל" };
            for (int i = 0; i < 4; i++) { chips[i] = Text(powers, 16, true); Frame(chips[i], 12); chips[i].text = names[i]; chips[i].style.marginTop = 6; chips[i].style.width = 330; }

            var center = new VisualElement { pickingMode = PickingMode.Ignore };
            center.style.position = Position.Absolute; center.style.left = 0; center.style.right = 0; center.style.bottom = 40; center.style.alignItems = Align.Center; play.Add(center);
            toast = Card(center, 20); prompt = Card(center, 21);

            aim = new VisualElement { pickingMode = PickingMode.Ignore }; var a = aim.style; a.position = Position.Absolute; a.left = a.top = Length.Percent(50); a.width = a.height = 7; a.marginLeft = a.marginTop = -3.5f;
            a.backgroundColor = new Color(1, 1, 1, 0.85f); a.borderTopLeftRadius = a.borderTopRightRadius = a.borderBottomLeftRadius = a.borderBottomRightRadius = 4; play.Add(aim);
            var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.position = Position.Absolute; top.style.left = top.style.right = 0; top.style.top = 18; top.style.alignItems = Align.Center; play.Add(top);
            view = Btn(top, "", game.ToggleView, new Color(0.13f, 0.14f, 0.32f, 0.55f)); view.style.fontSize = 15; view.style.paddingTop = view.style.paddingBottom = 6;

            win = Cover(root); winText = Text(win, 38, true); winText.style.unityTextAlign = TextAnchor.MiddleCenter;
            Btn(win, "לשחק שוב", game.Again); Btn(win, "תפריט", game.OpenMenu);

            menu = Cover(root);
            var head = Text(menu, 110, true); head.text = "5D"; head.style.color = new Color(1, 0.42f, 0.2f); head.style.marginBottom = 10;
            var two = new VisualElement(); two.style.flexDirection = FlexDirection.RowReverse; menu.Add(two);
            for (int i = 0; i < 2; i++) { int mode = i; modes[i] = Btn(two, "", () => game.Load(mode), i == 0 ? Blue : Violet); var s = modes[i].style; s.width = 440; s.height = 190; s.whiteSpace = WhiteSpace.Normal; s.fontSize = 30; s.marginLeft = s.marginRight = 12; }
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.RowReverse; row.style.marginTop = 26; menu.Add(row); var soft = new Color(0.13f, 0.14f, 0.32f, 0.75f);
            resume = Btn(row, "המשך  (Esc)", game.Resume, soft); Btn(row, "הגדרות", game.ToggleSettings, soft); Btn(row, "יציאה", Application.Quit, soft);

            settings = Cover(root); settings.style.backgroundColor = new Color(0.8f, 0.93f, 1, 0.35f);
            var card = new VisualElement(); Frame(card, 32); card.style.width = 640; settings.Add(card);
            Text(card, 34, true).text = "הגדרות";
            var g = Text(card, 20, true); g.text = "סגנון גרפי"; g.style.marginTop = 14;
            var styles = new VisualElement(); styles.style.flexDirection = FlexDirection.RowReverse; card.Add(styles);
            toy = Choice(styles, "כיפי", "חלק, עדין וצבעוני", () => game.SetStyle(false)); real = Choice(styles, "היפר־ריאליסטי", "הכי מפורט, כבד יותר למחשב", () => game.SetStyle(true));
            var cam = Text(card, 20, true); cam.text = "מבט  (V בזמן המשחק)"; cam.style.marginTop = 14;
            var views = new VisualElement(); views.style.flexDirection = FlexDirection.RowReverse; card.Add(views);
            first = Choice(views, "גוף ראשון", "רואים מהעיניים של הדמות", () => game.FirstPerson = true); third = Choice(views, "גוף שלישי", "רואים את הדמות מאחור", () => game.FirstPerson = false);
            var v = Text(card, 20, true); v.text = "עוצמת הקול"; v.style.marginTop = 14;
            var slider = new Slider(0, 1) { value = AudioListener.volume, focusable = false }; slider.languageDirection = LanguageDirection.LTR; slider.RegisterValueChangedCallback(e => game.SetVolume(e.newValue)); card.Add(slider);
            var back = Btn(card, "חזרה  (Esc)", game.ToggleSettings); back.style.marginTop = 24; back.style.alignSelf = Align.Center;
        }

        Button Choice(VisualElement parent, string name, string about, System.Action pick)
        {
            var b = Btn(parent, $"{name}\n<size=14>{about}</size>", pick); b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.height = 92; b.style.whiteSpace = WhiteSpace.Normal;
            b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 5; return b;
        }
        static void Mark(Button b, bool on)
        { var c = on ? new Color(1, 0.6f, 0.1f) : Color.clear; var s = b.style; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c; s.opacity = on ? 1 : 0.85f; }

        // ---------- small helpers ----------
        static VisualElement Fill(VisualElement parent)
        { var e = new VisualElement(); e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; parent.Add(e); return e; }
        static VisualElement Cover(VisualElement parent)
        { var e = Fill(parent); e.style.backgroundColor = new Color(0.8f, 0.93f, 1, 0.62f); e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; return e; }
        static void Frame(VisualElement e, float pad)
        {
            var s = e.style; s.backgroundColor = Panel; s.paddingLeft = s.paddingRight = pad; s.paddingTop = s.paddingBottom = pad * 0.7f;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 16;
            s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 2; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = Line;
        }
        static VisualElement Box(VisualElement parent, float? top, float? left, float? right, float? bottom, float width)
        {
            var e = new VisualElement(); Frame(e, 16); e.style.position = Position.Absolute; e.style.width = width;
            if (top.HasValue) e.style.top = top.Value; if (left.HasValue) e.style.left = left.Value;
            if (right.HasValue) e.style.right = right.Value; if (bottom.HasValue) e.style.bottom = bottom.Value;
            parent.Add(e); return e;
        }
        static Label Text(VisualElement parent, int size, bool bold = false)
        {
            var l = new Label(); l.style.fontSize = size; l.style.whiteSpace = WhiteSpace.Normal; l.style.unityTextAlign = TextAnchor.MiddleRight;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold; parent.Add(l); return l;
        }
        static Label Card(VisualElement parent, int size)
        { var l = Text(parent, size); Frame(l, 18); l.style.maxWidth = 760; l.style.marginTop = 10; l.style.unityTextAlign = TextAnchor.MiddleCenter; return l; }
        static Button Btn(VisualElement parent, string text, System.Action click, Color? back = null)
        {
            var normal = back ?? Blue; var hover = Color.Lerp(normal, Color.white, 0.25f);
            var b = new Button(click) { text = text }; Frame(b, 16); b.style.backgroundColor = normal; b.style.color = Color.white; b.style.fontSize = 18; b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.marginTop = b.style.marginBottom = b.style.marginLeft = b.style.marginRight = 6; b.focusable = false;
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = hover); b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = normal);
            parent.Add(b); return b;
        }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // ---------- events ----------
        public void Started() { mapKey = ""; toastLeft = practice = 0; lesson = GameView.IsDone(game.Mode) ? 99 : 0; }
        public void OnEvent(GameEvent e)
        {
            string s = e switch {
                GameEvent.Fork => "הזמן התפצל! בקו זמן אחר בחרת אחרת. T עובר ביניהם",
                GameEvent.Splash => "המים סחפו אותך חזרה לחוף",
                GameEvent.Press => "נפתח!",
                GameEvent.Shard => game.Sim.PortalOpen ? "זה היה הגביש האחרון! השער נפתח מתחת לעמוד האור הירוק" : $"גביש! נשארו {game.Sim.Level.Shards.Length - game.Sim.Shards.Count}", _ => null };
            if (s != null) { toast.text = s; toastLeft = 4; }
            if (e == GameEvent.Fork || e == GameEvent.Shift) flashA = 0.45f;
        }

        // ---------- every frame ----------
        public void Refresh(float dt)
        {
            var sim = game.Sim; var color = WorldView.ColorOf(sim.Current); bool four = sim.Level.FourD;
            Show(menu, game.InMenu && !game.SettingsOpen); Show(settings, game.InMenu && game.SettingsOpen); Show(win, sim.Won && !game.InMenu); Show(play, !game.InMenu && !sim.Won);
            Mark(toy, !Look.Realistic); Mark(real, Look.Realistic); Mark(first, game.FirstPerson); Mark(third, !game.FirstPerson); Show(aim, game.FirstPerson); view.text = game.FirstPerson ? "V  מעבר לגוף שלישי" : "V  מעבר לגוף ראשון";
            flashA = Mathf.MoveTowards(flashA, 0, dt * 1.4f); flash.style.backgroundColor = new Color(color.r, color.g, color.b, flashA);
            if (game.InMenu)
            {
                string Star(int i) => GameView.IsDone(i) ? "  ★" : "";
                modes[0].text = $"המשחק הרגיל{Star(0)}\n<size=17>עולם פתוח. הצעדים שלך מזיזים את הזמן,\nוכל בחירה מפצלת אותו.</size>";
                modes[1].text = $"אורח מהממד הרביעי{Star(1)}\n<size=17>מה שאפשר לעשות לציור על דף,\nאתם יכולים לעשות לעולם הזה.</size>";
                Show(resume, sim.Started && !sim.Won); return;
            }
            if (sim.Won) { winText.text = four ? "כל הגבישים אצלך, והדרך הביתה לממד הרביעי פתוחה!" : $"הצלחת! נוצרו בדרך {sim.Timelines.Count} קווי זמן"; return; }

            crystals.text = $"גבישים: {sim.Shards.Count} מתוך {sim.Level.Shards.Length}"; goal.text = sim.PortalOpen ? "השער פתוח: עמוד האור הירוק" : "מתחת לעמודי האור הזהובים";
            Show(clock, !four); Show(powers, four);
            if (!four)
            {
                float r = sim.Rate; dial.MarkDirtyRepaint(); rate.text = Mathf.Abs(r) < 0.05f ? "הזמן עומד" : $"{(r > 0 ? "קדימה" : "אחורה")}  ×{Mathf.Abs(r):0.0}"; rate.style.color = Mathf.Abs(r) < 0.05f ? Dim : r > 0 ? Blue : Red;
            }
            else
            {
                float c = Mathf.Cos(sim.Xw), s = sim.Size; bool thin = Mathf.Abs(c) < 0.5f; Chip(0, sim.W > 0.1f); Chip(1, sim.Carried >= 0 || sim.Hand(out _) != HandAct.None); Chip(2, c < 0.5f); Chip(3, Mathf.Abs(s - 1) > 0.05f);
                chips[1].text = sim.Carried >= 0 ? "F   להניח את הכפפה בכל מקום" : "F   להושיט יד לתוך דבר סגור";
                chips[2].text = "E   להסתובב: " + (thin ? "דק כמו נייר" : c < 0 ? "תמונת ראי" : "רגיל"); chips[3].text = "Q   לשנות גודל: " + (s < 0.95f ? "קטן" : s > 1.05f ? "ענק" : "רגיל");
                if (sim.Mirrored && !mirrored) { toast.text = "התהפכת: ימין ושמאל התחלפו, אז כל העולם נראה כמו במראה"; toastLeft = 5; }
                mirrored = sim.Mirrored;
            }

            string say = Say(sim); Show(prompt, say != null); if (say != null) prompt.text = say;
            toastLeft -= dt; Show(toast, toastLeft > 0); Lesson(sim, dt); RefreshLines(sim);
        }
        void Chip(int i, bool on) { chips[i].style.backgroundColor = on ? Violet : Panel; chips[i].style.color = on ? Color.white : Ink; }

        /// <summary>One message at a time: first a choice, then something in reach, then the tutorial, then a hint about a crystal close by.</summary>
        string Say(Simulation sim)
        {
            var node = sim.NearNode(); if (node != null) return $"<b>{node.Label}</b>\n" + string.Join("\n", node.Options.Select((o, i) => $"<b>{i + 1}</b>   {o}"));
            if (sim.NoRoom) return sim.Phased ? "יש כאן משהו. זזים קצת כדי לחזור לעולם" : "אין כאן מספיק מקום. זזים קצת";
            string hand = sim.Hand(out _) switch { HandAct.Crystal => "<b>F</b>  להושיט יד סביב הדופן ולקחת את הגביש", HandAct.Press => "<b>F</b>  לשלוח אצבע לכל כפתור, בבת אחת",
                HandAct.Take => "<b>F</b>  להוציא את הכפפה מהעולם", HandAct.Fit => "<b>F</b>  להניח את הכפפה במקום שלה", HandAct.Wrong => "הכפפה והמקום הם תמונות ראי, כמו יד ימין ויד שמאל.\n<b>E, E</b>  להתהפך דרך הממד הרביעי", _ => null };
            if (hand != null) return hand;
            var lessons = sim.Level.FourD ? visitor : walker; if (lesson < lessons.Length) return lessons[lesson];
            for (int i = 0; i < sim.Level.Shards.Length; i++) { var s = sim.Level.Shards[i]; if (!sim.Shards.Contains(i) && !string.IsNullOrEmpty(s.Hint) && (sim.Pos - s.HintAt).magnitude < s.HintR) return s.Hint; }
            return null;
        }
        static readonly string[] walker = {
            "<b>W</b>  הולכים קדימה: הזמן מתקדם. כדאי להסתכל על השעון ועל השמש", "<b>S</b>  הולכים אחורה: הזמן חוזר אחורה", "<b>A / D</b>  הולכים הצידה: הזמן עומד במקום",
            "<b>Shift</b>  רצים: מהר יותר, אז גם הזמן מהיר יותר", "7 גבישים מפוזרים בעולם, מתחת לעמודי האור. אפשר ללכת לכל מקום" };
        static readonly string[] visitor = {
            "קו על דף לא עוצר אצבע: מרימים אותה ומניחים מעבר לו.\nכאן הקירות הם הקו. מחזיקים <b>Shift</b> והולכים",
            "מחוץ לעולם אין כוח משיכה: מחזיקים <b>Shift</b>, מסתכלים למעלה והולכים", "יש בעיר 10 גבישים סגורים, וכל אחד דורש כוח אחר.\nקיר סגול סגור גם בממד הרביעי" };
        /// <summary>A lesson ends when the player did what it says for a moment.</summary>
        void Lesson(Simulation sim, float dt)
        {
            float speed = new Vector2(sim.Vel.x, sim.Vel.z).magnitude, r = sim.Rate; bool did, four = sim.Level.FourD;
            if (four) did = lesson == 0 ? sim.Phased : lesson != 1 || sim.Phased && sim.Vel.y > 1; else did = lesson switch { 0 => r > 0.4f, 1 => r < -0.4f, 2 => speed > 2 && Mathf.Abs(r) < 0.25f, 3 => Mathf.Abs(r) > 1.2f, _ => true };
            if (did) practice += dt; if (practice > (four ? lesson < 2 ? 0.4f : 9 : lesson == 4 ? 8 : 1.4f)) { practice = 0; lesson++; }
        }

        void RefreshLines(Simulation sim)
        {
            Show(lines, !sim.Level.FourD && sim.Timelines.Count > 1); string key = sim.Current.Id + ":" + sim.Timelines.Count + ":" + sim.Timelines.Sum(t => t.Choices.Count); draw.MarkDirtyRepaint();
            if (key == mapKey) return;
            mapKey = key; rows.Clear(); rows.style.height = sim.Timelines.Count * RowH;
            rows.Add(draw); draw.style.position = Position.Absolute; draw.style.left = draw.style.top = draw.style.bottom = 0; draw.style.right = 122;
            for (int i = 0; i < sim.Timelines.Count; i++)
            {
                var t = sim.Timelines[i]; var last = sim.Level.Nodes.Where(n => t.Choices.ContainsKey(n.Id)).OrderBy(n => t.Choices[n.Id].T).LastOrDefault();
                var l = Text(rows, 13, t == sim.Current); l.text = last == null ? "לפני הבחירה" : last.Options[t.Choices[last.Id].Option]; l.style.position = Position.Absolute; l.style.right = 0; l.style.top = i * RowH; l.style.width = 118; l.style.height = RowH; l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden;
            }
        }

        /// <summary>Time runs left to right, every row is a timeline, and forks connect parent to child.</summary>
        void DrawLines(MeshGenerationContext ctx)
        {
            var sim = game.Sim; var p = ctx.painter2D; float w = draw.resolvedStyle.width - 16; if (float.IsNaN(w) || w <= 0) return;
            float lo = Mathf.Min(sim.T, 0, sim.Timelines.Min(t => t.ForkT)), hi = Mathf.Max(sim.T, lo + 10, sim.Timelines.Max(t => t.ForkT) + 4);
            Vector2 At(int row, float t) => new Vector2(8 + w * Mathf.InverseLerp(lo, hi, t), (row + 0.5f) * RowH);
            for (int i = 0; i < sim.Timelines.Count; i++)
            {
                var t = sim.Timelines[i]; var c = WorldView.ColorOf(t); bool here = t == sim.Current; int parent = sim.Timelines.FindIndex(x => x.Id == t.Parent);
                p.strokeColor = here ? c : new Color(c.r, c.g, c.b, 0.55f); p.lineWidth = here ? 5 : 3; p.BeginPath();
                if (parent >= 0) { p.MoveTo(At(parent, t.ForkT)); p.LineTo(At(i, t.ForkT)); } else p.MoveTo(At(i, lo));
                p.LineTo(At(i, hi)); p.Stroke(); if (here) Dot(p, At(i, sim.T), 6, Ink);
            }
        }
        static void Dot(Painter2D p, Vector2 at, float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }

        /// <summary>A 24 hour dial with noon at the top. The arrow around it grows with the speed of time.</summary>
        void DrawClock(MeshGenerationContext ctx)
        {
            var sim = game.Sim; var p = ctx.painter2D; var c = new Vector2(62, 62); const float r = 44; float now = sim.Hour / 24 * 360 + 90, go = Mathf.Clamp(sim.Rate * 75, -160, 160); Vector2 On(float a, float d) => c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * d;
            void Half(float from, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, from, from + 180); p.ClosePath(); p.Fill(); }
            Half(180, new Color(0.55f, 0.85f, 1)); Half(0, Night); Dot(p, On(-90, 29), 7, new Color(1, 0.8f, 0.25f)); Dot(p, On(90, 29), 6, new Color(0.9f, 0.93f, 1)); Dot(p, On(90, 29) + new Vector2(3, -2), 5, Night);
            p.lineCap = LineCap.Round; p.strokeColor = Color.white; p.lineWidth = 7; p.BeginPath(); p.MoveTo(c); p.LineTo(On(now, r - 6)); p.Stroke(); p.strokeColor = Ink; p.lineWidth = 4; p.BeginPath(); p.MoveTo(c); p.LineTo(On(now, r - 6)); p.Stroke(); Dot(p, c, 5, Ink);
            if (Mathf.Abs(go) < 4) return;
            p.strokeColor = p.fillColor = go > 0 ? Blue : Red; p.lineWidth = 6; p.lineCap = LineCap.Butt; p.BeginPath(); p.Arc(c, r + 9, now, now + go, go > 0 ? ArcDirection.Clockwise : ArcDirection.CounterClockwise); p.Stroke();
            float end = now + go, tip = end + Mathf.Sign(go) * 15; p.BeginPath(); p.MoveTo(On(end, r + 1)); p.LineTo(On(tip, r + 9)); p.LineTo(On(end, r + 17)); p.ClosePath(); p.Fill();
        }
    }
}
