using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>All UI, built in code with UI Toolkit. Texts are Hebrew, right to left. Only what is needed now is on the screen.</summary>
    public class Hud
    {
        public static readonly Color Panel = new Color(1, 1, 1, 0.8f), Line = Color.white, Ink = new Color(0.13f, 0.14f, 0.32f), Dim = new Color(0.36f, 0.4f, 0.58f),
            Blue = new Color(0.13f, 0.5f, 0.95f), Violet = new Color(0.55f, 0.3f, 0.92f), Red = new Color(1, 0.36f, 0.28f), Night = new Color(0.17f, 0.2f, 0.45f);

        readonly GameView game;
        readonly VisualElement play, flash, clock, dial, powers, menu, win, settings, aim, talk, foe, map;
        public readonly VerseMap Map; public readonly Library Worlds; readonly Label crystals, goal, rate, prompt, toast, winText, place, leaving, foeName, line, tKey; readonly Diagram diagram; readonly VisualElement near; readonly VisualElement[] hearts = new VisualElement[6];
        readonly Label[] chips = new Label[5]; readonly Button toy, real, first, third, view;
        bool mirrored; float toastLeft, flashA, practice, wonder; int lesson, era = -1; bool crossing, blocked; Universe door;

        public Hud(VisualElement root, GameView game)
        {
            this.game = game;
            root.languageDirection = LanguageDirection.RTL;
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.style.color = Ink; root.style.fontSize = 18; root.style.flexGrow = 1;

            play = Fill(root); play.pickingMode = PickingMode.Ignore;
            flash = Fill(root); flash.pickingMode = PickingMode.Ignore;

            var info = Box(play, 24, null, 24, null, 290);
            place = Text(info, 15, true); crystals = Text(info, 26, true); goal = Text(info, 16); goal.style.color = Dim;

            // The clock: the hand shows the hour, the arc shows where time is going and how fast.
            clock = Box(play, 24, 24, null, null, 176); clock.style.alignItems = Align.Center;
            dial = new VisualElement { pickingMode = PickingMode.Ignore }; dial.style.width = dial.style.height = 124; dial.style.flexShrink = 0; dial.generateVisualContent += DrawClock; clock.Add(dial);
            rate = Text(clock, 17, true); rate.style.unityTextAlign = TextAnchor.MiddleCenter; leaving = Text(clock, 13); leaving.style.color = Dim; leaving.style.unityTextAlign = TextAnchor.MiddleCenter;
            near = Box(play, null, 24, null, 24, 292); near.pickingMode = PickingMode.Ignore; diagram = new Diagram(game, false); diagram.style.height = 190; near.Add(diagram); tKey = Text(near, 14, true); tKey.style.unityTextAlign = TextAnchor.MiddleCenter;

            powers = new VisualElement { pickingMode = PickingMode.Ignore }; var ps = powers.style; ps.position = Position.Absolute; ps.right = 24; ps.bottom = 24; play.Add(powers);
            var names = new[] { "Shift   לצאת מהעולם: לעבור קירות ולעוף", "F   להושיט יד לתוך דבר סגור", "E   להסתובב", "Q   לשנות גודל", "R   להחזיר את הזמן אחורה" };
            for (int i = 0; i < names.Length; i++) { chips[i] = Text(powers, 16, true); Frame(chips[i], 12); chips[i].text = names[i]; chips[i].style.marginTop = 6; chips[i].style.width = 330; }

            var center = new VisualElement { pickingMode = PickingMode.Ignore };
            center.style.position = Position.Absolute; center.style.left = 0; center.style.right = 0; center.style.bottom = 40; center.style.alignItems = Align.Center; play.Add(center);
            talk = new VisualElement { pickingMode = PickingMode.Ignore }; Frame(talk, 24); talk.style.width = 780; talk.style.marginBottom = 14; center.Add(talk); line = Text(talk, 22);
            toast = Card(center, 20); prompt = Card(center, 21);

            aim = new VisualElement { pickingMode = PickingMode.Ignore }; var a = aim.style; a.position = Position.Absolute; a.left = a.top = Length.Percent(50); a.width = a.height = 7; a.marginLeft = a.marginTop = -3.5f;
            a.backgroundColor = new Color(1, 1, 1, 0.85f); a.borderTopLeftRadius = a.borderTopRightRadius = a.borderBottomLeftRadius = a.borderBottomRightRadius = 4; play.Add(aim);
            var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.position = Position.Absolute; top.style.left = top.style.right = 0; top.style.top = 18; top.style.alignItems = Align.Center; play.Add(top);
            view = Btn(top, "", game.ToggleView, new Color(0.13f, 0.14f, 0.32f, 0.55f)); view.style.fontSize = 15; view.style.paddingTop = view.style.paddingBottom = 6;
            foe = new VisualElement { pickingMode = PickingMode.Ignore }; Frame(foe, 16); foe.style.alignItems = Align.Center; foe.style.marginTop = 6; foe.style.maxWidth = 620; top.Add(foe); foeName = Text(foe, 24, true); foeName.style.color = Red;
            var bar = new VisualElement(); bar.style.flexDirection = FlexDirection.Row; foe.Add(bar); for (int i = 0; i < hearts.Length; i++) { var h = hearts[i] = new VisualElement(); h.style.width = 46; h.style.height = 12; h.style.marginLeft = h.style.marginRight = 3; h.style.marginTop = h.style.marginBottom = 4; h.style.borderTopLeftRadius = h.style.borderTopRightRadius = h.style.borderBottomLeftRadius = h.style.borderBottomRightRadius = 6; bar.Add(h); }
            map = Cover(root); Map = new VerseMap(map, game);

            win = Cover(root); winText = Text(win, 38, true); winText.style.unityTextAlign = TextAnchor.MiddleCenter;
            Btn(win, "להישאר בעולם הזה", game.Stay); Btn(win, "עולם חדש", () => { game.OpenMenu(); Worlds.Create(game.Mode); }); Btn(win, "תפריט", game.OpenMenu);

            menu = Cover(root);
            Worlds = new Library(menu, game);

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
        public static void Mark(Button b, bool on)
        { var c = on ? new Color(1, 0.6f, 0.1f) : Color.clear; var s = b.style; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c; s.opacity = on ? 1 : 0.85f; }

        // ---------- small helpers ----------
        static VisualElement Fill(VisualElement parent)
        { var e = new VisualElement(); e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; parent.Add(e); return e; }
        static VisualElement Cover(VisualElement parent)
        { var e = Fill(parent); e.style.backgroundColor = new Color(0.8f, 0.93f, 1, 0.62f); e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; return e; }
        public static void Frame(VisualElement e, float pad)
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
        public static Label Text(VisualElement parent, int size, bool bold = false)
        {
            var l = new Label(); l.style.fontSize = size; l.style.whiteSpace = WhiteSpace.Normal; l.style.unityTextAlign = TextAnchor.MiddleRight;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold; parent.Add(l); return l;
        }
        static Label Card(VisualElement parent, int size)
        { var l = Text(parent, size); Frame(l, 18); l.style.maxWidth = 760; l.style.marginTop = 10; l.style.unityTextAlign = TextAnchor.MiddleCenter; return l; }
        /// <summary>A scroll bar that is only a soft line.</summary>
        public static void Thin(ScrollView view)
        {
            var bar = view.verticalScroller; Show(bar.lowButton, false); Show(bar.highButton, false); bar.style.width = bar.slider.style.width = 14; bar.style.borderLeftWidth = bar.style.borderRightWidth = 0; bar.slider.style.marginTop = bar.slider.style.marginBottom = 0; bar.style.backgroundColor = Color.clear;
            foreach (var part in new[] { "unity-base-slider__tracker", "unity-base-slider__dragger-border", "unity-base-slider__dragger" }) if (bar.slider.Q(className: part) is VisualElement e)
            {
                bool grip = part.EndsWith("dragger"); var s = e.style; s.backgroundColor = grip ? new Color(0.36f, 0.4f, 0.58f, 0.55f) : Color.clear; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 0; if (!grip) continue;
                s.width = 8; s.left = 3; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 4;
            }
        }
        public static Button Btn(VisualElement parent, string text, System.Action click, Color? back = null)
        {
            var normal = back ?? Blue; var hover = Color.Lerp(normal, Color.white, 0.25f);
            var b = new Button(click) { text = text }; Frame(b, 16); b.style.backgroundColor = normal; b.style.color = Color.white; b.style.fontSize = 18; b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.marginTop = b.style.marginBottom = b.style.marginLeft = b.style.marginRight = 6; b.focusable = false;
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = hover); b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = normal);
            parent.Add(b); return b;
        }
        public static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // ---------- events ----------
        public void Started()
        {
            var sim = game.Sim; bool four = sim.Level.FourD; toastLeft = practice = wonder = 0; crossing = blocked = mirrored = false; door = null; era = -1;
            if (GameView.IsDone(game.Mode) || sim.Stars > 0 || (four ? sim.Shards.Count > 0 : sim.Verses.Count > 1)) Learned(); lesson = PlayerPrefs.GetInt("learned" + game.Mode) == 1 ? 99 : 0; if (four && lesson > 0 && First(5)) Toast(visitor[3], 12);
        }
        void Learned() => PlayerPrefs.SetInt("learned" + game.Mode, 1);
        static readonly string[] powerText = { "<b>רווח באוויר</b> מחליף בין יום ללילה", "הזמן יכול לרוץ עד פי 12. הולכים ימינה כדי להאיץ", "<b>להחזיק רווח</b> בנפילה כדי לרחף", "קפיצה גבוהה יותר", "הזמן יכול לרוץ עד פי 40, ולהחליף עידנים שלמים", "רגליים מהירות יותר" };
        /// <summary>The game explains every new thing once, when it happens for the first time.</summary>
        static bool First(int what) { int told = PlayerPrefs.GetInt("told"); if ((told & 1 << what) != 0) return false; PlayerPrefs.SetInt("told", told | 1 << what); return true; }
        public static string Deed(Deed d) => d == null ? "העולם הראשון" : d.Kind switch { DeedKind.Stone => d.Dir < 0 ? "הסלע התגלגל מערבה" : "הסלע התגלגל מזרחה", DeedKind.Pillar => "העמוד נפל " + (d.Dir switch { 0 => "צפונה", 1 => "מזרחה", 2 => "דרומה", _ => "מערבה" }), DeedKind.Seed => "נשתל עץ", DeedKind.Press => "הכפתורים נלחצו", DeedKind.Plate => "האבן הכבדה ירדה", DeedKind.Take => "הכפפה נלקחה", DeedKind.Put => "הכפפה הונחה במקום אחר", DeedKind.Fit => "הכפפה נכנסה למקומה", DeedKind.Crystal => "הגביש נלקח", _ => "הענק הובס" };
        void Toast(string s, float seconds) { toast.text = s; toastLeft = seconds; }
        public void OnEvent(GameEvent e)
        {
            var sim = game.Sim; bool four = sim.Level.FourD;
            string s = e switch {
                GameEvent.Fork => four ? First(4) ? "הזמן כבר עבר כאן פעם, ועכשיו קרה משהו אחר: נולד ענף חדש.\nהעולם הקודם ממשיך בלעדיי. <b>T</b> מראה את כל הענפים ואת היומן" : "ענף חדש: " + Deed(sim.Here.Cause) : First(0) ? "העולם התפצל לשניים. כאן זה קרה, ובעולם שלידך זה לא קרה.\nמחזיקים <b>Q</b> והולכים עם <b>A</b> או <b>D</b> כדי ללכת אליו בממד החמישי" : "עולם חדש: " + Deed(sim.Here.Cause),
                GameEvent.Reach => four ? null : sim.Here.Cause == null ? "העולם הראשון" : "העולם שבו " + Deed(sim.Here.Cause),
                GameEvent.Take => four ? null : First(1) ? "זרע. אפשר לשתול אותו בכל מקום ובכל זמן. עץ צריך מים, ומאות שנים" : "זרע",
                GameEvent.Shift => four ? null : "ארץ חדשה: " + sim.Level.Name,
                GameEvent.Flip => sim.Hour > 6 && sim.Hour < 18 ? "יום" : "לילה", GameEvent.Hit => "פגיעה!", GameEvent.Hurt => "אאוץ׳!",
                GameEvent.BossDown => "הענק הובס. בעולם הזה לא יהיה חורבן",
                GameEvent.Round => (sim.Rate < 0 ? "לזמן אין התחלה: לפני שחר העולם היה סוף של גלגול אחר" : "לזמן אין סוף: אחרי הכול מתחיל גלגול חדש"), GameEvent.Door => four ? "עברתי אל " + Simulation.World(sim.Here.Id) : null, GameEvent.Cut => "הענף נגזם. מה שקרה בו נשאר כתוב ביומן",
                GameEvent.Power => "כוח חדש! " + powerText[System.Array.IndexOf(Simulation.Price, sim.Stars)],
                GameEvent.Splash => "המים סחפו אותך חזרה לחוף",
                GameEvent.Press => "נפתח!",
                GameEvent.Shard => !four ? $"אור! עכשיו אפשר ללכת {sim.Reach:0} מ׳ בממד החמישי, גם אל עולמות שונים יותר" : sim.PortalOpen ? "זה היה הגביש האחרון! השער נפתח מתחת לעמוד האור הירוק" : $"גביש! נשארו {sim.Level.Shards.Length - sim.Shards.Count}", _ => null };
            if (s != null && four && wonder == 2.5f) toast.text = s + "\n" + toast.text;      // a branch was born by this deed: both are told
            else if (s != null) { Toast(s, e == GameEvent.Fork && s.Length > 60 ? 13 : e == GameEvent.Power || e == GameEvent.BossDown || e == GameEvent.Take || e == GameEvent.Round ? 7 : e == GameEvent.Flip || e == GameEvent.Hit || e == GameEvent.Hurt ? 1.2f : 4); }
            if (e == GameEvent.Shift) flashA = 1; if (e == GameEvent.Hurt) flashA = 0.3f; if (e == GameEvent.Fork) { flashA = 0.45f; wonder = 2.5f; }
        }

        // ---------- every frame ----------
        public void Refresh(float dt)
        {
            var sim = game.Sim; var color = WorldView.ColorOf(sim); bool four = sim.Level.FourD;
            Show(menu, game.InMenu && !game.SettingsOpen); Show(settings, game.InMenu && game.SettingsOpen); Show(win, sim.Won && !game.InMenu); Show(play, !game.InMenu && !sim.Won && !game.MapOpen); Show(map, !game.InMenu && game.MapOpen); if (game.MapOpen && !game.InMenu) { Map.Tick(); }
            Mark(toy, !Look.Realistic); Mark(real, Look.Realistic); Mark(first, game.FirstPerson); Mark(third, !game.FirstPerson); Show(aim, game.FirstPerson); view.text = game.FirstPerson ? "V  מעבר לגוף שלישי" : "V  מעבר לגוף ראשון";
            flashA = Mathf.MoveTowards(flashA, 0, dt * 1.4f); flash.style.backgroundColor = Color.Lerp(new Color(color.r, color.g, color.b, flashA), new Color(1, 1, 1, flashA), flashA);
            Worlds.Tick(game.InMenu); if (game.InMenu) return;
            if (sim.Won) { winText.text = four ? $"כל הגבישים אצלך, והדרך הביתה לממד הרביעי פתוחה!\n<size=20>{Simulation.Span(sim.Kept.Played)}   ·   {(sim.Verses.Count == 1 ? "ענף אחד" : sim.Verses.Count + " ענפים")}   ·   {sim.Notes.Count} שורות ביומן</size>" : ""; return; }

            Show(goal, four); crystals.text = four ? $"גבישים: {sim.Shards.Count} מתוך {sim.Level.Shards.Length}" : $"<size=18>אורות: {sim.Stars}</size>"; goal.text = four ? (sim.PortalOpen ? "השער פתוח: עמוד האור הירוק" : "מתחת לעמודי האור הזהובים") + "\n<size=14><b>T</b>   הענפים והיומן</size>" : "";
            Show(powers, four); dial.MarkDirtyRepaint(); wonder -= dt; if (sim.Door != door) { door = sim.Door; if (door != null) Toast($"דלת אל {Simulation.World(door.Id)} נפתחה. היא נסגרת בעוד {Simulation.Span(Simulation.DoorTime)}", 5); }
            if (!four)
            {
                float r = sim.Rate; Show(near, true); Show(clock, true); rate.text = Mathf.Abs(r) < 0.05f ? "הזמן עומד" : $"{(r > 0 ? "קדימה" : "אחורה")}  ×{Mathf.Abs(r):0.0}"; rate.style.color = Mathf.Abs(r) < 0.05f ? Dim : r > 0 ? Blue : Red; Endless(sim);
            }
            else
            {
                float c = Mathf.Cos(sim.Xw), s = sim.Size; bool thin = Mathf.Abs(c) < 0.5f; Chip(0, sim.W > 0.1f); Chip(1, sim.Carried >= 0 || sim.Hand(out _) != HandAct.None); Chip(2, c < 0.5f); Chip(3, Mathf.Abs(s - 1) > 0.05f);
                chips[1].text = sim.Carried >= 0 ? "F   להניח את הכפפה בכל מקום" : "F   להושיט יד לתוך דבר סגור";
                chips[2].text = "E   להסתובב: " + (thin ? "דק כמו נייר" : c < 0 ? "תמונת ראי" : "רגיל"); chips[3].text = "Q   לשנות גודל: " + (s < 0.95f ? "קטן" : s > 1.05f ? "ענק" : "רגיל");
                Show(talk, false); Show(foe, false); if (sim.Mirrored && !mirrored) { toast.text = "התהפכת: ימין ושמאל התחלפו, אז כל העולם נראה כמו במראה"; toastLeft = 5; }
                mirrored = sim.Mirrored; Past(sim);
            }

            string say = Say(sim); Show(prompt, say != null); if (say != null) prompt.text = say;
            toastLeft -= dt; Show(toast, toastLeft > 0); Lesson(sim, dt);
        }
        /// <summary>What is on the screen only in the endless game.</summary>
        void Endless(Simulation sim)
        {
            var u = sim.Here; bool many = sim.Verses.Count(v => !v.Cut) > 1; int now = sim.S.Ruin > 0.5f ? Era.Ruin : Era.At(sim.T); place.text = $"<size=22>{Era.Names[now]}</size>\n{Era.Say(Era.Year(sim.T))}{(sim.Round == 0 ? "" : "\n" + Era.Turn(sim.Round))}\n<size=14>{sim.Level.Name}{(many ? "   ·   " + Simulation.World(u.Id) : "")}</size>"; place.style.color = Ink; bool walk = sim.To != null;
            if (now != era) { if (era >= 0 && !walk && toastLeft < 1.5f) Toast(now == Era.Ruin ? "הענק התעורר והחריב את העולם הזה. הזמן הולך גם אחורה" : $"{(sim.Rate < 0 ? "חזרה אל" : "עידן חדש:")} {Era.Names[now]}", now == Era.Ruin ? 7 : 4); era = now; }
            Show(leaving, many && !walk); leaving.text = $"בלעדיך, הזמן כאן ימשיך {(sim.Flow > 0 ? "קדימה" : "אחורה")} ×{Mathf.Abs(sim.Flow):0.#}"; tKey.text = (many ? "Q + A / D   ללכת לעולם שליד\n" : "") + "T   כל הענפים והיומן"; diagram.Tick(Time.deltaTime);
            if (walk)
            {
                rate.text = "הזמן עומד"; rate.style.color = Violet; if (!crossing && First(2)) Toast("זה הממד החמישי: הזמן עומד, וההיסטוריה עצמה משתנה סביבך.\nעולמות דומים קרובים זה לזה, ועולמות שונים רחוקים", 9);
                if (sim.Pulled) Toast($"העולם הזה רחוק {sim.Gap:0.0} מ׳, ואפשר ללכת רק {sim.Reach:0}. הוא שונה מדי.\nקרוב לרגע שבו העולמות התפצלו הם עוד דומים", 5);
            }
            else if (sim.Pulled) Toast(many ? "בצד הזה אין עולם" : "אין עדיין עולם אחר. עולם חדש נוצר רק ממעשה שלך", 2.5f);
            crossing = walk; bool shut = Mathf.Abs(sim.S.Stone) > 0.97f; if (shut && !blocked && !walk && First(3)) Toast("הסלע חסם זרוע אחת של הנהר, וכל המים זורמים בשנייה.\nמה זה יעשה לשני הצדדים בעוד אלף שנה?", 9); blocked = shut;
            Show(talk, sim.Said != null); if (sim.Said != null) line.text = sim.Said;
            var b = sim.Level.Boss; bool fight = b != null && sim.BossAlive && (sim.Pos - b.P).magnitude < 40; Show(foe, fight);
            if (fight) { foeName.text = b.Name; for (int i = 0; i < hearts.Length; i++) { Show(hearts[i], i < b.Hits); hearts[i].style.backgroundColor = i < b.Hits - sim.Hits ? new Color(1, 0.3f, 0.5f) : new Color(0.7f, 0.72f, 0.8f); } }
        }
        /// <summary>What the visitor sees of the time: the clock only when there is a past ahead, the small tree only when it has more than one line.</summary>
        void Past(Simulation sim)
        {
            bool many = sim.Verses.Count(v => !v.Cut) > 1, wind = Mathf.Abs(sim.Rate) > 1.5f, past = sim.Lag > 1 || wind; Show(clock, past || wonder > 0); Show(near, past || many); if (past || many) diagram.Tick(Time.deltaTime);
            place.text = $"<size=18>{sim.Kept.Name}</size>{(many ? "\n" + Simulation.World(sim.Here.Id) : "")}"; tKey.text = "T   כל הענפים והיומן";
            rate.text = wind ? $"{(sim.Rate > 0 ? "קדימה" : "אחורה")}  ×{Mathf.Abs(sim.Rate):0}" : wonder > 0 ? "נולד ענף חדש" : "הזמן רץ כרגיל"; rate.style.color = !wind ? Dim : sim.Rate > 0 ? Blue : Red; Show(leaving, true); leaving.text = sim.Lag > 1 ? $"עוד {Simulation.Span(sim.Lag)} עד ההווה" : "ההווה";
            Chip(4, past); chips[4].text = sim.Lag > 1 && sim.Rate > -1.5f ? "G   לחזור קדימה אל ההווה" : "R   להחזיר את הזמן אחורה";
        }
        void Chip(int i, bool on) { chips[i].style.backgroundColor = on ? Violet : Panel; chips[i].style.color = on ? Color.white : Ink; }

        /// <summary>One message at a time: what is in reach, then the tutorial. Nobody here says what to do: that is for the player to find out.</summary>
        string Say(Simulation sim)
        {
            if (!sim.Level.FourD)
            {
                if (sim.To != null) return null;
                string act = sim.Can(out _) switch { Act.Push => "לדחוף את הסלע", Act.Topple => "להפיל את העמוד", Act.Pick => "לקחת זרע", Act.Plant => lesson < walker.Length ? null : "לשתול את הזרע", Act.Talk => sim.Said == null ? "לדבר" : null, _ => null }; if (act != null) return $"<b>E</b>  {act}";
                for (int i = 0; i < sim.Level.Shards.Length; i++) if (sim.Level.Shards[i].Between && !sim.Shards.Contains(i) && (sim.ShardAt(i) - sim.Pos).magnitude < 5) return "האור הזה לא נמצא בשום עולם. הוא נמצא ביניהם";
            }
            if (sim.NoRoom) return sim.Phased ? "יש כאן משהו. זזים קצת כדי לחזור לעולם" : "אין כאן מספיק מקום. זזים קצת";
            string hand = sim.Hand(out _) switch { HandAct.Crystal => "<b>F</b>  להושיט יד סביב הדופן ולקחת את הגביש", HandAct.Press => "<b>F</b>  לשלוח אצבע לכל כפתור, בבת אחת",
                HandAct.Take => "<b>F</b>  להוציא את הכפפה מהעולם", HandAct.Fit => "<b>F</b>  להניח את הכפפה במקום שלה", HandAct.Wrong => "הכפפה והמקום הם תמונות ראי, כמו יד ימין ויד שמאל.\n<b>E, E</b>  להתהפך דרך הממד הרביעי", _ => null };
            if (hand != null) return hand;
            var lessons = sim.Level.FourD ? visitor : walker; if (lesson < lessons.Length) return string.Format(lessons[lesson], sim.Level.Shards.Length);
            for (int i = 0; i < sim.Level.Shards.Length; i++) { var s = sim.Level.Shards[i]; if (!sim.Shards.Contains(i) && !string.IsNullOrEmpty(s.Hint) && (sim.Pos - s.HintAt).magnitude < s.HintR) return s.Hint; }
            return null;
        }
        static readonly string[] walker = {
            "<b>W</b>  הולכים קדימה: הזמן מתקדם. כדאי להסתכל על השעון ועל השמש", "<b>S</b>  הולכים אחורה: הזמן חוזר אחורה", "<b>D</b>  הולכים ימינה: הזמן יהיה מהיר יותר", "<b>A</b>  הולכים שמאלה: הזמן יהיה איטי יותר",
            "<b>רווח</b>  קופצים, ובאוויר עוד רווח מדלג חצי יום קדימה. ככל שגבוהים יותר, הזמן מהיר יותר", "על הגבעה מצפון עומד סלע, בדיוק מעל המקום שבו הנהר מתפצל.\nמה יקרה לעולם אם הוא יתגלגל?" };
        static readonly string[] visitor = {
            "קו על דף לא עוצר אצבע: מרימים אותה ומניחים מעבר לו.\nכאן הקירות הם הקו. מחזיקים <b>Shift</b> והולכים",
            "מחוץ לעולם אין כוח משיכה: מחזיקים <b>Shift</b>, מסתכלים למעלה והולכים", "יש כאן {0} גבישים סגורים, וכל אחד דורש כוח אחר.\nקיר סגול סגור גם בממד הרביעי",
            "גם הזמן הוא רק עוד כיוון. מחזיקים <b>R</b> והוא חוזר אחורה, <b>G</b> מחזיר אותו קדימה.\nמי שעושה בעבר משהו אחר יוצר ענף חדש" };
        /// <summary>A lesson ends when the player did what it says for a moment.</summary>
        void Lesson(Simulation sim, float dt)
        {
            float r = sim.Rate; bool did, four = sim.Level.FourD;
            if (four) did = lesson == 0 ? sim.Phased : lesson != 1 || sim.Phased && sim.Vel.y > 1; else did = lesson switch { 0 => r > 0.4f, 1 => r < -0.4f, 2 => sim.Gear > 1.5f, 3 => sim.Gear < 0.8f, 4 => !sim.Grounded, _ => true };
            if (did) practice += dt; if (practice > (four ? lesson < 2 ? 0.4f : 9 : lesson switch { 5 => 14, 4 => 0.5f, 2 => 0.1f, 3 => 0.1f, _ => 1.4f })) { practice = 0; if (++lesson == (four ? visitor : walker).Length) Learned(); }
        }

        static void Dot(Painter2D p, Vector2 at, float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }

        /// <summary>A 24 hour dial with noon at the top. The arrow around it grows with the speed of time.</summary>
        void DrawClock(MeshGenerationContext ctx)
        {
            var sim = game.Sim; var p = ctx.painter2D; var c = new Vector2(62, 62); const float r = 44; float now = sim.Hour / 24 * 360 + 90, go = Mathf.Clamp(sim.Rate * 75, -160, 160); Vector2 On(float a, float d) => c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * d;
            void Half(float from, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, from, from + 180); p.ClosePath(); p.Fill(); }
            Half(180, new Color(0.55f, 0.85f, 1)); Half(0, Night); Dot(p, On(-90, 29), 7, new Color(1, 0.8f, 0.25f)); Dot(p, On(90, 29), 6, new Color(0.9f, 0.93f, 1)); Dot(p, On(90, 29) + new Vector2(3, -2), 5, Night);
            p.lineCap = LineCap.Round; p.strokeColor = Color.white; p.lineWidth = 7; p.BeginPath(); p.MoveTo(c); p.LineTo(On(now, r - 6)); p.Stroke(); p.strokeColor = Ink; p.lineWidth = 4; p.BeginPath(); p.MoveTo(c); p.LineTo(On(now, r - 6)); p.Stroke(); Dot(p, c, 5, Ink);
            // The clock has a small face. It looks to where time goes, and it is surprised when a branch is born.
            float open = Mathf.Repeat(Time.unscaledTime, 4.3f) < 0.13f ? 0 : wonder > 0 ? 6 : 5; foreach (int s in new[] { -1, 1 })
            {
                var eye = c + new Vector2(15 * s, -9); if (open > 0) { Dot(p, eye, open, Color.white); Dot(p, eye + new Vector2(Mathf.Clamp(sim.Rate, -1, 1) * 1.8f, 0), 2.4f, Ink); continue; }
                p.strokeColor = Ink; p.lineWidth = 2; p.BeginPath(); p.MoveTo(eye - new Vector2(5, 0)); p.LineTo(eye + new Vector2(5, 0)); p.Stroke();
            }
            p.strokeColor = Color.white; p.lineWidth = 2.5f; p.BeginPath(); if (wonder > 0) p.Arc(c + new Vector2(0, 14), 4, 0, 360); else p.Arc(c + new Vector2(0, 5), 11, 30, 150); p.Stroke();
            if (Mathf.Abs(go) < 4) return;
            p.strokeColor = p.fillColor = go > 0 ? Blue : Red; p.lineWidth = 6; p.lineCap = LineCap.Butt; p.BeginPath(); p.Arc(c, r + 9, now, now + go, go > 0 ? ArcDirection.Clockwise : ArcDirection.CounterClockwise); p.Stroke();
            float end = now + go, tip = end + Mathf.Sign(go) * 15; p.BeginPath(); p.MoveTo(On(end, r + 1)); p.LineTo(On(tip, r + 9)); p.LineTo(On(end, r + 17)); p.ClosePath(); p.Fill();
        }
    }
}
