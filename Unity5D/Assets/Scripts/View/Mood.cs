using System.Collections.Generic;
using UnityEngine;

namespace Game5D.View
{
    /// <summary>The colours of one universe at one moment: they come from its Dna, and change with its ages.</summary>
    public struct Mood
    {
        public Color Leaf, Grass, Sand, Rock, Shallow, Deep, Air; public float Tint, Fire;      // Tint: how strongly Air colours the sky; Fire: the water glows

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static Mood Of(Color leaf, Color grass, Color sand, Color rock, Color shallow, Color deep, Color air, float tint, float fire = 0) =>
            new Mood { Leaf = leaf, Grass = grass, Sand = sand, Rock = rock, Shallow = shallow, Deep = deep, Air = air, Tint = tint, Fire = fire };
        static readonly Color grey = C(0.66f, 0.65f, 0.68f), sea = C(0.2f, 0.85f, 0.95f), deep = C(0.05f, 0.45f, 0.9f);
        static readonly Mood[] biomes =
        {
            Of(C(0.3f, 0.58f, 0.2f), C(0.5f, 0.7f, 0.28f), C(0.93f, 0.83f, 0.64f), grey, sea, deep, C(0.72f, 0.92f, 1), 0),
            Of(C(0.13f, 0.42f, 0.24f), C(0.27f, 0.5f, 0.25f), C(0.55f, 0.46f, 0.33f), C(0.45f, 0.5f, 0.47f), C(0.2f, 0.6f, 0.55f), C(0.04f, 0.26f, 0.3f), C(0.66f, 0.86f, 0.8f), 0.45f),
            Of(C(0.36f, 0.56f, 0.3f), C(0.95f, 0.74f, 0.42f), C(0.97f, 0.83f, 0.55f), C(0.83f, 0.5f, 0.32f), C(0.25f, 0.85f, 0.75f), C(0.05f, 0.5f, 0.6f), C(1, 0.82f, 0.55f), 0.6f),
            Of(C(0.62f, 0.8f, 0.82f), C(0.92f, 0.96f, 1), C(0.8f, 0.9f, 0.98f), C(0.6f, 0.72f, 0.84f), C(0.75f, 0.94f, 1), C(0.3f, 0.6f, 0.85f), C(0.86f, 0.94f, 1), 0.65f),
            Of(C(0.86f, 0.35f, 0.42f), C(0.44f, 0.42f, 0.62f), C(0.8f, 0.68f, 0.72f), C(0.55f, 0.48f, 0.62f), C(0.75f, 0.55f, 0.95f), C(0.35f, 0.2f, 0.6f), C(0.88f, 0.7f, 0.95f), 0.6f),
            Of(C(0.5f, 0.5f, 0.95f), C(0.42f, 0.66f, 0.72f), C(0.85f, 0.85f, 0.95f), C(0.5f, 0.46f, 0.72f), C(0.5f, 0.95f, 0.95f), C(0.15f, 0.35f, 0.8f), C(0.68f, 0.74f, 1), 0.6f),
            Of(C(0.5f, 0.3f, 0.16f), C(0.34f, 0.29f, 0.28f), C(0.24f, 0.2f, 0.2f), C(0.27f, 0.23f, 0.24f), C(1, 0.52f, 0.1f), C(0.85f, 0.14f, 0.02f), C(1, 0.56f, 0.36f), 0.65f, 1),
            Of(C(0.1f, 0.55f, 0.2f), C(0.24f, 0.62f, 0.2f), C(0.72f, 0.56f, 0.36f), C(0.4f, 0.46f, 0.38f), C(0.2f, 0.8f, 0.6f), C(0.02f, 0.35f, 0.32f), C(0.75f, 0.96f, 0.7f), 0.45f),
            Of(C(1, 0.5f, 0.5f), C(0.95f, 0.76f, 0.7f), C(1, 0.92f, 0.85f), C(0.85f, 0.6f, 0.62f), C(0.35f, 0.98f, 0.9f), C(0.02f, 0.55f, 0.75f), C(1, 0.84f, 0.85f), 0.5f),
            Of(C(0.93f, 0.6f, 0.14f), C(0.92f, 0.73f, 0.3f), C(0.97f, 0.86f, 0.62f), C(0.76f, 0.6f, 0.42f), C(0.95f, 0.85f, 0.5f), C(0.6f, 0.4f, 0.1f), C(1, 0.86f, 0.6f), 0.55f),
        };
        static readonly Mood dawn = Of(C(0.3f, 0.2f, 0.16f), C(0.23f, 0.18f, 0.18f), C(0.3f, 0.2f, 0.17f), C(0.17f, 0.14f, 0.16f), C(1, 0.55f, 0.1f), C(0.9f, 0.15f, 0.02f), C(0.95f, 0.36f, 0.2f), 0.85f, 1),
            ruin = Of(C(0.22f, 0.17f, 0.16f), C(0.28f, 0.25f, 0.25f), C(0.36f, 0.32f, 0.31f), C(0.2f, 0.18f, 0.19f), C(0.65f, 0.2f, 0.12f), C(0.22f, 0.04f, 0.05f), C(0.75f, 0.3f, 0.28f), 0.85f, 0.35f);

        public static Mood Mix(Mood a, Mood b, float k) => new Mood { Leaf = Color.Lerp(a.Leaf, b.Leaf, k), Grass = Color.Lerp(a.Grass, b.Grass, k), Sand = Color.Lerp(a.Sand, b.Sand, k), Rock = Color.Lerp(a.Rock, b.Rock, k),
            Shallow = Color.Lerp(a.Shallow, b.Shallow, k), Deep = Color.Lerp(a.Deep, b.Deep, k), Air = Color.Lerp(a.Air, b.Air, k), Tint = Mathf.Lerp(a.Tint, b.Tint, k), Fire = Mathf.Lerp(a.Fire, b.Fire, k) };
        static Color Turn(Color c, float hue, float full = 1) { Color.RGBToHSV(c, out var h, out var s, out var v); return Color.HSVToRGB(Mathf.Repeat(h + hue, 1), Mathf.Clamp01(s * full), v); }

        static Mood At(Dna d, int era)
        {
            if (era == Era.Dawn) return dawn; if (era == Era.Ruin) return ruin;
            var m = biomes[d.Biome]; float hue = d.Hue > 0.5f ? d.Hue - 1 : d.Hue; hue *= 0.35f + 0.65f * Mathf.Clamp01(d.Strange);
            m.Leaf = Turn(m.Leaf, hue); m.Grass = Turn(m.Grass, hue * 0.8f); m.Air = Turn(m.Air, hue * 0.5f); m.Tint = Mathf.Max(m.Tint, Mathf.Abs(hue) * 1.5f); if (m.Fire < 0.5f) { m.Shallow = Turn(m.Shallow, hue * 0.5f); m.Deep = Turn(m.Deep, hue * 0.5f); }
            if (d.Heat > 0) { m.Grass = Color.Lerp(m.Grass, C(0.85f, 0.68f, 0.36f), d.Heat * 0.35f); m.Air = Color.Lerp(m.Air, C(1, 0.78f, 0.55f), d.Heat * 0.4f); }
            else { m.Grass = Color.Lerp(m.Grass, C(0.92f, 0.96f, 1), -d.Heat * 0.5f); m.Leaf = Color.Lerp(m.Leaf, C(0.75f, 0.88f, 0.9f), -d.Heat * 0.35f); }
            switch (era)
            {
                case Era.Beasts: m.Leaf = Turn(Color.Lerp(m.Leaf, C(0.12f, 0.5f, 0.2f), 0.25f), 0, 1.2f); m.Grass = Turn(Color.Lerp(m.Grass, C(0.3f, 0.55f, 0.2f), 0.3f), 0, 1.15f); m.Air = Color.Lerp(m.Air, C(1, 0.9f, 0.62f), 0.35f); m.Tint = Mathf.Max(m.Tint, 0.35f); break;
                case Era.Stone: m.Air = Color.Lerp(m.Air, C(0.95f, 0.9f, 0.85f), 0.4f); m.Tint = Mathf.Max(m.Tint, 0.25f); break;
                case Era.City: m.Grass = Color.Lerp(m.Grass, C(0.6f, 0.61f, 0.6f), 0.35f); m.Air = Color.Lerp(m.Air, C(0.86f, 0.83f, 0.78f), 0.5f); m.Tint = Mathf.Max(m.Tint, 0.4f); break;
                case Era.Future: m.Grass = Color.Lerp(m.Grass, C(0.45f, 0.72f, 0.75f), 0.3f); m.Air = Color.Lerp(m.Air, C(0.6f, 0.78f, 1), 0.5f); m.Tint = Mathf.Max(m.Tint, 0.45f); break;
                case Era.After: m.Leaf = Color.Lerp(m.Leaf, C(0.16f, 0.36f, 0.16f), 0.4f); m.Grass = Color.Lerp(m.Grass, C(0.5f, 0.52f, 0.26f), 0.45f); m.Air = Color.Lerp(m.Air, C(1, 0.8f, 0.72f), 0.5f); m.Tint = Mathf.Max(m.Tint, 0.4f); break;
            }
            return m;
        }

        static readonly Mood autumn = Of(C(0.93f, 0.45f, 0.14f), C(0.62f, 0.66f, 0.27f), C(0.86f, 0.7f, 0.45f), grey, sea, deep, C(0.8f, 0.92f, 1), 0);
        /// <summary>The colours of a small painted planet: a biome of the endless game, or a look of the visitor's worlds.</summary>
        public static Mood Planet(int mode, int look) => mode == 0 ? biomes[Mathf.Clamp(look, 0, biomes.Length - 1)] : look == 0 ? autumn : Town(look);
        /// <summary>The colours around the visitor, when it is not autumn: winter, desert, and a purple night.</summary>
        public static Mood Town(int theme) => biomes[theme == 1 ? Dna.Ice : theme == 2 ? Dna.Desert : Dna.Mushroom];

        /// <summary>The mood at a moment: one age melts into the next, the last one into the first of the next round, and a destroyed world grows dark.</summary>
        public static Mood Of(Dna d, Snap s, int round) { var m = Of(d, s.T, round); return s.Ruin < 0.01f ? m : Mix(m, Mix(ruin, At(In(d, round), Era.After), 0.15f), s.Ruin); }
        static Mood Of(Dna d, float t, int round)
        {
            int era = Era.At(t); var here = In(d, round);
            float into = t - era * Era.Long, left = Era.Long - into; const float soft = 30; var m = At(here, era);
            if (into < soft) return Mix(m, era > 0 ? At(here, era - 1) : At(In(d, round - 1), Era.After), 0.5f - 0.5f * into / soft);
            if (left < soft) return Mix(m, era < Era.After ? At(here, era + 1) : dawn, 0.5f - 0.5f * left / soft);
            return m;
        }
        static readonly Dictionary<(Dna, int), Dna> rounds = new Dictionary<(Dna, int), Dna>();
        static Dna In(Dna d, int round) { if (round == 0) return d; if (rounds.TryGetValue((d, round), out var other)) return other; if (rounds.Count > 8) rounds.Clear(); return rounds[(d, round)] = d.In(round); }

        // How much of every colour family a material takes, and how bright.
        static readonly Dictionary<string, float> leaves = new Dictionary<string, float> { ["Leaf"] = 1, ["LeafB"] = 1.35f, ["LeafDark"] = 0.6f, ["Cactus"] = 1, ["Pine"] = 0.85f, ["PineB"] = 1.15f, ["PineDark"] = 0.55f, ["Leaves"] = 1, ["Ivy"] = 0.9f, ["Fern"] = 1, ["Needles"] = 0.85f, ["Blossom"] = 1.2f };
        static readonly Color leaf0 = C(0.3f, 0.58f, 0.2f), grass0 = C(0.5f, 0.7f, 0.28f), sand0 = C(0.93f, 0.83f, 0.64f);
        /// <summary>The realistic textures already have a colour, so only the difference from the first meadow is put on them.</summary>
        static Color Ratio(Color c, Color was, Color on) => new Color(on.r * Mathf.Lerp(1, c.r / was.r, 0.85f), on.g * Mathf.Lerp(1, c.g / was.g, 0.85f), on.b * Mathf.Lerp(1, c.b / was.b, 0.7f));

        /// <summary>The sand photo is yellow. Snow and other cold grounds need that yellow taken out.</summary>
        static Color OnSand(Color c) => Color.Lerp(c * 1.2f, new Color(c.r / 0.65f, c.g / 0.54f, c.b / 0.39f) * 0.85f, Mathf.InverseLerp(0.5f, 1, c.b / c.r));

        /// <summary>Paints all materials of a world.</summary>
        public void Dress(Dictionary<string, Material> named, Material land, Material water, Look.Soil soil)
        {
            bool real = Look.Realistic; void Set(Material m, Color c) { c.a = 1; m.SetColor("_BaseColor", c); }
            foreach (var (name, m) in named)
                if (leaves.TryGetValue(name, out float k)) Set(m, real ? Ratio(Leaf, leaf0, Look.Base(name)) : Leaf * k);
                else if (name == "Blade" || name == "Grass") Set(m, real ? Ratio(Grass, grass0, Look.Base(name)) : Color.Lerp(Grass, Leaf, 0.3f));
                else if (name == "Rock") Set(m, real ? Rock * 2.9f : Rock);
            if (real) Look.Lay(land, soil);
            Set(land, !real ? Grass : soil == Look.Soil.Sand ? OnSand(Grass) : soil == Look.Soil.Rock ? Grass * 2.6f : Ratio(Grass, grass0, C(1.15f, 1.75f, 0.8f))); land.SetColor("_SandColor", real ? Ratio(Sand, sand0, C(1.1f, 1.02f, 0.94f)) : Sand); land.SetColor("_RockColor", real ? Rock * 2.7f : Rock);
            if (water == null) return;
            water.SetColor("_Shallow", real && Fire < 0.3f ? Color.Lerp(Shallow, C(0.32f, 0.5f, 0.46f), 0.65f) : Shallow); water.SetColor("_Deep", real && Fire < 0.3f ? Color.Lerp(Deep, C(0.05f, 0.17f, 0.21f), 0.65f) : Deep); water.SetFloat("_Fire", Fire);
        }
    }
}
