using UnityEngine;

public enum MurkKind { Crawler, Moth, Spitter, Brute, Boss }

public enum Upgrade { Damage, FireRate, Speed, MaxHealth, Pierce, Mend }

public static class Waves
{
    public const int FinalWave = 10;
    public const float CandleHealth = 300f;

    public static bool IsBossWave(int wave) => wave % 5 == 0;

    public static int Count(MurkKind kind, int wave)
    {
        int n = kind switch
        {
            MurkKind.Crawler => 4 + wave * 2,
            MurkKind.Moth => wave >= 2 ? wave + 1 : 0,
            MurkKind.Spitter => wave >= 3 ? (wave - 1) / 2 : 0,
            MurkKind.Brute => wave >= 4 ? (wave - 2) / 2 : 0,
            _ => IsBossWave(wave) ? 1 : 0
        };
        return kind != MurkKind.Boss && IsBossWave(wave) ? n / 2 : n;
    }

    public static float HealthScale(int wave) => 1f + 0.12f * (wave - 1);

    public static float SpawnInterval(int wave) => Mathf.Max(0.25f, 1.1f - wave * 0.06f);

    public static int Wax(MurkKind kind) => kind switch
    {
        MurkKind.Crawler => 2,
        MurkKind.Moth => 1,
        MurkKind.Spitter => 3,
        MurkKind.Brute => 5,
        _ => 30
    };

    public static int MaxLevel(Upgrade u) => u switch
    {
        Upgrade.Pierce => 3,
        Upgrade.Mend => int.MaxValue,
        _ => 5
    };

    public static int Cost(Upgrade u, int level) => u switch
    {
        Upgrade.Damage => 10 * (level + 1),
        Upgrade.FireRate => 12 * (level + 1),
        Upgrade.Speed => 8 * (level + 1),
        Upgrade.MaxHealth => 10 * (level + 1),
        Upgrade.Pierce => 20 * (level + 1),
        _ => 6
    };

    public static float Damage(int level) => 12f * (1f + 0.25f * level);
    public static float FireRate(int level) => 4f * (1f + 0.18f * level);
    public static float MoveSpeed(int level) => 6f * (1f + 0.08f * level);
    public static float MaxHealth(int level) => 100f + 25f * level;
    public static int Pierce(int level) => level;
    public static float MendAmount => CandleHealth * 0.3f;

    public static string Name(Upgrade u) => u switch
    {
        Upgrade.Damage => "Hotter Sparks",
        Upgrade.FireRate => "Quick Wick",
        Upgrade.Speed => "Light Feet",
        Upgrade.MaxHealth => "Thick Wax",
        Upgrade.Pierce => "Piercing Flame",
        _ => "Mend the Candle"
    };
}
