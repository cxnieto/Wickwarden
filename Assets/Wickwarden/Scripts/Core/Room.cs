using System.Collections.Generic;

namespace Wick.Core
{
    /// Something standing in a place, as the rules see it: where it is and how much room it takes.
    public readonly struct Prop
    {
        public readonly string Model;
        public readonly float X, Z, Radius;
        public readonly bool Solid;
        public Prop(string model, float x, float z, float radius, bool solid) { Model = model; X = x; Z = z; Radius = radius; Solid = solid; }
    }

    public static class Room
    {
        public static readonly (float x, float z)[] Gates = { (0f, 39f), (39f, 0f), (0f, -39f), (-39f, 0f) };

        public static bool Free(List<Prop> l, float x, float z, float gap)
        {
            foreach (var p in l)
            {
                float dx = p.X - x, dz = p.Z - z, r = p.Radius + gap;
                if (dx * dx + dz * dz < r * r) return false;
            }
            return true;
        }

        /// A trap needs open ground inside the walls, away from the candle, the stall and other traps.
        public static bool CanBuild(List<Prop> props, List<Placed> traps, float x, float z)
        {
            if (x * x + z * z > 40f * 40f) return false;
            foreach (var t in traps) if ((t.x - x) * (t.x - x) + (t.z - z) * (t.z - z) < 2.4f * 2.4f) return false;
            return Free(props, x, z, 0.5f);
        }
    }
}
