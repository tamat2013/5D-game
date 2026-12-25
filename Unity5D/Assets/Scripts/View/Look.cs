using System.Collections.Generic;
using UnityEngine;

namespace Game5D.View
{
    /// <summary>The two graphics styles: a glossy toy world (default) and a realistic one.</summary>
    public static class Look
    {
        public struct Mat { public Color C; public float Smooth, Metal, Scale, Bump, Rim; public string Tex; public bool Leaf, Thin; }

        static bool? realistic;
        public static bool Realistic
        {
            get => realistic ??= PlayerPrefs.GetInt("realistic", 0) == 1;
            set { realistic = value; PlayerPrefs.SetInt("realistic", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);
        /// <summary>A soft, finely textured surface of the fun style.</summary>
        static Mat Toy(float r, float g, float b, float smooth = 0.55f, string tex = "Satin", float scale = 2.5f, float bump = 0.35f, float metal = 0) => new Mat { C = Rgb(r, g, b), Smooth = smooth, Metal = metal, Tex = tex, Scale = scale, Bump = bump, Rim = 0.22f };
        /// <summary>A leaf or petal made of real geometry: light shines through it.</summary>
        static Mat Soft(float r, float g, float b, float smooth = 0.42f) => new Mat { C = Rgb(r, g, b), Smooth = smooth, Rim = 0.1f, Thin = true };
        static Mat Real(string tex, float scale, float r, float g, float b, float smooth = 1, float bump = 1) => new Mat { Tex = tex, Scale = scale, C = Rgb(r, g, b), Smooth = smooth, Bump = bump };
        static Mat Plain(float r, float g, float b, float smooth, float metal = 0) => new Mat { C = Rgb(r, g, b), Smooth = smooth, Metal = metal };
        static Mat Leaves(string tex, float r, float g, float b) => new Mat { Tex = tex, C = Rgb(r, g, b), Smooth = 0.25f, Leaf = true };

        /// <summary>Materials by the names used in the Blender models and in WorldView. Textures are dark, so their tints are above 1.</summary>
        static readonly Dictionary<string, Mat> toy = new Dictionary<string, Mat> {
            ["White"] = Toy(0.95f, 0.94f, 0.92f, 0.7f), ["Trim"] = Toy(0.93f, 0.42f, 0.14f, 0.62f), ["Dark"] = Toy(0.17f, 0.18f, 0.24f), ["Visor"] = Toy(0.025f, 0.03f, 0.06f, 0.95f, bump: 0), ["Metal"] = Toy(0.95f, 0.74f, 0.4f, 0.74f, scale: 4, bump: 0.2f, metal: 0.9f),
            ["Leaf"] = Soft(0.3f, 0.58f, 0.2f), ["LeafB"] = Soft(0.5f, 0.71f, 0.25f), ["LeafDark"] = Soft(0.15f, 0.34f, 0.15f), ["Pine"] = Soft(0.16f, 0.46f, 0.33f), ["PineB"] = Soft(0.27f, 0.57f, 0.37f), ["PineDark"] = Soft(0.08f, 0.26f, 0.21f),
            ["Pink"] = Soft(0.96f, 0.55f, 0.64f), ["PinkB"] = Soft(1, 0.74f, 0.77f), ["PinkDark"] = Soft(0.66f, 0.29f, 0.4f), ["Yellow"] = Soft(1, 0.79f, 0.22f), ["Lilac"] = Soft(0.68f, 0.56f, 0.94f), ["Blade"] = Soft(0.42f, 0.66f, 0.2f, 0.35f),
            ["Wood"] = Toy(0.7f, 0.47f, 0.31f, 0.5f, "Grain", 1.1f, 0.6f), ["Rock"] = Toy(0.64f, 0.63f, 0.66f, 0.42f, scale: 1.2f, bump: 0.8f), ["Stone"] = Toy(0.74f, 0.71f, 0.69f, 0.42f, scale: 1.6f, bump: 0.7f), ["Cloud"] = Toy(1, 1, 1, 0.2f, null, bump: 0),
            ["Wall"] = Toy(0.96f, 0.89f, 0.78f, 0.35f, scale: 1.2f, bump: 0.8f), ["Roof"] = Toy(0.8f, 0.35f, 0.25f, 0.5f), ["RoofB"] = Toy(0.88f, 0.45f, 0.32f, 0.5f), ["Frame"] = Toy(0.97f, 0.94f, 0.88f, 0.55f), ["Door"] = Toy(0.16f, 0.49f, 0.55f, 0.55f, "Grain", 1.3f, 0.35f), ["Window"] = Toy(0.4f, 0.62f, 0.74f, 0.95f, bump: 0),
            ["Skin"] = Toy(0.96f, 0.76f, 0.65f, 0.45f, scale: 5, bump: 0.12f), ["Coat"] = Toy(0.13f, 0.5f, 0.58f, 0.8f, "Cloth", 9, 0.6f), ["Lining"] = Toy(0.98f, 0.62f, 0.3f, 1, "Knit", 9, 0.8f), ["Scarf"] = Toy(1, 0.86f, 0.45f, 1, "Knit", 6, 1), ["Shorts"] = Toy(0.7f, 0.62f, 0.5f, 0.8f, "Cloth", 9, 0.6f), ["Hair"] = Toy(0.4f, 0.24f, 0.16f, 0.55f, "Grain", 6, 0.8f),
            ["Eye"] = Toy(1, 1, 1, 0.92f, bump: 0), ["Iris"] = Toy(0.25f, 0.6f, 0.45f, 0.92f, bump: 0), ["Mouth"] = Toy(0.62f, 0.25f, 0.24f), ["Leather"] = Toy(0.52f, 0.33f, 0.22f, 0.5f, scale: 7, bump: 0.8f), ["Sole"] = Toy(0.2f, 0.2f, 0.23f, 0.35f),
            ["Base"] = Toy(0.8f, 0.76f, 0.71f, 0.45f, scale: 1, bump: 0.8f), ["TileA"] = Toy(0.93f, 0.88f, 0.82f, 0.62f, "Hex", 0.28f, 1), ["TileB"] = Toy(0.9f, 0.86f, 0.8f, 0.55f, scale: 1.3f, bump: 0.6f), ["LiftA"] = Toy(0.86f, 0.62f, 0.41f, 0.55f, "Grain", 0.9f, 0.6f), ["LiftB"] = Toy(0.78f, 0.53f, 0.34f, 0.55f, "Grain", 0.9f, 0.6f),
            ["Wall4"] = Toy(0.6f, 0.44f, 0.86f, 0.6f, scale: 1, bump: 0.7f), ["Gold"] = Toy(1, 0.78f, 0.36f, 0.8f, scale: 4, bump: 0.15f, metal: 0.85f), ["Steel"] = Toy(0.74f, 0.79f, 0.86f, 0.72f, scale: 1.5f, bump: 0.15f, metal: 0.45f), ["Glazing"] = Toy(0.16f, 0.26f, 0.38f, 0.95f, bump: 0), ["Bricks"] = Toy(0.78f, 0.42f, 0.33f, 0.4f, scale: 1.6f, bump: 0.7f), ["Concrete"] = Toy(0.72f, 0.72f, 0.72f, 0.35f, scale: 0.8f, bump: 0.8f), ["Mud"] = Toy(0.85f, 0.66f, 0.44f, 0.35f, scale: 1, bump: 0.9f), ["Marble"] = Toy(0.95f, 0.93f, 0.9f, 0.75f, scale: 0.8f, bump: 0.2f), ["Burnt"] = Toy(0.16f, 0.14f, 0.15f, 0.35f, scale: 1, bump: 1), ["BossSkin"] = Toy(0.6f, 0.6f, 0.64f),
            ["Ice"] = Toy(0.68f, 0.88f, 0.98f, 0.92f, scale: 0.7f, bump: 0.4f), ["Gem"] = Toy(0.62f, 0.5f, 0.98f, 0.95f, scale: 0.8f, bump: 0.15f), ["Coral"] = Toy(1, 0.52f, 0.46f, 0.5f, scale: 1.6f, bump: 1), ["CoralB"] = Toy(1, 0.74f, 0.42f, 0.5f, scale: 1.6f, bump: 1), ["Bark"] = Toy(0.5f, 0.35f, 0.25f, 0.4f, "Grain", 0.9f, 0.8f), ["Mush"] = Toy(0.95f, 0.88f, 0.78f, 0.6f, scale: 1, bump: 0.4f), ["Cap"] = Toy(0.86f, 0.24f, 0.26f, 0.8f, scale: 1, bump: 0.2f), ["Spots"] = Toy(1, 0.95f, 0.88f, 0.6f, scale: 2, bump: 0.3f), ["Cactus"] = Toy(0.32f, 0.62f, 0.34f, 0.5f, scale: 2, bump: 0.5f), ["Snow"] = Toy(0.95f, 0.97f, 1, 0.5f, scale: 1, bump: 0.5f), ["Tent"] = Toy(0.8f, 0.62f, 0.42f, 0.35f, scale: 3, bump: 0.6f), ["Cloth"] = Toy(0.82f, 0.42f, 0.24f, 0.4f, scale: 3, bump: 0.6f), ["Straw"] = Toy(0.86f, 0.7f, 0.36f, 0.4f, "Grain", 2, 1), ["Hide"] = Toy(0.36f, 0.62f, 0.36f, 0.6f, scale: 3, bump: 0.8f), ["HideB"] = Toy(0.93f, 0.86f, 0.6f, 0.55f, scale: 3, bump: 0.5f), ["Fur"] = Toy(0.5f, 0.32f, 0.22f, 0.9f, "Knit", 1.6f, 1), ["Bone"] = Toy(0.98f, 0.94f, 0.84f, 0.7f, scale: 2, bump: 0.2f), ["Feather"] = Toy(0.95f, 0.95f, 0.98f, 0.5f, scale: 3, bump: 0.4f), ["Suit4"] = Toy(0.52f, 0.38f, 0.86f, 0.62f, scale: 4), ["Skin4"] = Toy(0.98f, 0.7f, 0.82f, 0.55f, scale: 4) };
        static readonly Dictionary<string, Mat> real = new Dictionary<string, Mat> {
            ["Bark"] = Real("Bark", 0.7f, 2.2f, 2.1f, 2), ["Leaves"] = Leaves("Leaves", 1.25f, 1.25f, 1.1f), ["Fern"] = Leaves("FernLeaves", 1.7f, 1.55f, 1.3f), ["Ivy"] = Leaves("Leaves", 0.85f, 1, 0.9f), ["Needles"] = Leaves("Needles", 2, 2, 1.7f), ["Blossom"] = Leaves("Leaves", 2.7f, 1, 0.9f),
            ["Rock"] = Real("Rock", 0.45f, 1.9f, 1.85f, 1.75f), ["Paving"] = Real("Paving", 0.42f, 1.5f, 1.45f, 1.35f), ["Plaster"] = Real("Plaster", 0.6f, 2, 1.9f, 1.7f), ["Tiles"] = Real("Tiles", 0.55f, 1.6f, 1.5f, 1.5f), ["Planks"] = Real("Planks", 0.7f, 1.5f, 1.5f, 1.5f), ["Wood"] = Real("Planks", 0.9f, 0.9f, 0.85f, 0.8f), ["Shutter"] = Real("Plaster", 0.9f, 0.35f, 0.75f, 0.7f),
            ["Window"] = Plain(0.05f, 0.07f, 0.09f, 0.95f), ["Metal"] = Plain(0.75f, 0.7f, 0.6f, 0.75f, 1), ["Dark"] = Plain(0.12f, 0.12f, 0.14f, 0.5f, 0.6f), ["Visor"] = Plain(0.03f, 0.035f, 0.05f, 0.95f), ["Skin"] = Plain(0.75f, 0.53f, 0.42f, 0.4f), ["Sole"] = Plain(0.06f, 0.06f, 0.06f, 0.2f),
            ["Jacket"] = Real("Cloth", 4, 1.7f, 0.62f, 0.3f), ["Trousers"] = Real("Cloth", 5, 0.55f, 0.58f, 0.62f), ["Leather"] = Real("Cloth", 7, 0.6f, 0.38f, 0.25f), ["Pack"] = Real("Cloth", 6, 0.6f, 0.8f, 0.55f), ["Roll"] = Real("Cloth", 6, 1.3f, 1.2f, 0.9f), ["Wool"] = Real("Cloth", 9, 0.35f, 0.5f, 0.85f), ["Scarf"] = Real("Cloth", 9, 1.6f, 1.25f, 0.45f),
            ["Stem"] = Plain(0.25f, 0.42f, 0.15f, 0.3f), ["Petal"] = Plain(0.95f, 0.95f, 0.92f, 0.3f), ["Yellow"] = Plain(0.95f, 0.72f, 0.12f, 0.3f), ["Grass"] = Plain(0.3f, 0.42f, 0.15f, 0.2f), ["Dirt"] = Plain(0.35f, 0.25f, 0.17f, 0.1f),
            ["Base"] = Real("Rock", 0.4f, 1.7f, 1.6f, 1.5f), ["TileA"] = Real("Paving", 0.42f, 1.55f, 1.5f, 1.4f), ["TileB"] = Real("Paving", 0.42f, 1.3f, 1.27f, 1.22f), ["LiftA"] = Real("Planks", 0.7f, 1.7f, 1.6f, 1.5f), ["LiftB"] = Real("Planks", 0.7f, 1.4f, 1.35f, 1.3f),
            ["Blade"] = Plain(0.46f, 0.56f, 0.2f, 0.25f), ["Wall4"] = Real("Rock", 0.4f, 1.6f, 1.2f, 2.2f), ["Gold"] = Plain(1, 0.76f, 0.34f, 0.85f, 1), ["Steel"] = Plain(0.52f, 0.55f, 0.58f, 0.72f, 0.95f), ["Glazing"] = Plain(0.03f, 0.05f, 0.07f, 0.97f), ["Bricks"] = Real("Paving", 0.9f, 1.7f, 0.85f, 0.65f), ["Concrete"] = Real("Plaster", 0.35f, 1.25f, 1.25f, 1.25f), ["Mud"] = Real("Plaster", 0.5f, 1.9f, 1.4f, 0.95f), ["Marble"] = Real("Plaster", 0.25f, 1.45f, 1.42f, 1.36f, 1), ["Burnt"] = Real("Rock", 0.5f, 0.32f, 0.29f, 0.28f), ["BossSkin"] = Real("Rock", 0.6f, 1.8f, 1.8f, 1.8f),
            ["Ice"] = Plain(0.6f, 0.82f, 0.92f, 0.93f), ["Gem"] = Plain(0.42f, 0.32f, 0.85f, 0.95f, 0.3f), ["Coral"] = Real("Rock", 0.8f, 3.2f, 1.45f, 1.25f), ["CoralB"] = Real("Rock", 0.8f, 3.1f, 2.1f, 1.1f), ["Mush"] = Real("Plaster", 0.5f, 2.1f, 1.85f, 1.5f), ["Cap"] = Plain(0.6f, 0.08f, 0.06f, 0.75f), ["Spots"] = Plain(0.9f, 0.86f, 0.78f, 0.35f), ["Cactus"] = Real("Bark", 0.8f, 1, 1.9f, 0.9f), ["Snow"] = Plain(0.88f, 0.91f, 0.96f, 0.35f), ["Tent"] = Real("Cloth", 1.6f, 1.75f, 1.25f, 0.8f), ["Cloth"] = Real("Cloth", 4, 1.7f, 0.8f, 0.45f), ["Straw"] = Real("Bark", 1.2f, 3.4f, 2.6f, 1.4f), ["Hide"] = Real("Rock", 1.3f, 0.95f, 1.15f, 0.65f), ["HideB"] = Real("Rock", 1.3f, 2.1f, 1.8f, 1.2f), ["Hair"] = Real("Bark", 3.5f, 0.7f, 0.45f, 0.32f), ["Fur"] = Real("Bark", 1.4f, 1.5f, 0.95f, 0.65f), ["Bone"] = Plain(0.82f, 0.77f, 0.66f, 0.5f), ["Feather"] = Plain(0.78f, 0.78f, 0.8f, 0.3f), ["LeafB"] = Plain(0.3f, 0.45f, 0.14f, 0.4f), ["Leaf"] = Plain(0.2f, 0.34f, 0.1f, 0.4f), ["LeafDark"] = Plain(0.1f, 0.2f, 0.07f, 0.35f), ["Pine"] = Plain(0.09f, 0.2f, 0.11f, 0.3f), ["PineB"] = Plain(0.13f, 0.26f, 0.13f, 0.3f), ["PineDark"] = Plain(0.05f, 0.12f, 0.07f, 0.3f), ["Eye"] = Plain(0.9f, 0.9f, 0.9f, 0.9f), ["Mouth"] = Plain(0.34f, 0.13f, 0.12f, 0.5f), ["Suit4"] = Plain(0.42f, 0.3f, 0.72f, 0.7f, 0.3f), ["Skin4"] = Plain(0.86f, 0.62f, 0.7f, 0.7f, 0.2f) };

        /// <summary>The second map has autumn colours, so it never looks like the first one.</summary>
        public static bool Autumn;
        static readonly Dictionary<string, Color> autumnToy = new Dictionary<string, Color> { ["Leaf"] = Rgb(0.9f, 0.46f, 0.13f), ["LeafB"] = Rgb(0.98f, 0.66f, 0.2f), ["LeafDark"] = Rgb(0.58f, 0.22f, 0.12f), ["Pine"] = Rgb(0.44f, 0.32f, 0.66f), ["PineB"] = Rgb(0.6f, 0.45f, 0.8f), ["PineDark"] = Rgb(0.24f, 0.17f, 0.4f), ["Blade"] = Rgb(0.92f, 0.72f, 0.28f), ["Roof"] = Rgb(0.3f, 0.36f, 0.62f), ["RoofB"] = Rgb(0.38f, 0.45f, 0.72f) };
        static readonly Dictionary<string, Color> autumnReal = new Dictionary<string, Color> { ["Leaves"] = Rgb(2.7f, 1.15f, 0.45f), ["Ivy"] = Rgb(2.2f, 0.7f, 0.4f), ["Fern"] = Rgb(2.3f, 1.3f, 0.6f), ["Needles"] = Rgb(2.1f, 1.7f, 1.1f), ["Blossom"] = Rgb(2.6f, 1.7f, 0.5f), ["Blade"] = Rgb(0.7f, 0.52f, 0.22f) };
        /// <summary>The colour a material has before a mood paints it.</summary>
        public static Color Base(string name) => (Realistic ? real : toy)[name].C;
        public static float GrassReach => Realistic ? 34 : 28;
        public static Material Make(string name)
        {
            var all = Realistic ? real : toy;
            if (!all.TryGetValue(name, out var d)) { Debug.LogWarning("No look for " + name); d = Plain(0.7f, 0.7f, 0.7f, 0.4f); }
            if (Autumn && (Realistic ? autumnReal : autumnToy).TryGetValue(name, out var warm)) d.C = warm;
            var m = new Material(Resources.Load<Material>("Materials/World")) { name = name };
            m.SetColor("_BaseColor", d.C); m.SetFloat("_Smoothness", d.Smooth); m.SetFloat("_Metallic", d.Metal); m.SetFloat("_Rim", d.Rim); m.SetFloat("_Local", 1); m.SetFloat("_Fine", !Realistic || d.Tex == null ? 0 : d.Tex == "Paving" || d.Tex == "Planks" ? 0.05f : 1); m.SetFloat("_Bump", d.Bump);
            m.SetVector("_Scale", Vector4.one * d.Scale); if (d.Tex != null) m.SetTexture("_BaseMap", Tex(d.Tex)); if (d.Bump > 0) m.SetTexture("_NormalMap", Tex(d.Tex + "_N"));
            if (d.Leaf) { m.SetFloat("_UseUV", 1); m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Cull", 0); m.SetFloat("_Trans", 0.7f); m.SetFloat("_Wind", 0.012f); }
            if (d.Thin) { m.SetFloat("_Cull", 0); m.SetFloat("_Trans", 0.4f); m.SetFloat("_Wind", 0.01f); }
            if (name == "Blade") { m.SetFloat("_UseUV", 1); m.SetFloat("_Blade", 1); m.SetFloat("_Cull", 0); m.SetFloat("_Wind", Realistic ? 0.16f : 0.12f); m.SetFloat("_Trans", 0.4f); m.SetFloat("_Rim", 0); m.SetFloat("_Reach", GrassReach); }
            return m;
        }
        static Texture Tex(string name) => Resources.Load<Texture2D>("Textures/" + name);

        public static Material Land()
        {
            var m = new Material(Resources.Load<Material>("Materials/World"));
            if (Realistic)
            {
                m.SetTexture("_BaseMap", Tex("Meadow")); m.SetTexture("_NormalMap", Tex("Meadow_N")); m.SetTexture("_SandMap", Tex("Sand")); m.SetTexture("_RockMap", Tex("Rock"));
                m.SetColor("_BaseColor", Autumn ? Rgb(1.75f, 1.5f, 0.75f) : Rgb(1.15f, 1.75f, 0.8f)); m.SetColor("_SandColor", Rgb(1.1f, 1.02f, 0.94f)); m.SetColor("_RockColor", Rgb(1.9f, 1.85f, 1.75f)); m.SetFloat("_Land", 1); m.SetFloat("_Fine", 1); m.SetFloat("_Bump", 1); m.SetFloat("_Smoothness", 0.8f);
            }
            else
            {
                m.SetTexture("_BaseMap", Tex("Lawn")); m.SetTexture("_NormalMap", Tex("Lawn_N")); m.SetVector("_Scale", Vector4.one * 0.45f);
                m.SetColor("_BaseColor", Autumn ? Rgb(0.95f, 0.74f, 0.35f) : Rgb(0.5f, 0.7f, 0.28f)); m.SetColor("_SandColor", Rgb(0.93f, 0.83f, 0.64f)); m.SetColor("_RockColor", Rgb(0.7f, 0.67f, 0.68f)); m.SetFloat("_Land", 0.45f); m.SetFloat("_Bump", 0.6f); m.SetFloat("_Smoothness", 0.6f); m.SetFloat("_Rim", 0.1f);
            }
            return m;
        }
        public enum Soil { Meadow, Sand, Rock }
        /// <summary>Which realistic texture covers the land now.</summary>
        public static Soil Ground(Dna d, float t, float end)
        {
            int era = Era.At(t, end); if (era == Era.Dawn || era == Era.Ruin || d.Biome == Dna.Volcano) return Soil.Rock;
            return d.Biome == Dna.Desert || d.Biome == Dna.Ice || d.Biome == Dna.Coral || d.Biome == Dna.Crystal ? Soil.Sand : Soil.Meadow;
        }
        public static void Lay(Material land, Soil s) { string n = s.ToString(); if (land.GetTexture("_BaseMap").name == n) return; land.SetTexture("_BaseMap", Tex(n)); land.SetTexture("_NormalMap", Tex(n + "_N")); }
        public static Material Water()
        {
            var m = new Material(Resources.Load<Material>("Materials/Water")); m.SetTexture("_NormalMap", Tex("Ripples_N"));
            m.SetColor("_Shallow", Realistic ? Rgb(0.32f, 0.5f, 0.46f) : Rgb(0.2f, 0.85f, 0.95f)); m.SetColor("_Deep", Realistic ? Rgb(0.05f, 0.17f, 0.21f) : Rgb(0.05f, 0.45f, 0.9f));
            m.SetFloat("_Foam", Realistic ? 0.35f : 0.95f); m.SetFloat("_Ripple", Realistic ? 0.12f : 0.07f); m.SetFloat("_Clear", Realistic ? 1.4f : 1.1f); m.SetFloat("_Mirror", Realistic ? 1 : 0); return m;
        }
        public static Material Shafts() => new Material(Resources.Load<Material>("Materials/Shafts"));

        // ---------- sky and light ----------
        static Material sky; static Color horizon, tint;
        /// <summary>0 = day, 1 = night.</summary>
        public static float Night { get; private set; }
        /// <summary>The colour of the air of this universe, and in alpha how strong it is.</summary>
        public static Color Air;
        /// <summary>The parts of the light that do not depend on the hour. Call after a style change or a new map.</summary>
        public static void Light(Light sun, float hour)
        {
            if (sky == null) sky = new Material(Resources.Load<Material>("Materials/Sky"));
            sky.SetFloat("_Clouds", Realistic ? 1 : 0); RenderSettings.skybox = sky; RenderSettings.fogStartDistance = Realistic ? 25 : 60; RenderSettings.fogEndDistance = Realistic ? 260 : 230;
            Shader.SetGlobalVector("_Air", Realistic ? new Vector4(0.008f, 0.05f, 1) : Vector4.zero);
            tint = Color.clear; Shader.SetGlobalVector("_SkyTint", Vector4.zero); Shader.SetGlobalFloat("_GameTime", 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; Day(sun, 13); DynamicGI.UpdateEnvironment(); Day(sun, hour);
        }
        /// <summary>Every frame: the sun, the moon and all colours of the sky follow the hour of the game's time.</summary>
        /// <param name="calm">When time runs very fast the light stays in the middle of the day, so nothing flickers.</param>
        public static void Day(Light sun, float hour, float calm = 0)
        {
            float a = (hour - 6) / 12 * Mathf.PI; var up = new Vector3(Mathf.Cos(a), 0.85f * Mathf.Sin(a), -0.5f).normalized; if (calm > 0) up = Vector3.Slerp(up, new Vector3(0.45f, 0.72f, -0.5f).normalized, calm); bool moon = up.y < 0; float h = Mathf.Abs(up.y);
            float day = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.12f, 0.25f, up.y)), dusk = Mathf.Exp(-up.y * up.y / 0.05f) * 0.9f; Night = 1 - day;
            Color Mix(Color night, Color noon, Color low) => Color.Lerp(Color.Lerp(night, noon, day), low, dusk);
            bool r = Realistic; Color top, ground, light;
            if (r)
            {
                top = Mix(Rgb(0.02f, 0.035f, 0.1f), Rgb(0.17f, 0.35f, 0.66f), Rgb(0.2f, 0.27f, 0.5f)); horizon = Mix(Rgb(0.07f, 0.1f, 0.19f), Rgb(0.74f, 0.79f, 0.84f), Rgb(0.93f, 0.6f, 0.42f)); ground = Mix(Rgb(0.03f, 0.04f, 0.05f), Rgb(0.33f, 0.35f, 0.27f), Rgb(0.28f, 0.24f, 0.2f));
                light = moon ? Rgb(0.6f, 0.72f, 1) : Color.Lerp(Rgb(1, 0.92f, 0.8f), Rgb(1, 0.6f, 0.33f), dusk);
                sky.SetColor("_CloudDark", Mix(Rgb(0.04f, 0.05f, 0.09f), Rgb(0.56f, 0.6f, 0.68f), Rgb(0.45f, 0.36f, 0.42f))); sky.SetColor("_CloudLit", Mix(Rgb(0.13f, 0.16f, 0.25f), Rgb(1, 0.98f, 0.95f), Rgb(1, 0.72f, 0.5f)));
            }
            else
            {
                top = Mix(Rgb(0.05f, 0.1f, 0.32f), Rgb(0.16f, 0.55f, 1), Rgb(0.4f, 0.42f, 0.88f)); horizon = Mix(Rgb(0.17f, 0.26f, 0.54f), Rgb(0.72f, 0.92f, 1), Rgb(1, 0.7f, 0.56f)); ground = Mix(Rgb(0.09f, 0.13f, 0.26f), Rgb(0.55f, 0.7f, 0.6f), Rgb(0.6f, 0.5f, 0.52f));
                light = moon ? Rgb(0.62f, 0.75f, 1) : Color.Lerp(Rgb(1, 0.94f, 0.82f), Rgb(1, 0.72f, 0.46f), dusk);
            }
            if (Autumn) { horizon = Color.Lerp(horizon, Rgb(1, 0.74f, 0.5f), 0.45f); light = Color.Lerp(light, Rgb(1, 0.76f, 0.48f), 0.5f); }
            if (Air.a > 0)
            {   // The air of this universe: at night only a little of it is left.
                var air = Air * Mathf.Lerp(0.16f, 1, day); horizon = Color.Lerp(horizon, air, Air.a * 0.8f); top = Color.Lerp(top, air * Rgb(0.55f, 0.6f, 0.8f), Air.a * 0.55f); light = Color.Lerp(light, Rgb(Air.r, Air.g, Air.b), Air.a * 0.3f);
                if (r) sky.SetColor("_CloudLit", Color.Lerp(sky.GetColor("_CloudLit"), air, Air.a * 0.5f));
            }
            var shine = moon ? light * 0.6f : light; sky.SetColor("_Top", top); sky.SetColor("_Horizon", horizon); sky.SetColor("_Ground", Color.Lerp(ground, horizon, Mathf.Min(0.8f, Air.a * 2))); sky.SetColor("_Sun", shine);
            // The light goes out while the sun and the moon change places at the horizon.
            sun.transform.rotation = Quaternion.LookRotation(moon ? new Vector3(up.x, up.y, -up.z) : -up); sun.color = light; sun.intensity = Mathf.SmoothStep(0, 1, h / 0.16f) * (moon ? r ? 0.8f : 0.5f : r ? 3.2f : 1.55f);
            Shader.SetGlobalVector("_SunDir", -sun.transform.forward); Shader.SetGlobalVector("_AirColor", horizon.linear); Shader.SetGlobalVector("_AirSun", (shine * Mathf.Lerp(0.25f, 1, day)).linear); Shader.SetGlobalFloat("_Night", Night);
            RenderSettings.ambientSkyColor = Color.Lerp(top, horizon, 0.45f) * (r ? 1 : Autumn ? 1.25f : 1.05f); RenderSettings.ambientEquatorColor = horizon * 0.72f; RenderSettings.ambientGroundColor = ground * 0.6f; RenderSettings.reflectionIntensity = Mathf.Lerp(0.12f, 1, day);
        }
        /// <summary>Every frame: a touch of the timeline's colour in the sky, and violet while the hero is outside our world. Clouds, wind and water follow the game's time.</summary>
        public static void Sky(Color timeline, float w, float time, float dt)
        {
            var c = Color.Lerp(timeline, Rgb(0.7f, 0.5f, 1), w); c.a = Mathf.Lerp(Realistic ? 0.05f : 0.1f, 0.6f, w);
            tint = Color.Lerp(tint, c, 1 - Mathf.Exp(-5 * dt)); Shader.SetGlobalVector("_SkyTint", tint.linear); Shader.SetGlobalFloat("_GameTime", time);
            RenderSettings.fogColor = Color.Lerp(horizon, new Color(tint.r, tint.g, tint.b), tint.a * 0.6f);
        }
    }

    /// <summary>The walking hero of the regular game: Blender parts that turn at the joints.</summary>
    public class HeroRig
    {
        public readonly Transform Root;
        readonly Transform body, head; readonly Transform[] arm = new Transform[2], fore = new Transform[2], thigh = new Transform[2], shin = new Transform[2];
        readonly Vector3 bodyAt; Vector3 last; float walk, run, air;

        /// <param name="part">Loads one model (name, parent).</param>
        public HeroRig(System.Func<string, Transform, Transform> part, Transform parent)
        {
            bool man = Look.Realistic; string k = man ? "Man_" : "Kid_";
            Root = new GameObject("Hero").transform; Root.SetParent(parent, false);
            Transform Add(string name, Transform to, float x, float y) { var t = part(k + name, to); t.localPosition = new Vector3(x, y, 0); return t; }
            bodyAt = new Vector3(0, man ? 0.96f : 0.64f, 0); body = Add("Body", Root, 0, bodyAt.y); head = Add("Head", body, 0, man ? 0.6f : 0.47f);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; arm[i] = Add("Arm", body, s * (man ? 0.19f : 0.158f), man ? 0.46f : 0.355f); fore[i] = Add("Fore", arm[i], 0, man ? -0.28f : -0.185f);
                thigh[i] = Add("Thigh", Root, s * (man ? 0.09f : 0.08f), man ? 0.95f : 0.62f); shin[i] = Add("Shin", thigh[i], 0, man ? -0.46f : -0.297f);
            }
        }

        public void Pose(Vector3 pos, Quaternion facing, bool grounded, float dt)
        {
            var d = pos - last; last = pos; d.y = 0; if (d.magnitude > 2) d = Vector3.zero;
            bool man = Look.Realistic; float speed = dt > 0 ? d.magnitude / dt : 0, k = 1 - Mathf.Exp(-12 * dt); walk += d.magnitude * (man ? 2.1f : 2.8f);
            run = Mathf.Lerp(run, Mathf.Clamp01(speed / 5), k); air = Mathf.Lerp(air, grounded ? 0 : 1, k);
            Root.SetPositionAndRotation(pos, facing);
            float bob = Mathf.Abs(Mathf.Sin(walk)) * run * (1 - air); body.localPosition = bodyAt + Vector3.up * (bob * 0.05f); body.localRotation = Quaternion.Euler(run * 9, Mathf.Sin(walk) * 7 * run, man ? 0 : Mathf.Sin(walk) * 3 * run);
            head.localRotation = Quaternion.Euler(-run * 6, -Mathf.Sin(walk) * 6 * run, 0);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; float a = Mathf.Sin(walk) * s, lift = Mathf.Max(0, Mathf.Cos(walk) * s);
                thigh[i].localRotation = Quaternion.Euler(Mathf.Lerp(-a * 42 * run - lift * 14 * run, s > 0 ? -50 : 8, air), 0, 0);
                shin[i].localRotation = Quaternion.Euler(Mathf.Lerp(lift * 70 * run + 4, s > 0 ? 65 : 35, air), 0, 0);
                arm[i].localRotation = Quaternion.Euler(Mathf.Lerp(a * 45 * run, -35, air), 0, s * Mathf.Lerp(man ? 5 : 8, man ? 40 : 55, air));
                fore[i].localRotation = Quaternion.Euler(Mathf.Lerp(-12 - 60 * run, -25, air), 0, 0);
            }
        }
    }
}
