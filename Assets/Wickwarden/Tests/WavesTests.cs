using NUnit.Framework;

public class WavesTests
{
    [Test]
    public void BossNightsAreFifthAndTenth()
    {
        Assert.IsTrue(Waves.IsBossNight(5));
        Assert.IsTrue(Waves.IsBossNight(10));
        Assert.IsFalse(Waves.IsBossNight(4));
        Assert.AreEqual(1, Waves.Count(HollowKind.King, 5));
        Assert.AreEqual(0, Waves.Count(HollowKind.King, 4));
    }

    [Test]
    public void FirstNightIsOnlyShamblers()
    {
        foreach (HollowKind k in System.Enum.GetValues(typeof(HollowKind)))
            if (k != HollowKind.Shambler) Assert.AreEqual(0, Waves.Count(k, 1), k.ToString());
        Assert.AreEqual(5, Waves.Count(HollowKind.Shambler, 1));
    }

    [Test]
    public void NightsGetHarder()
    {
        for (int n = 1; n < Waves.FinalNight; n++)
        {
            if (Waves.IsBossNight(n) || Waves.IsBossNight(n + 1)) continue;
            Assert.Greater(Waves.Count(HollowKind.Shambler, n + 1), Waves.Count(HollowKind.Shambler, n));
            Assert.LessOrEqual(Waves.SpawnInterval(n + 1), Waves.SpawnInterval(n));
        }
        Assert.Greater(Waves.HealthScale(10), Waves.HealthScale(1));
    }

    [Test]
    public void EndlessKeepsTheKingToBossNights()
    {
        Assert.AreEqual(0, Waves.Count(HollowKind.King, Waves.MixNight(11)));
        Assert.AreEqual(1, Waves.Count(HollowKind.King, Waves.MixNight(15)));
        Assert.AreEqual(7, Waves.MixNight(7));
    }

    [Test]
    public void CostsRiseWithLevel()
    {
        Assert.Greater(Waves.Cost(Ware.Damage, 3), Waves.Cost(Ware.Damage, 0));
        Assert.AreEqual(Waves.Cost(Ware.Ammo, 0), Waves.Cost(Ware.Ammo, 9));
        Assert.AreEqual(1, Waves.MaxLevel(Ware.Shotgun));
    }

    [Test]
    public void VillageCenterIsFlat()
    {
        Assert.AreEqual(0f, Waves.Height(0f, 0f), 1e-4f);
        Assert.AreEqual(0f, Waves.Height(6f, -5f), 1e-4f);
        Assert.Greater(Waves.Height(48f, 0f), 4f);
    }

    [Test]
    public void StatsScale()
    {
        Assert.AreEqual(100f, Waves.MaxHealth(0));
        Assert.AreEqual(1.4f, Waves.DamageScale(2), 1e-4f);
        Assert.Greater(Waves.MaxStamina(5), Waves.MaxStamina(0));
    }
}
