using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>The things of the special mode: glass cases, violet cages, the glove, the buttons and the giant's stone.</summary>
    public partial class WorldView
    {
        readonly List<Transform> gloves = new List<Transform>(), fingers = new List<Transform>(); readonly List<(GameObject go, string flag)> cages = new List<(GameObject, string)>(); readonly List<Transform> moulds = new List<Transform>();
        Material buttonGlow, plateGlow; float pressed;

        void BuildThings()
        {
            var l = sim.Level; if (!l.FourD) return;
            Transform At(Mesh mesh, Vector3 p, bool shadow, params Material[] mats)
            { var t = Make("Thing", mesh, mats).transform; t.position = p; if (!shadow) t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return t; }
            Mesh Cube(Vector3 s, float r) { var k = new MeshKit(); k.RoundBox(Vector3.zero, s, r, 0, 2); return k.ToMesh(); }

            var pane = Cube(new Vector3(0.8f, 0.9f, 0.8f), 0.02f); var clear = Glass(new Color(0.75f, 0.95f, 1), 0.3f, 0.7f); var rim = Edges(new Vector3(0.82f, 0.9f, 0.82f), 0.035f);
            foreach (var p in l.Items.Select(i => i.P).Concat(l.Slots.Select(s => s.P)).Concat(l.Buttons)) { At(pane, p, false, clear); At(rim, p, true, Named("Gold")); }
            var shut = Cube(new Vector3(1.7f, 2.05f, 1.7f), 0.02f); var violet = Glass(new Color(0.62f, 0.35f, 1), 0.3f, 0.5f);
            foreach (var (p, flag) in l.Cages) cages.Add((At(shut, p + Vector3.up * 0.1f, false, violet).gameObject, flag));

            var glove = Glove(); var cloth = Named(real ? "Jacket" : "Coat"); var ghost = Glass(new Color(0.62f, 0.35f, 1), 0.45f, 1);
            foreach (var i in l.Items) gloves.Add(At(glove, i.P, true, cloth, Named("Gold")));
            foreach (var s in l.Slots) { var t = At(glove, s.P, false, ghost, ghost); t.localScale = new Vector3(s.Mirrored ? -1 : 1, 1, 1); moulds.Add(t); }

            buttonGlow = Glow(Color.white, 1); plateGlow = Glow(Color.white, 1);
            var knob = Cube(new Vector3(0.34f, 0.34f, 0.34f), 0.12f); var ring = Cube(new Vector3(0.54f, 0.1f, 0.54f), 0.045f); var finger = Cube(new Vector3(0.2f, 0.7f, 0.2f), 0.095f);
            foreach (var p in l.Buttons) { At(knob, p - Vector3.up * 0.2f, true, Named("Gold")); At(ring, p - Vector3.up * 0.38f, false, buttonGlow); fingers.Add(At(finger, p, false, Named("Skin4"))); }
            if (l.Plate is Vector3 at)      // a giant footprint
            {
                var k = new MeshKit(); k.RoundBox(new Vector3(0, 0.02f, -0.75f), new Vector3(0.95f, 0.05f, 0.9f), 0.02f); k.RoundBox(new Vector3(0, 0.02f, 0.35f), new Vector3(1.25f, 0.05f, 1.1f), 0.02f);
                for (int i = 0; i < 4; i++) k.RoundBox(new Vector3(-0.47f + i * 0.31f, 0.02f, 1.13f), new Vector3(0.24f, 0.05f, 0.3f), 0.02f);
                At(k.ToMesh(), at, false, plateGlow);
            }
        }

        /// <summary>A left glove: the golden mark is on its back, so turning it in 3D never makes it a right one.</summary>
        static Mesh Glove()
        {
            var k = new MeshKit(2); k.RoundBox(new Vector3(0, -0.02f, 0), new Vector3(0.27f, 0.25f, 0.11f), 0.045f, 0, 2); k.RoundBox(new Vector3(0, -0.22f, 0), new Vector3(0.25f, 0.16f, 0.13f), 0.04f, 0, 2);
            float[] len = { 0.17f, 0.22f, 0.24f, 0.2f };
            for (int i = 0; i < 4; i++) k.RoundBox(new Vector3(-0.102f + i * 0.068f, 0.09f + len[i] / 2, 0), new Vector3(0.062f, len[i], 0.075f), 0.03f, 0, 2);
            k.RoundBox(new Vector3(0.18f, 0, 0), new Vector3(0.07f, 0.2f, 0.08f), 0.034f, 0, 2, Quaternion.Euler(0, 0, -38));
            k.RoundBox(new Vector3(0, 0, -0.06f), new Vector3(0.12f, 0.12f, 0.03f), 0.014f, 1, 2, Quaternion.Euler(0, 0, 45)); k.RoundBox(new Vector3(0, -0.28f, 0), new Vector3(0.27f, 0.05f, 0.15f), 0.02f, 1, 2);
            return k.ToMesh();
        }

        /// <summary>The twelve edges of a box.</summary>
        static Mesh Edges(Vector3 s, float t)
        {
            var k = new MeshKit();
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            {
                k.RoundBox(new Vector3(a * s.x / 2, 0, b * s.z / 2), new Vector3(t, s.y, t), t * 0.3f);
                k.RoundBox(new Vector3(0, a * (s.y - t) / 2, b * s.z / 2), new Vector3(s.x, t, t), t * 0.3f);
                k.RoundBox(new Vector3(a * s.x / 2, (s.y - t) / 2 * b, 0), new Vector3(t, t, s.z), t * 0.3f);
            }
            return k.ToMesh();
        }

        public void Press() => pressed = 1;
        void RefreshThings(float dt, Transform cam, bool first)
        {
            if (!sim.Level.FourD) return;
            foreach (var (go, flag) in cages) go.SetActive(!sim.Flags.Contains(flag));
            for (int i = 0; i < gloves.Count; i++)
            {
                bool held = sim.Carried == i; float side = (held ? sim.CarriedMirrored : sim.ItemMirrored[i]) ? -1 : 1, grow = 1; var g = gloves[i];
                if (!held) g.SetPositionAndRotation(sim.ItemAt[i], Quaternion.identity);
                else if (first) { grow = 0.3f; g.SetPositionAndRotation(cam.position + lag[1] * new Vector3(0.17f, -0.1f, 0.42f), lag[1] * Quaternion.Euler(12, 0, 0)); }
                else { grow = Mathf.Max(0.6f, sim.Size); g.SetPositionAndRotation(sim.Pos + Vector3.up * (0.62f * sim.Tall) + facing * new Vector3(0, 0, 0.45f * sim.Size), facing); }
                // On the way to the mirror image it is as thin as paper.
                g.localScale = new Vector3(side * grow * (held ? Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(sim.Xw))) : 1), grow, grow);
            }
            for (int i = 0; i < moulds.Count; i++) moulds[i].gameObject.SetActive(!sim.Flags.Contains(sim.Level.Slots[i].Item));
            pressed = Mathf.MoveTowards(pressed, 0, dt * 0.8f); float down = Mathf.Sin(Mathf.Clamp01(pressed) * Mathf.PI);
            for (int i = 0; i < fingers.Count; i++) { fingers[i].gameObject.SetActive(down > 0.02f); fingers[i].position = sim.Level.Buttons[i] + Vector3.up * 0.3f; fingers[i].localScale = Vector3.one * Mathf.Max(0.01f, down); }
            Color On(string flag) => sim.Flags.Contains(flag) ? new Color(0.35f, 1, 0.5f) * 1.6f : new Color(1, 0.4f, 0.25f) * (1.2f + 0.3f * Mathf.Sin(sim.T * 4));
            buttonGlow.SetColor("_BaseColor", On("buttons")); plateGlow.SetColor("_BaseColor", On("plate"));
        }
    }
}
