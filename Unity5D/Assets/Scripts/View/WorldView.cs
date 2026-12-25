using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game5D.View
{
    /// <summary>Draws one simulation. This part moves things every frame; Scenery.cs builds the world, Fields.cs draws the grass.</summary>
    public partial class WorldView
    {
        /// <summary>Boxes that exist only in some states of the world, like a door that opens at noon.</summary>
        class Group { public System.Func<WorldState, bool> When; public int Eras; public Transform Solid; }

        static readonly Color Gold = new Color(1, 0.72f, 0.2f);
        readonly Simulation sim; readonly bool real = Look.Realistic;
        readonly GameObject root = new GameObject("World");
        readonly List<Group> groups = new List<Group>(); readonly List<(BoxDef def, Transform tr)> movers = new List<(BoxDef, Transform)>();
        readonly List<(Transform tr, Figure4D fig)> shards = new List<(Transform, Figure4D)>();
        readonly List<Light> lamps = new List<Light>();
        readonly HeroRig rig; readonly Figure4D hero; readonly Transform heroTr, shadowTr, portal, portalRay; Transform water; Material shardGlow;
        readonly Material glass, glow, timelineGlow, heroGlow, shadowMat, portalGlow, rayMat, openRay; readonly ParticleSystem dust;
        readonly List<Object> owned = new List<Object>();
        readonly Transform[] hands = new Transform[2]; readonly Figure4D[] hands4 = new Figure4D[2]; readonly Quaternion[] lag = { Quaternion.identity, Quaternion.identity }; readonly List<Renderer> own = new List<Renderer>(); bool eyes; float stride, reaching;
        float walk, swing; Vector3 lastPos; Quaternion facing;

        public WorldView(Simulation sim)
        {
            this.sim = sim; Look.Autumn = sim.Level.FourD && sim.Level.Theme == 0; facing = Quaternion.Euler(0, sim.Level.SpawnYaw, 0);
            glass = Resources.Load<Material>("Materials/Glass"); glow = Resources.Load<Material>("Materials/Glow");
            timelineGlow = Glow(Color.cyan, 1); heroGlow = Glow(Color.cyan, 1); portalGlow = Glow(Color.white, 1); rayMat = Glass(Gold, 0.42f, 1.6f); openRay = Glass(new Color(0.35f, 1, 0.5f), 0.5f, 1.6f);
            Shader.SetGlobalFloat("_Shore", sim.Level.HighWater); Shader.SetGlobalFloat("_Phase", 0);
            var dna = sim.Level.Dna; aura = dna == null ? Color.cyan : Color.HSVToRGB(Mathf.Repeat(dna.Hue + 0.5f, 1), 0.7f, 1); neon = Glow(aura, 1.3f); ember = Glow(new Color(1, 0.3f, 0.05f), 1.8f);
            BuildLand(); BuildBoxes(); BuildProps(); BuildThings(); BuildBeasts(); BuildNature(); BuildBoss(); BuildBranches(); PrepareFields(); Paint();

            var ray = new MeshKit(); ray.Ray(0.55f, 60); var rayMesh = ray.ToMesh();
            Transform Ray(Transform at, Material m) { var t = Make("Light beam", rayMesh, m).transform; t.SetParent(at, false); t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return t; }
            if (sim.Level.FourD) { portal = Prop("Portal", portalGlow, root.transform); portal.position = sim.Level.Portal; portalRay = Ray(portal, openRay); }
            var shardMat = shardGlow = Glow(new Color(1, 0.8f, 0.15f), 1.3f);
            for (int i = 0; i < sim.Level.Shards.Length; i++)
            {
                var fig = Figure4D.Shard(); var holder = new GameObject("Crystal").transform; holder.SetParent(root.transform, false);
                Make("Gem", fig.Slice, shardMat, Named("Gold")).transform.SetParent(holder, false); Ray(holder, rayMat); shards.Add((holder, fig));
            }

            if (sim.Level.FourD)
            {
                hero = Figure4D.Hero(); heroTr = Make("Hero", hero.Slice, Named("Suit4"), Named("Gold"), Named("Visor"), Named("Skin4")).transform;
                shadowMat = Glass(Color.white, 0.12f, 1); shadowTr = Make("4D shadow", hero.Shadow, shadowMat).transform; shadowTr.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            else rig = new HeroRig((n, p) => Prop(n, heroGlow, p), root.transform);
            own.AddRange((rig != null ? rig.Root : heroTr).GetComponentsInChildren<Renderer>()); Hands();
            // While the visitor is outside our space, the whole 3D world is seen through. What is solid in W too stays as it is.
            foreach (var m in named.Values) if (!Solid4.Contains(m.name)) m.SetFloat("_Through", 1);
            dust = Dust(); lastPos = sim.Pos;
        }
        static readonly string[] Solid4 = { "Wall4", "Suit4", "Visor", "Skin4", "Gold", "Blade" };

        // ---------- building blocks ----------
        Material Own(Material m) { owned.Add(m); return m; }
        Material Glass(Color c, float alpha, float emit) { var m = Own(new Material(glass)); SetGlass(m, c, alpha, emit); return m; }
        static void SetGlass(Material m, Color c, float alpha, float emit) { m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha)); m.SetColor("_EmissionColor", c * emit * alpha); }
        Material Glow(Color c, float power) { var m = Own(new Material(glow)); m.SetColor("_BaseColor", c * power); return m; }

        GameObject Make(string name, Mesh mesh, params Material[] mats)
        {
            owned.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            return go;
        }

        readonly Dictionary<string, Material> named = new Dictionary<string, Material>();
        Material Named(string name)
        {
            if (!named.TryGetValue(name, out var m)) named[name] = m = Own(Look.Make(name));
            return m;
        }
        /// <summary>A Blender model, in this style's version if there is one. Its material names say which game material to use. The wrapper keeps the model's own import rotation.</summary>
        Transform Prop(string name, Material glowMat, Transform parent)
        {
            var holder = new GameObject(name).transform; holder.SetParent(parent, false);
            var go = Object.Instantiate(Load(name), holder);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "Glow" ? glowMat : Named(m.name)).ToArray();
            return holder;
        }

        GameObject Load(string name)
        {
            foreach (string n in new[] { (real ? "Real_" : "Toy_") + name, name }) { var g = Resources.Load<GameObject>("Models/" + n); if (g != null) return g; }
            Debug.LogWarning("No model " + name); return Resources.Load<GameObject>("Models/" + (real ? "Real_Rock" : "Toy_Rock"));
        }

        ParticleSystem Dust()
        {
            var go = new GameObject("Dust"); go.transform.SetParent(root.transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.startLifetime = 8; main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(0.01f, real ? 0.022f : 0.035f); main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true; main.loop = true;
            var em = ps.emission; em.rateOverTime = 25;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36, 12, 36);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.6f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.2f, 1), new Keyframe(1, 0)));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = timelineGlow;
            ps.Play(); return ps;
        }

        // ---------- every frame ----------
        public void Refresh(float dt, Transform cam, bool first)
        {
            var eye = cam.position; RefreshAges(); RefreshLots(); Paint(); Grow(eye); foreach (var f in fields) if ((f.Eras & sim.Age) != 0) f.Draw(eye, !sim.Level.FourD && f.Cell == Cell ? Green : null); Eyes(dt, cam, first);
            var color = ColorOf(sim); var state = sim.State(); float night = Look.Night;
            timelineGlow.SetColor("_BaseColor", color); heroGlow.SetColor("_BaseColor", color * 1.15f);

            Shader.SetGlobalFloat("_Tide", sim.Water); Shader.SetGlobalFloat("_Phase", Mathf.Clamp01(sim.W / Simulation.PhaseW));
            if (water != null) water.position = Vector3.up * sim.Water;
            foreach (var g in groups) g.Solid.gameObject.SetActive((g.Eras & sim.Age) != 0 && g.When(state));
            foreach (var (def, tr) in movers) if ((def.Eras & sim.Age) != 0) { var at = sim.Center(def); tr.position = at; if (def.Live != null) tr.gameObject.SetActive(at.y > -50); }
            RefreshBeasts(eye); RefreshBoss(dt);

            for (int i = 0; i < shards.Count; i++)
            {
                var (tr, fig) = shards[i]; var def = sim.Level.Shards[i]; bool here = !sim.Shards.Contains(i) && (sim.Level.FourD || (def.Eras & sim.Age) != 0); tr.gameObject.SetActive(here); if (!here) continue;
                if (def.Between) tr.GetChild(0).GetComponent<MeshRenderer>().sharedMaterials = sim.Solid(def) ? new[] { shardGlow, Named("Gold") } : new[] { ghost, ghost };
                tr.position = sim.ShardAt(i);
                // The crystals turn in 4D, so their slice changes shape.
                fig.Update(sim.T * 1.3f + i, sim.T * 0.9f + 0.4f, 0.16f * Mathf.Sin(sim.T * 1.7f));
            }
            if (portal != null)
            {   // Hidden when the camera is inside it, or it would fill the whole view.
                portal.gameObject.SetActive((eye - portal.position - Vector3.up * 1.5f).magnitude > (first ? 0.9f : 2.6f)); portalRay.gameObject.SetActive(sim.PortalOpen);
                portalGlow.SetColor("_BaseColor", sim.PortalOpen ? new Color(0.35f, 1, 0.5f) * 1.8f : new Color(0.7f, 0.72f, 0.8f) * Mathf.Lerp(1, 0.5f, night));
            }

            if (named.TryGetValue("Window", out var window)) window.SetColor("_EmissionColor", new Color(1, 0.62f, 0.25f) * night * 1.6f);
            if (named.TryGetValue("Glazing", out var panes)) panes.SetColor("_EmissionColor", (age & Era.Mask(Era.After, Era.Ruin)) != 0 ? Color.black : new Color(1, 0.72f, 0.4f) * night * 0.9f);
            foreach (var l in lamps) l.enabled = (l.transform.position - eye).sqrMagnitude < 1600;

            RefreshHero(dt, color); RefreshBranches(dt); RefreshThings(dt, cam, first); RefreshNature(cam, first);
            dust.transform.position = sim.Pos + Vector3.up * 2; var main = dust.main; main.simulationSpeed = Mathf.Min(6, Mathf.Abs(sim.Rate));
        }

        // ---------- first person: our own hands; the body only keeps its shadow ----------
        void Hands()
        {
            for (int i = 0; i < 2; i++)
            {
                if (hero != null) { hands4[i] = Figure4D.Hand(i * 2 - 1); hands[i] = Make("Hand", hands4[i].Slice, Named("Suit4"), Named("Gold"), Named("Visor"), Named("Skin4")).transform; }
                else { hands[i] = Prop("Hand", heroGlow, root.transform); if (i == 0) hands[i].localScale = new Vector3(-1, 1, 1); }
                foreach (var r in hands[i].GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                hands[i].gameObject.SetActive(false);
            }
        }
        public void ReachOut() => reaching = 1;
        void Eyes(float dt, Transform cam, bool first)
        {
            if (first != eyes)
            {
                eyes = first; foreach (var r in own) r.shadowCastingMode = first ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
                if (shadowTr != null) shadowTr.gameObject.SetActive(!first); foreach (var h in hands) h.gameObject.SetActive(first);
            }
            if (!first) return;
            float speed = new Vector2(sim.Vel.x, sim.Vel.z).magnitude, go = sim.Grounded ? Mathf.Clamp01(speed / 5) : 0; stride += speed * dt * 1.7f; reaching = Mathf.MoveTowards(reaching, 0, dt * 1.6f);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; float a = Mathf.Sin(stride) * s * go, grab = i == 1 ? Mathf.Sin(reaching * Mathf.PI) : 0, air = sim.Grounded ? 0 : 0.03f;
                lag[i] = Quaternion.Slerp(lag[i], cam.rotation, 1 - Mathf.Exp(-22 * dt));      // the hands follow the look a little late
                // Drawn at half size and half distance, so they do not go into walls.
                var at = new Vector3(s * (0.155f - 0.03f * grab), -0.15f + air + 0.012f * Mathf.Abs(a) + 0.04f * grab, 0.2f + 0.035f * a + 0.16f * grab);
                hands[i].SetPositionAndRotation(cam.position + lag[i] * at, lag[i] * Quaternion.Euler(-14 - 6 * a, -s * 13, -s * 12));
                hands[i].localScale = new Vector3(hero == null && i == 0 ? -0.5f : 0.5f, 0.5f, 0.5f);
                hands4[i]?.Update(sim.Xw, 0, sim.W + 0.12f * grab);
            }
        }

        void RefreshHero(float dt, Color color)
        {
            var move = sim.Pos - lastPos; lastPos = sim.Pos;
            var flat = new Vector3(sim.Vel.x, 0, sim.Vel.z);
            if (eyes) facing = Quaternion.Euler(0, lag[0].eulerAngles.y, 0);
            else if (flat.magnitude > 0.5f && !sim.Won) facing = Quaternion.Slerp(facing, Quaternion.LookRotation(flat), 1 - Mathf.Exp(-14 * dt));
            if (rig != null) { rig.Pose(sim.Pos, facing, sim.Grounded, dt); return; }
            walk += new Vector2(move.x, move.z).magnitude * 2.6f / sim.Size;
            float target = !sim.Grounded && !sim.Phased ? 0.5f : flat.magnitude > 0.5f && !sim.Won ? Mathf.Sin(walk) * 0.75f : 0;
            swing = Mathf.Lerp(swing, target, 1 - Mathf.Exp(-20 * dt));
            hero.Update(sim.Xw, 0, sim.W, swing, true);
            heroTr.localScale = shadowTr.localScale = Vector3.one * sim.Size; heroTr.SetPositionAndRotation(sim.Pos + Vector3.up * sim.Tall / 2, facing); shadowTr.SetPositionAndRotation(heroTr.position, facing);
            SetGlass(shadowMat, color, Mathf.Lerp(0.3f, 0.8f, sim.W + 0.3f * Mathf.Sin(2 * sim.Xw)), 1);
        }

        public void Destroy()
        {
            Shader.SetGlobalFloat("_Phase", 0); Object.Destroy(root); foreach (var o in owned) Object.Destroy(o);
            if (hero != null) { Object.Destroy(hero.Shadow); Object.Destroy(twin.Shadow); foreach (var h in hands4) Object.Destroy(h.Shadow); }
        }
    }
}
