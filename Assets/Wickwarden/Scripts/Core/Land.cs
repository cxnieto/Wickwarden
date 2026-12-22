using System;
using System.Collections.Generic;

namespace Wick.Core
{
    /// A place with a Great Candle in it: its ground, what stands on it, who lives there and who rules it.
    public sealed class Land
    {
        public string Key, Name, Text, Unlock, Boss, Quiet, Rises, Falls, Weak, Calls, Saved, Still, Flag, Omen, Warning;
        public string[] Court;
        public int Index;
        public Func<float, float, float> Ground;
        public Func<List<Prop>> Props;
        public float StallX = 7.5f, StallZ = -6f, BellX = -6.5f, BellZ = -7f, FlagTop = 9.1f;

        public static readonly Land[] All =
        {
            new Land
            {
                Index = 0, Key = "village", Name = "The Village", Text = "Walls, roofs and a bell tower. Everybody else has left.", Boss = "king",
                Ground = Village.Ground, Props = Village.Props, Quiet = "The village is quiet", Rises = "The Gloom King walks tonight", Falls = "The King is out",
                Weak = "The King is burning low", Calls = "The King calls his court", Court = new[] { "shambler", "leaper", "runner" }, Warning = "Tonight the King comes. Spend everything.",
                Saved = "The village stands", Still = "The village is still here", Flag = "The flag is up, and there are torches on the road."
            },
            new Land
            {
                Index = 1, Key = "wood", Name = "The Old Wood", Text = "A candle in a clearing, and nothing between the trunks but eyes.", Boss = "stag", Unlock = "Raise the flag over the village",
                Ground = Wood.Ground, Props = Wood.Props, Quiet = "The wood is holding its breath", Rises = "The Antlered One is awake", Falls = "The Antlered One is down", FlagTop = 8.65f,
                Weak = "His candles are going out", Calls = "The wood answers him", Court = new[] { "briar", "moth", "runner" }, Warning = "Tonight the Antlered One comes. Spend everything.",
                Saved = "The wood is quiet", Still = "Birds, for the first time in a year", Flag = "The camp saw the flag over the trees."
            }
        };

        public static Land Of(int i) => All[Math.Min(All.Length - 1, Math.Max(0, i))];
        public bool Has(Foe f) => f.Land < 0 || f.Land == Index;
        public bool Open(Book b) => Index == 0 || b.wins > 0;
    }

    /// The second map: a clearing in an old forest, with a woodcutters' camp around the candle.
    public static class Wood
    {
        public static float Ground(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 17f) / 24f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.5f) / 5f));
            float hills = 1.1f + (float)(Math.Sin(x * 0.17 + 0.4) * Math.Cos(z * 0.15 + 1.1) * 1.25 + Math.Sin((x - z) * 0.23) * 0.5);
            float rim = Math.Max(0f, r - 45f);
            return t * (0.55f + (hills - 0.55f) * road) + Math.Min(5f, rim * rim * 0.12f) + (float)(Math.Sin(x * 0.9) * Math.Sin(z * 0.8)) * 0.06f;
        }

        static float Facing(float x, float z) => (float)(Math.Atan2(-x, -z) * 180.0 / Math.PI);

        static void Around(List<Prop> l, string model, float angle, float far, float turn = 0f, float scale = 1f)
        {
            double a = angle * Math.PI / 180.0;
            float x = (float)Math.Sin(a) * far, z = (float)Math.Cos(a) * far;
            l.Add(new Prop(model, x, z, Facing(x, z) + turn, scale));
        }

        public static List<Prop> Props()
        {
            var l = new List<Prop>();
            var d = new Dice(411);
            l.Add(new Prop("candle", 0f, 0f, 0f));
            l.Add(new Prop("w_wagon", 7.5f, -6f, Facing(7.5f, -6f)));
            l.Add(new Prop("w_bell", -6.5f, -7f, 30f));
            Around(l, "w_watch", 315f, 14.5f);
            Around(l, "w_cabin", 58f, 17f, 6f);
            Around(l, "w_cabin", 236f, 18f, -8f);
            Around(l, "w_tent", 26f, 14f, 10f);
            Around(l, "w_tent", 110f, 13.5f, -12f);
            Around(l, "w_tent", 152f, 15.5f, 14f);
            foreach (float a in new[] { 34f, 128f, 206f, 290f }) Around(l, "w_oak", a, 25.5f, a * 7f);
            for (int i = 0; i < 4; i++) l.Add(new Prop("w_arch", Village.Gates[i].x / 39f * 27f, Village.Gates[i].z / 39f * 27f, i % 2 == 0 ? 0f : 90f));
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3.0;
                l.Add(new Prop("w_stone", 25.5f + (float)Math.Sin(a) * 4.4f, 24.5f + (float)Math.Cos(a) * 4.4f, (float)(a * 180.0 / Math.PI) + 180f, d.Range(0.85f, 1.2f)));
            }
            foreach (float a in new[] { 14f, 76f, 104f, 166f, 194f, 256f, 284f, 346f }) Around(l, "lamp", a, 11.5f);
            Village.Scatter(l, d, 9, 9f, 24f, 1.4f, "barrel", "crate", "w_stump", "w_stump", "w_log");
            Village.Scatter(l, d, 9, 18f, 42f, 2.2f, "w_log");
            Village.Scatter(l, d, 22, 13f, 43f, 1.2f, "w_mush", "w_mush", "w_stump", "rock");
            Village.Scatter(l, d, 118, 19f, 46f, 1.35f, "w_pine", "w_pine", "w_pine", "tree_a");
            for (int i = 0, tries = 0; i < 130 && tries < 900; tries++)
            {
                double a = d.Value * Math.PI * 2.0;
                float r = d.Range(11f, 45f), x = (float)Math.Sin(a) * r, z = (float)Math.Cos(a) * r;
                if (Math.Min(Math.Abs(x), Math.Abs(z)) < 2.6f || !Village.Free(l, x, z, 0.1f)) continue;
                l.Add(new Prop("w_fern", x, z, d.Range(0f, 360f), d.Range(0.8f, 1.5f), false));
                i++;
            }
            for (int i = 0; i < 120; i++)
            {
                double a = i * Math.PI * 2.0 / 120.0;
                float r = 47.5f + i % 3 * 1.9f + d.Range(-0.5f, 0.5f);
                l.Add(new Prop("w_pine", (float)Math.Sin(a) * r, (float)Math.Cos(a) * r, d.Range(0f, 360f), d.Range(1f, 1.5f), false));
            }
            return l;
        }
    }
}
