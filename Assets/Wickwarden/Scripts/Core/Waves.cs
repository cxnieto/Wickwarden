using UnityEngine;

public enum HollowKind { Shambler, Runner, Leaper, Spitter, Brute, King }

public enum Ware { Shotgun, Damage, Ammo, Bombs, MaxHealth, Stamina, Mend }

public static class Waves
{
    public const int FinalNight = 10;
    public const float CandleHealth = 400f;
    public const float VillageRadius = 27f;
    public const float WorldRadius = 52f;

    public static bool IsBossNight(int night) => night % 5 == 0;

    public static int MixNight(int night) => night <= FinalNight ? night : IsBossNight(night) ? FinalNight : FinalNight - 1;

    public static int Count(HollowKind kind, int night)
    {
        int n = kind switch
        {
            HollowKind.Shambler => 3 + night * 2,
            HollowKind.Runner => night >= 2 ? night : 0,
            HollowKind.Leaper => night >= 3 ? night - 1 : 0,
            HollowKind.Spitter => night >= 3 ? (night - 1) / 2 : 0,
            HollowKind.Brute => night >= 4 ? (night - 2) / 2 : 0,
            _ => IsBossNight(night) ? 1 : 0
        };
        return kind != HollowKind.King && IsBossNight(night) ? n / 2 : n;
    }

    public static float HealthScale(int night) => 1f + 0.12f * (night - 1);

    public static float SpawnInterval(int night) => Mathf.Max(0.4f, 2.4f - night * 0.2f);

    public static int Wax(HollowKind kind) => kind switch
    {
        HollowKind.Shambler => 2,
        HollowKind.Runner => 2,
        HollowKind.Leaper => 3,
        HollowKind.Spitter => 3,
        HollowKind.Brute => 6,
        _ => 40
    };

    public static int MaxLevel(Ware w) => w switch
    {
        Ware.Shotgun => 1,
        Ware.Damage or Ware.MaxHealth or Ware.Stamina => 5,
        _ => int.MaxValue
    };

    public static int Cost(Ware w, int level) => w switch
    {
        Ware.Shotgun => 35,
        Ware.Damage => 12 * (level + 1),
        Ware.MaxHealth => 12 * (level + 1),
        Ware.Stamina => 9 * (level + 1),
        Ware.Ammo => 6,
        Ware.Bombs => 8,
        _ => 8
    };

    public static float DamageScale(int level) => 1f + 0.2f * level;
    public static float MaxHealth(int level) => 100f + 25f * level;
    public static float MaxStamina(int level) => 100f + 30f * level;
    public const int AmmoPack = 24, BombPack = 2;
    public static float MendAmount => CandleHealth * 0.25f;

    public static string Name(Ware w) => w switch
    {
        Ware.Shotgun => "Bellows Shotgun",
        Ware.Damage => "Hotter Tallow",
        Ware.Ammo => "Box of Shot",
        Ware.Bombs => "Two Tallow Bombs",
        Ware.MaxHealth => "Thick Coat",
        Ware.Stamina => "Strong Lungs",
        _ => "Mend the Candle"
    };

    public static float Height(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        float rim = Mathf.SmoothStep(0f, 1f, (r - 24f) / 26f) * 7f;
        float roll = (Mathf.Sin(x * 0.19f) * Mathf.Cos(z * 0.15f) + Mathf.Sin((x + z) * 0.07f)) * 0.8f;
        return rim + roll * Mathf.Clamp01((r - 10f) / 12f);
    }
}
