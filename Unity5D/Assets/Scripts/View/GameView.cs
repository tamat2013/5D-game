using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Game5D.View
{
    /// <summary>Entry point: reads input, runs the simulation, moves the camera and updates the UI.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameView : MonoBehaviour
    {
        public Camera Cam; public Light Sun; public Volume Effects; public VolumeProfile ToyEffects, RealEffects;
        public Simulation Sim { get; private set; }
        /// <summary>0 = the regular game, 1 = the visitor from the fourth dimension.</summary>
        public int Mode { get; private set; }
        public bool InMenu { get; private set; } = true;

        WorldView world; Hud hud; Sfx sfx; Shelf shelf;
        bool rebuild, flipQueued; float saveIn = 20; int fresh;
        float yaw, pitch = 18, distance = 6.5f, inside, step; bool jumpQueued; int turn, size;
        static readonly float[] sizes = { 1, Simulation.Small, Simulation.Big };

        void Start()
        {
            QualitySettings.vSyncCount = 1;
            AudioListener.volume = PlayerPrefs.GetFloat("volume", 1);
            sfx = new Sfx(gameObject);
            hud = new Hud(GetComponent<UIDocument>().rootVisualElement, this);
            string dir = Application.persistentDataPath; shelf = new Shelf(Path.Combine(dir, "worlds")); shelf.Adopt(Path.Combine(dir, "worlds.json"));
            var last = shelf.All().FirstOrDefault(); Play((last == null ? null : shelf.Load(last.Id)) ?? Simulation.New()); InMenu = true;
        }

        // ---------- the shelf: every world that was made, with everything that happened in it ----------
        public List<Card> Worlds(int mode = -1) => shelf.All(mode);
        /// <summary>The world behind the menu before anything was made is not kept.</summary>
        void Save()
        {
            saveIn = 20; if (Sim == null || Sim.Kept.Id == "" && Sim.Kept.Name == "" && !Sim.Started) return;
            if (Sim.Kept.Name == "") Sim.Kept.Name = Mode == 1 ? Levels.NameOf(1, Sim.Kept.Plan.Theme, Sim.Kept.Plan.Seed) : Levels.NameOf(0, Sim.Lands[0].Dna.Biome, Sim.Lands[0].Dna.Seed);
            fresh = Sim.Fresh; shelf.Save(Sim);
        }
        void OnApplicationQuit() => Save();
        /// <summary>Goes on in a world from the shelf.</summary>
        public void Open(string id) { if (Sim.Kept.Id == id && !Sim.Won) { Resume(); return; } Save(); if (shelf.Load(id) is SaveData d) Play(d); }
        public void Delete(string id) { shelf.Delete(id); if (Sim.Kept.Id != id) return; Sim = null; Play(Simulation.New()); InMenu = true; }
        public void Play(SaveData data)
        {
            Save(); if (data.Mode == 1 && data.Done) data.Pos = Vector3.zero;      // whoever comes back to a finished town starts at its gate, not in the way out
            Mode = data.Mode; Sim = new Simulation(data); fresh = Sim.Fresh; BuildWorld(); MapOpen = rebuild = false;
            yaw = Sim.Level.SpawnYaw; pitch = FirstPerson ? 2 : 18; InMenu = jumpQueued = false; turn = size = 0; hud.Started(); Save();
        }
        /// <summary>After the end: stay in the same world.</summary>
        public void Stay() => Play(Sim.Save());

        // ---------- the map of all the branches, and the chronicle ----------
        public bool MapOpen { get; private set; }
        public void ToggleMap() { MapOpen = !MapOpen; if (MapOpen) hud.Map.Open(); }

        bool? firstPerson;
        /// <summary>First person (default) or third person. The choice is remembered.</summary>
        public bool FirstPerson
        {
            get => firstPerson ??= PlayerPrefs.GetInt("firstPerson", 1) == 1;
            set { if (value != FirstPerson) pitch = value ? 2 : 18; firstPerson = value; PlayerPrefs.SetInt("firstPerson", value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public void ToggleView() => FirstPerson = !FirstPerson;

        public bool SettingsOpen { get; private set; }
        public void ToggleSettings() => SettingsOpen = !SettingsOpen;
        /// <summary>Changes the graphics style. Only the view is rebuilt, so the game goes on from the same moment.</summary>
        public void SetStyle(bool realistic)
        {
            if (Look.Realistic == realistic) return;
            limit = 1; Look.Realistic = realistic; BuildWorld();
        }
        public void SetVolume(float v) { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }
        void BuildWorld() { world?.Destroy(); world = new WorldView(Sim); Effects.sharedProfile = Look.Realistic ? RealEffects : ToyEffects; Look.Light(Sun, Sim.Hour); }

        public static bool IsDone(int mode) => PlayerPrefs.GetInt("finished" + mode, 0) == 1;

        public void OpenMenu() { InMenu = true; SettingsOpen = false; Save(); }
        public void Resume() => InMenu = false;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var k = Keyboard.current;
            if (k != null) Keys(k);
            if (rebuild) { rebuild = false; BuildWorld(); dt = 0.02f; }
            bool playing = !InMenu && !Sim.Won && !MapOpen; if (!InMenu) Sim.Background(dt);
            if (playing) { Sim.Kept.Played += dt; if (Sim.Fresh != fresh) { fresh = Sim.Fresh; saveIn = Mathf.Min(saveIn, 2); } if ((saveIn -= dt) < 0) Save(); }      // a new line in the chronicle is on the disk two seconds later

            if (playing)
            {
                var input = k != null ? ReadMove(k) : new MoveInput { Face = Ahead };
                int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 60 - 0.01f));
                for (int i = 0; i < steps; i++) { Sim.Step(dt / steps, input); input.Jump = input.Flip = false; }
                jumpQueued = flipQueued = false;
            }
            while (Sim.Events.Count > 0) Handle(Sim.Events.Dequeue());

            FitResolution();
            if (rebuild) { hud.Refresh(dt); return; }      // the flash covers the screen; the new world is built in the next frame
            Look.Day(Sun, Sim.Hour, Mathf.InverseLerp(9, 20, Mathf.Abs(Sim.Rate))); Look.Sky(WorldView.ColorOf(Sim), Mathf.Clamp01(Sim.W / Simulation.MaxW), Sim.T, dt);
            MoveCamera(playing, dt);
            world.Refresh(dt, Cam.transform, inside > 0.8f);
            hud.Refresh(dt);
            sfx.Tick(playing, playing ? Sim.Rate : 0);
            UnityEngine.Cursor.lockState = playing && Application.isFocused ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !playing;
        }

        float slowTime; int slowFrames;
        /// <summary>Keeps the game smooth on weak graphics cards: the 3D picture (not the text) is drawn smaller and sharpened.</summary>
        void FitResolution()
        {
            if (Application.isEditor || !Application.isFocused || Time.unscaledDeltaTime > 0.25f) return;
            slowTime += Time.unscaledDeltaTime; slowFrames++;
            if (slowTime < 1) return;
            float fps = slowFrames / slowTime; slowTime = slowFrames = 0;
            var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            float scale = fps < 42 ? urp.renderScale - 0.1f : fps > 57 ? urp.renderScale + 0.05f : urp.renderScale;
            scale = Mathf.Clamp(scale, 0.5f, limit);
            if (scale < urp.renderScale) limit = Mathf.Max(0.5f, scale + 0.05f);     // do not swing up and down
            if (Mathf.Abs(scale - urp.renderScale) > 0.01f) { urp.renderScale = scale; Debug.Log($"fps {fps:0}, picture scale {scale:0.00}"); }
        }
        float limit = 1;

        void Handle(GameEvent e)
        {
            sfx.Play(e); hud.OnEvent(e); if (e == GameEvent.Reach && Sim.Level.FourD) world.ReachOut(); if (e == GameEvent.Press) world.Press();
            if (e == GameEvent.Hit || e == GameEvent.BossDown || e == GameEvent.Hurt) world.Shake();
            if (e == GameEvent.Shift) { rebuild = true; yaw = Sim.Level.SpawnYaw; Save(); }
            if (e == GameEvent.Win) { PlayerPrefs.SetInt("finished" + Mode, 1); PlayerPrefs.Save(); Save(); }
        }

        // Physical key positions are used, so the game also works with a Hebrew keyboard layout.
        void Keys(Keyboard k)
        {
            if (k.escapeKey.wasPressedThisFrame) { if (MapOpen) MapOpen = false; else if (InMenu && SettingsOpen) SettingsOpen = false; else if (InMenu && hud.Worlds.Back()) { } else if (InMenu) InMenu = false; else OpenMenu(); }
            if (InMenu || Sim.Won) return;
            if (k.tKey.wasPressedThisFrame) ToggleMap(); if (MapOpen) return;
            if (k.vKey.wasPressedThisFrame) ToggleView();
            if (k.spaceKey.wasPressedThisFrame) { jumpQueued = true; flipQueued = !Sim.Grounded; }
            if (Sim.Level.FourD)
            {
                if (k.fKey.wasPressedThisFrame) Sim.UseHand();
                if (k.eKey.wasPressedThisFrame) turn++;
                if (k.qKey.wasPressedThisFrame) size = (size + 1) % sizes.Length;
                return;
            }
            if (k.eKey.wasPressedThisFrame) { if (Sim.Use() is Act.Push or Act.Topple or Act.Pick or Act.Plant) world.ReachOut(); }
        }

        Vector2 Ahead => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        MoveInput ReadMove(Keyboard k)
        {
            float f = Axis(k.wKey, k.upArrowKey) - Axis(k.sKey, k.downArrowKey), r = Axis(k.dKey, k.rightArrowKey) - Axis(k.aKey, k.leftArrowKey); var a = Ahead; bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed, four = Sim.Level.FourD; if (Sim.Mirrored) r = -r;
            // Outside the 3D world the visitor flies where they look.
            float up = four ? Mathf.Sin((FirstPerson ? -pitch : 12 - pitch) * Mathf.Deg2Rad) * f + Axis(k.spaceKey) : 0;
            if (!four && k.qKey.isPressed) return new MoveInput { Face = a, Fifth = true, Cross = r };
            return new MoveInput { Dir = Vector2.ClampMagnitude(new Vector2(a.x * f + a.y * r, a.y * f - a.x * r), 1), Face = a, Jump = jumpQueued || k.spaceKey.isPressed, Hold = k.spaceKey.isPressed, Flip = flipQueued, Run = shift && !four, Phase = shift, Up = up, Turn = turn, Size = sizes[size], Wind = four ? Axis(k.gKey) - Axis(k.rKey) : 0 };
        }
        static float Axis(params UnityEngine.InputSystem.Controls.KeyControl[] keys) { foreach (var k in keys) if (k.isPressed) return 1; return 0; }

        void MoveCamera(bool playing, float dt)
        {
            if (playing && Mouse.current != null && UnityEngine.Cursor.lockState == CursorLockMode.Locked)
            {
                var d = Mouse.current.delta.ReadValue() * 0.12f;
                yaw += Sim.Mirrored ? -d.x : d.x; pitch = FirstPerson ? Mathf.Clamp(pitch - d.y, -85, 85) : Mathf.Clamp(pitch - d.y, -25, 75);
            }
            bool title = InMenu && !Sim.Started; if (title) yaw += dt * 4;
            // The camera slides between the eyes and its place behind the hero.
            bool eyes = FirstPerson && !Sim.Won && !title; float speed = new Vector2(Sim.Vel.x, Sim.Vel.z).magnitude;
            inside = Mathf.MoveTowards(inside, eyes ? 1 : 0, dt * 3.5f); float close = Mathf.SmoothStep(0, 1, inside);
            if (Sim.Grounded && playing) step += speed * dt * 1.7f;
            float bob = Sim.Grounded && playing ? Mathf.Clamp01(speed / 5) : 0; Cam.fieldOfView = Mathf.Lerp(62, 70 + Mathf.Clamp(speed - Simulation.Speed, 0, 4) * 1.2f, close);
            var target = Sim.Pos + Vector3.up * Mathf.Lerp(1.3f * Sim.Size, Sim.Tall * 0.9f + 0.03f * bob * Mathf.Sin(step * 2), close); var rot = Quaternion.Euler(pitch, yaw, 0); var back = rot * Vector3.back;
            float want = FreeDistance(target, back, title ? 16 : 6.5f * Mathf.Lerp(1, Sim.Size, 0.7f));
            distance = want < distance ? want : Mathf.Lerp(distance, want, 1 - Mathf.Exp(-5 * dt));
            Cam.transform.SetPositionAndRotation(target + back * (distance * (1 - close)) + rot * Vector3.right * (0.02f * bob * close * Mathf.Sin(step)), rot);
            Shader.SetGlobalFloat("_Veil", distance * 0.85f * (1 - close));      // leaves between the camera and the hero disappear
            MirrorPicture();
        }

        // Someone who turned over through the fourth dimension sees the whole world as in a mirror.
        void OnEnable() { RenderPipelineManager.beginCameraRendering += Flip; RenderPipelineManager.endCameraRendering += Unflip; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Flip; RenderPipelineManager.endCameraRendering -= Unflip; GL.invertCulling = false; }
        void Flip(ScriptableRenderContext _, Camera c) { if (c == Cam) GL.invertCulling = Sim.Mirrored; }
        void Unflip(ScriptableRenderContext _, Camera c) => GL.invertCulling = false;
        void MirrorPicture() { Cam.ResetProjectionMatrix(); if (Sim.Mirrored) Cam.projectionMatrix *= Matrix4x4.Scale(new Vector3(-1, 1, 1)); }

        /// <summary>Pull the camera in when the ground or something solid is between it and the hero.</summary>
        float FreeDistance(Vector3 from, Vector3 dir, float max)
        {
            var boxes = Sim.Near(Sim.Pos, max + 2); float water = Sim.Water + 0.2f; bool wet = from.y < water;
            for (float d = 0.5f; d < max; d += 0.2f)
            {
                var p = from + dir * d; if (p.y < Sim.Level.Ground.At(p.x, p.z) + 0.3f || !wet && p.y < water) return Mathf.Max(0.6f, d - 0.2f);
                foreach (var b in boxes)
                    if (b.H.x + b.H.z > 0.8f && !(b.Def.Kind == Kind.Solid && Sim.W > 0.3f) && Mathf.Abs(p.x - b.P.x) < b.H.x + 0.25f && Mathf.Abs(p.y - b.P.y) < b.H.y + 0.25f && Mathf.Abs(p.z - b.P.z) < b.H.z + 0.25f)
                        return Mathf.Max(0.6f, d - 0.2f);
            }
            return max;
        }
    }
}
