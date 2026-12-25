using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>The tree of all the worlds. Up is the future, and the tree has no top and no bottom. Every world is a line: it leaves its parent at the deed that made it.
    /// In the endless game sideways is the fifth dimension, and lines go away from each other as their worlds become different. The visitor sees every branch in a column of its own.</summary>
    public class Diagram : VisualElement
    {
        const int Steps = 42; const double Cell = 80;      // the endless game is measured at whole steps of time, on a little more than one round of all the ages
        static readonly Color pale = new Color(0.68f, 0.76f, 1, 0.6f), orange = new Color(1, 0.55f, 0.15f); static Texture2D fade;
        readonly GameView game; readonly bool big; readonly List<Label> labels = new List<Label>(); readonly List<(Rect at, int id)> names = new List<(Rect, int)>(); int used;
        readonly Dictionary<(int, int, int), float> apart = new Dictionary<(int, int, int), float>(); Simulation known;
        List<Universe> all = new List<Universe>(); int[] from = new int[0]; double[] begin = new double[0]; float[][] line = new float[0][]; double first, lo, hi, tick; int land, me = -1, to; float wait, scale; bool four; List<Vector2> burning; float burnt;
        /// <summary>The world and the line of the chronicle that are open next to the tree, and what to do when a world is clicked.</summary>
        public int Chosen; public Note Mark; public Action<int> Pick;

        public Diagram(GameView game, bool big)
        {
            this.game = game; this.big = big; style.overflow = Overflow.Hidden; style.flexShrink = 0; languageDirection = LanguageDirection.LTR; generateVisualContent += Draw; if (!big) { pickingMode = PickingMode.Ignore; return; }
            Fade(true, 110); Fade(false, 70); RegisterCallback<PointerDownEvent>(e => { int id = Under(e.localPosition); if (id > 0) Pick?.Invoke(id); });
        }
        /// <summary>The lines melt into the dark at both ends, because they go on.</summary>
        void Fade(bool top, float high)
        {
            if (fade == null) { fade = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 32; y++) fade.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, y / 31f * 1.25f))); fade.Apply(); }
            var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.position = Position.Absolute; s.left = s.right = 0; s.height = high; if (top) s.top = 0; else { s.bottom = 0; s.scale = new Scale(new Vector3(1, -1, 1)); } s.backgroundImage = fade; s.unityBackgroundImageTintColor = VerseMap.Dark; Add(e);
        }

        // ---------- where every line is ----------
        /// <summary>When the histories of two worlds stopped being the same one.</summary>
        static double Split(Simulation sim, Universe a, Universe b)
        {
            var seen = new Dictionary<int, double>(); double t = double.MaxValue; for (var u = a; u != null; u = sim.Verse(u.Parent)) { seen[u.Id] = t; t = Math.Min(t, u.Birth); }
            t = double.MaxValue; for (var u = b; u != null; u = sim.Verse(u.Parent)) { if (seen.TryGetValue(u.Id, out double s)) return Math.Min(s, t); t = Math.Min(t, u.Birth); } return double.MinValue;
        }
        float Apart(Simulation sim, Universe a, Universe b, double t) { var key = (a.Id, b.Id, (int)Math.Round(t / Cell)); if (!apart.TryGetValue(key, out float d)) apart[key] = d = sim.Between(a, b, t); return d; }
        void Measure(Simulation sim)
        {
            wait = 0.5f; four = sim.Level.FourD; all = sim.Verses.Where(v => !v.Cut).ToList(); int n = all.Count; from = new int[n]; begin = new double[n];
            for (int i = 0; i < n; i++)
            {
                double at = all[i].Birth; var p = sim.Verse(all[i].Parent); while (p != null && p.Cut) { at = Math.Min(at, p.Birth); p = sim.Verse(p.Parent); }      // the child of a pruned world begins where its parent did
                from[i] = p == null ? -1 : all.IndexOf(p); begin[i] = p == null ? double.MinValue : at;
            }
            if (four) return; if (land != sim.Land.Id || apart.Count > 20000) apart.Clear(); land = sim.Land.Id; first = Math.Floor((sim.Now - Era.Round / 2) / Cell) * Cell; line = all.Select(_ => new float[Steps + 1]).ToArray();
            for (int i = 1; i < n; i++)
            {
                double split = Split(sim, all[i - 1], all[i]); var gap = Enumerable.Range(0, Steps + 1).Select(s => first + s * Cell).Select(t => t <= split ? 0 : Apart(sim, all[i - 1], all[i], t) + Simulation.Closest * Mathf.Clamp01((float)(t - split) / 80)).ToArray();
                for (int k = 0; k < 3; k++) { var old = (float[])gap.Clone(); for (int s = 1; s < Steps; s++) if (gap[s] > 0) gap[s] = (old[s - 1] + 2 * old[s] + old[s + 1]) / 4; }      // soft bends
                for (int s = 0; s <= Steps; s++) line[i][s] = line[i - 1][s] + gap[s];
            }
        }
        /// <summary>Which part of the time is in the picture. In the endless game now is always in the middle.</summary>
        void Window(Simulation sim)
        {
            double now = sim.Now; if (!four) { lo = now - Era.Round / 2; hi = now + Era.Round / 2; return; }
            double a = Math.Min(0, now), b = now; foreach (var u in all) { b = Math.Max(b, u.Edge); foreach (var d in u.Deeds) a = Math.Min(a, d.At); }
            double span = Math.Max(60, b - a); lo = a - span * 0.14; hi = b + span * 0.2; if (!big && span > 260) { lo = Math.Max(lo, now - 150); hi = Math.Min(hi, now + 150); }
            tick = Math.Ceiling((hi - lo) / 32400) * 3600; foreach (double t in new[] { 1800, 600, 300, 120, 60, 30, 15.0 }) if ((hi - lo) / t < 9) tick = t;
        }
        public void Tick(float dt)
        {
            var sim = game.Sim; if (sim != known) { known = sim; wait = 0; apart.Clear(); burning = null; }
            if ((wait -= dt) <= 0 || !four && (land != sim.Land.Id || sim.Now - Era.Round / 2 < first || sim.Now + Era.Round / 2 > first + Steps * Cell) || all.Count != sim.Verses.Count(v => !v.Cut)) Measure(sim);
            me = all.IndexOf(sim.Here); to = sim.To == null ? -1 : all.IndexOf(sim.To); Window(sim); float w = contentRect.width; if (!(w > 10) || me < 0) return;
            if (four) scale = Mathf.Min(big ? 130 : 46, (w - (big ? 190 : 40)) / Mathf.Max(1, all.Count - 1));
            else { float most = sim.Reach + 2; if (big) { most = 6; foreach (var l in line) for (int s = 0; s <= Steps; s += 2) most = Mathf.Max(most, Mathf.Abs(l[s] - Mine(sim, first + s * Cell))); } scale = (w / 2 - (big ? 150 : 14)) / most; }
            Words(sim); MarkDirtyRepaint();
        }

        float At(float[] l, double t) { float f = Mathf.Clamp((float)((t - first) / Cell), 0, Steps); int i = Mathf.Min(Steps - 1, (int)f); return Mathf.Lerp(l[i], l[i + 1], f - i); }
        float Mine(Simulation sim, double t) { float x = At(line[me], t); return to < 0 ? x : Mathf.Lerp(x, At(line[to], t), sim.K); }
        float X(Simulation sim, int i, double t)
        {
            float middle = contentRect.width / 2; if (!four) return middle + (At(line[i], t) - Mine(sim, t)) * scale;
            if (t < begin[i]) return X(sim, from[i], t); float own = middle + (i - (all.Count - 1) / 2f) * scale; return from[i] < 0 ? own : Mathf.Lerp(X(sim, from[i], begin[i]), own, Mathf.SmoothStep(0, 1, (float)((t - begin[i]) / (hi - lo)) * 9));
        }
        float Y(double t) => contentRect.height * (1 - Mathf.Clamp01((float)((t - lo) / (hi - lo))));
        double When(float y) => lo + (hi - lo) * (1 - y / contentRect.height);
        Vector2 On(Simulation sim, int i, double t) => new Vector2(X(sim, i, t), Y(t));
        /// <summary>The world under the mouse: its name, or the nearest line.</summary>
        int Under(Vector2 at)
        {
            var sim = game.Sim; if (me < 0 || sim != known) return 0; foreach (var (r, id) in names) if (r.Contains(at)) return id;
            double t = When(at.y); int best = 0; float near = 30; for (int i = 0; i < all.Count; i++) if (t >= begin[i] && Mathf.Abs(X(sim, i, t) - at.x) is float d && d < near) { near = d; best = all[i].Id; } return best;
        }
        /// <summary>A pruned branch burns down from its end to its root.</summary>
        public void Burn(int id) { int i = all.FindIndex(u => u.Id == id); if (i < 0) return; double a = Math.Max(begin[i], lo); burning = Enumerable.Range(0, 41).Select(k => On(game.Sim, i, a + (hi - a) * k / 40)).ToList(); burnt = Time.unscaledTime; }

        // ---------- the picture ----------
        static void Dot(Painter2D p, Vector2 at, float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }
        static void Link(Painter2D p, Vector2 a, Vector2 b, Color c, float width) { p.strokeColor = c; p.lineWidth = width; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
        void Draw(MeshGenerationContext ctx)
        {
            var sim = game.Sim; float w = contentRect.width, h = contentRect.height; if (sim != known || me < 0 || me >= all.Count || !(w > 10)) return;
            var p = ctx.painter2D; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; float wide = big ? 5 : 4, clock = Time.unscaledTime; double now = sim.Now;
            void Across(double t, float strong) => Link(p, new Vector2(0, Y(t)), new Vector2(w, Y(t)), big ? new Color(0.6f, 0.7f, 1, 0.1f * strong) : new Color(0.2f, 0.25f, 0.5f, 0.12f * strong), 1);
            if (!four) for (int e = (int)Math.Ceiling(lo / Era.Long); e * (double)Era.Long < hi; e++) Across(e * (double)Era.Long, e % 8 == 0 ? 4 : 1); else if (big) for (double t = Math.Ceiling(lo / tick) * tick; t < hi; t += tick) Across(t, 1);
            void Piece(int i, double a, double b, Color c, float width)
            {
                a = Math.Max(a, lo); b = Math.Min(b, hi); if (b <= a) return; int n = Mathf.Clamp((int)((Y(a) - Y(b)) / 9), 1, 80); p.strokeColor = c; p.lineWidth = width;
                p.BeginPath(); p.MoveTo(On(sim, i, a)); for (int k = 1; k <= n; k++) p.LineTo(On(sim, i, a + (b - a) * k / n)); p.Stroke();
            }
            for (int i = 0; i < all.Count; i++)
            {
                var u = all[i]; bool mine = i == me, on = big && u.Id == Chosen; double at = mine ? now : u.At, lived = Math.Max(begin[i], four ? Math.Max(u.Edge, at) : at); var c = WorldView.ColorOf(u.Id); Color Thin(float a) { var s = c; s.a = a; return s; }
                if (from[i] >= 0 && begin[i] > lo && begin[i] < hi) Link(p, On(sim, from[i], begin[i]), On(sim, i, begin[i]), Thin(0.6f), 2);
                if (big) { Piece(i, begin[i], hi, Thin(on ? 0.2f : 0.09f), wide * 5); Piece(i, begin[i], hi, Thin(on ? 0.35f : 0.18f), wide * 2.6f); }
                Piece(i, lived, hi, Thin(big ? 0.45f : 0.3f), wide * 0.7f); Piece(i, begin[i], lived, big ? Color.Lerp(c, Color.white, 0.35f) : c, mine ? wide * 1.5f : wide);
                foreach (var d in u.Deeds) if (d.At >= begin[i] && d.At > lo && d.At < hi) Dot(p, On(sim, i, d.At), (d.At == u.Birth && from[i] >= 0 ? 1.15f : 0.8f) * wide, big ? Color.white : Hud.Ink);
            }
            foreach (var u in sim.Verses) if (u.Cut && u.Birth > lo && u.Birth < hi && all.IndexOf(sim.Verse(u.Parent)) is int i && i >= 0)      // what is left of a pruned branch
            { float s = big ? 1 : 0.6f; var at = On(sim, i, u.Birth); var tip = at + new Vector2(15, -15) * s; var grey = big ? pale : Hud.Dim; Link(p, at, tip, grey, 2); Link(p, tip + new Vector2(-4, -4) * s, tip + new Vector2(4, 4) * s, grey, 2); Link(p, tip + new Vector2(-4, 4) * s, tip + new Vector2(4, -4) * s, grey, 2); }
            if (burning != null)
            {
                float k = (clock - burnt) / 0.9f; int n = Mathf.CeilToInt((burning.Count - 1) * (1 - k)); if (n < 1) burning = null;
                else { p.strokeColor = orange; p.lineWidth = wide * 1.6f; p.BeginPath(); p.MoveTo(burning[0]); for (int i = 1; i <= n; i++) p.LineTo(burning[i]); p.Stroke(); Dot(p, burning[n], wide * 3, new Color(1, 0.55f, 0.15f, 0.35f)); Dot(p, burning[n], wide * 1.5f, new Color(1, 0.9f, 0.6f)); }
            }
            // The way to the two neighbours: a full line can be walked, a red one is too long.
            var here = new Vector2(four ? X(sim, me, now) : w / 2, Y(now)); if (!four && to < 0) foreach (int side in new[] { -1, 1 }) if (me + side >= 0 && me + side < all.Count)
            {
                var n = all[me + side]; var at = new Vector2(X(sim, me + side, Math.Min(hi, Math.Max(lo, n.At))), Edge(n.At)); bool can = sim.Between(sim.Here, n) <= sim.Reach; var c = can ? big ? new Color(0.35f, 0.95f, 0.6f) : new Color(0.1f, 0.65f, 0.35f) : new Color(0.95f, 0.35f, 0.3f, 0.7f); float len = (at - here).magnitude;
                for (float a = 0; a < len; a += can ? 7 : 12) Link(p, Vector2.Lerp(here, at, a / len), Vector2.Lerp(here, at, Mathf.Min(1, (a + (can ? 6 : 4)) / len)), c, 2);
            }
            for (int i = 0; i < all.Count; i++) if (i != me)
            {
                double t = all[i].At; var c = WorldView.ColorOf(all[i].Id); if (t > lo && t < hi) { var at = On(sim, i, t); Dot(p, at, wide * 1.5f, Color.white); Dot(p, at, wide * 1.05f, c); continue; }
                float x = X(sim, i, t < lo ? lo : hi), y = Edge(t), way = t < lo ? 1 : -1; p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(x - wide * 1.5f, y)); p.LineTo(new Vector2(x + wide * 1.5f, y)); p.LineTo(new Vector2(x, y + way * wide * 2)); p.ClosePath(); p.Fill();      // it is in another round of time
            }
            if (big) for (float y = h - Mathf.Repeat(clock * 26, 52); y > 0; y -= 52) Dot(p, new Vector2(X(sim, me, When(y)), y), 2.4f, new Color(1, 1, 1, 0.9f));      // time always flows
            float beat = 1 + 0.12f * Mathf.Sin(clock * 5); Dot(p, here, wide * 2.5f * beat, Color.white); Dot(p, here, wide * 1.8f, new Color(1, 0.45f, 0.15f));
            if (big && Mark != null && Mark.At > lo && Mark.At < hi && all.FindIndex(u => u.Id == Mark.Verse) is int m && m >= 0) { p.strokeColor = new Color(1, 0.85f, 0.35f); p.lineWidth = 3; p.BeginPath(); p.Arc(On(sim, m, Mark.At), 15 + 2 * Mathf.Sin(clock * 4), 0, 360); p.Stroke(); }
        }
        /// <summary>The height of a moment. What is outside of the picture is at its edge.</summary>
        float Edge(double t) => t <= lo ? contentRect.height - (big ? 24 : 12) : t >= hi ? big ? 104 : 14 : Y(t);

        // ---------- the words on it ----------
        void Write(string s, Vector2 at, int size, Color c, float width, bool plate = false)
        {
            if (used == labels.Count) { var l = Hud.Text(this, size, true); l.style.position = Position.Absolute; l.pickingMode = PickingMode.Ignore; l.languageDirection = LanguageDirection.RTL; l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.borderTopLeftRadius = l.style.borderTopRightRadius = l.style.borderBottomLeftRadius = l.style.borderBottomRightRadius = 6; labels.Add(l); }
            var n = labels[used++]; n.text = s; var under = big ? VerseMap.Dark : Color.white; under.a = 0.72f; n.style.backgroundColor = plate ? under : Color.clear; n.style.fontSize = size; n.style.color = c; n.style.width = width; n.style.left = Mathf.Clamp(at.x - width / 2, 0, Mathf.Max(0, contentRect.width - width)); n.style.top = at.y; n.style.display = DisplayStyle.Flex;
        }
        void Words(Simulation sim)
        {
            used = 0; names.Clear(); float w = contentRect.width; double now = sim.Now;
            if (!four && to < 0) foreach (int side in new[] { -1, 1 }) if (me + side >= 0 && me + side < all.Count)
            {
                var n = all[me + side]; float gap = sim.Between(sim.Here, n), x = X(sim, me + side, Math.Min(hi, Math.Max(lo, n.At))), y = Edge(n.At); bool can = gap <= sim.Reach; string s = $"{gap:0.0} מ׳";
                if (big) Write(s, new Vector2(w / 2 + side * Mathf.Max(46, Mathf.Abs(x - w / 2) / 2), (y + Y(now)) / 2 + (Mathf.Abs(x - w / 2) < 90 ? 26 : -26)), 16, can ? new Color(0.5f, 1, 0.7f) : new Color(1, 0.6f, 0.55f), 68, true); else Write(s, new Vector2(side < 0 ? 28 : w - 28, 2), 14, can ? new Color(0.05f, 0.5f, 0.25f) : Hud.Red, 56, true);
            }
            if (big && four) for (double t = Math.Ceiling(lo / tick) * tick; t < hi; t += tick) { if (Y(t) > 120) Write(Simulation.Clock4((float)t), new Vector2(w - 36, Y(t) - 20), 13, pale, 64); }
            if (big && !four) for (int e = (int)Math.Floor(lo / Era.Long); e * (double)Era.Long < hi; e++)
            {
                int age = (e % 8 + 8) % 8, round = (e - age) / 8; double a = Math.Max(lo, e * (double)Era.Long), b = Math.Min(hi, (e + 1) * (double)Era.Long); string Name(int r) => r == 0 ? "הגלגול שבו התחלתי" : Era.Turn(r);
                if (b - a > 110) Write(Era.Names[age], new Vector2(w - 70, Y((a + b) / 2) - 10), 14, pale, 132);
                if (age == 0 && a > lo) { Write(Name(round), new Vector2(82, Y(a) - 23), 14, Color.white, 160); Write(Name(round - 1), new Vector2(82, Y(a) + 3), 14, pale, 160); }
            }
            if (big)
            {
                // Where the lines are close together there is place only for the numbers, under the full names of my world and the chosen one.
                var row = new[] { -999f, -999, -999, -999 }; bool tight = all.Count > 4 && (X(sim, all.Count - 1, hi) - X(sim, 0, hi)) / (all.Count - 1) < 24; foreach (int i in Enumerable.Range(0, all.Count).OrderBy(i => X(sim, i, hi)))
                {
                    int id = all[i].Id; bool on = id == Chosen, full = !tight || on || i == me; float wide = full ? 72 : 20, x = Mathf.Clamp(X(sim, i, hi), wide / 2, w - wide / 2), y; int r = tight && full ? on ? 0 : 1 : Array.FindIndex(row, tight ? 2 : 0, v => x - v > wide); if (r < 0) continue; if (!tight || !full) row[r] = x; y = 10 + r * 21;
                    string s = full ? Simulation.World(id) : id.ToString(); Write(on ? $"<u>{s}</u>" : s, new Vector2(x, y), full ? 15 : 13, on ? Color.white : Color.Lerp(WorldView.ColorOf(id), Color.white, 0.4f), wide, true); names.Add((new Rect(x - wide / 2, y, wide, 20), id));
                }
            }
            for (int i = used; i < labels.Count; i++) labels[i].style.display = DisplayStyle.None;
        }
    }

    /// <summary>The screen on the T key: the tree of all the worlds, and next to it the chronicle: who did what, where, how and why, and what came of it.</summary>
    public class VerseMap
    {
        public static readonly Color Dark = new Color(0.05f, 0.06f, 0.17f); static readonly Color grey = new Color(0.36f, 0.4f, 0.58f, 0.85f), gold = new Color(0.9f, 0.45f, 0.1f);
        readonly GameView game; readonly Diagram tree; readonly VisualElement dot; readonly Label name, born, what, facts, why, came, help; readonly Label[] results = new Label[3]; readonly Button door, prune, story, every; readonly ListView list;
        List<Note> lines = new List<Note>(); Note note; int chosen, seen = -1; bool whole, sure; float wait;

        public VerseMap(VisualElement cover, GameView game)
        {
            this.game = game; cover.style.backgroundColor = new Color(0.03f, 0.04f, 0.12f, 0.72f);
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.width = Length.Percent(95); row.style.height = Length.Percent(83); cover.Add(row);
            tree = new Diagram(game, true) { Pick = Choose }; var s = tree.style; s.flexGrow = 1; s.flexShrink = 1; s.flexBasis = 0; s.marginRight = 14; var back = Dark; back.a = 0.96f; s.backgroundColor = back; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 18; row.Add(tree);

            var side = new VisualElement(); Hud.Frame(side, 18); side.style.width = 570; side.style.flexShrink = 0; side.style.backgroundColor = new Color(1, 1, 1, 0.94f); row.Add(side);
            var head = Row(side); dot = Circle(head, 20); name = Hud.Text(head, 26, true); name.style.marginRight = 10; born = Hud.Text(side, 15); born.style.color = Hud.Dim;
            var acts = Row(side); acts.style.marginTop = 4; door = Hud.Btn(acts, "", Through, gold); prune = Hud.Btn(acts, "", Prune, grey); prune.RegisterCallback<MouseLeaveEvent>(_ => sure = false);
            var tabs = Row(side); story = Tab(tabs, "הסיפור של העולם הזה", false); every = Tab(tabs, "כל מה שקרה, מהסוף", true);
            list = new ListView { fixedItemHeight = 31, selectionType = SelectionType.None, makeItem = Line, bindItem = Bind, itemsSource = lines }; list.style.flexGrow = 1; list.style.flexShrink = 1; list.style.flexBasis = 0; list.style.marginTop = 4; side.Add(list); Hud.Thin(list.Q<ScrollView>());

            var card = new VisualElement(); var c = card.style; c.height = 216; c.flexShrink = 0; c.marginTop = 8; c.paddingTop = 8; c.borderTopWidth = 2; c.borderTopColor = new Color(0.36f, 0.4f, 0.58f, 0.3f); c.overflow = Overflow.Hidden; side.Add(card);
            what = Hud.Text(card, 19, true); facts = Hud.Text(card, 15); why = Hud.Text(card, 15); why.RegisterCallback<ClickEvent>(_ => { if (note != null && game.Sim.Cause(note) is Note n) Select(n); }); came = Hud.Text(card, 15, true); came.style.marginTop = 3;
            for (int i = 0; i < results.Length; i++) { var r = results[i] = Hud.Text(card, 15); r.style.color = Hud.Blue; r.RegisterCallback<ClickEvent>(_ => { if (r.userData is Note n) Select(n); }); }

            var end = Row(cover); end.style.marginTop = 6; end.style.width = Length.Percent(95); Hud.Btn(end, "חזרה למשחק  (T)", game.ToggleMap); help = Hud.Text(end, 15); help.style.color = new Color(0.86f, 0.9f, 1); help.style.marginRight = 12; help.style.flexShrink = 1;
        }
        static VisualElement Row(VisualElement parent) { var r = new VisualElement(); r.style.flexDirection = FlexDirection.RowReverse; r.style.alignItems = Align.Center; r.style.flexShrink = 0; parent.Add(r); return r; }
        static VisualElement Circle(VisualElement parent, float size) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.width = s.height = size; s.flexShrink = 0; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = size / 2; parent.Add(e); return e; }
        Button Tab(VisualElement parent, string text, bool all) { var b = Hud.Btn(parent, text, () => { whole = all; Reload(); Find(); }, grey); var s = b.style; s.flexGrow = 1; s.flexBasis = 0; s.fontSize = 16; s.paddingTop = s.paddingBottom = 6; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 4; return b; }

        // ---------- the lines of the chronicle ----------
        VisualElement Line()
        {
            var r = new VisualElement(); r.style.flexDirection = FlexDirection.RowReverse; r.style.alignItems = Align.Center; r.style.paddingLeft = r.style.paddingRight = 8; Circle(r, 10);
            var t = Hud.Text(r, 13); t.style.width = 128; t.style.flexShrink = 0; t.style.marginRight = 8; t.style.color = Hud.Dim; t.style.whiteSpace = WhiteSpace.NoWrap; var w = Hud.Text(r, 16); w.style.flexGrow = 1; w.style.flexShrink = 1; w.style.flexBasis = 0; w.style.whiteSpace = WhiteSpace.NoWrap; w.style.overflow = Overflow.Hidden;
            r.RegisterCallback<ClickEvent>(_ => { if (r.userData is Note n) Select(n); }); return r;
        }
        void Bind(VisualElement r, int i)
        {
            if (i >= lines.Count) return; var sim = game.Sim; var n = lines[i]; r.userData = n; r[0].style.backgroundColor = WorldView.ColorOf(n.Verse); ((Label)r[1]).text = sim.Level.FourD ? Simulation.Clock4(n.T) : Era.Say(Era.Year(n.T)); var w = (Label)r[2]; w.text = sim.What(n);
            w.style.color = n.Natural ? Hud.Dim : Hud.Ink; w.style.unityFontStyleAndWeight = n.Natural ? FontStyle.Normal : FontStyle.Bold; r.style.backgroundColor = n == note ? new Color(1, 0.72f, 0.3f, 0.45f) : Color.clear; r.style.opacity = !whole && n.At > sim.Now + 0.5 ? 0.5f : 1;      // what comes after now is pale
        }
        void Reload() { var sim = game.Sim; seen = sim.Fresh; wait = 0.5f; lines = whole ? sim.Notes.AsEnumerable().Reverse().ToList() : sim.Story(sim.Verse(chosen)); list.itemsSource = lines; list.RefreshItems(); }
        /// <summary>Scrolls to the chosen line, with a little of what comes after it.</summary>
        void Find() => list.schedule.Execute(() => { int i = lines.IndexOf(note); if (i < 0) return; list.ScrollToItem(Math.Min(i + 3, lines.Count - 1)); list.ScrollToItem(Math.Max(0, i - 1)); }).StartingIn(60);
        void Select(Note n) { note = n; if (!lines.Contains(n)) { whole = true; Reload(); } else list.RefreshItems(); Tell(); Find(); }
        /// <summary>Everything that is known about the chosen line: who, what, when, where, how, why, and what it caused.</summary>
        void Tell()
        {
            var sim = game.Sim; var n = note; var after = n == null ? new List<Note>() : sim.Notes.Where(m => m.Cause == n.Id).ToList(); what.text = n == null ? "" : sim.What(n); facts.text = "";
            string reason = n == null ? "" : sim.Why(n); bool link = n != null && sim.Cause(n) != null; Hud.Show(why, reason != ""); why.text = $"<b>למה:</b> {(link ? $"<u>{reason}</u>" : reason)}"; why.style.color = link ? Hud.Blue : Hud.Ink;
            if (n != null) { string how = sim.How(n); facts.text = $"<b>מי:</b> {sim.Who(n)}   ·   <b>מתי:</b> {sim.When(n)}\n<b>איפה:</b> {sim.Where(n)}   ·   {Simulation.World(n.Verse)}{(how == "" ? "" : "\n<b>איך:</b> " + how)}"; }
            Hud.Show(came, after.Count > 0); came.text = "מה יצא מזה:" + (after.Count > results.Length ? $"  ({after.Count})" : "");
            for (int i = 0; i < results.Length; i++) { bool on = i < after.Count; Hud.Show(results[i], on); results[i].userData = on ? after[i] : null; if (on) results[i].text = $"<u>{sim.What(after[i])}</u>"; }
        }

        // ---------- the chosen world ----------
        void Choose(int id)
        {
            var sim = game.Sim; chosen = id; whole = sure = false; Reload(); note = lines.LastOrDefault(n => !n.Natural && n.At <= sim.Now + 0.5) ?? lines.LastOrDefault(); list.RefreshItems(); Tell(); Find();
            var u = sim.Verse(id); var deed = sim.Notes.LastOrDefault(n => n.Kind == Fact.Branch && n.Arg == id); if (deed != null) deed = sim.Cause(deed); dot.style.backgroundColor = WorldView.ColorOf(id);
            born.text = u.Parent == 0 ? "העולם הראשון. כל האחרים התפצלו ממנו" : $"התפצל מ{Simulation.World(u.Parent)}, כי {(deed != null ? sim.What(deed) : Hud.Deed(u.Cause))}";
        }
        void Through() { if (game.Sim.Open(game.Sim.Verse(chosen))) game.ToggleMap(); }
        void Prune() { if (!sure) { sure = true; return; } tree.Burn(chosen); if (game.Sim.Prune(game.Sim.Verse(chosen))) Choose(game.Sim.Here.Id); }
        public void Open() { note = null; Choose(game.Sim.Here.Id); }
        public void Tick()
        {
            var sim = game.Sim; bool four = sim.Level.FourD; if ((wait -= Time.deltaTime) < 0 && seen != sim.Fresh) { Reload(); Tell(); }
            var u = sim.Verse(chosen); bool here = u == sim.Here, open = !here && !u.Cut; float gap = here || four ? 0 : sim.Between(sim.Here, u); name.text = Simulation.World(chosen) + (here ? "   <size=17>אני כאן</size>" : u.Cut ? "   <size=17>נגזם</size>" : four ? "" : $"   <size=17>במרחק {gap:0.0} מ׳</size>");
            Hud.Show(door, open); door.SetEnabled(open && sim.CanOpen(u)); door.text = gap <= sim.Reach ? "לפתוח אליו דלת" : $"רחוק מדי לדלת (עד {sim.Reach:0} מ׳)"; Hud.Show(prune, sim.CanPrune(u)); prune.text = sure ? "בטוח? לגזום" : "לגזום את הענף"; Hud.Mark(story, !whole); Hud.Mark(every, whole);
            help.text = four ? "למעלה העתיד, למטה העבר, ולשניהם אין סוף. כל קו הוא ענף: עולם שבו עשיתי משהו אחר. לחיצה על ענף מספרת את הסיפור שלו." : $"למעלה העתיד, למטה העבר, ולשניהם אין סוף. לצדדים הממד החמישי: עולמות שונים יותר רחוקים יותר. אפשר ללכת עד {sim.Reach:0} מ׳.";
            tree.Chosen = chosen; tree.Mark = note; tree.Tick(Time.deltaTime);
        }
    }
}
