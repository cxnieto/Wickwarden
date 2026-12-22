public static class Env
{
    public const int World = 8, Foe = 9, Hands = 10;
    public const int WorldMask = 1 << World, HitMask = 1 << World | 1 << Foe;
}
