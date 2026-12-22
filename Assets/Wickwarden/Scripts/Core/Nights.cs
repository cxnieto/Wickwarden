using System;
using System.Collections.Generic;

namespace Wick.Core
{
    public readonly struct Spawn
    {
        public readonly float At;
        public readonly int Foe, Gate;
        public readonly bool Elite;
        public Spawn(float at, int foe, int gate, bool elite) { At = at; Foe = foe; Gate = gate; Elite = elite; }
    }

    /// Who comes, when and from which side. Night six belongs to the king; after it the horde never ends.
    public static class Nights
    {
        public const int Final = 6, Gates = 4;

        public static int Count(int night) => night <= 5 ? new[] { 0, 28, 46, 70, 98, 130 }[Math.Max(0, night)] : night == Final ? 64 : 130 + (night - Final) * 24;
        public static int Alive(int night) => Math.Min(130, 18 + night * 14);
        public static float Length(int night) => Math.Min(210f, 75f + night * 19f);
        public static float HealthScale(int night) => night <= 6 ? 1f + (night - 1) * 0.2f : 2f * (float)Math.Pow(1.17, night - 6);
        public static float DamageScale(int night) => 1f + (night - 1) * 0.09f;
        public static float SpeedScale(int night) => Math.Min(1.35f, 1f + (night - 1) * 0.03f);
        public static bool HasBoss(int night) => night >= Final && night % Final == 0;

        public static List<Spawn> Plan(int night, uint seed, Land land = null)
        {
            land = land ?? Land.All[0];
            var dice = new Dice(seed * 7919u + (uint)night * 104729u);
            var list = new List<Spawn>();
            int total = Count(night), waves = Math.Min(5, 2 + night / 2);
            float length = Length(night);
            for (int w = 0; w < waves; w++)
            {
                int n = total / waves + (w < total % waves ? 1 : 0);
                float start = 2f + length * w / waves, span = length / waves * 0.72f;
                int gate = dice.Range(Gates), other = (gate + 1 + dice.Range(Gates - 1)) % Gates;
                for (int i = 0; i < n; i++)
                {
                    int foe = Pick(night, dice, land);
                    bool elite = night >= 2 && dice.Chance(0.02f + 0.006f * night);
                    float at = start + span * (float)Math.Pow((i + dice.Value) / n, 0.8);
                    list.Add(new Spawn(at, foe, dice.Chance(0.62f) ? gate : dice.Chance(0.6f) ? other : dice.Range(Gates), elite));
                }
            }
            if (HasBoss(night)) list.Add(new Spawn(6f, Content.FoeIndex(land.Boss), dice.Range(Gates), false));
            list.Sort((a, b) => a.At.CompareTo(b.At));
            return list;
        }

        static int Pick(int night, Dice dice, Land land)
        {
            float sum = 0f;
            foreach (var f in Content.Foes) if (!f.Boss && land.Has(f) && f.From <= night) sum += Weight(f, night);
            float r = dice.Value * sum;
            for (int i = 0; i < Content.Foes.Length; i++)
            {
                var f = Content.Foes[i];
                if (f.Boss || !land.Has(f) || f.From > night) continue;
                r -= Weight(f, night);
                if (r <= 0f) return i;
            }
            return 0;
        }

        static float Weight(Foe f, int night) => f.Weight * (f.From <= 1 ? 1f : Math.Min(1.8f, 0.6f + 0.25f * (night - f.From + 1)));

        /// The first night a kind of Hollow can appear is announced to the player.
        public static List<Foe> New(int night, Land land)
        {
            var l = new List<Foe>();
            foreach (var f in Content.Foes) if (f.From == night && land.Has(f)) l.Add(f);
            return l;
        }
    }
}
