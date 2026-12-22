using System;

namespace Wick.Core
{
    public enum Stat
    {
        Damage, FireRate, Reload, Mag, Reserve, Crit, CritPower, Head, Pierce, Melee, Reach, Burn, BurnPower, Chill, Knock,
        Health, Regen, Armor, Stamina, Speed, Jump, Climb, Leech, LastStand, Thorns, Revive,
        Wax, Xp, Magnet, Price, Choices, AmmoDrop,
        Bombs, BombPower, KillBlast,
        CandleHealth, CandleRegen, CandleArmor, CandleAura, NearCandle, TrapPower, TrapSlots, BossPower, Airborne,
        Count
    }

    /// Every bonus in the game is a number added to one of these, whether it comes from a skill, a relic or the warden.
    public sealed class Sheet
    {
        readonly float[] v = new float[(int)Stat.Count];
        public float this[Stat s] => v[(int)s];
        public void Clear() => Array.Clear(v, 0, v.Length);
        public void Add(Stat s, float amount) => v[(int)s] += amount;
        public void Add(Mod[] mods, int times = 1) { foreach (var m in mods) v[(int)m.Stat] += m.Amount * times; }

        /// 1 + bonus, never below a fifth of the base value.
        public float Scale(Stat s) => Math.Max(0.2f, 1f + v[(int)s]);
    }

    public readonly struct Mod
    {
        public readonly Stat Stat;
        public readonly float Amount;
        public Mod(Stat s, float a) { Stat = s; Amount = a; }
    }

    /// Small repeatable generator, so a night can be replayed exactly.
    public sealed class Dice
    {
        uint s;
        public Dice(uint seed) { s = seed == 0 ? 1u : seed; for (int i = 0; i < 4; i++) Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public int Range(int max) => (int)(Next() % (uint)Math.Max(1, max));
        public float Range(float a, float b) => a + (b - a) * Value;
        public bool Chance(float p) => Value < p;
    }
}
