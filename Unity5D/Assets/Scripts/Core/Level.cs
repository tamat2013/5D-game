using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game5D
{
    public enum Kind { Solid, Wall4, Decor }     // Solid can be crossed through W; Wall4 is solid in W too; Decor is only drawn.

    /// <summary>What a world object may depend on.</summary>
    public struct WorldState
    {
        public float T;
        public HashSet<string> Flags;
    }

    public class BoxDef
    {
        public Kind Kind; public Vector3 P, S; public string Skin;      // Skin null: a collider that is not drawn
        public Func<float, Vector3> Move;     // offset at world time t
        public Func<WorldState, bool> When;   // does it exist in this state?
        public int Eras = Era.All;            // the ages in which it exists, one bit for each
        public Lot Lot; public Func<Snap, Vector3> Live;      // what it rises and sinks with; its offset in this state of the land (endless game)
        public bool Static => Move == null && When == null && Lot == null && Live == null;
    }
    /// <summary>Things that rise from the earth and sink into it together: how much of them there is depends on the state of the land.</summary>
    public class Lot { public Func<Snap, float> Much; public float Deep = 4, Now = 1; public Vector3 Drop => Vector3.down * ((1 - Now) * Deep); }
    public enum PropKind { Tree, House, Rock, Bush, Model }
    public class PropDef { public PropKind Kind; public string Model, Skin; public int Eras = Era.All; public Vector3 P; public float Turn, Size = 1; public int Variant; public Lot Lot; }
    public class ItemDef { public string Id; public Vector3 P; }                              // a thing the visitor can carry
    public class SlotDef { public string Item; public Vector3 P; public bool Mirrored; }      // its place, which may want the mirror image
    /// <summary>An animal or a person on an endless round. It moves with the time of the world.</summary>
    public class BeastDef
    {
        public string Model; public Vector2 C; public float R, Speed, Phase, Size, Fly; public int Eras; public Lot Lot; public bool Talks;
        public Vector2 At(float t) { float a = Phase + t * Speed; return C + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.25f * Mathf.Sin(2 * a)) * R; }
    }
    public class ShardDef
    {
        public Vector3 P; public Func<float, Vector3> Move; public string Hint, Place = "", How = ""; public Riddle Riddle;      // Hint is shown near it until it is taken; Place and How are for the chronicle: where it was, and how it was taken
        public Vector3 HintAt; public float HintR = 14; public int Eras = Era.All; public bool Between;      // Between: solid only on the way from one world to another
        public Vector3 At(float t) => Move == null ? P : P + Move(t);
    }

    /// <summary>The land: a one metre height grid, read on the same triangles as the drawn mesh.</summary>
    public class Ground
    {
        public const int Half = 112, N = 2 * Half + 1;
        public readonly Func<float, float, float> Shape;
        readonly float[] h = new float[N * N];
        public Ground(Func<float, float, float> shape)
        {
            Shape = shape;
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) h[i * N + j] = shape(i - Half, j - Half);
        }
        public float this[int x, int z] => h[(x + Half) * N + z + Half];

        void Cell(float x, float z, out float h00, out float gx, out float gz, out float fx, out float fz)
        {
            x = Mathf.Clamp(x + Half, 0, N - 1.001f); z = Mathf.Clamp(z + Half, 0, N - 1.001f);
            int i = (int)x, j = (int)z, k = i * N + j; fx = x - i; fz = z - j; h00 = h[k];
            if (fx <= fz) { gz = h[k + 1] - h00; gx = h[k + N + 1] - h[k + 1]; }
            else { gx = h[k + N] - h00; gz = h[k + N + 1] - h[k + N]; }
        }
        public float At(float x, float z) { Cell(x, z, out var h0, out var gx, out var gz, out var fx, out var fz); return h0 + gx * fx + gz * fz; }
        public Vector2 Slope(float x, float z) { Cell(x, z, out _, out var gx, out var gz, out _, out _); return new Vector2(gx, gz); }
        public Vector3 On(float x, float z, float up = 0) => new Vector3(x, At(x, z) + up, z);
    }

    public class Level
    {
        public const float Day = 80;       // one day of the world, in seconds of world time
        public string Name; public int Theme;      // Theme: the look of a world of the visitor
        /// <summary>Special mode: a geometric 4D visitor (x, y, z, w) in the 3D world. The regular game has a normal 3D hero.</summary>
        public bool FourD;
        public Vector3 Spawn, Portal; public float SpawnYaw, Radius = 90, StartHour = 8;
        public BoxDef[] Boxes; public PropDef[] Props; public ShardDef[] Shards;
        // The endless game only.
        public Dna Dna; public BeastDef[] Beasts = Array.Empty<BeastDef>(); public BossDef Boss; public Lot[] Lots = Array.Empty<Lot>(); public List<BoxDef> Extra = new List<BoxDef>(); public Vector2 Pillar, Mother; public Func<float, float, bool> Pass;
        // The special mode only.
        public ItemDef[] Items = Array.Empty<ItemDef>(); public SlotDef[] Slots = Array.Empty<SlotDef>(); public Vector3[] Buttons = Array.Empty<Vector3>(); public Vector3? Plate;
        public (Vector3 P, string Flag)[] Cages = Array.Empty<(Vector3, string)>();      // violet boxes that open when the flag is set
        public Ground Ground;
        public Func<float, float> Water = t => -50;            // height of all water at world time t
        public float HighWater = -50;
        public Func<float, float, float> Path = (x, z) => 0;   // 0 = grass, 1 = trodden earth
        public float Hour(float t) => FourD ? StartHour + 1.2f * Mathf.Sin(t / 90) : Mathf.Repeat(StartHour + t * 24 / Day, 24);
    }
}
