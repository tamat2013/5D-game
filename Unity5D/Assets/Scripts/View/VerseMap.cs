using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>A spacetime diagram. Up is the future, and sideways is the fifth dimension. Every universe is a line: it leaves its parent at the deed that made it, and goes away from it as they become different.</summary>
    public class Diagram : VisualElement
    {
        const int Steps = 40; readonly GameView game; readonly bool big; readonly List<Label> notes = new List<Label>(); int used;
        float[][] line = new float[0][]; int count, land = -1; float wait; Snap[] looks = new Snap[0];
        public Diagram(GameView game, bool big) { this.game = game; this.big = big; pickingMode = PickingMode.Ignore; style.overflow = Overflow.Hidden; style.flexShrink = 0; languageDirection = LanguageDirection.LTR; generateVisualContent += Draw; }

        static float At(float[] l, float t) { float f = Mathf.Clamp(t / Era.End, 0, 1) * Steps; int i = Mathf.Min(Steps - 1, (int)f); return Mathf.Lerp(l[i], l[i + 1], f - i); }
        /// <summary>When the histories of two universes stopped being the same one.</summary>
        public static float Split(Simulation sim, Universe a, Universe b)
        {
            var chain = new Dictionary<int, float>(); float t = float.MaxValue; for (var u = a; u != null; u = sim.Verse(u.Parent)) { if (chain.ContainsKey(u.Id)) break; chain[u.Id] = t; t = Mathf.Min(t, u.Born); }
            t = float.MaxValue; int guard = 0; for (var u = b; u != null && guard++ < 1000; u = sim.Verse(u.Parent)) { if (chain.TryGetValue(u.Id, out float s)) return Mathf.Min(s, t); t = Mathf.Min(t, u.Born); } return 0;
        }
        /// <summary>The place of every universe in the fifth dimension at every moment.</summary>
        void Measure(Simulation sim)
        {
            var all = sim.Verses; count = all.Count; land = sim.Land.Id; wait = 0.5f; line = all.Select(_ => new float[Steps + 1]).ToArray();
            for (int i = 1; i < count; i++) { float split = Split(sim, all[i - 1], all[i]); for (int s = 0; s <= Steps; s++) { float t = s * Era.End / Steps; line[i][s] = line[i - 1][s] + (t <= split ? 0 : sim.Between(all[i - 1], all[i], t) + Simulation.Closest * Mathf.Clamp01((t - split) / 80)); } }
        }
        public void Tick(float dt) { var sim = game.Sim; if (sim.Verses == null) return; wait -= dt; if (wait < 0 || count != sim.Verses.Count || land != sim.Land.Id) Measure(sim); Notes(sim); MarkDirtyRepaint(); }

        float Mine(Simulation sim, float t) { int me = sim.Verses.IndexOf(sim.Here); float x = At(line[me], t); return sim.To == null ? x : Mathf.Lerp(x, At(line[sim.Verses.IndexOf(sim.To)], t), sim.K); }
        float High => contentRect.height - (big ? 24 : 12); float Y(float t) => (big ? 12 : 6) + High * (1 - Mathf.Clamp01(t / Era.End));
        float PerMetre(Simulation sim)
        {
            float half = contentRect.width / 2 - (big ? 130 : 14), most = sim.Reach + 2; if (big) { most = 6; foreach (var l in line) for (int s = 0; s <= Steps; s += 2) most = Mathf.Max(most, Mathf.Abs(l[s] - Mine(sim, s * Era.End / Steps))); } return half / most;
        }
        Vector2 On(Simulation sim, float[] l, float t, float scale) => new Vector2(contentRect.width / 2 + (At(l, t) - Mine(sim, t)) * scale, Y(t));

        void Draw(MeshGenerationContext ctx)
        {
            var sim = game.Sim; if (sim.Verses == null || count != sim.Verses.Count || float.IsNaN(contentRect.width) || contentRect.width < 10) return; var p = ctx.painter2D; float scale = PerMetre(sim), w = contentRect.width, wide = big ? 6 : 4;
            for (int e = 1; e < 8; e++) { p.strokeColor = new Color(0.2f, 0.25f, 0.5f, 0.12f); p.lineWidth = 1; p.BeginPath(); p.MoveTo(new Vector2(0, Y(e * Era.Long))); p.LineTo(new Vector2(w, Y(e * Era.Long))); p.Stroke(); }
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            void Piece(float[] l, float a, float b, Color c, float width)
            {
                if (b - a < 1) return; p.strokeColor = c; p.lineWidth = width; p.BeginPath(); p.MoveTo(On(sim, l, a, scale)); int n = Mathf.Max(2, (int)((b - a) / 60)); for (int i = 1; i <= n; i++) p.LineTo(On(sim, l, Mathf.Lerp(a, b, i / (float)n), scale)); p.Stroke();
            }
            for (int i = 0; i < count; i++)
            {
                var u = sim.Verses[i]; bool me = u == sim.Here; float now = me ? sim.To == null ? sim.T : u.T : u.T, from = u.Parent == 0 || sim.Verse(u.Parent) == null ? 0 : u.Born; var c = WorldView.ColorOf(u.Id); var soft = c; soft.a = 0.3f; float width = me ? wide * 1.6f : wide;
                Piece(line[i], Mathf.Max(from, now), Era.End, soft, width * 0.7f); Piece(line[i], from, Mathf.Max(from, now), c, width);
                if (from > 0) Dot(p, On(sim, line[i], from, scale), wide * 1.1f, Hud.Ink);
            }
            // The way to the two neighbours: a full line can be walked, a red one is too long.
            var here = new Vector2(w / 2, Y(sim.T)); if (sim.To == null) foreach (int side in new[] { -1, 1 }) if (Next(sim, side) is Universe n)
            {
                var at = On(sim, line[sim.Verses.IndexOf(n)], n.T, scale); bool can = sim.Between(sim.Here, n) <= sim.Reach; p.strokeColor = can ? new Color(0.1f, 0.65f, 0.35f) : new Color(0.95f, 0.35f, 0.3f, 0.7f); p.lineWidth = 2; float len = (at - here).magnitude;
                for (float a = 0; a < len; a += can ? 7 : 12) { p.BeginPath(); p.MoveTo(Vector2.Lerp(here, at, a / len)); p.LineTo(Vector2.Lerp(here, at, Mathf.Min(1, (a + (can ? 6 : 4)) / len))); p.Stroke(); }
            }
            for (int i = 0; i < count; i++) { var u = sim.Verses[i]; if (u != sim.Here) { Dot(p, On(sim, line[i], u.T, scale), wide * 1.5f, Color.white); Dot(p, On(sim, line[i], u.T, scale), wide * 1.05f, WorldView.ColorOf(u.Id)); } }
            float beat = 1 + 0.12f * Mathf.Sin(Time.time * 5); Dot(p, here, wide * 2.5f * beat, Color.white); Dot(p, here, wide * 1.8f, new Color(1, 0.45f, 0.15f));
        }
        static void Dot(Painter2D p, Vector2 at, float r, Color c) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill(); }
        static Universe Next(Simulation sim, int side) { int i = sim.Verses.IndexOf(sim.Here) + side; return i >= 0 && i < sim.Verses.Count ? sim.Verses[i] : null; }

        void Note(string s, Vector2 at, int size, Color c, float width = 150)
        {
            if (used == notes.Count) { var l = Hud.Text(this, size, true); l.style.position = Position.Absolute; l.pickingMode = PickingMode.Ignore; l.languageDirection = LanguageDirection.RTL; l.style.unityTextAlign = TextAnchor.MiddleCenter; notes.Add(l); }
            var n = notes[used++]; n.text = s; n.style.fontSize = size; n.style.color = c; n.style.width = width; n.style.left = Mathf.Clamp(at.x - width / 2, 0, Mathf.Max(0, contentRect.width - width)); n.style.top = at.y; n.style.display = DisplayStyle.Flex;
        }
        void Notes(Simulation sim)
        {
            used = 0; float w = contentRect.width; if (!float.IsNaN(w) && w > 10)
            {
                float scale = PerMetre(sim);
                if (sim.To == null) foreach (int side in new[] { -1, 1 }) if (Next(sim, side) is Universe n)
                { float gap = sim.Between(sim.Here, n); string s = $"{gap:0.0} מ׳"; var c = gap <= sim.Reach ? new Color(0.05f, 0.5f, 0.25f) : Hud.Red; var at = On(sim, line[sim.Verses.IndexOf(n)], n.T, scale); if (big) Note(s, new Vector2((at.x + w / 2) / 2, (at.y + Y(sim.T)) / 2 + (Mathf.Abs(at.x - w / 2) < 90 ? 26 : -24)), 16, c, 70); else Note(s, new Vector2(side < 0 ? 28 : w - 28, 2), 14, c, 56); }
                if (big)
                {
                    for (int e = 0; e < 8; e++) Note(Era.Names[e], new Vector2(w - 55, Y((e + 0.5f) * Era.Long) - 10), 14, Hud.Dim, 110);
                    var tops = new List<Vector2>(); for (int i = 0; i < count; i++) { var u = sim.Verses[i]; var at = On(sim, line[i], Mathf.Min(Era.End, Mathf.Max(u.Born, 0) + 260), scale) + new Vector2(0, -10); while (tops.Any(t => Mathf.Abs(t.x - at.x) < 120 && Mathf.Abs(t.y - at.y) < 20)) at.y -= 21; tops.Add(at); Note(Hud.Deed(u.Cause), at, 14, Color.Lerp(WorldView.ColorOf(u.Id), Color.black, 0.45f), 130); }
                }
            }
            for (int i = used; i < notes.Count; i++) notes[i].style.display = DisplayStyle.None;
        }
    }

    /// <summary>The big diagram on the T key.</summary>
    public class VerseMap
    {
        readonly Diagram all; readonly Label text; readonly GameView game;
        public VerseMap(VisualElement cover, GameView game)
        {
            this.game = game; var title = Hud.Text(cover, 30, true); title.text = "כל העולמות שיצרת";
            text = Hud.Text(cover, 17); text.style.unityTextAlign = TextAnchor.MiddleCenter; text.style.marginBottom = 8; text.style.maxWidth = 1000;
            all = new Diagram(game, true); var s = all.style; s.width = 1120; s.height = 590; s.backgroundColor = new Color(1, 1, 1, 0.8f); s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 18; cover.Add(all);
            Hud.Btn(cover, "חזרה למשחק  (T)", game.ToggleMap);
        }
        public void Open() { }
        public void Tick() { text.text = $"למעלה: העתיד. למטה: העבר. לצדדים: הממד החמישי. כל קו הוא עולם, וכל נקודה שחורה היא מעשה שלך שפיצל אותו.\nככל ששני עולמות שונים יותר, הם רחוקים יותר. עכשיו אפשר ללכת עד {game.Sim.Reach:0} מ׳."; all.Tick(Time.deltaTime); }
    }
}
