using System;

namespace Wick.Core
{
    /// A place with a Great Candle in it: what it says, who lives there and who rules it. How it looks is in its scene.
    [Serializable]
    public sealed class Land
    {
        public string Key, Scene, Name, Text, Unlock, Boss, Quiet, Rises, Falls, Weak, Calls, Saved, Still, Flag, Warning;
        public string[] Court;
        /// Songs carry this at the end; the village has the first ones.
        public string Tune = "";
        public bool Roof;

        public int Index { get; private set; }
        public static Land[] All { get; private set; }

        public static void Use(Land[] all)
        {
            All = all;
            for (int i = 0; i < all.Length; i++) all[i].Index = i;
        }

        public static Land Of(int i) => All[Math.Min(All.Length - 1, Math.Max(0, i))];
        /// Everyone finds their way to the last one.
        public bool Has(Foe f) => f.Land < 0 || f.Land == Index || Index == All.Length - 1 && !f.Boss;
        public bool Open(Book b) => Index == 0 || b.Won(Index - 1) > 0;
        public float Ground(float x, float z) => Soil.At(Index, x, z);
    }

    /// The shape of the ground in each place. The horde, the traps and the meshes all read it from here.
    public static class Soil
    {
        public static float At(int land, float x, float z) => land switch { 1 => Wood(x, z), 2 => Mine(x, z), 3 => Hill(x, z), 4 => Nave(x, z), _ => Village(x, z) };

        static float Village(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 29f) / 18f));
            t = t * t * (3f - 2f * t);
            float hills = 1.5f + (float)(Math.Sin(x * 0.13 + 1.2) * Math.Cos(z * 0.11) * 1.5 + Math.Sin((x + z) * 0.21) * 0.45);
            float rim = Math.Max(0f, r - 45f);
            return t * hills + Math.Min(5f, rim * rim * 0.12f) + (float)(Math.Sin(x * 0.7) * Math.Sin(z * 0.63)) * 0.05f;
        }

        static float Wood(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 17f) / 24f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.5f) / 5f));
            float hills = 1.1f + (float)(Math.Sin(x * 0.17 + 0.4) * Math.Cos(z * 0.15 + 1.1) * 1.25 + Math.Sin((x - z) * 0.23) * 0.5);
            float rim = Math.Max(0f, r - 45f);
            return t * (0.55f + (hills - 0.55f) * road) + Math.Min(5f, rim * rim * 0.12f) + (float)(Math.Sin(x * 0.9) * Math.Sin(z * 0.8)) * 0.06f;
        }

        static float Mine(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 16f) / 20f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.6f) / 6f));
            float heaps = 1.3f + (float)(Math.Sin(x * 0.21 + 2.1) * Math.Cos(z * 0.19 - 0.6) * 1.2 + Math.Sin((x + z) * 0.27) * 0.55);
            float rim = Math.Max(0f, r - 44.5f);
            return t * heaps * road + Math.Min(16f, rim * rim * 0.42f) + (float)(Math.Sin(x * 1.1) * Math.Sin(z * 0.9)) * 0.07f;
        }

        static float Hill(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 12f) / 34f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.4f) / 6f)), waves = (float)(Math.Sin(x * 0.19 + 0.9) * Math.Sin(z * 0.16 + 2.0) * 0.8);
            float rim = Math.Max(0f, r - 45f);
            return -3.4f * t + waves * t * road + Math.Min(4f, rim * rim * 0.1f) + (float)(Math.Sin(x * 0.8) * Math.Sin(z * 0.75)) * 0.05f;
        }

        static float Nave(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 31.5f) / 12f)), rim = Math.Max(0f, r - 45f);
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.5f) / 6f));
            return t * (-1.1f + road * (0.9f + (float)(Math.Sin(x * 0.2) * Math.Cos(z * 0.17)) * 0.9f)) + Math.Min(5f, rim * rim * 0.12f);
        }

        public static float Roof(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 24f) / 25f)), hole = Math.Max(0f, 7.5f - r);
            float rough = (float)(Math.Sin(x * 0.33 + 0.7) * Math.Cos(z * 0.29) * 1.5 + Math.Sin((x - z) * 0.61) * 0.7 + Math.Sin(x * 1.3) * Math.Cos(z * 1.15) * 0.45);
            return 16f + rough - 12.5f * t * t + Math.Min(34f, hole * hole * 1.9f);
        }
    }
}
