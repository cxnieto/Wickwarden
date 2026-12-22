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

    public static class Mode
    {
        public const int Story = 0, Endless = 1, Daily = 2, Bosses = 3;
        public const int Fast = 1, Fog = 2, Gold = 3, ThinWax = 4, Glass = 5, Crowd = 6;

        public static readonly (string name, string text)[] Twists =
        {
            ("Nothing special", "A night like any other."),
            ("Fast Feet", "Every Hollow is a third faster."),
            ("Thick Fog", "You will hear them first."),
            ("Golden Night", "Five times as many golden Hollow."),
            ("Thin Wax", "The candle is almost half what it was."),
            ("Glass Night", "Everything hurts almost twice as much. You too."),
            ("Standing Room Only", "Twice the Hollow, half as tough.")
        };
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

        public static bool HasBoss(RunState s) => s.mode == Mode.Bosses || s.mode == Mode.Endless && s.night % 5 == 0 || s.mode == Mode.Story && HasBoss(s.night);

        /// The night that a run has in front of it, whatever kind of run it is.
        public static List<Spawn> Plan(RunState s)
        {
            var land = Land.Of(s.map);
            if (s.mode == Mode.Bosses) return Duel(s, land);
            var l = Plan(s.night, (uint)s.seed, land, s.twist == Mode.Gold ? 5f : 1f, s.twist == Mode.Crowd ? 2f : 1f);
            if (s.mode != Mode.Story) l.RemoveAll(q => Content.Foes[q.Foe].Boss);
            if (s.mode == Mode.Endless && s.night % 5 == 0)
            {
                var d = new Dice((uint)(s.seed + s.night));
                var kings = new List<int>();
                for (int i = 0; i < Content.Foes.Length; i++) if (Content.Foes[i].Boss) kings.Add(i);
                l.Insert(0, new Spawn(1f, kings[d.Range(kings.Count)], d.Range(Gates), false));
            }
            return l;
        }

        static List<Spawn> Duel(RunState s, Land land)
        {
            var d = new Dice((uint)(s.seed * 31 + s.stage));
            var l = new List<Spawn> { new Spawn(2f, Content.FoeIndex(land.Boss), d.Range(Gates), false) };
            int n = 20 + s.stage * 6;
            for (int i = 0; i < n; i++) l.Add(new Spawn(6f + 80f * i / n, Pick(3 + s.stage, d, land), d.Range(Gates), d.Chance(0.05f)));
            return l;
        }

        public static List<Spawn> Plan(int night, uint seed, Land land = null, float gold = 1f, float crowd = 1f)
        {
            land = land ?? Land.All[0];
            var dice = new Dice(seed * 7919u + (uint)night * 104729u);
            var list = new List<Spawn>();
            int total = (int)(Count(night) * crowd), waves = Math.Min(5, 2 + night / 2);
            float length = Length(night);
            for (int w = 0; w < waves; w++)
            {
                int n = total / waves + (w < total % waves ? 1 : 0);
                float start = 2f + length * w / waves, span = length / waves * 0.72f;
                int gate = dice.Range(Gates), other = (gate + 1 + dice.Range(Gates - 1)) % Gates;
                for (int i = 0; i < n; i++)
                {
                    int foe = Pick(night, dice, land);
                    bool elite = night >= 2 && dice.Chance((0.02f + 0.006f * night) * gold);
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
