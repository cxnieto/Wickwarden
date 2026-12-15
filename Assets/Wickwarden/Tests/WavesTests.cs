using NUnit.Framework;

public class WavesTests
{
    [Test]
    public void BossEveryFifthWave()
    {
        Assert.AreEqual(1, Waves.Count(MurkKind.Boss, 5));
        Assert.AreEqual(1, Waves.Count(MurkKind.Boss, 10));
        Assert.AreEqual(0, Waves.Count(MurkKind.Boss, 4));
    }

    [Test]
    public void FirstWaveIsOnlyCrawlers()
    {
        Assert.Greater(Waves.Count(MurkKind.Crawler, 1), 0);
        Assert.AreEqual(0, Waves.Count(MurkKind.Moth, 1));
        Assert.AreEqual(0, Waves.Count(MurkKind.Spitter, 1));
        Assert.AreEqual(0, Waves.Count(MurkKind.Brute, 1));
    }

    [Test]
    public void BossWavesHaveFewerMinions()
    {
        Assert.Less(Waves.Count(MurkKind.Crawler, 5), Waves.Count(MurkKind.Crawler, 4));
    }

    [Test]
    public void EnemiesGetTougherAndFaster()
    {
        Assert.Greater(Waves.HealthScale(10), Waves.HealthScale(1));
        Assert.Less(Waves.SpawnInterval(10), Waves.SpawnInterval(1));
        Assert.GreaterOrEqual(Waves.SpawnInterval(99), 0.25f);
    }

    [Test]
    public void UpgradesCostMoreEachLevel()
    {
        foreach (Upgrade u in System.Enum.GetValues(typeof(Upgrade)))
            if (u != Upgrade.Mend) Assert.Greater(Waves.Cost(u, 2), Waves.Cost(u, 1));
        Assert.AreEqual(Waves.Cost(Upgrade.Mend, 0), Waves.Cost(Upgrade.Mend, 9));
    }

    [Test]
    public void UpgradesImproveStats()
    {
        Assert.Greater(Waves.Damage(1), Waves.Damage(0));
        Assert.Greater(Waves.FireRate(1), Waves.FireRate(0));
        Assert.Greater(Waves.MoveSpeed(1), Waves.MoveSpeed(0));
        Assert.Greater(Waves.MaxHealth(1), Waves.MaxHealth(0));
        Assert.AreEqual(3, Waves.MaxLevel(Upgrade.Pierce));
    }

    [Test]
    public void FirstWaveIsWorthAnUpgrade()
    {
        int wax = Waves.Count(MurkKind.Crawler, 1) * Waves.Wax(MurkKind.Crawler);
        Assert.GreaterOrEqual(wax, Waves.Cost(Upgrade.Damage, 0));
    }
}
