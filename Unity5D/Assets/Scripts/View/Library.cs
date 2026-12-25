using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>A small painted planet in the colours of a world.</summary>
    public class Planet : VisualElement
    {
        Mood look; int seed;
        public Planet(float size) { style.width = style.height = size; style.flexShrink = 0; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public Planet Of(int mode, int kind, int number) { look = Mood.Planet(mode, kind); seed = number; MarkDirtyRepaint(); return this; }
        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; var c = contentRect.center; float r = contentRect.width / 2 - 3; var dice = new Dice(seed); Vector2 On(float a, float d) => c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            void Disc(Vector2 at, float size, Color k) { p.fillColor = k; p.BeginPath(); p.Arc(at, size, 0, 360); p.Fill(); }
            Disc(c, r + 2.5f, new Color(1, 1, 1, 0.75f)); Disc(c, r, Color.Lerp(look.Shallow, look.Deep, 0.45f));
            for (int i = 0; i < 7; i++) { float size = r * dice.Range(0.18f, 0.44f); Disc(On(i * 2.4f + dice.Next(), (r - size) * Mathf.Sqrt(dice.Range(0.1f, 1))), size, i % 3 == 2 ? look.Leaf : look.Grass); }
            p.fillColor = new Color(0.05f, 0.05f, 0.2f, 0.22f); p.BeginPath(); p.Arc(c, r, -30, 120); p.QuadraticCurveTo(On(0.785f, r * 0.55f), On(-0.5236f, r)); p.ClosePath(); p.Fill();      // the side of the night
        }
    }

    /// <summary>The menu. Three pages: the two games, the shelf with all the worlds that were made, and the table where a new world is made.</summary>
    public class Library
    {
        const int Home = 0, Shelf = 1, Maker = 2;
        static readonly string[] games = { "הממד החמישי", "אורח מהממד הרביעי" }, about = { "ההליכה שלך מזיזה את הזמן.\nכל מעשה מפצל את העולם, ואפשר ללכת ביניהם.", "מה שאפשר לעשות לציור על דף,\nאתם יכולים לעשות לעולם הזה." },
            folks = { "אנשים", "רובוטים", "דינוזאורים", "אף אחד", "אנשי פטריות" }, shapes = { "גבעות", "דיונות", "מדרגות", "מכתשים", "רכסים" };
        static readonly Color soft = new Color(0.13f, 0.14f, 0.32f, 0.75f), pale = new Color(0.36f, 0.4f, 0.58f, 0.85f);

        readonly GameView game; readonly VisualElement[] pages = new VisualElement[3]; readonly Button[] modes = new Button[2]; readonly Button resume; readonly Label title; readonly ScrollView list; readonly VisualElement below;
        int page, from, mode, seed; bool open, typed; readonly int[] pick = new int[3]; TextField name; Planet planet; Action marks;

        public Library(VisualElement cover, GameView game)
        {
            this.game = game; for (int i = 0; i < 3; i++) { pages[i] = new VisualElement(); pages[i].style.alignItems = Align.Center; cover.Add(pages[i]); Hud.Show(pages[i], i == Home); }

            var head = Hud.Text(pages[Home], 110, true); head.text = "5D"; head.style.color = new Color(1, 0.42f, 0.2f); head.style.marginBottom = 10;
            var two = Row(pages[Home]); for (int i = 0; i < 2; i++) { int m = i; modes[i] = Hud.Btn(two, "", () => Enter(m), i == 0 ? Hud.Blue : Hud.Violet); var s = modes[i].style; s.width = 440; s.height = 190; s.whiteSpace = WhiteSpace.Normal; s.fontSize = 30; s.marginLeft = s.marginRight = 12; }
            var row = Row(pages[Home], 26); resume = Hud.Btn(row, "", game.Resume, soft); Hud.Btn(row, "הגדרות", game.ToggleSettings, soft); Hud.Btn(row, "יציאה", Application.Quit, soft);

            title = Hud.Text(pages[Shelf], 40, true); title.style.marginBottom = 8;
            list = new ScrollView(ScrollViewMode.Vertical) { mouseWheelScrollSize = 60, horizontalScrollerVisibility = ScrollerVisibility.Hidden }; list.style.width = 960; list.style.maxHeight = 540; list.style.flexShrink = 1; pages[Shelf].Add(list); Hud.Thin(list);
            below = Row(pages[Shelf], 14);
        }

        static VisualElement Row(VisualElement parent, float above = 0) { var r = new VisualElement(); r.style.flexDirection = FlexDirection.RowReverse; r.style.alignItems = Align.Center; r.style.marginTop = above; parent.Add(r); return r; }
        static string Some(int n, string one, string many) => n == 1 ? one : $"{n} {many}";

        // ---------- the pages ----------
        void Go(int to)
        {
            name?.Blur(); page = to; for (int i = 0; i < 3; i++) Hud.Show(pages[i], i == to);
            if (to == Home)
            {
                var all = game.Worlds(); for (int i = 0; i < 2; i++) { int n = all.Count(c => c.Mode == i); modes[i].text = $"{games[i]}{(i == 1 && GameView.IsDone(1) ? "  ★" : "")}\n<size=17>{about[i]}</size>\n<size=15>{(n == 0 ? " " : Some(n, "עולם אחד על המדף", "עולמות על המדף"))}</size>"; }
                Hud.Show(resume, game.Sim.Kept.Id != "" && !game.Sim.Won); resume.text = $"המשך: {game.Sim.Kept.Name}  (Esc)";
            }
            else if (to == Shelf) Fill();
        }
        /// <summary>Called every frame. The files are read only when the menu opens.</summary>
        public void Tick(bool on) { if (on == open) return; open = on; if (on) Go(page); else { name?.Blur(); page = Home; } }
        /// <summary>One page back. False on the first page.</summary>
        public bool Back() { if (page == Home) return false; Go(page == Maker ? from : Home); return true; }
        void Enter(int m) { mode = m; if (m == 0 && game.Worlds(0).Count == 0) Create(0); else Go(Shelf); }

        // ---------- the shelf ----------
        void Fill()
        {
            below.Clear(); Hud.Btn(below, "עולם חדש", () => Create(mode), mode == 0 ? Hud.Blue : Hud.Violet); Hud.Btn(below, "חזרה  (Esc)", () => Back(), soft);
            title.text = games[mode]; list.Clear(); list.scrollOffset = Vector2.zero; var all = game.Worlds(mode);
            foreach (var c in all)
            {
                var parts = new List<string>(); if (mode == 1) parts.Add($"גבישים: {c.Got} מתוך {c.All}"); else if (c.Stars > 0) parts.Add("✦ " + Some(c.Stars, "אור אחד", "אורות"));
                if (c.Worlds > 1) parts.Add($"{c.Worlds} ענפים"); parts.Add(Some(c.Lines, "שורה אחת ביומן", "שורות ביומן")); if (c.Played >= 60) parts.Add(Simulation.Span(c.Played)); if (c.Done) parts.Add("הושלם ★");
                var row = Item(c.Name, string.Join("   ·   ", parts), mode == 0 ? c.Biome : c.Plan.Theme, (int)(c.Made >> 8 & 0xffff), () => game.Open(c.Id));
                Button gone = null; bool sure = false; gone = Hud.Btn(row, "למחוק", () => { if (sure) { game.Delete(c.Id); Fill(); } else { sure = true; gone.text = "בטוח? למחוק"; } }, pale); gone.RegisterCallback<MouseLeaveEvent>(_ => { sure = false; gone.text = "למחוק"; });
            }
            if (mode == 0) return;      // worlds of the visitor that are always there
            foreach (var p in Levels.Ready) if (!all.Any(c => c.Plan.Same(p))) Item(Levels.NameOf(1, p.Theme, p.Seed), (p.Seed == 0 ? 10 : Levels.Crystals[p.Size]) + " גבישים   ·   כאן עוד לא קרה כלום", p.Theme, p.Seed, () => Begin(Simulation.Visit(p), Levels.NameOf(1, p.Theme, p.Seed)));
        }
        VisualElement Item(string name, string details, int look, int number, Action enter)
        {
            var row = Row(list, 0); Hud.Frame(row, 12); row.style.marginBottom = 8; row.Add(new Planet(62).Of(mode, look, number));
            var words = new VisualElement(); words.style.flexGrow = 1; words.style.flexShrink = 1; words.style.marginRight = 14; row.Add(words); Hud.Text(words, 23, true).text = name; var d = Hud.Text(words, 15); d.text = details; d.style.color = Hud.Dim;
            Hud.Btn(row, "להיכנס", enter, mode == 0 ? Hud.Blue : Hud.Violet); return row;
        }
        void Begin(SaveData d, string called) { d.Name = called; game.Play(d); }

        // ---------- the table of worlds: how it looks, who lives there, how big it is ----------
        public void Create(int m)
        {
            from = page == Shelf ? Shelf : Home; mode = m; typed = false; marks = null; var p = pages[Maker]; p.Clear(); Hud.Text(p, 40, true).text = "עולם חדש";
            var top = Row(p, 4); planet = new Planet(104); top.Add(planet); var box = new VisualElement(); box.style.marginRight = 18; top.Add(box); Hud.Text(box, 16, true).text = "איך קוראים לו?";
            name = new TextField { maxLength = 30 }; name.style.width = 440; name.style.marginLeft = name.style.marginRight = 0; box.Add(name); name.RegisterValueChangedCallback(_ => typed = true);
            var input = name.Q(TextField.textInputUssName).style; input.backgroundColor = Color.white; input.color = Hud.Ink; input.fontSize = 24; input.paddingLeft = input.paddingRight = 14; input.paddingTop = input.paddingBottom = 8; input.unityTextAlign = TextAnchor.MiddleRight;
            input.borderTopLeftRadius = input.borderTopRightRadius = input.borderBottomLeftRadius = input.borderBottomRightRadius = 12; input.borderTopWidth = input.borderBottomWidth = input.borderLeftWidth = input.borderRightWidth = 0;
            if (m == 0) { Group(0, "איך הוא נראה?", Levels.Names.Select(n => n.Substring(5)).ToArray(), true); Group(1, "מי גר בו?", folks); Group(2, "מה צורת הארץ?", shapes); }
            else { Group(0, "איך הוא נראה?", Levels.Themes, true); Group(1, "כמה הוא גדול?", Levels.Sizes.Select((s, i) => $"{s}\n<size=14>{Levels.Crystals[i]} גבישים</size>").ToArray()); }
            var end = Row(p, 18); Hud.Btn(end, "ליצור את העולם", Make, m == 0 ? Hud.Blue : Hud.Violet).style.fontSize = 24; Hud.Btn(end, "להפתיע אותי", Surprise, soft); Hud.Btn(end, "חזרה  (Esc)", () => Back(), soft);
            Surprise(); if (m == 0) pick[1] = Dna.People; else pick[1] = 1; Renew(); Go(Maker);
        }
        void Group(int which, string ask, string[] names, bool looks = false)
        {
            var t = Hud.Text(pages[Maker], 18, true); t.text = ask; t.style.marginTop = 12; t.style.marginBottom = 2; var row = Row(pages[Maker]); row.style.flexWrap = Wrap.Wrap; row.style.justifyContent = Justify.Center; row.style.width = 5 * 176;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i; var b = Hud.Btn(row, names[i], () => { pick[which] = k; Renew(); }, pale); var s = b.style; s.width = 164; s.whiteSpace = WhiteSpace.Normal; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 4; s.paddingTop = s.paddingBottom = 7;
                if (looks) { s.paddingRight = 60; s.height = 60; s.unityTextAlign = TextAnchor.MiddleRight; var small = new Planet(44).Of(mode, i, i * 7 + 3); small.style.position = Position.Absolute; small.style.right = 8; small.style.top = 4; b.Add(small); }
                marks += () => Hud.Mark(b, pick[which] == k);
            }
        }
        void Surprise() { for (int i = 0; i < 3; i++) pick[i] = UnityEngine.Random.Range(0, mode == 0 ? i == 0 ? 10 : 5 : i == 0 ? 4 : 3); Renew(); }
        void Renew() { seed = UnityEngine.Random.Range(1, 1000000); planet.Of(mode, pick[0], seed); marks(); if (!typed || name.value.Trim() == "") { name.SetValueWithoutNotify(Levels.NameOf(mode, pick[0], seed)); typed = false; } }
        void Make()
        {
            string called = name.value.Trim(); if (called == "") called = Levels.NameOf(mode, pick[0], seed);
            Begin(mode == 0 ? Simulation.New(Levels.Born(seed, pick[0], pick[1], pick[2])) : Simulation.Visit(new Plan { Seed = seed, Theme = pick[0], Size = pick[1] }), called);
        }
    }
}
