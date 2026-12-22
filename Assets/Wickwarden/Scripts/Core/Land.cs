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
        /// Songs carry this at the end; the village has the first ones.
        public string Tune = "";
        public bool Roof;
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
                Index = 1, Key = "wood", Tune = "_wood", Name = "The Old Wood", Text = "A candle in a clearing, and nothing between the trunks but eyes.", Boss = "stag", Unlock = "Raise the flag over the village",
                Ground = Wood.Ground, Props = Wood.Props, Quiet = "The wood is holding its breath", Rises = "The Antlered One is awake", Falls = "The Antlered One is down", FlagTop = 8.65f,
                Weak = "His candles are going out", Calls = "The wood answers him", Court = new[] { "briar", "moth", "runner" }, Warning = "Tonight the Antlered One comes. Spend everything.",
                Saved = "The wood is quiet", Still = "Birds, for the first time in a year", Flag = "The camp saw the flag over the trees."
            },
            new Land
            {
                Index = 2, Key = "mine", Tune = "_mine", Name = "The Deep Mine", Text = "The third candle burns at the bottom, where nobody clocked out.", Boss = "foreman", Unlock = "Finish the Old Wood", Roof = true,
                Ground = Mine.Ground, Props = Mine.Props, Quiet = "Water, dripping somewhere", Rises = "The Foreman calls the shift", Falls = "The shift is over", FlagTop = 8.65f,
                Weak = "The Foreman is cracking", Calls = "The Foreman wants more hands", Court = new[] { "miner", "mole", "runner" }, Warning = "Tonight the Foreman comes. Spend everything.",
                Saved = "The mine is closed", Still = "Someone turned the lamps off, and nothing happened", Flag = "The flag is on the lift, and the lift is going up."
            },
            new Land
            {
                Index = 3, Key = "grave", Tune = "_grave", Name = "The Hill of Names", Text = "A candle among the graves. Some of them are open from the inside.", Boss = "sexton", Unlock = "Finish the Deep Mine",
                Ground = Hill.Ground, Props = Hill.Props, Quiet = "The hill is asleep", Rises = "The Sexton is digging", Falls = "The Sexton lies down", FlagTop = 8.6f,
                Weak = "The Sexton has run out of graves", Calls = "The Sexton wakes the hill", Court = new[] { "sleeper", "leaper", "runner" }, Warning = "Tonight the Sexton comes. Spend everything.",
                Saved = "The hill can rest", Still = "Every name is where it should be", Flag = "The flag is on the chapel. Someone left flowers."
            },
            new Land
            {
                Index = 4, Key = "nave", Tune = "_nave", Name = "The Last Cathedral", Text = "The first candle ever lit, and the one who put it out.", Boss = "keeper", Unlock = "Finish the Hill of Names",
                Ground = Nave.Ground, Props = Nave.Props, Quiet = "The organ is out of breath", Rises = "The First Keeper is at the door", Falls = "The First Keeper lets go", FlagTop = 8.62f,
                Weak = "He remembers the snow", Calls = "They all come when he asks", Court = new[] { "sleeper", "acolyte", "briar" }, Warning = "Tonight the First Keeper comes. Spend everything.",
                Saved = "Five candles", Still = "It is only morning, and that is enough", Flag = "From the roof you can see all five of them burning."
            }
        };

        public static Land Of(int i) => All[Math.Min(All.Length - 1, Math.Max(0, i))];
        /// Everyone finds their way to the last one.
        public bool Has(Foe f) => f.Land < 0 || f.Land == Index || Index == All.Length - 1 && !f.Boss;
        public bool Open(Book b) => Index == 0 || b.Won(Index - 1) > 0;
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

        public static float Facing(float x, float z) => (float)(Math.Atan2(-x, -z) * 180.0 / Math.PI);

        public static void Around(List<Prop> l, string model, float angle, float far, float turn = 0f, float scale = 1f)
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

    /// The third map: a cavern with a hole in its roof, and everything the miners left where they were standing.
    public static class Mine
    {
        public static float Ground(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 16f) / 20f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.6f) / 6f));
            float heaps = 1.3f + (float)(Math.Sin(x * 0.21 + 2.1) * Math.Cos(z * 0.19 - 0.6) * 1.2 + Math.Sin((x + z) * 0.27) * 0.55);
            float rim = Math.Max(0f, r - 44.5f);
            return t * heaps * road + Math.Min(16f, rim * rim * 0.42f) + (float)(Math.Sin(x * 1.1) * Math.Sin(z * 0.9)) * 0.07f;
        }

        /// The roof comes down to meet the walls, and opens over the candle.
        public static float Roof(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 24f) / 25f)), hole = Math.Max(0f, 7.5f - r);
            float rough = (float)(Math.Sin(x * 0.33 + 0.7) * Math.Cos(z * 0.29) * 1.5 + Math.Sin((x - z) * 0.61) * 0.7 + Math.Sin(x * 1.3) * Math.Cos(z * 1.15) * 0.45);
            return 16f + rough - 12.5f * t * t + Math.Min(34f, hole * hole * 1.9f);
        }

        public static List<Prop> Props()
        {
            var l = new List<Prop>();
            var d = new Dice(733);
            l.Add(new Prop("candle", 0f, 0f, 0f));
            l.Add(new Prop("m_stall", 7.5f, -6f, Wood.Facing(7.5f, -6f)));
            l.Add(new Prop("m_bell", -6.5f, -7f, 24f));
            Wood.Around(l, "m_lift", 315f, 14.5f);
            Wood.Around(l, "m_shed", 62f, 17.5f, 5f);
            Wood.Around(l, "m_shed", 120f, 18f, -7f);
            Wood.Around(l, "m_shed", 234f, 18.5f, 9f);
            Wood.Around(l, "m_engine", 28f, 15f, 70f);
            Wood.Around(l, "m_engine", 205f, 16.5f, -60f);
            for (int i = 0; i < 4; i++) l.Add(new Prop("m_gate", Village.Gates[i].x / 39f * 28f, Village.Gates[i].z / 39f * 28f, i % 2 == 0 ? 0f : 90f));
            // two lines of rail cross the cavern and stop short of the candle
            for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 })
            {
                l.Add(new Prop("m_track", 0f, s * (7.2f + i * 4f), 0f, 1f, false));
                l.Add(new Prop("m_track", s * (7.2f + i * 4f), 0f, 90f, 1f, false));
            }
            Wood.Around(l, "m_cart", 12f, 21f, 80f);
            Wood.Around(l, "m_cart", 101f, 22.5f, 4f);
            Wood.Around(l, "m_cart", 257f, 20.5f, 95f);
            foreach (float a in new[] { 14f, 76f, 104f, 166f, 194f, 256f, 284f, 346f }) Wood.Around(l, "lamp", a, 11.5f);
            for (int i = 0; i < 5; i++) Wood.Around(l, "m_crystal", 38f + i * 2.5f + (i % 2) * 4f, 27f + i * 3.4f, i * 60f, 1.2f + 0.15f * i);
            Village.Scatter(l, d, 13, 9f, 25f, 1.4f, "barrel", "crate", "m_ore", "crate", "m_cart");
            Village.Scatter(l, d, 24, 17f, 43f, 1.4f, "m_crystal");
            Village.Scatter(l, d, 30, 19f, 44f, 1.7f, "m_rock", "m_rock", "m_ore");
            Village.Scatter(l, d, 46, 21f, 44f, 1.3f, "m_spire");
            for (int i = 0; i < 80; i++)
            {
                double a = i * Math.PI * 2.0 / 80.0;
                float r = 45.5f + i % 3 * 1.4f + d.Range(-0.5f, 0.5f);
                l.Add(new Prop(i % 3 == 0 ? "m_spire" : "m_rock", (float)Math.Sin(a) * r, (float)Math.Cos(a) * r, d.Range(0f, 360f), d.Range(1.2f, 2.1f), false));
            }
            return l;
        }
    }

    /// The fourth map: a graveyard on a hill, with paths between the rows and a chapel nobody finished repairing.
    public static class Hill
    {
        public static float Ground(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 12f) / 34f));
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.4f) / 6f)), waves = (float)(Math.Sin(x * 0.19 + 0.9) * Math.Sin(z * 0.16 + 2.0) * 0.8);
            float rim = Math.Max(0f, r - 45f);
            return -3.4f * t + waves * t * road + Math.Min(4f, rim * rim * 0.1f) + (float)(Math.Sin(x * 0.8) * Math.Sin(z * 0.75)) * 0.05f;
        }

        public static List<Prop> Props()
        {
            var l = new List<Prop>();
            var d = new Dice(1291);
            l.Add(new Prop("candle", 0f, 0f, 0f));
            l.Add(new Prop("g_hearse", 7.5f, -6f, Wood.Facing(7.5f, -6f)));
            l.Add(new Prop("g_bell", -6.5f, -7f, 32f));
            Wood.Around(l, "g_chapel", 315f, 15f);
            Wood.Around(l, "g_crypt", 60f, 18f, 3f);
            Wood.Around(l, "g_crypt", 122f, 19f, -4f);
            Wood.Around(l, "g_crypt", 238f, 18.5f, 6f);
            foreach (float a in new[] { 27f, 153f, 207f, 333f }) Wood.Around(l, "g_angel", a, a == 333f ? 22f : 13.5f);
            foreach (float a in new[] { 40f, 140f, 220f, 296f }) Wood.Around(l, "g_yew", a, 27f, a * 5f);
            for (int i = 0; i < 4; i++) l.Add(new Prop("g_gate", Village.Gates[i].x / 39f * 33f, Village.Gates[i].z / 39f * 33f, i % 2 == 0 ? 0f : 90f));
            const int n = 66;
            for (int i = 0; i < n; i++)
            {
                double a = (i + 0.5) * Math.PI * 2.0 / n;
                float x = (float)Math.Sin(a) * 33f, z = (float)Math.Cos(a) * 33f;
                if (Math.Min(Math.Abs(x), Math.Abs(z)) < 4.6f || i % 11 == 4) continue;
                l.Add(new Prop("g_fence", x, z, (float)(a * 180.0 / Math.PI)));
            }
            foreach (float a in new[] { 14f, 76f, 104f, 166f, 194f, 256f, 284f, 346f }) Wood.Around(l, "lamp", a, 11.5f);
            // rows, all looking the same way, with room to run between them
            for (int i = -9; i <= 9; i++)
                for (int j = -7; j <= 7; j++)
                {
                    float x = i * 3.1f + d.Range(-0.25f, 0.25f), z = j * 4.1f + 1.6f + d.Range(-0.3f, 0.3f), r = (float)Math.Sqrt(x * x + z * z);
                    if (r < 15f || r > 31f || Math.Min(Math.Abs(x), Math.Abs(z)) < 3.2f || d.Chance(0.16f) || !Village.Free(l, x, z, 1.1f)) continue;
                    l.Add(new Prop(d.Chance(0.16f) ? "g_slab" : d.Chance(0.3f) ? "g_cross" : d.Chance(0.55f) ? "grave_a" : "grave_b", x, z, d.Range(-7f, 7f), d.Range(0.9f, 1.15f)));
                }
            Village.Scatter(l, d, 10, 9f, 22f, 1.2f, "barrel", "crate", "g_cross");
            Village.Scatter(l, d, 26, 12f, 43f, 0.8f, "g_light");
            Village.Scatter(l, d, 34, 35.5f, 45f, 1.6f, "tree_a", "tree_b", "rock", "tree_a");
            for (int i = 0; i < 110; i++)
            {
                double a = i * Math.PI * 2.0 / 110.0;
                float r = 47.5f + i % 3 * 1.9f + d.Range(-0.5f, 0.5f);
                l.Add(new Prop(i % 4 == 0 ? "tree_a" : "tree_b", (float)Math.Sin(a) * r, (float)Math.Cos(a) * r, d.Range(0f, 360f), d.Range(1.1f, 1.7f), false));
            }
            return l;
        }
    }

    /// The last map: a round cathedral without a roof. Two rings of columns, four doors, and the candle where the altar was.
    public static class Nave
    {
        public static float Ground(float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z), t = Math.Min(1f, Math.Max(0f, (r - 31.5f) / 12f)), rim = Math.Max(0f, r - 45f);
            t = t * t * (3f - 2f * t);
            float road = Math.Min(1f, Math.Max(0f, (Math.Min(Math.Abs(x), Math.Abs(z)) - 2.5f) / 6f));
            return t * (-1.1f + road * (0.9f + (float)(Math.Sin(x * 0.2) * Math.Cos(z * 0.17)) * 0.9f)) + Math.Min(5f, rim * rim * 0.12f);
        }

        public static List<Prop> Props()
        {
            var l = new List<Prop>();
            var d = new Dice(1777);
            l.Add(new Prop("candle", 0f, 0f, 0f));
            l.Add(new Prop("c_stall", 7.5f, -6f, Wood.Facing(7.5f, -6f)));
            l.Add(new Prop("c_bell", -6.8f, -7.2f, 40f));
            Wood.Around(l, "c_organ", 315f, 18.5f);
            for (int i = 0; i < 4; i++) l.Add(new Prop("c_gate", Village.Gates[i].x / 39f * 30.5f, Village.Gates[i].z / 39f * 30.5f, i % 2 == 0 ? 0f : 90f));
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f;
                if (i % 6 == 0) continue;
                Wood.Around(l, "c_wall", a, 30.5f);
            }
            for (int i = 0; i < 12; i++) { float a = 15f + i * 30f; if (Math.Abs(a - 315f) > 8f) Wood.Around(l, i % 5 == 3 ? "c_stub" : "c_col", a, 13.2f); }
            for (int i = 0; i < 16; i++) { float a = 11.25f + i * 22.5f; if (Math.Abs(a - 315f) > 14f) Wood.Around(l, i % 7 == 2 ? "c_stub" : "c_col", a, 22.5f); }
            foreach (float a in new[] { 45f, 135f, 225f }) Wood.Around(l, "c_saint", a, 26.5f);
            foreach (float a in new[] { 30f, 60f, 106f, 152f, 204f, 248f, 294f, 335f }) Wood.Around(l, "lamp", a, 10.2f);
            foreach (float a in new[] { 26f, 64f, 116f, 154f, 206f, 244f }) for (int k = 0; k < 3; k++) if (a != 206f || k > 0) Wood.Around(l, "c_pew", a, 16f + k * 1.7f, 180f);
            Village.Scatter(l, d, 9, 9f, 27f, 1.3f, "crate", "barrel", "c_rubble");
            Village.Scatter(l, d, 14, 15f, 28.5f, 1.1f, "c_lights");
            Village.Scatter(l, d, 9, 14f, 28f, 1.6f, "c_rubble");
            Village.Scatter(l, d, 40, 34.5f, 45.5f, 1.6f, "c_rubble", "tree_a", "rock", "c_stub", "tree_a");
            for (int i = 0; i < 110; i++)
            {
                double a = i * Math.PI * 2.0 / 110.0;
                float r = 47.5f + i % 3 * 1.9f + d.Range(-0.5f, 0.5f);
                l.Add(new Prop(i % 5 == 0 ? "tree_a" : "tree_b", (float)Math.Sin(a) * r, (float)Math.Cos(a) * r, d.Range(0f, 360f), d.Range(1.1f, 1.8f), false));
            }
            return l;
        }
    }
}
