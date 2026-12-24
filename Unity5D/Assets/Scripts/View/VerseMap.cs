using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>The map of all universes (T). Every card is a live picture: the clocks go on, so ages change while you look.</summary>
    public class VerseMap
    {
        const float W = 236, H = 328, StepX = 300, StepY = 350, Sky = 120;
        class Card { public Universe U; public VisualElement Box, Picture; public Label Name, Age, Flow; public Vector2 At; }

        readonly GameView game; readonly ScrollView scroll; readonly VisualElement field, lines; readonly Label tip, notes; readonly List<Card> cards = new List<Card>(); float next;

        public VerseMap(VisualElement cover, GameView game)
        {
            this.game = game; cover.style.justifyContent = Justify.FlexStart; cover.style.backgroundColor = new Color(0.09f, 0.1f, 0.26f, 0.93f);
            var title = Hud.Text(cover, 34, true); title.text = "מפת היקומים"; title.style.color = Color.white; title.style.marginTop = 18;
            tip = Hud.Text(cover, 18); tip.style.color = new Color(0.8f, 0.86f, 1); tip.style.unityTextAlign = TextAnchor.MiddleCenter; tip.style.marginBottom = 8;
            scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal); scroll.style.flexGrow = 1; scroll.style.alignSelf = Align.Stretch; scroll.style.marginLeft = scroll.style.marginRight = 30; scroll.style.marginBottom = 10; cover.Add(scroll);
            field = new VisualElement(); field.style.flexShrink = 0; scroll.Add(field); lines = new VisualElement { pickingMode = PickingMode.Ignore }; lines.generateVisualContent += DrawLines;
            var page = new ScrollView(ScrollViewMode.Vertical); page.style.width = 900; page.style.height = 176; page.style.flexShrink = 0; page.style.backgroundColor = new Color(1, 1, 1, 0.1f); page.style.paddingLeft = page.style.paddingRight = 18; page.style.paddingTop = page.style.paddingBottom = 8; page.style.borderTopLeftRadius = page.style.borderTopRightRadius = page.style.borderBottomLeftRadius = page.style.borderBottomRightRadius = 14; cover.Add(page);
            notes = Hud.Text(page, 16); notes.style.color = new Color(0.92f, 0.95f, 1);
            Hud.Btn(cover, "חזרה  (T)", game.ToggleMap);
        }

        /// <summary>A family tree: the first universe is on the right, and every decision adds a column to the left.</summary>
        public void Open()
        {
            var all = game.Sim.Verses; cards.Clear(); field.Clear(); field.Add(lines); lines.style.position = Position.Absolute; lines.style.left = lines.style.right = lines.style.top = lines.style.bottom = 0;
            var children = all.ToLookup(u => u.Parent); float row = 0; var at = new Dictionary<int, float>();
            float Place(Universe u) { var own = children[u.Id].Where(c => c != u).ToList(); float y = own.Count == 0 ? row++ : own.Select(Place).ToList().Average(); return at[u.Id] = y; }
            Place(all[0]); int last = all.Max(u => u.Chapter); field.style.width = last * StepX + 20; field.style.height = row * StepY;
            foreach (var u in all) cards.Add(Make(u, new Vector2((u.Chapter - 1) * StepX + 10, at[u.Id] * StepY + 6)));
            tip.text = all.Count == 1 ? "כרגע יש רק עולם אחד" : "הזמן בכולם ממשיך לרוץ, כמו שהשארת אותו"; Tell(game.Sim.Here);
            next = 0; Tick(); var mine = cards.First(c => c.U == game.Sim.Here).Box; scroll.schedule.Execute(() => scroll.ScrollTo(mine)).ExecuteLater(60);
        }

        Card Make(Universe u, Vector2 at)
        {
            var c = new Card { U = u, At = at }; bool here = u == game.Sim.Here; var color = WorldView.ColorOf(u.Id);
            var b = c.Box = new VisualElement(); field.Add(b); var s = b.style; s.position = Position.Absolute; s.right = at.x; s.top = at.y; s.width = W; s.height = H; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0;
            s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0; s.backgroundColor = new Color(0.97f, 0.98f, 1); s.overflow = Overflow.Hidden; s.alignItems = Align.Stretch; s.justifyContent = Justify.FlexStart;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 16; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = here ? 6 : 3; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = here ? new Color(1, 0.75f, 0.15f) : color;
            b.RegisterCallback<MouseEnterEvent>(_ => { s.scale = new Scale(Vector2.one * 1.04f); Tell(u); }); b.RegisterCallback<MouseLeaveEvent>(_ => s.scale = new Scale(Vector2.one));
            c.Picture = new VisualElement { pickingMode = PickingMode.Ignore }; c.Picture.style.height = Sky; c.Picture.style.flexShrink = 0; c.Picture.generateVisualContent += ctx => Paint(ctx.painter2D, u, W - (here ? 12 : 6), Sky); b.Add(c.Picture);
            Label Row(int size, bool bold) { var l = Hud.Text(b, size, bold); l.pickingMode = PickingMode.Ignore; l.style.color = Hud.Ink; l.style.marginLeft = l.style.marginRight = 10; l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden; l.style.marginTop = 1; return l; }
            c.Name = Row(15, true); c.Age = Row(14, false); c.Flow = Row(14, true); var tale = Row(15, true); tale.style.whiteSpace = WhiteSpace.Normal; tale.style.color = Hud.Ink; tale.text = !string.IsNullOrEmpty(u.Choice) ? $"החלטת: {u.Choice}" : u.Tale ?? "כאן הכול התחיל";
            if (u.Id != game.Sim.Verses[0].Id) { var split = Row(12, false); split.style.whiteSpace = WhiteSpace.Normal; split.style.color = Hud.Dim; split.text = $"נפרד ב{Era.Names[Era.At(u.Born)]}, {Era.Say(Era.Year(u.Born))}, בשעה {Mathf.FloorToInt(Mathf.Repeat(8 + u.Born / Level.Day * 24, 24))}:00"; }
            return c;
        }

        /// <summary>What people said there. Finding out what it means is the game.</summary>
        void Tell(Universe u)
        { notes.text = $"<b>מה ששמעת ב{u.Name}</b>\n" + (u.Heard.Count == 0 ? "עוד לא דיברת כאן עם אף אחד" : string.Join("\n", Enumerable.Reverse(u.Heard))); }

        public void Tick()
        {
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.2f; var sim = game.Sim;
            foreach (var c in cards)
            {
                var u = c.U; bool here = u == sim.Here; float t = here ? sim.T : u.T, flow = here ? sim.Flow : u.Flow;
                c.Name.text = here ? $"כאן: {u.Name}" : u.Name; c.Age.text = $"{Era.Names[Era.At(t, u.End)]}, {Era.Say(Era.Year(t))}";
                bool stuck = flow > 0 ? t >= u.Last - 0.5f : t <= 0.5f; c.Flow.text = $"{(stuck ? "הגיע לקצה הזמן" : (flow > 0 ? "קדימה" : "אחורה") + $" ×{Mathf.Abs(flow):0.#}")}"; c.Flow.style.color = flow > 0 ? Hud.Blue : Hud.Red;
                c.Picture.MarkDirtyRepaint();
            }
        }

        void DrawLines(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float w = lines.resolvedStyle.width; if (float.IsNaN(w)) return;
            foreach (var c in cards)
            {
                var from = cards.Find(o => o.U.Id == c.U.Parent && o != c); if (from == null) continue; var color = WorldView.ColorOf(c.U.Id);
                Vector2 a = new Vector2(w - from.At.x - W, from.At.y + H / 2), b = new Vector2(w - c.At.x, c.At.y + H / 2); float half = (a.x - b.x) / 2;
                p.strokeColor = color; p.lineWidth = 5; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(a); p.BezierCurveTo(a - new Vector2(half, 0), b + new Vector2(half, 0), b); p.Stroke();
            }
        }

        // ---------- the picture of a universe ----------
        static float Hash(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f, 1);
        static void Shape(Painter2D p, Color c, params Vector2[] at) { p.fillColor = c; p.BeginPath(); p.MoveTo(at[0]); for (int i = 1; i < at.Length; i++) p.LineTo(at[i]); p.ClosePath(); p.Fill(); }
        static void Rect(Painter2D p, Color c, float x, float y, float w, float h) => Shape(p, c, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h));
        static void Circle(Painter2D p, Color c, float x, float y, float r) { p.fillColor = c; p.BeginPath(); p.Arc(new Vector2(x, y), r, 0, 360); p.Fill(); }
        static Color Dark(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        void Paint(Painter2D p, Universe u, float w, float h)
        {
            float t = u == game.Sim.Here ? game.Sim.T : u.T; int era = Era.At(t, u.End), style = u.Dna.Style(era); var m = Mood.Of(u.Dna, t, u.End); float hour = Mathf.Repeat(8 + t / Level.Day * 24, 24), light = Mathf.Clamp01(0.5f + 0.9f * Mathf.Cos((hour - 12) / 12 * Mathf.PI)), dim = Mathf.Lerp(0.35f, 1, light);
            var high = Color.Lerp(new Color(0.07f, 0.09f, 0.25f), Color.Lerp(new Color(0.35f, 0.68f, 1), m.Air, m.Tint), light); var low = Color.Lerp(high, Color.white, 0.45f * light); for (int i = 0; i < 6; i++) Rect(p, Color.Lerp(high, low, i / 5f), 0, h * 0.11f * i, w, h * 0.11f + 1);
            float a = (hour - 6) / 12 * Mathf.PI; bool day = Mathf.Sin(a) > 0; if (!day) { a += Mathf.PI; for (int i = 0; i < 9; i++) Circle(p, new Color(1, 1, 1, 0.8f), Hash(i, 3) * w, Hash(i, 4) * h * 0.4f, 1.2f); }
            Circle(p, day ? new Color(1, 0.86f, 0.35f) : new Color(0.92f, 0.95f, 1), w / 2 - Mathf.Cos(a) * w * 0.42f, h * 0.6f - Mathf.Abs(Mathf.Sin(a)) * h * 0.45f, day ? 11 : 8);
            float Ground(float x) => h * 0.7f - Mathf.Sin(x / w * 5 + u.Dna.Seed % 7) * 9 - Mathf.Sin(x / w * 11 + u.Dna.Seed % 5) * 4;
            void Hill(Color c, float lift, float phase) { var l = new List<Vector2>(); for (int i = 0; i <= 16; i++) { float x = w * i / 16; l.Add(new Vector2(x, Ground(x + phase) - lift)); } l.Add(new Vector2(w, h)); l.Add(new Vector2(0, h)); Shape(p, c, l.ToArray()); }
            Hill(Dark(Color.Lerp(m.Rock, low, 0.45f), dim), 24, 60); Hill(Dark(m.Grass, dim), 0, 0); Rect(p, Dark(m.Fire > 0.2f ? new Color(1, 0.45f, 0.08f) : m.Shallow, m.Fire > 0.2f ? 1 : dim), 0, h * 0.9f, w, h * 0.1f);
            for (int i = 0; i < 8; i++)
            {
                float x = w * (i + 0.5f) / 8 + (Hash(u.Dna.Seed, i) - 0.5f) * 12, y = Ground(x) + 3, s = 0.8f + 0.5f * Hash(i, u.Dna.Seed); bool house = era >= Era.Stone && era <= Era.After && u.Dna.Folk != Dna.Nobody && i % 2 == 1;
                if (house) Home(p, era == Era.After ? Era.City : style, x, y, s, dim, 1 - light, era == Era.After); else if (era > Era.Dawn) Plant(p, era == Era.Ruin ? -1 : u.Dna.Biome, x, y, s, m, dim);
            }
            if (era == Era.Beasts) Dino(p, w * 0.5f, Ground(w * 0.5f) + 4, Dark(new Color(0.3f, 0.55f, 0.32f), dim));
            if (era == Era.Dawn || u.Dna.Biome == Dna.Volcano && era != Era.Ruin) { float x = w * 0.75f, y = Ground(x); Shape(p, Dark(m.Rock, dim), new Vector2(x - 34, y + 6), new Vector2(x - 9, y - 42), new Vector2(x + 9, y - 42), new Vector2(x + 34, y + 6)); Shape(p, new Color(1, 0.45f, 0.1f), new Vector2(x - 8, y - 42), new Vector2(x + 8, y - 42), new Vector2(x + 2, y - 14)); }
        }
        static void Home(Painter2D p, int style, float x, float y, float s, float dim, float night, bool wreck)
        {
            var lit = night > 0.5f && !wreck ? new Color(1, 0.85f, 0.4f) : Dark(new Color(0.3f, 0.36f, 0.45f), dim);
            switch (style)
            {
                case Era.Stone: Shape(p, Dark(new Color(0.78f, 0.6f, 0.36f), dim), new Vector2(x - 12 * s, y), new Vector2(x, y - 20 * s), new Vector2(x + 12 * s, y)); Shape(p, lit, new Vector2(x - 3, y), new Vector2(x, y - 9 * s), new Vector2(x + 3, y)); break;
                case Era.Ancient: for (int i = -1; i < 2; i++) Rect(p, Dark(new Color(0.93f, 0.89f, 0.8f), dim), x + i * 8 * s - 2, y - 18 * s, 4, 18 * s); Shape(p, Dark(new Color(0.86f, 0.8f, 0.7f), dim), new Vector2(x - 14 * s, y - 18 * s), new Vector2(x, y - 27 * s), new Vector2(x + 14 * s, y - 18 * s)); break;
                case Era.Village: Rect(p, Dark(new Color(0.98f, 0.93f, 0.85f), dim), x - 9 * s, y - 13 * s, 18 * s, 13 * s); Shape(p, Dark(new Color(0.88f, 0.36f, 0.27f), dim), new Vector2(x - 12 * s, y - 13 * s), new Vector2(x, y - 24 * s), new Vector2(x + 12 * s, y - 13 * s)); Rect(p, lit, x - 3, y - 9 * s, 6, 5); break;
                case Era.City: { float t = 42 * s; Rect(p, Dark(wreck ? new Color(0.45f, 0.55f, 0.42f) : new Color(0.68f, 0.72f, 0.78f), dim), x - 9, y - t, 18, t); for (float v = 5; v < t - 6; v += 8) for (int i = 0; i < 2; i++) if (Hash((int)(v + x), i) > 0.25f) Rect(p, lit, x - 6 + i * 7, y - t + v, 5, 4); break; }
                default: { float t = 50 * s; Shape(p, Dark(new Color(0.75f, 0.88f, 1), dim), new Vector2(x - 9, y), new Vector2(x - 3, y - t), new Vector2(x + 3, y - t), new Vector2(x + 9, y)); Circle(p, new Color(0.35f, 1, 0.95f), x, y - t, 5); Rect(p, new Color(0.35f, 1, 0.95f), x - 6, y - t * 0.45f, 12, 2.5f); break; }
            }
        }
        static void Plant(Painter2D p, int biome, float x, float y, float s, Mood m, float dim)
        {
            var leaf = Dark(m.Leaf, dim); var wood = Dark(new Color(0.42f, 0.29f, 0.2f), dim);
            void Trunk(float hi) => Rect(p, wood, x - 1.8f, y - hi, 3.6f, hi);
            switch (biome)
            {
                case -1: Trunk(17 * s); p.strokeColor = wood; p.lineWidth = 2; p.BeginPath(); p.MoveTo(new Vector2(x, y - 9 * s)); p.LineTo(new Vector2(x + 7 * s, y - 17 * s)); p.MoveTo(new Vector2(x, y - 12 * s)); p.LineTo(new Vector2(x - 6 * s, y - 20 * s)); p.Stroke(); break;
                case Dna.Forest: case Dna.Ice: Trunk(6); for (int i = 0; i < 3; i++) Shape(p, leaf, new Vector2(x - (11 - i * 2.5f) * s, y - (4 + i * 7) * s), new Vector2(x, y - (17 + i * 7) * s), new Vector2(x + (11 - i * 2.5f) * s, y - (4 + i * 7) * s)); break;
                case Dna.Desert: { p.strokeColor = leaf; p.lineWidth = 6 * s; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x, y - 21 * s)); p.Stroke(); p.lineWidth = 4 * s; p.BeginPath(); p.MoveTo(new Vector2(x, y - 9 * s)); p.LineTo(new Vector2(x + 8 * s, y - 9 * s)); p.LineTo(new Vector2(x + 8 * s, y - 16 * s)); p.Stroke(); break; }
                case Dna.Mushroom: Rect(p, Dark(new Color(0.95f, 0.88f, 0.78f), dim), x - 3 * s, y - 14 * s, 6 * s, 14 * s); p.fillColor = leaf; p.BeginPath(); p.Arc(new Vector2(x, y - 13 * s), 12 * s, 180, 360); p.ClosePath(); p.Fill(); break;
                case Dna.Crystal: Shape(p, leaf, new Vector2(x - 5 * s, y), new Vector2(x - 6 * s, y - 15 * s), new Vector2(x, y - 27 * s), new Vector2(x + 4 * s, y - 14 * s), new Vector2(x + 5 * s, y)); break;
                case Dna.Jungle: Trunk(20 * s); for (int i = -2; i < 3; i++) { p.strokeColor = leaf; p.lineWidth = 3.5f; p.BeginPath(); p.MoveTo(new Vector2(x, y - 20 * s)); p.QuadraticCurveTo(new Vector2(x + i * 5 * s, y - 28 * s), new Vector2(x + i * 7 * s, y - (18 - Mathf.Abs(i)) * s)); p.Stroke(); } break;
                case Dna.Coral: p.strokeColor = leaf; p.lineCap = LineCap.Round; p.lineWidth = 4 * s; for (int i = -1; i < 2; i++) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.QuadraticCurveTo(new Vector2(x + i * 3, y - 9 * s), new Vector2(x + i * 9 * s, y - 19 * s)); p.Stroke(); } break;
                default: Trunk(12 * s); Circle(p, leaf, x, y - 17 * s, 9 * s); Circle(p, leaf, x - 6 * s, y - 13 * s, 6 * s); Circle(p, leaf, x + 6 * s, y - 13 * s, 6 * s); break;
            }
        }
        static void Dino(Painter2D p, float x, float y, Color c)
        {
            p.strokeColor = c; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.lineWidth = 6; p.BeginPath(); p.MoveTo(new Vector2(x + 24, y - 38)); p.LineTo(new Vector2(x + 17, y - 38)); p.QuadraticCurveTo(new Vector2(x + 15, y - 18), new Vector2(x, y - 15)); p.QuadraticCurveTo(new Vector2(x - 18, y - 14), new Vector2(x - 30, y - 3)); p.Stroke();
            p.lineWidth = 15; p.BeginPath(); p.MoveTo(new Vector2(x - 6, y - 14)); p.LineTo(new Vector2(x + 6, y - 15)); p.Stroke(); Rect(p, c, x - 11, y - 12, 5, 12); Rect(p, c, x + 6, y - 12, 5, 12);
        }
    }
}
