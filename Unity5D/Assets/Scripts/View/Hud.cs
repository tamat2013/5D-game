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
        readonly VisualElement play, flash, clock, dial, powers, menu, win, settings, aim, gate, foe, map;
        public readonly VerseMap Map; readonly Label crystals, goal, rate, prompt, toast, winText, place, leaving, story, foeName, foeHint, tKey; readonly Label[] wishes = new Label[3]; readonly VisualElement[] hearts = new VisualElement[6]; readonly Button fresh;
        readonly Label[] chips = new Label[4]; readonly Button[] modes = new Button[2]; readonly Button resume, toy, real, first, third, view;
        bool mirrored; float toastLeft, flashA, practice; int lesson, era = -1; bool sure, mapSeen, traveled;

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
            tKey = Text(play, 16, true); Frame(tKey, 12); tKey.style.position = Position.Absolute; tKey.style.left = 24; tKey.style.bottom = 24;

            powers = new VisualElement { pickingMode = PickingMode.Ignore }; var ps = powers.style; ps.position = Position.Absolute; ps.right = 24; ps.bottom = 24; play.Add(powers);
            var names = new[] { "Shift   לצאת מהעולם: לעבור קירות ולעוף", "F   להושיט יד לתוך דבר סגור", "E   להסתובב", "Q   לשנות גודל" };
            for (int i = 0; i < 4; i++) { chips[i] = Text(powers, 16, true); Frame(chips[i], 12); chips[i].text = names[i]; chips[i].style.marginTop = 6; chips[i].style.width = 330; }

            var center = new VisualElement { pickingMode = PickingMode.Ignore };
            center.style.position = Position.Absolute; center.style.left = 0; center.style.right = 0; center.style.bottom = 40; center.style.alignItems = Align.Center; play.Add(center);
            gate = new VisualElement { pickingMode = PickingMode.Ignore }; Frame(gate, 26); gate.style.width = 780; gate.style.marginBottom = 14; center.Add(gate); story = Text(gate, 24, true); story.style.unityTextAlign = TextAnchor.MiddleCenter; story.style.marginBottom = 8;
            for (int i = 0; i < 3; i++) { var l = wishes[i] = Text(gate, 20); Frame(l, 14); l.style.marginTop = 8; }
            var note = Text(gate, 15); note.style.color = Dim; note.style.marginTop = 10; note.style.unityTextAlign = TextAnchor.MiddleCenter; note.text = "לוחצים על המספר במקלדת. רק מה שבחרת יקרה, וייצור יקום חדש. אפשר לחזור לשער ולבחור שוב";
            toast = Card(center, 20); prompt = Card(center, 21);

            aim = new VisualElement { pickingMode = PickingMode.Ignore }; var a = aim.style; a.position = Position.Absolute; a.left = a.top = Length.Percent(50); a.width = a.height = 7; a.marginLeft = a.marginTop = -3.5f;
            a.backgroundColor = new Color(1, 1, 1, 0.85f); a.borderTopLeftRadius = a.borderTopRightRadius = a.borderBottomLeftRadius = a.borderBottomRightRadius = 4; play.Add(aim);
            var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.position = Position.Absolute; top.style.left = top.style.right = 0; top.style.top = 18; top.style.alignItems = Align.Center; play.Add(top);
            view = Btn(top, "", game.ToggleView, new Color(0.13f, 0.14f, 0.32f, 0.55f)); view.style.fontSize = 15; view.style.paddingTop = view.style.paddingBottom = 6;
            foe = new VisualElement { pickingMode = PickingMode.Ignore }; Frame(foe, 16); foe.style.alignItems = Align.Center; foe.style.marginTop = 6; foe.style.maxWidth = 620; top.Add(foe); foeName = Text(foe, 24, true); foeName.style.color = Red;
            var bar = new VisualElement(); bar.style.flexDirection = FlexDirection.Row; foe.Add(bar); for (int i = 0; i < hearts.Length; i++) { var h = hearts[i] = new VisualElement(); h.style.width = 46; h.style.height = 12; h.style.marginLeft = h.style.marginRight = 3; h.style.marginTop = h.style.marginBottom = 4; h.style.borderTopLeftRadius = h.style.borderTopRightRadius = h.style.borderBottomLeftRadius = h.style.borderBottomRightRadius = 6; bar.Add(h); }
            foeHint = Text(foe, 16); foeHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            map = Cover(root); Map = new VerseMap(map, game);

            win = Cover(root); winText = Text(win, 38, true); winText.style.unityTextAlign = TextAnchor.MiddleCenter;
            Btn(win, "לשחק שוב", game.Again); Btn(win, "תפריט", game.OpenMenu);

            menu = Cover(root);
            var head = Text(menu, 110, true); head.text = "5D"; head.style.color = new Color(1, 0.42f, 0.2f); head.style.marginBottom = 10;
            var two = new VisualElement(); two.style.flexDirection = FlexDirection.RowReverse; menu.Add(two);
            for (int i = 0; i < 2; i++) { int mode = i; modes[i] = Btn(two, "", () => { if (mode == 0 && game.Mode == 0) game.Resume(); else game.Load(mode); }, i == 0 ? Blue : Violet); var s = modes[i].style; s.width = 440; s.height = 190; s.whiteSpace = WhiteSpace.Normal; s.fontSize = 30; s.marginLeft = s.marginRight = 12; }
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.RowReverse; row.style.marginTop = 26; menu.Add(row); var soft = new Color(0.13f, 0.14f, 0.32f, 0.75f);
            resume = Btn(row, "המשך  (Esc)", game.Resume, soft); fresh = Btn(row, "", () => { if (sure) { sure = false; game.NewGame(); } else sure = true; }, soft); Btn(row, "הגדרות", game.ToggleSettings, soft); Btn(row, "יציאה", Application.Quit, soft);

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
        public static Label Text(VisualElement parent, int size, bool bold = false)
        {
            var l = new Label(); l.style.fontSize = size; l.style.whiteSpace = WhiteSpace.Normal; l.style.unityTextAlign = TextAnchor.MiddleRight;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold; parent.Add(l); return l;
        }
        static Label Card(VisualElement parent, int size)
        { var l = Text(parent, size); Frame(l, 18); l.style.maxWidth = 760; l.style.marginTop = 10; l.style.unityTextAlign = TextAnchor.MiddleCenter; return l; }
        public static Button Btn(VisualElement parent, string text, System.Action click, Color? back = null)
        {
            var normal = back ?? Blue; var hover = Color.Lerp(normal, Color.white, 0.25f);
            var b = new Button(click) { text = text }; Frame(b, 16); b.style.backgroundColor = normal; b.style.color = Color.white; b.style.fontSize = 18; b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.marginTop = b.style.marginBottom = b.style.marginLeft = b.style.marginRight = 6; b.focusable = false;
            b.RegisterCallback<MouseEnterEvent>(_ => b.style.backgroundColor = hover); b.RegisterCallback<MouseLeaveEvent>(_ => b.style.backgroundColor = normal);
            parent.Add(b); return b;
        }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // ---------- events ----------
        public void Started() { var sim = game.Sim; toastLeft = practice = 0; sure = traveled = false; mapSeen = sim.Verses != null && sim.Verses.Count(v => v.Seen) > 2; era = -1; lesson = GameView.IsDone(game.Mode) || sim.Stars > 0 || sim.Verses != null && sim.Verses.Count > 1 ? 99 : 0; }
        static readonly string[] powerText = { "<b>רווח באוויר</b> מחליף בין יום ללילה", "הזמן יכול לרוץ עד פי 8. הולכים ימינה כדי להאיץ", "<b>להחזיק רווח</b> בנפילה כדי לרחף", "קפיצה גבוהה יותר", "הזמן יכול לרוץ עד פי 32, ולהחליף עידנים שלמים", "רגליים מהירות יותר" };
        void Toast(string s, float seconds) { toast.text = s; toastLeft = seconds; }
        public void OnEvent(GameEvent e)
        {
            string s = e switch {
                GameEvent.Fork => $"יקום חדש: {game.Sim.Here.Name}. הבחירה שלך יצרה אותו. חוזרים ליקום הקודם עם T", GameEvent.Doom => $"{game.Sim.Verse(game.Sim.Here.Parent).Name} נחרב. עברתם ליקום אחר, והוא בשלום",
                GameEvent.Flip => game.Sim.Hour > 6 && game.Sim.Hour < 18 ? "יום" : "לילה", GameEvent.Hit => "פגיעה!", GameEvent.Hurt => "אאוץ׳!",
                GameEvent.BossDown => game.Sim.Bosses == 1 ? "הבוס הובס! כוח חדש: " + powerText[4] : "הבוס הובס!",
                GameEvent.Power => "כוח חדש! " + powerText[System.Array.IndexOf(Simulation.Price, game.Sim.Stars)],
                GameEvent.Splash => "המים סחפו אותך חזרה לחוף",
                GameEvent.Press => "נפתח!",
                GameEvent.Shard => game.Sim.PortalOpen ? (game.Sim.Verses == null ? "זה היה הגביש האחרון! השער נפתח מתחת לעמוד האור הירוק" : "כל הגבישים כאן! השער נפתח, מתחת לעמוד האור הירוק") : game.Sim.Shards.Count == game.Sim.Level.Shards.Length ? $"כל הגבישים כאן! עכשיו {game.Sim.Level.Boss.Name} שומר על השער" : $"גביש! נשארו {game.Sim.Level.Shards.Length - game.Sim.Shards.Count}", _ => null };
            if (s != null) { Toast(s, e == GameEvent.Power || e == GameEvent.BossDown || e == GameEvent.Fork || e == GameEvent.Doom ? 7 : e == GameEvent.Flip || e == GameEvent.Hit || e == GameEvent.Hurt ? 1.2f : 4); }
            if (e == GameEvent.Shift) { flashA = 1; traveled = true; } if (e == GameEvent.Fork || e == GameEvent.Doom) traveled = false; if (e == GameEvent.Hurt) flashA = 0.3f;
        }

        // ---------- every frame ----------
        public void Refresh(float dt)
        {
            var sim = game.Sim; var color = WorldView.ColorOf(sim); bool four = sim.Level.FourD;
            Show(menu, game.InMenu && !game.SettingsOpen); Show(settings, game.InMenu && game.SettingsOpen); Show(win, sim.Won && !game.InMenu); Show(play, !game.InMenu && !sim.Won); Show(map, !game.InMenu && game.MapOpen); if (game.MapOpen && !game.InMenu) { Map.Tick(); mapSeen = true; }
            Mark(toy, !Look.Realistic); Mark(real, Look.Realistic); Mark(first, game.FirstPerson); Mark(third, !game.FirstPerson); Show(aim, game.FirstPerson); view.text = game.FirstPerson ? "V  מעבר לגוף שלישי" : "V  מעבר לגוף ראשון";
            flashA = Mathf.MoveTowards(flashA, 0, dt * 1.4f); flash.style.backgroundColor = Color.Lerp(new Color(color.r, color.g, color.b, flashA), new Color(1, 1, 1, flashA), flashA);
            if (game.InMenu)
            {
                string best = game.Mode == 0 && sim.Bosses > 0 ? "  ★" + (sim.Bosses > 1 ? " " + sim.Bosses : "") : "";
                modes[0].text = $"אינסוף יקומים{best}\n<size=17>הצעדים שלך מזיזים את הזמן.\nכל בחירה יוצרת יקום חדש ושונה.</size>";
                modes[1].text = $"אורח מהממד הרביעי{(GameView.IsDone(1) ? "  ★" : "")}\n<size=17>מה שאפשר לעשות לציור על דף,\nאתם יכולים לעשות לעולם הזה.</size>";
                Show(resume, (sim.Started || sim.Stars > 0) && !sim.Won); Show(fresh, game.HasProgress); fresh.text = sure ? "כל היקומים יימחקו. ללחוץ שוב" : "התחלה מחדש"; return;
            }
            if (sim.Won) { winText.text = four ? "כל הגבישים אצלך, והדרך הביתה לממד הרביעי פתוחה!" : ""; return; } sure = false;

            crystals.text = $"גבישים: {sim.Shards.Count} מתוך {sim.Level.Shards.Length}"; goal.text = Goal(sim); Show(place, !four); Show(tKey, !four);
            Show(clock, !four); Show(powers, four);
            if (!four)
            {
                float r = sim.Rate; dial.MarkDirtyRepaint(); rate.text = Mathf.Abs(r) < 0.05f ? "הזמן עומד" : $"{(r > 0 ? "קדימה" : "אחורה")}  ×{Mathf.Abs(r):0.0}"; rate.style.color = Mathf.Abs(r) < 0.05f ? Dim : r > 0 ? Blue : Red; Endless(sim);
            }
            else
            {
                float c = Mathf.Cos(sim.Xw), s = sim.Size; bool thin = Mathf.Abs(c) < 0.5f; Chip(0, sim.W > 0.1f); Chip(1, sim.Carried >= 0 || sim.Hand(out _) != HandAct.None); Chip(2, c < 0.5f); Chip(3, Mathf.Abs(s - 1) > 0.05f);
                chips[1].text = sim.Carried >= 0 ? "F   להניח את הכפפה בכל מקום" : "F   להושיט יד לתוך דבר סגור";
                chips[2].text = "E   להסתובב: " + (thin ? "דק כמו נייר" : c < 0 ? "תמונת ראי" : "רגיל"); chips[3].text = "Q   לשנות גודל: " + (s < 0.95f ? "קטן" : s > 1.05f ? "ענק" : "רגיל");
                Show(gate, false); Show(foe, false); if (sim.Mirrored && !mirrored) { toast.text = "התהפכת: ימין ושמאל התחלפו, אז כל העולם נראה כמו במראה"; toastLeft = 5; }
                mirrored = sim.Mirrored;
            }

            string say = Say(sim); Show(prompt, say != null); if (say != null) prompt.text = say;
            toastLeft -= dt; Show(toast, toastLeft > 0); Lesson(sim, dt);
        }
        static string Goal(Simulation sim)
        {
            if (sim.PortalOpen) return "השער פתוח: עמוד האור הירוק"; if (sim.Verses == null) return "מתחת לעמודי האור הזהובים";
            if (sim.Shards.Count == sim.Level.Shards.Length) return $"{sim.Level.Boss.Name} שומר על השער";
            int next = Enumerable.Range(0, Simulation.Price.Length).Where(i => Simulation.Price[i] > sim.Stars).OrderBy(i => Simulation.Price[i]).DefaultIfEmpty(-1).First();
            return "מתחת לעמודי האור הזהובים" + (next < 0 ? "" : $"\n<size=14>הכוח הבא: עוד {Simulation.Price[next] - sim.Stars}</size>");
        }
        /// <summary>What is on the screen only in the endless game.</summary>
        void Endless(Simulation sim)
        {
            var u = sim.Here; int now = Era.At(sim.T, u.End); place.text = $"{u.Name}\n<size=20>{Era.Names[now]}</size>\n<size=14>{Era.Say(Era.Year(sim.T))}</size>"; place.style.color = Ink;
            if (now != era)
            {
                if (traveled) { double gone = Era.Year(sim.T) - Era.Year(u.Left); if (u.Left > 0 && System.Math.Abs(gone) > 1) Toast($"{(gone > 0 ? "עברו כאן" : "הזמן כאן חזר אחורה")} {Era.Amount(System.Math.Abs(gone))}. עכשיו: {Era.Names[now]}", 6); else Toast($"{u.Name}: {Era.Names[now]}", 5); }
                else if (era >= 0 && toastLeft < 1.5f) Toast($"{(sim.Rate < 0 ? "חזרה אל" : "עידן חדש:")} {Era.Names[now]}", 4);
                era = now;
            }
            traveled = false;
            bool many = sim.Verses.Count > 1; Show(leaving, many); leaving.text = $"אם עוזבים, הזמן כאן ימשיך {(sim.Flow > 0 ? "קדימה" : "אחורה")} ×{Mathf.Abs(sim.Flow):0.#}";
            tKey.text = many ? $"T   מפת היקומים ({sim.Verses.Count})" : "T   מפת היקומים"; tKey.style.backgroundColor = many && !mapSeen ? new Color(1, 0.8f, 0.3f) : Panel;
            bool ask = sim.AtGate && sim.Offer != null; Show(gate, ask);
            if (ask) { story.text = sim.Offer.Scene; for (int i = 0; i < 3; i++) { bool on = i < sim.Offer.Wishes.Length; Show(wishes[i], on); if (!on) continue; var w = sim.Offer.Wishes[i]; wishes[i].text = $"<b>{i + 1}</b>    {w.Text}" + (w.Destroy ? "\n<size=15>היקום הזה ייחרב. האחרים יישארו</size>" : ""); wishes[i].style.color = w.Destroy ? Red : Ink; } }
            var b = sim.Level.Boss; bool fight = b != null && sim.BossAlive && (sim.Pos - b.P).magnitude < 40; Show(foe, fight);
            if (fight) { foeName.text = b.Name; foeHint.text = b.Hint; for (int i = 0; i < hearts.Length; i++) { Show(hearts[i], i < b.Hits); hearts[i].style.backgroundColor = i < b.Hits - u.Hits ? new Color(1, 0.3f, 0.5f) : new Color(0.7f, 0.72f, 0.8f); } }
        }
        void Chip(int i, bool on) { chips[i].style.backgroundColor = on ? Violet : Panel; chips[i].style.color = on ? Color.white : Ink; }

        /// <summary>One message at a time: first a choice, then something in reach, then the tutorial, then a hint about a crystal close by.</summary>
        string Say(Simulation sim)
        {
            if (sim.Verses != null && sim.AtGate) return null;
            if (sim.Verses != null && sim.Verses.Count > 1 && !mapSeen) return "<b>T</b>  פותחים את מפת היקומים, רואים את כולם, ועוברים לכל יקום שרוצים";
            if (sim.NoRoom) return sim.Phased ? "יש כאן משהו. זזים קצת כדי לחזור לעולם" : "אין כאן מספיק מקום. זזים קצת";
            string hand = sim.Hand(out _) switch { HandAct.Crystal => "<b>F</b>  להושיט יד סביב הדופן ולקחת את הגביש", HandAct.Press => "<b>F</b>  לשלוח אצבע לכל כפתור, בבת אחת",
                HandAct.Take => "<b>F</b>  להוציא את הכפפה מהעולם", HandAct.Fit => "<b>F</b>  להניח את הכפפה במקום שלה", HandAct.Wrong => "הכפפה והמקום הם תמונות ראי, כמו יד ימין ויד שמאל.\n<b>E, E</b>  להתהפך דרך הממד הרביעי", _ => null };
            if (hand != null) return hand;
            var lessons = sim.Level.FourD ? visitor : walker; if (lesson < lessons.Length) return lessons[lesson];
            for (int i = 0; i < sim.Level.Shards.Length; i++) { var s = sim.Level.Shards[i]; if (!sim.Shards.Contains(i) && !string.IsNullOrEmpty(s.Hint) && (sim.Pos - s.HintAt).magnitude < s.HintR) return s.Hint; }
            return null;
        }
        static readonly string[] walker = {
            "<b>W</b>  הולכים קדימה: הזמן מתקדם. כדאי להסתכל על השעון ועל השמש", "<b>S</b>  הולכים אחורה: הזמן חוזר אחורה", "<b>D</b>  הולכים ימינה: הזמן יהיה מהיר יותר", "<b>A</b>  הולכים שמאלה: הזמן יהיה איטי יותר",
            "<b>רווח</b>  גם למעלה ולמטה מזיזים את הזמן: עולים וזה קדימה, יורדים וזה אחורה", "3 גבישים מחכים מתחת לעמודי האור. הם פותחים את השער, והשער יוצר יקומים חדשים" };
        static readonly string[] visitor = {
            "קו על דף לא עוצר אצבע: מרימים אותה ומניחים מעבר לו.\nכאן הקירות הם הקו. מחזיקים <b>Shift</b> והולכים",
            "מחוץ לעולם אין כוח משיכה: מחזיקים <b>Shift</b>, מסתכלים למעלה והולכים", "יש בעיר 10 גבישים סגורים, וכל אחד דורש כוח אחר.\nקיר סגול סגור גם בממד הרביעי" };
        /// <summary>A lesson ends when the player did what it says for a moment.</summary>
        void Lesson(Simulation sim, float dt)
        {
            float r = sim.Rate; bool did, four = sim.Level.FourD;
            if (four) did = lesson == 0 ? sim.Phased : lesson != 1 || sim.Phased && sim.Vel.y > 1; else did = lesson switch { 0 => r > 0.4f, 1 => r < -0.4f, 2 => sim.Gear > 1.5f, 3 => sim.Gear < 0.8f, 4 => !sim.Grounded, _ => true };
            if (did) practice += dt; if (practice > (four ? lesson < 2 ? 0.4f : 9 : lesson switch { 5 => 9, 4 => 0.5f, 2 => 0.1f, 3 => 0.1f, _ => 1.4f })) { practice = 0; lesson++; }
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
