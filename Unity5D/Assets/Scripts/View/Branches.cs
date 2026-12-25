using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>What can be seen of the other worlds inside this one: an open door of time, and another me.</summary>
    public partial class WorldView
    {
        static readonly Color Amber = new Color(1, 0.55f, 0.15f);
        Transform gate, twinTr; Light gateLight; Material gateRim, gatePane, gateCore; Material[] twinMats; float gateOpen; int gateTo;
        Figure4D twin; Vector3 twinAt; float twinWalk, twinSwing, twinSeen;

        void BuildBranches()
        {
            gate = new GameObject("Door of time").transform; gate.SetParent(root.transform, false); gateRim = Glow(Color.white, 1); gatePane = Glass(Amber, 0.5f, 1); gateCore = Glass(Amber, 0.4f, 1);
            void Part(Mesh mesh, Material m) { var t = Make("Part", mesh, m).transform; t.SetParent(gate, false); t.localPosition = Vector3.up * 1.27f; t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            Mesh Slab(float x, float y, float z) { var k = new MeshKit(); k.RoundBox(Vector3.zero, new Vector3(x, y, z), 0.01f); return k.ToMesh(); }
            Part(Edges(new Vector3(1.4f, 2.5f, 0.07f), 0.055f), gateRim); Part(Slab(1.34f, 2.44f, 0.03f), gatePane); Part(Slab(0.9f, 2, 0.06f), gateCore);
            var bulb = new GameObject("Light").transform; bulb.SetParent(gate, false); bulb.localPosition = Vector3.up * 1.3f; gateLight = bulb.gameObject.AddComponent<Light>(); gateLight.type = LightType.Point; gateLight.range = 7; gateLight.color = Amber; gateLight.shadows = LightShadows.None;
            gate.gameObject.SetActive(false); if (!sim.Level.FourD) return;
            twin = Figure4D.Hero(); twinMats = new[] { Glass(Color.white, 0, 0), Glass(Color.white, 0, 0), Glass(Color.white, 0, 0), Glass(Color.white, 0, 0) };
            twinTr = Make("Another me", twin.Slice, twinMats).transform; twinTr.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        void RefreshBranches(float dt)
        {
            // The door opens from a line of light, its edge has the colour of the world behind it, and it trembles before it closes.
            bool on = sim.Door != null; if (on) { gateTo = sim.Door.Id; gate.SetPositionAndRotation(sim.DoorAt, Quaternion.Euler(0, sim.DoorYaw, 0)); }
            gateOpen = Mathf.MoveTowards(gateOpen, on && sim.DoorLeft > 0.4f ? 1 : 0, dt * 2.5f); gate.gameObject.SetActive(gateOpen > 0);
            if (gateOpen > 0)
            {
                float k = Mathf.SmoothStep(0, 1, gateOpen), power = on && sim.DoorLeft < 5 ? 0.7f + 0.3f * Mathf.Sin(Time.time * 16) : 1 + 0.08f * Mathf.Sin(Time.time * 3); gate.localScale = new Vector3(Mathf.Max(0.02f, k), 0.4f + 0.6f * k, 1);
                gateRim.SetColor("_BaseColor", Color.Lerp(ColorOf(gateTo), Color.white, 0.25f) * 1.5f * power); SetGlass(gatePane, Amber, 0.55f, 1.1f * power); SetGlass(gateCore, new Color(1, 0.75f, 0.35f), 0.35f, 1.3f * power); gateLight.intensity = (real ? 8 : 5) * k * power;
            }
            // The other me is clear like glass: in the past it has the colour of this world, and in a new branch the colour of the world where it lives on.
            if (twin == null) return; bool seen = sim.Other(out var at, out float yaw, out float size, out bool mine); twinSeen = Mathf.MoveTowards(twinSeen, seen ? 1 : 0, dt * 2);
            if (seen)
            {
                float step = new Vector2(at.x - twinAt.x, at.z - twinAt.z).magnitude; twinAt = at; if (step < 3) twinWalk += step * 2.6f / size;
                twinSwing = Mathf.Lerp(twinSwing, step > 0.5f * dt ? Mathf.Sin(twinWalk) * 0.75f : 0, 1 - Mathf.Exp(-20 * dt)); twin.Update(0, 0, 0, twinSwing);
                twinTr.localScale = Vector3.one * size; twinTr.SetPositionAndRotation(at + Vector3.up * (sim.Tall / sim.Size * size / 2), Quaternion.Euler(0, yaw, 0));
                var c = ColorOf(mine ? sim.Here.Id : sim.Here.Parent); float a = twinSeen * Mathf.Clamp01((at - sim.Pos).magnitude - 0.6f);
                SetGlass(twinMats[0], c, 0.55f * a, 0.5f); SetGlass(twinMats[1], Gold, 0.85f * a, 0.8f); SetGlass(twinMats[2], new Color(0.06f, 0.07f, 0.22f), 0.85f * a, 0); SetGlass(twinMats[3], Color.Lerp(c, Color.white, 0.6f), 0.55f * a, 0.4f);
            }
            twinTr.gameObject.SetActive(seen && (at - sim.Pos).magnitude > 0.62f);
        }
    }
}
