using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game5D
{
    public enum Kind { Floor, Wall, Wall4, Laser }     // Wall can be crossed through W; Wall4 is solid in W too.
    public enum TimeLaw { Flow, Axis, Relativity }
    [Flags] public enum Ability { None = 0, Rotate = 1, Phase = 2, Shift = 4, Rewind = 8, Reach = 16,
        Timelines = Shift | Rewind, All = 31 }

    /// <summary>What a world object may depend on: world time, choices and pressed plates.</summary>
    public struct WorldState
    {
        public float T;
        public Func<string, int> Choice;      // -1 while not decided in this timeline
        public Func<string, bool> Plate;
    }

    public class BoxDef
    {
        public Kind Kind; public Vector3 P, S; public bool Door;
        public Func<float, Vector3> Move;     // offset at world time t
        public Func<WorldState, bool> When;   // does it exist in this state?
    }
    public class NodeDef { public string Id, Label; public Vector3 P; public string[] Options; }
    public class PlateDef { public string Id; public Vector3 P; }

    public class Level
    {
        public string Name, Dim, Hint;
        /// <summary>Special mode: a geometric 4D hero (x, y, z, w) in the 3D world. The regular game has a normal 3D hero.</summary>
        public bool FourD => (Abilities & (Ability.Rotate | Ability.Phase | Ability.Reach)) != 0;
        public TimeLaw Law; public Ability Abilities; public bool Sandbox;
        public Vector3 Spawn, Portal;
        public BoxDef[] Boxes;
        public Vector3[] Shards = Array.Empty<Vector3>();
        public NodeDef[] Nodes = Array.Empty<NodeDef>();
        public PlateDef[] Plates = Array.Empty<PlateDef>();
        public Func<WorldState, float> Gravity;

        /// <summary>Water reaches this far from every bridge and moving platform. The rest of the world is meadow.</summary>
        public const float Shore = 4;
        Rect[] course, water;
        void Survey()
        {
            Rect Of(BoxDef b, Vector3 o) => new Rect(b.P.x + o.x - b.S.x / 2, b.P.z + o.z - b.S.z / 2, b.S.x, b.S.z);
            var c = new List<Rect>(); var w = new List<Rect>();
            foreach (var b in Boxes)
            {
                if (b.Kind != Kind.Floor) continue;
                if (b.Move == null && b.When == null) { c.Add(Of(b, Vector3.zero)); continue; }
                var r = Of(b, Vector3.zero);
                if (b.Move != null) { r = Of(b, b.Move(0)); for (float t = 0; t < 30; t += 0.25f) { var q = Of(b, b.Move(t)); r = Rect.MinMaxRect(Mathf.Min(r.xMin, q.xMin), Mathf.Min(r.yMin, q.yMin), Mathf.Max(r.xMax, q.xMax), Mathf.Max(r.yMax, q.yMax)); } }
                w.Add(r);
            }
            water = w.Where(r => !c.Any(f => f.xMin <= r.xMin && f.xMax >= r.xMax && f.yMin <= r.yMin && f.yMax >= r.yMax)).ToArray();
            course = c.ToArray();
        }
        static float Distance(Rect[] rects, float x, float z)
        {
            float best = 1000;
            foreach (var r in rects) best = Mathf.Min(best, new Vector2(Mathf.Max(0, r.xMin - x, x - r.xMax), Mathf.Max(0, r.yMin - z, z - r.yMax)).magnitude);
            return best;
        }
        public float ToWater(float x, float z) { if (course == null) Survey(); return Distance(water, x, z); }
        public float ToCourse(float x, float z) { if (course == null) Survey(); return Distance(course, x, z); }
        /// <summary>Meadow behind the hedge: part of the same world, but the hero stays on the course.</summary>
        public bool IsLand(float x, float z) => ToCourse(x, z) > 0 && ToWater(x, z) >= Shore;
    }
}
