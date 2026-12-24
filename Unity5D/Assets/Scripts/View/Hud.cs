using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>All UI, built in code with UI Toolkit. Texts are Hebrew, right to left.</summary>
    public class Hud
    {
        static readonly Color Panel = new Color(1, 1, 1, 0.8f), Line = Color.white, Ink = new Color(0.13f, 0.14f, 0.32f), Dim = new Color(0.36f, 0.4f, 0.58f),
            Blue = new Color(0.13f, 0.5f, 0.95f), Violet = new Color(0.55f, 0.3f, 0.92f);
        static readonly string[] LawNames = { "זרימה: זזת, הזמן זז", "ציר: קדימה = עתיד, אחורה = עבר", "יחסות: מהר = זמן איטי" };
        const float RowH = 34;

        readonly GameView game;
        readonly VisualElement root, play, flash, rateFill, energyFill, xwFill, ywFill, body, mapPanel, mapRows, mapDraw, menu, win, settings;
        readonly Label title, time, law, shards, hint, prompt, toast, winText;
        readonly VisualElement aim; readonly Button resume, toy, real, first, third, view; readonly Button[] levelButtons;
        float toastLeft, flashA; string mapKey = "";

        public Hud(VisualElement root, GameView game)
        {
            this.game = game; this.root = root;
            root.languageDirection = LanguageDirection.RTL;
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.style.color = Ink; root.style.fontSize = 18; root.style.flexGrow = 1;

            play = Fill(root); play.pickingMode = PickingMode.Ignore;
            flash = Fill(root); flash.pickingMode = PickingMode.Ignore;

            var info = Box(play, 24, null, 24, null, 330);
            title = Text(info, 24, true); shards = Text(info, 18); shards.style.color = new Color(0.85f, 0.42f, 0);

            var clock = Box(play, 24, 24, null, null, 300);
            time = Text(clock, 30, true); law = Text(clock, 15); law.style.color = Dim;
            rateFill = Bar(clock, "קצב הזמן");

            body = Box(play, null, 24, null, 24, 300);
            energyFill = Bar(body, "אנרגיית W: יציאה (Shift), יד (F)"); xwFill = Bar(body, "סיבוב XW: צר  (Q / E)"); ywFill = Bar(body, "סיבוב YW: שטוח  (Z / C)");

            var center = new VisualElement { pickingMode = PickingMode.Ignore };
            center.style.position = Position.Absolute; center.style.left = 0; center.style.right = 0; center.style.bottom = 24; center.style.alignItems = Align.Center;
            play.Add(center);
            toast = Card(center, 20); prompt = Card(center, 20); hint = Card(center, 17);

            aim = new VisualElement { pickingMode = PickingMode.Ignore }; var a = aim.style; a.position = Position.Absolute; a.left = a.top = Length.Percent(50); a.width = a.height = 7; a.marginLeft = a.marginTop = -3.5f;
            a.backgroundColor = new Color(1, 1, 1, 0.85f); a.borderTopLeftRadius = a.borderTopRightRadius = a.borderBottomLeftRadius = a.borderBottomRightRadius = 4; play.Add(aim);
            var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.position = Position.Absolute; top.style.left = top.style.right = 0; top.style.top = 18; top.style.alignItems = Align.Center; play.Add(top);
            view = Btn(top, "", game.ToggleView, new Color(0.13f, 0.14f, 0.32f, 0.55f)); view.style.fontSize = 15; view.style.paddingTop = view.style.paddingBottom = 6;

            mapPanel = Box(root, 150, null, 24, null, 330);
            var mapTitle = Text(mapPanel, 16, true); mapTitle.text = "מימד 5: קווי הזמן  (Tab)";
            mapRows = new ScrollView(ScrollViewMode.Vertical); mapPanel.Add(mapRows); mapRows.style.maxHeight = 480;
            mapDraw = new VisualElement { pickingMode = PickingMode.Ignore }; mapDraw.generateVisualContent += DrawMap;

            win = Cover(root); winText = Text(win, 40, true);
            Btn(win, "לשלב הבא  (Enter)", game.Next); Btn(win, "תפריט", game.OpenMenu);

            menu = Cover(root);
            var head = Text(menu, 76, true); head.text = "5D"; head.style.color = new Color(1, 0.42f, 0.2f); head.style.marginBottom = 0;
            levelButtons = new Button[Levels.All.Length];
            Section(false, "המשחק: שלושה מימדי מרחב, זמן שתלוי בתנועה, וקווי זמן", "WASD תנועה · עכבר מבט · רווח קפיצה · 1/2/3 בחירה בצומת · T קו זמן הבא · Tab מפה · V גוף ראשון / שלישי · R חזרה לתחילת הזמן · H רמז · Backspace התחלה מחדש");
            Section(true, "מצב מיוחד: דמות 4D גאומטרית בעולם 3D, עם כל הכוחות", "בנוסף: E/Q גוף צר · C/Z גוף שטוח · Shift יציאה לציר W · F יד דרך W");
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.RowReverse; row.style.marginTop = 12; menu.Add(row);
            resume = Btn(row, "המשך  (Esc)", game.Resume); Btn(row, "הגדרות", game.ToggleSettings); Btn(row, "יציאה מהמשחק", Application.Quit);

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

        void Section(bool fourD, string name, string keys)
        {
            var color = fourD ? Violet : Blue;
            var h = Text(menu, 22, true); h.text = name; h.style.color = color; h.style.marginTop = 14;
            var grid = new VisualElement(); grid.style.flexDirection = FlexDirection.RowReverse; grid.style.flexWrap = Wrap.Wrap; grid.style.width = 1000; grid.style.justifyContent = Justify.Center; menu.Add(grid);
            for (int i = 0; i < Levels.All.Length; i++)
            {
                if (Levels.All[i].FourD != fourD) continue;
                int level = i; var b = Btn(grid, "", () => game.Load(level), color); b.style.width = 232; b.style.height = 78; b.style.whiteSpace = WhiteSpace.Normal;
                levelButtons[i] = b;
            }
            var k = Text(menu, 15); k.text = keys; k.style.color = Dim;
        }
        /// <summary>Levels are numbered separately in each mode.</summary>
        static int Number(int i) => Levels.All.Take(i + 1).Count(l => l.FourD == Levels.All[i].FourD);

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
        static VisualElement Bar(VisualElement parent, string name)
        {
            var l = Text(parent, 15); l.text = name; l.style.marginTop = 6;
            var back = new VisualElement(); back.style.height = 8; back.style.backgroundColor = new Color(0.1f, 0.15f, 0.4f, 0.14f); back.style.marginTop = 3; parent.Add(back);
            var fill = new VisualElement(); fill.style.height = 8; fill.style.position = Position.Absolute; fill.style.left = 0; fill.style.backgroundColor = Violet; back.Add(fill); return fill;
        }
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
        public void LevelLoaded() { mapKey = ""; toastLeft = 0; }
        public void OnEvent(GameEvent e)
        {
            string s = e switch {
                GameEvent.Fork => "המציאות התפצלה! כל האפשרויות קיימות עכשיו. T עובר ביניהן",
                GameEvent.Rewind => "זמן 0, קו זמן חדש. ההד שלך חוזר על הצעדים שלך",
                GameEvent.Death => "קו הזמן קרס. חזרת להתחלה, והרסיסים נשארו איתך",
                GameEvent.Ejected => "נגמרה האנרגיה של W, והמרחב דחף אותך החוצה",
                GameEvent.Shard => "רסיס נאסף",
                GameEvent.Reach => "היד עברה דרך W והוציאה את הרסיס", _ => null };
            if (s != null) { toast.text = s; toastLeft = 4; }
            if (e == GameEvent.Fork || e == GameEvent.Shift || e == GameEvent.Rewind || e == GameEvent.Death) flashA = 0.45f;
        }

        // ---------- every frame ----------
        public void Refresh(float dt)
        {
            var sim = game.Sim; var color = WorldView.ColorOf(sim.Current);
            Show(menu, game.InMenu && !game.SettingsOpen); Show(settings, game.InMenu && game.SettingsOpen); Mark(toy, !Look.Realistic); Mark(real, Look.Realistic); Mark(first, game.FirstPerson); Mark(third, !game.FirstPerson); Show(aim, game.FirstPerson); view.text = game.FirstPerson ? "V  מעבר לגוף שלישי" : "V  מעבר לגוף ראשון"; Show(win, sim.Won && !game.InMenu); Show(play, !game.InMenu && !sim.Won);
            Show(mapPanel, !game.InMenu && !sim.Won && sim.Can(Ability.Shift));
            flashA = Mathf.MoveTowards(flashA, 0, dt * 1.4f); flash.style.backgroundColor = new Color(color.r, color.g, color.b, flashA);
            if (game.InMenu)
            {
                for (int i = 0; i < levelButtons.Length; i++) levelButtons[i].text = $"{Number(i)}. {Levels.All[i].Name}{(GameView.IsDone(i) ? "  ★" : "")}\n<size=14>{Levels.All[i].Dim}</size>";
                Show(resume, sim.Started || sim.T > 0); return;
            }
            if (sim.Won) { winText.text = $"הגעת! קו זמן {sim.Current.Id} הוא המציאות שלך"; return; }

            title.text = $"{(sim.Level.FourD ? "מיוחד " : "")}{Number(game.LevelIndex)}. {sim.Level.Name}"; shards.text = $"רסיסים: {sim.Shards.Count} מתוך {sim.Level.Shards.Length}";
            time.text = $"זמן: {sim.T:0.0}"; law.text = LawNames[(int)sim.Law];
            rateFill.style.width = Length.Percent(Mathf.Abs(sim.Rate) * 100); rateFill.style.backgroundColor = sim.Rate < 0 ? new Color(1, 0.35f, 0.25f) : color;
            Show(body, sim.Level.FourD);
            energyFill.style.width = Length.Percent(sim.Energy / Simulation.MaxEnergy * 100);
            Show(energyFill.parent, sim.Can(Ability.Phase));
            xwFill.style.width = Length.Percent(sim.Xw / Mathf.PI * 200); ywFill.style.width = Length.Percent(sim.Yw / Mathf.PI * 200);

            var node = sim.NearNode();
            Show(prompt, node != null);
            if (node != null) prompt.text = sim.Current.Choices.TryGetValue(node.Id, out var d)
                ? $"כאן נבחר: {node.Options[d.Option]}. שאר האפשרויות קיימות בקווים אחרים (T)"
                : $"<b>{node.Label}</b>   " + string.Join("   ", node.Options.Select((o, i) => $"[{i + 1}] {o}"));
            else if (sim.ReachTarget() >= 0) { Show(prompt, true); prompt.text = "[F] הושט יד דרך W וקח את הרסיס"; }
            toastLeft -= dt; Show(toast, toastLeft > 0);
            Show(hint, game.HintOpen); hint.text = sim.Level.Hint + "  <color=#5c6694>(H מסתיר)</color>";
            RefreshMap();
        }

        void RefreshMap()
        {
            var sim = game.Sim;
            mapPanel.style.width = game.MapOpen ? 760 : 330;
            string key = game.MapOpen + ":" + sim.Current.Id + ":" + string.Join("|", sim.Timelines.Select(t => t.Id + t.Key + t.Echoes.Count));
            if (key != mapKey)
            {
                mapKey = key; mapRows.Clear();
                var area = new VisualElement(); area.style.height = sim.Timelines.Count * RowH; mapRows.Add(area);
                area.Add(mapDraw); mapDraw.style.position = Position.Absolute; mapDraw.style.left = 0; mapDraw.style.top = 0; mapDraw.style.bottom = 0; mapDraw.style.right = 190;
                for (int i = 0; i < sim.Timelines.Count; i++)
                {
                    var t = sim.Timelines[i];
                    var b = new Button(() => { game.Sim.ShiftTo(t); if (game.MapOpen) game.ToggleMap(); }) { focusable = false };
                    var s = b.style; s.position = Position.Absolute; s.right = 0; s.top = i * RowH + 2; s.height = RowH - 4; s.width = 184; s.fontSize = 14; s.color = Ink; s.unityTextAlign = TextAnchor.MiddleRight;
                    s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0; s.overflow = Overflow.Hidden;
                    s.backgroundColor = Color.Lerp(Color.white, WorldView.ColorOf(t), t == sim.Current ? 0.55f : 0.2f); s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 0;
                    var chosen = sim.Level.Nodes.Where(n => t.Choices.ContainsKey(n.Id)).Select(n => n.Options[t.Choices[n.Id].Option]);
                    b.text = $"קו {t.Id}" + string.Concat(chosen.Select(c => " · " + c)) + (t.Echoes.Count > 0 ? $" · הדים: {t.Echoes.Count}" : "");
                    area.Add(b);
                }
            }
            mapDraw.MarkDirtyRepaint();
        }

        /// <summary>The multiverse: time runs left to right, every row is a timeline, and forks connect parent to child.</summary>
        void DrawMap(MeshGenerationContext ctx)
        {
            var sim = game.Sim; var p = ctx.painter2D; float w = mapDraw.resolvedStyle.width - 16;
            if (float.IsNaN(w) || w <= 0) return;
            float max = Mathf.Max(10, sim.T, sim.Timelines.Max(t => t.ForkT + 2));
            Vector2 At(int row, float t) => new Vector2(8 + w * t / max, (row + 0.5f) * RowH);
            for (int i = 0; i < sim.Timelines.Count; i++)
            {
                var t = sim.Timelines[i]; var c = WorldView.ColorOf(t); bool here = t == sim.Current;
                p.strokeColor = here ? c : new Color(c.r, c.g, c.b, 0.55f); p.lineWidth = here ? 4 : 2;
                p.BeginPath();
                int parent = sim.Timelines.FindIndex(x => x.Id == t.Parent);
                if (parent >= 0) { p.MoveTo(At(parent, t.ForkT)); p.LineTo(At(i, t.ForkT)); } else p.MoveTo(At(i, t.ForkT));
                p.LineTo(At(i, max)); p.Stroke();
                foreach (var d in t.Choices.Values) Dot(p, At(i, d.T), 4, c);
                if (here) Dot(p, At(i, sim.T), 7, Ink);
            }
        }
        static void Dot(Painter2D p, Vector2 at, float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }
    }
}
