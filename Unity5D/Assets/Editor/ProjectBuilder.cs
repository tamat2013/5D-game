using System.IO;
using System.Reflection;
using Game5D.View;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

/// <summary>Creates the materials, UI settings and scene, and builds the Windows game. Menu: Game5D.</summary>
public static class ProjectBuilder
{
    const string Scene = "Assets/Scenes/Game.unity", Materials = "Assets/Resources/Materials/";

    [MenuItem("Game5D/Rebuild scene")]
    public static void Setup()
    {
        Directory.CreateDirectory(Materials); Directory.CreateDirectory("Assets/UI"); AssetDatabase.Refresh();
        var lit = Shader.Find("Universal Render Pipeline/Lit"); var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        ImportTextures();
        Save("World", Shader.Find("Game5D/World"), m => m.enableInstancing = true); Save("Water", Shader.Find("Game5D/Water"), m => { }); Save("Sky", Shader.Find("Game5D/Sky"), m => { }); Save("Shafts", Shader.Find("Game5D/Shafts"), m => { });
        AssetDatabase.DeleteAsset(Materials + "Solid.mat"); Save("Glow", unlit, m => { });
        Save("Glass", lit, m =>
        {
            Emit(m); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        });

        // Hebrew needs right-to-left text, which UI Toolkit has only in its advanced text generator. The setting has no public API.
        System.Type.GetType("UnityEditor.UIElements.UIToolkitProjectSettings, UnityEditor.UIElementsModule")
            ?.GetProperty("enableAdvancedText", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(null, true);

        const string tss = "Assets/UI/Theme.tss", panelPath = "Assets/UI/Panel.asset";
        if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
        var panel = LoadOrCreate<PanelSettings>(panelPath);
        panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1600, 900); panel.match = 0.5f; EditorUtility.SetDirty(panel);

        AssetDatabase.DeleteAsset("Assets/Settings/GameVolume.asset");
        var toy = Profile("ToyVolume", 0.3f, 1.1f, TonemappingMode.Neutral, 5, 0.12f, 10, 0.16f, true); var real = Profile("RealVolume", 0.25f, 1.3f, TonemappingMode.ACES, -6, 0.45f, 4, 0.2f, false);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 62; cam.nearClipPlane = 0.05f; cam.farClipPlane = 260;
        var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var sun = Light("Sun", new Vector3(48, 62, 0), new Color(1, 0.95f, 0.82f), 1.25f, LightShadows.Soft);
        RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Sky.mat"); RenderSettings.sun = sun;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 50; RenderSettings.fogEndDistance = 170;
        var vol = new GameObject("Post effects").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = toy;
        var game = new GameObject("Game"); game.AddComponent<UIDocument>().panelSettings = panel; var view = game.AddComponent<GameView>(); view.Cam = cam; view.Sun = sun; view.Effects = vol; view.ToyEffects = toy; view.RealEffects = real;

        EditorSceneManager.SaveScene(scene, Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.productName = "5D Game"; PlayerSettings.companyName = "Game5D";
        AssetDatabase.SaveAssets();
        Debug.Log("Game5D: setup done");
    }

    /// <summary>F5 in Unity: the same as F5 in VS Code. A separate program does it, so it can build through this editor.</summary>
    [MenuItem("Game5D/Play full screen _F5")]
    static void Play() => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell", $"-NoProfile -ExecutionPolicy Bypass -File \"{Path.GetFullPath("../play.ps1")}\"") { UseShellExecute = true });

    [MenuItem("Game5D/Build Windows game")]
    public static void BuildWindows()
    {
        Directory.CreateDirectory("../Build");
        const string stamp = "../Build/built.txt"; File.Delete(stamp);     // play.ps1 reads its date
        var r = BuildPipeline.BuildPlayer(new[] { Scene }, "../Build/Game5D.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"Game5D: build {r.summary.result}, {r.summary.totalSize / 1048576} MB, errors {r.summary.totalErrors}");
        if (r.summary.result == BuildResult.Succeeded) File.WriteAllText(stamp, "Written after each good build");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    static VolumeProfile Profile(string name, float bloomPower, float threshold, TonemappingMode tone, float saturation, float exposure, float contrast, float vignette, bool blurFar)
    {
        var path = $"Assets/Settings/{name}.asset"; AssetDatabase.DeleteAsset(path); var profile = LoadOrCreate<VolumeProfile>(path);
        T Fx<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
        var bloom = Fx<Bloom>(); bloom.intensity.value = bloomPower; bloom.threshold.value = threshold; bloom.scatter.value = 0.6f;
        Fx<Tonemapping>().mode.value = tone;
        var color = Fx<ColorAdjustments>(); color.saturation.value = saturation; color.postExposure.value = exposure; color.contrast.value = contrast;
        Fx<Vignette>().intensity.value = vignette;
        if (!blurFar)
        {
            // A real camera: grain, a hint of colour split at the edges, warm lights and cool shadows.
            var g = Fx<FilmGrain>(); g.type.value = FilmGrainLookup.Thin2; g.intensity.value = 0.28f; g.response.value = 0.75f; Fx<ChromaticAberration>().intensity.value = 0.07f;
            var s = Fx<SplitToning>(); s.shadows.value = new Color(0.42f, 0.5f, 0.6f); s.highlights.value = new Color(0.6f, 0.52f, 0.42f); s.balance.value = 10;
        }
        if (blurFar) { var d = Fx<DepthOfField>(); d.mode.value = DepthOfFieldMode.Gaussian; d.gaussianStart.value = 35; d.gaussianEnd.value = 110; d.gaussianMaxRadius.value = 0.8f; }
        EditorUtility.SetDirty(profile); return profile;
    }

    /// <summary>Import settings of the textures made by art/make_textures.py.</summary>
    static void ImportTextures()
    {
        foreach (var path in Directory.GetFiles("Assets/Resources/Textures", "*.png"))
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); bool normal = path.EndsWith("_N.png"), leaf = path.Contains("Leaves") || path.Contains("Needles");
            if (t.anisoLevel == 4) continue;     // done before
            t.anisoLevel = 4; t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.mipMapsPreserveCoverage = leaf; t.alphaTestReferenceValue = 0.4f; t.alphaIsTransparency = leaf;
            t.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.SaveAndReimport();
        }
    }

    static Light Light(string name, Vector3 rot, Color c, float power, LightShadows shadows)
    { var l = new GameObject(name).AddComponent<Light>(); l.type = LightType.Directional; l.transform.eulerAngles = rot; l.color = c; l.intensity = power; l.shadows = shadows; return l; }
    static void Emit(Material m) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", Color.white * 0.01f); }
    static void Save(string name, Shader shader, System.Action<Material> edit)
    {
        var path = Materials + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader; edit(m); EditorUtility.SetDirty(m);
    }
    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
        return a;
    }
}
