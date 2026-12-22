using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wick.Core;

public class WickTests
{
    static Run New(string hero = "warden") => new Run(Run.Fresh(hero, 5));

    [Test]
    public void ContentHasWhatWasPromised()
    {
        Assert.AreEqual(9, Content.Weapons.Length);
        Assert.AreEqual(40, Content.Skills.Length);
        Assert.AreEqual(24, Content.Relics.Length);
        Assert.AreEqual(4, Content.Traps.Length);
        Assert.AreEqual(5, Content.Heroes.Length);
        foreach (var w in Content.Weapons) Assert.AreEqual(3, w.Upgrades.Length, w.Key);
    }

    [Test]
    public void KeysAreUnique()
    {
        Assert.AreEqual(40, Content.Skills.Select(s => s.Key).Distinct().Count());
        Assert.AreEqual(24, Content.Relics.Select(s => s.Key).Distinct().Count());
        Assert.AreEqual(Feats.All.Length, Feats.All.Select(s => s.Name).Distinct().Count());
    }

    [Test]
    public void HeroesStartWithTheirWeapon()
    {
        foreach (var h in Content.Heroes)
        {
            var r = New(h.Key);
            Assert.NotNull(r.Find("pistol"));
            Assert.NotNull(r.Find(h.Weapon), h.Key);
            Assert.AreEqual(r.MaxHealth, r.S.health, 0.01f);
        }
    }

    [Test]
    public void EveryUpgradeChangesItsWeapon()
    {
        foreach (var b in Content.Weapons)
            for (int i = 0; i < 3; i++)
            {
                var r = New();
                r.S.wax = 9999;
                r.Give(b.Key);
                var w = r.Weapon(b.Key);
                var was = (w.Damage, w.Mag, w.Rate, w.Range, w.Burn, w.Blast, w.Knock, w.Pellets, w.Spread);
                Assert.IsTrue(r.BuyUpgrade(b.Key, i));
                w = r.Weapon(b.Key);
                Assert.AreNotEqual(was, (w.Damage, w.Mag, w.Rate, w.Range, w.Burn, w.Blast, w.Knock, w.Pellets, w.Spread), b.Key + i);
                Assert.IsFalse(r.BuyUpgrade(b.Key, i));
            }
        Assert.AreEqual(24f, Content.Weapons[0].Damage);
    }

    [Test]
    public void EverySkillAndRelicChangesTheSheet()
    {
        foreach (var s in Content.Skills)
        {
            var r = New();
            r.S.points = 99;
            for (int i = 0; i < s.Max; i++) Assert.IsTrue(r.Learn(s), s.Key);
            Assert.IsFalse(r.Learn(s), s.Key);
            Assert.IsTrue(s.Mods.All(m => Math.Abs(r.Sheet[m.Stat]) > 0.001f), s.Key);
        }
        foreach (var q in Content.Relics) { var r = New(); r.Take(q); Assert.IsTrue(q.Mods.All(m => r.Sheet[m.Stat] != 0f), q.Key); }
    }

    [Test]
    public void LevelsFollowTheOldCurve()
    {
        Assert.AreEqual(100, Run.Need(1));
        Assert.AreEqual(160, Run.Need(2));
        var r = New();
        Assert.AreEqual(2, r.Learn(260));
        Assert.AreEqual(3, r.S.level);
        Assert.AreEqual(2, r.S.points);
        Assert.AreEqual(0, r.S.xp);
    }

    [Test]
    public void CardsNeverRepeatAndRespectTheCap()
    {
        var r = New("novice");
        for (int i = 0; i < 200; i++)
        {
            r.S.points = 1;
            var c = r.SkillCards();
            if (c.Count == 0) break;
            Assert.AreEqual(c.Count, c.Distinct().Count());
            Assert.LessOrEqual(c.Count, 4);
            Assert.IsTrue(r.Learn(Content.Skills[c[0]]));
        }
        for (int i = 0; i < Content.Skills.Length; i++) Assert.LessOrEqual(r.S.skills[i], Content.Skills[i].Max);
    }

    [Test]
    public void MoneyIsNeverNegative()
    {
        var r = New();
        r.S.wax = 10;
        Assert.IsFalse(r.Buy(Content.Weapons[2]));
        Assert.IsFalse(r.BuyBomb());
        Assert.IsFalse(r.Place(Content.Traps[0], 5, 5, 0));
        Assert.AreEqual(10, r.S.wax);
    }

    [Test]
    public void ReloadMovesOnlyWhatThereIs()
    {
        var r = New();
        r.Give("shotgun");
        var a = r.Find("shotgun");
        a.mag = 0;
        a.reserve = 2;
        Assert.IsTrue(r.Reload("shotgun"));
        Assert.AreEqual(2, a.mag);
        Assert.AreEqual(0, a.reserve);
        Assert.IsFalse(r.Reload("shotgun"));
        r.Find("pistol").mag = 0;
        Assert.IsTrue(r.Reload("pistol"));
        Assert.AreEqual(8, r.Find("pistol").mag);
    }

    [Test]
    public void CatSkullSavesOnlyOnce()
    {
        var r = New();
        r.Take(Content.Relics.First(q => q.Key == "catskull"));
        Assert.IsFalse(r.Hurt(500));
        Assert.Greater(r.S.health, 0f);
        Assert.IsTrue(r.Hurt(500));
    }

    [Test]
    public void ArmourAndPricesHaveALimit()
    {
        var r = New();
        r.S.points = 99;
        foreach (string k in new[] { "armor", "price", "carmor" }) for (int i = 0; i < 5; i++) r.Learn(Content.Skills.First(s => s.Key == k));
        foreach (string k in new[] { "thimble", "ledger", "glassdome" }) r.Take(Content.Relics.First(s => s.Key == k));
        float h = r.S.health;
        r.Hurt(10);
        Assert.Greater(h - r.S.health, 2.9f);
        Assert.GreaterOrEqual(r.Price(100), 50);
    }

    [Test]
    public void NightsGrowAndAreRepeatable()
    {
        for (int n = 1; n <= 12; n++)
        {
            var a = Nights.Plan(n, 9);
            var b = Nights.Plan(n, 9);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Foe, b[i].Foe);
            Assert.AreEqual(Nights.Count(n) + (Nights.HasBoss(n) ? 1 : 0), a.Count);
            Assert.IsTrue(a.All(s => Content.Foes[s.Foe].From <= n));
            Assert.Less(a[a.Count - 1].At, Nights.Length(n) + 3f);
        }
    }

    [Test]
    public void TheKingComesOnNightSix()
    {
        for (int n = 1; n <= 12; n++) Assert.AreEqual(n % 6 == 0, Nights.Plan(n, 3).Any(s => Content.Foes[s.Foe].Boss), n.ToString());
    }

    [Test]
    public void EveryKindShowsUpInAStory()
    {
        foreach (var land in Land.All)
        {
            var seen = new HashSet<int>();
            for (int n = 1; n <= 6; n++) foreach (var s in Nights.Plan(n, 21, land)) seen.Add(s.Foe);
            Assert.AreEqual(Content.Foes.Count(land.Has), seen.Count, land.Name);
            Assert.IsTrue(seen.All(i => land.Has(Content.Foes[i])), land.Name);
        }
    }

    [Test]
    public void EveryPlaceIsOpenAndTidy()
    {
        foreach (var land in Land.All)
        {
            var p = land.Props();
            Assert.AreEqual(1, p.Count(q => q.Model == "candle"), land.Name);
            Assert.AreEqual(1, p.Count(q => Math.Abs(q.X - land.StallX) + Math.Abs(q.Z - land.StallZ) < 1f), land.Name + " stall");
            Assert.AreEqual(1, p.Count(q => Math.Abs(q.X - land.BellX) + Math.Abs(q.Z - land.BellZ) < 1f), land.Name + " bell");
            if (land.Index == 0) continue;
            string[] doors = { "w_arch", "m_gate", "g_gate", "c_gate" };
            var solid = p.Where(q => q.Solid && q.Model != "candle" && !doors.Contains(q.Model)).ToList();
            foreach (var g in Village.Gates)
                for (float t = 0.12f; t <= 1f; t += 0.03f)
                    foreach (var q in solid)
                        Assert.IsTrue(Math.Pow(q.X - g.x * t, 2) + Math.Pow(q.Z - g.z * t, 2) > Math.Pow(Village.Size(q.Model) * 0.8, 2), land.Name + ": " + q.Model + " blocks the way at " + g + t);
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                {
                    if (solid[i].Model == solid[j].Model && solid[i].Model is "c_wall" or "g_fence" or "c_pew") continue;
                    double d = Math.Sqrt(Math.Pow(solid[i].X - solid[j].X, 2) + Math.Pow(solid[i].Z - solid[j].Z, 2));
                    Assert.Greater(d, (Village.Size(solid[i].Model) + Village.Size(solid[j].Model)) * 0.6, land.Name + ": " + solid[i].Model + " on " + solid[j].Model + $" at {solid[i].X:0},{solid[i].Z:0}");
                }
            for (int c = 0; c < Field.N * Field.N; c++) if (Field.X(c) * Field.X(c) + Field.Z(c) * Field.Z(c) < 45f * 45f) Assert.Less(Math.Abs(land.Ground(Field.X(c), Field.Z(c)) - land.Ground(Field.X(c) + 1f, Field.Z(c))), 1.05f, land.Name + ": a step in the ground at " + Field.X(c) + "," + Field.Z(c));
            foreach (var g in Village.Gates) Assert.IsTrue(Village.CanBuild(p, new List<Placed>(), g.x * 0.42f, g.z * 0.42f), land.Name + ": no room for a trap on the way in");
        }
    }

    [Test]
    public void TheMineRoofLeavesRoom()
    {
        for (float x = -46f; x <= 46f; x += 1f)
            for (float z = -46f; z <= 46f; z += 1f)
            {
                float r = (float)Math.Sqrt(x * x + z * z);
                if (r < 43f) Assert.Greater(Mine.Roof(x, z) - Mine.Ground(x, z), r < 20f ? 11.5f : 3.6f, "low roof at " + x + "," + z);
            }
        Assert.Less(Mine.Roof(52f, 0f), Mine.Ground(52f, 0f));
        Assert.Greater(Mine.Roof(0f, 0f), 40f);
    }

    [Test]
    public void PlacesOpenOneAfterAnother()
    {
        var b = new Book();
        for (int i = 0; i < Land.All.Length; i++)
        {
            Assert.IsTrue(Land.All[i].Open(b), Land.All[i].Name);
            if (i + 1 < Land.All.Length) Assert.IsFalse(Land.All[i + 1].Open(b));
            b.Win(i);
            b.Reach(i, i + 3);
            Assert.AreEqual(1, b.Won(i));
            Assert.AreEqual(i + 3, b.Best(i));
            Assert.AreEqual(i, Content.Foes[Content.FoeIndex(Land.All[i].Boss)].Land);
            foreach (string k in Land.All[i].Court) Assert.GreaterOrEqual(Content.FoeIndex(k), 0);
            b.Down(Land.All[i].Boss);
        }
        Assert.AreEqual(5, b.Bosses);
        Assert.AreEqual(14, Content.Foes.Count(f => !f.Boss));
        Assert.AreEqual(40, Feats.All.Length);
    }

    [Test]
    public void TheNightOfTheDayIsTheSameForEveryone()
    {
        var twists = new HashSet<int>();
        var lands = new HashSet<int>();
        var heroes = new HashSet<string>();
        for (int day = 20260101; day < 20260101 + 120; day++)
        {
            var a = Run.Daily(day);
            var b = Run.Daily(day);
            Assert.AreEqual((a.hero, a.map, a.twist, a.night, a.relics[0], a.relics[1]), (b.hero, b.map, b.twist, b.night, b.relics[0], b.relics[1]));
            var plan = Nights.Plan(a);
            Assert.IsTrue(plan.SequenceEqual(Nights.Plan(b)));
            Assert.IsFalse(plan.Any(s => Content.Foes[s.Foe].Boss));
            Assert.AreEqual(a.arms.Count, a.arms.Select(q => q.key).Distinct().Count());
            twists.Add(a.twist); lands.Add(a.map); heroes.Add(a.hero);
        }
        Assert.AreEqual(Mode.Twists.Length - 1, twists.Count);
        Assert.AreEqual(5, lands.Count);
        Assert.AreEqual(5, heroes.Count);
    }

    [Test]
    public void BossesComeOneByOneAndTheHordeNeverEnds()
    {
        var s = Run.Fresh("hunter", 9, 3, Mode.Bosses);
        for (int i = 0; i < 5; i++)
        {
            s.map = s.stage = i;
            var p = Nights.Plan(s);
            Assert.AreEqual(1, p.Count(q => Content.Foes[q.Foe].Boss));
            Assert.AreEqual(Land.All[i].Boss, Content.Foes[p[0].Foe].Key);
            Assert.IsTrue(Nights.HasBoss(s));
        }
        var r = new Run(Run.Fresh("warden", 4, 2, Mode.Endless));
        int relics = 0;
        for (int h = 1; h <= 12; h++)
        {
            var p = Nights.Plan(r.S);
            Assert.AreEqual(h % 5 == 0 ? 1 : 0, p.Count(q => Content.Foes[q.Foe].Boss), "hour " + h);
            Assert.Greater(p.Count, 20);
            if (r.Hour()) relics++;
        }
        Assert.AreEqual(6, relics);
        Assert.AreEqual(13, r.S.night);
    }

    [Test]
    public void MovingOnGivesTheTrapsBack()
    {
        var r = new Run(Run.Fresh("warden", 4, 0, Mode.Bosses));
        r.S.wax = 500;
        Assert.IsTrue(r.Place(Content.Traps[0], 9f, 9f, 0f));
        r.S.candle = 5f;
        r.Travel(2);
        Assert.AreEqual((500, 0, 2), (r.S.wax, r.S.traps.Count, r.S.map));
        Assert.AreEqual(r.MaxCandle, r.S.candle);
    }

    static Field Town()
    {
        var f = new Field();
        for (int i = 0; i < f.Height.Length; i++) f.Height[i] = Village.Ground(Field.X(i), Field.Z(i));
        return f;
    }

    static int Walk(Field f, Field.Flow w, float x, float z, float gx, float gz, out float top)
    {
        int c = Field.Cell(x, z), goal = Field.Cell(gx, gz), n = 0;
        top = f.Height[c];
        while (c != goal && n < 600)
        {
            int k = w.Next(c);
            if (k == c) return -1;
            c = k;
            top = Math.Max(top, f.Height[c]);
            n++;
        }
        return n;
    }

    [Test]
    public void TheHordeWalksAroundAWallAndClimbsAClosedOne()
    {
        var f = Town();
        for (int i = -10; i <= 10; i++) f.Height[Field.Cell(i, 12)] = 6f;
        var w = new Field.Flow();
        w.Aim(f, 0, 0);
        Assert.Greater(Walk(f, w, 0, 20, 0, 0, out float top), 19);
        Assert.Less(top, 3f);
        for (int i = 0; i < Field.N; i++) f.Height[Field.Cell(i - Field.Half + 0.5f, 12)] = 3f;
        w.Aim(f, 0, 0);
        Assert.Greater(Walk(f, w, 0, 20, 0, 0, out top), 0);
        Assert.AreEqual(3f, top, 0.01f);
    }

    [Test]
    public void SomeoneOnARoofIsNotSafe()
    {
        var f = Town();
        for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) f.Height[Field.Cell(15 + i, 15 + j)] = 5f;
        var w = new Field.Flow();
        w.Aim(f, 15, 15);
        Assert.Greater(Walk(f, w, 0, 40, 15, 15, out float top), 0);
        Assert.AreEqual(5f, top, 0.01f);
        for (int i = 0; i < f.Height.Length; i++) if (f.Height[i] < 20f) Assert.Less(w.Cost[i], int.MaxValue);
    }

    [Test]
    public void TheVillageIsOpenAndTidy()
    {
        var p = Village.Props();
        Assert.Greater(p.Count, 200);
        Assert.AreEqual(8, p.Count(q => q.Model.StartsWith("house")));
        var big = p.Where(q => q.Model.StartsWith("house") || q.Model is "tower" or "candle" or "stall" or "well" or "belfry").ToList();
        for (int i = 0; i < big.Count; i++)
            for (int j = i + 1; j < big.Count; j++)
            {
                double d = Math.Sqrt(Math.Pow(big[i].X - big[j].X, 2) + Math.Pow(big[i].Z - big[j].Z, 2));
                Assert.Greater(d, (Village.Size(big[i].Model) + Village.Size(big[j].Model)) * 0.85, big[i].Model + " " + big[j].Model + " " + i + "," + j);
            }
        foreach (var g in Village.Gates)
            for (float t = 0.08f; t < 1f; t += 0.01f)
                Assert.IsTrue(p.Where(q => q.Model != "gate" && q.Model != "candle").All(q => Math.Pow(q.X - g.x * t, 2) + Math.Pow(q.Z - g.z * t, 2) > Math.Pow(Village.Size(q.Model) * 0.8, 2)), "road blocked at " + g + t);
    }

    [Test]
    public void TrapsRespectSpaceAndSlots()
    {
        var p = Village.Props();
        var r = New();
        r.S.wax = 9999;
        Assert.IsFalse(Village.CanBuild(p, r.S.traps, 0.5f, 0.5f));
        Assert.IsTrue(Village.CanBuild(p, r.S.traps, 0f, 24f));
        for (int i = 0; i < 9; i++) r.Place(Content.Traps[0], i * 4, 0, 0);
        Assert.AreEqual(r.MaxTraps, r.S.traps.Count);
        Assert.IsFalse(Village.CanBuild(p, new List<Placed> { new Placed { x = 0, z = 24 } }, 1f, 24f));
        int wax = r.S.wax;
        r.Remove(r.S.traps[0]);
        Assert.AreEqual(wax + 30, r.S.wax);
    }

    [Test]
    public void FeatsUnlockOnceAndHeroesToo()
    {
        var b = new Book { bestNight = 4, kills = 120 };
        Assert.AreEqual(3, Feats.Check(b).Count);
        Assert.AreEqual(0, Feats.Check(b).Count);
        Assert.IsTrue(b.Unlocked(Content.Heroes[1]));
        Assert.IsFalse(b.Unlocked(Content.Heroes[4]));
    }

    /// A careful but average player: hits six shots in ten, a fifth of them in the head, buys the best thing they can afford.
    public static (float busy, int wax, int level, float dps)[] Play(uint seed, string hero = "warden")
    {
        var r = new Run(Run.Fresh(hero, (int)seed));
        var rows = new (float, int, int, float)[Nights.Final];
        for (int n = 1; n <= Nights.Final; n++)
        {
            foreach (var w in Content.Weapons.OrderByDescending(w => w.Price)) if (w.Price > 0 && w.Price <= 700 && r.S.arms.Count < 5 && r.S.wax >= r.Price(w.Price) + 40) r.Buy(w);
            for (int i = 0; i < 3; i++) foreach (var a in r.S.arms.ToList()) if (Best(r) == a.key) r.BuyUpgrade(a.key, i);
            float dps = Dps(r), work = 0f;
            foreach (var s in Nights.Plan(n, seed))
            {
                var f = Content.Foes[s.Foe];
                work += f.Health * Nights.HealthScale(n) * (s.Elite ? 2.5f : 1f) * (f.Boss ? 1f / 1.4f : 1f);
                r.Kill(f, s.Elite);
                while (r.S.points > 0) { var c = r.SkillCards(); if (c.Count == 0) break; r.Learn(Content.Skills[c.OrderByDescending(k => Worth(Content.Skills[k])).First()]); }
            }
            rows[n - 1] = (work / dps / Nights.Length(n), r.S.wax, r.S.level, dps);
            r.Dawn();
            var cards = r.RelicCards();
            if (cards.Count > 0) r.Take(cards[0]);
        }
        return rows;
    }

    static int Worth(Skill s) => s.Key is "grit" or "haste" or "crit" ? 3 : s.Key is "head" or "critpower" or "reload" or "mag" ? 2 : s.Key is "health" or "armor" ? 1 : 0;

    static string Best(Run r) => r.S.arms.OrderByDescending(a => One(r, r.Weapon(a.key))).First().key;

    static float One(Run r, Weapon w)
    {
        float d = w.Damage * w.Pellets * r.Sheet.Scale(Stat.Damage) * (1f + 0.2f * (1f + r.Sheet[Stat.Head])) * (1f + (0.04f + r.Sheet[Stat.Crit]) * (0.8f + r.Sheet[Stat.CritPower])), rate = r.Rate(w);
        if (w.Melee) return d * rate * 0.55f * (w.Range > 3f ? 1.6f : 1.2f) * r.Sheet.Scale(Stat.Melee);
        int mag = r.MagSize(w);
        float many = w.Kind is Fire.Bolt or Fire.Lob ? 2.2f : w.Kind == Fire.Flame ? 2f : 1f;
        return d * 0.6f * many * mag / (mag / rate + r.ReloadTime(w));
    }

    static float Dps(Run r) => One(r, r.Weapon(Best(r)));

    [Test]
    public void AnAverageRunIsHardButPossible()
    {
        for (uint seed = 1; seed <= 12; seed++)
        {
            var rows = Play(seed);
            for (int n = 0; n < rows.Length; n++)
            {
                Assert.Less(rows[n].busy, 0.95f, "night " + (n + 1) + " seed " + seed + " asks for more than there is");
                Assert.Greater(rows[n].busy, 0.1f, "night " + (n + 1) + " seed " + seed + " is a walk");
            }
        }
    }

    public static void Diag()
    {
        foreach (var h in Content.Heroes)
        {
            Console.WriteLine(h.Key);
            var rows = Play(4, h.Key);
            for (int n = 0; n < rows.Length; n++) Console.WriteLine($"  night {n + 1}: busy {rows[n].busy:0.00}  wax {rows[n].wax}  level {rows[n].level}  dps {rows[n].dps:0}");
        }
    }
}
