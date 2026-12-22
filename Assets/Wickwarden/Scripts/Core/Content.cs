using System;

namespace Wick.Core
{
    public enum Fire { Shot, Melee, Bolt, Flame, Lob }

    public sealed class Weapon
    {
        public string Key, Name, Text;
        public Fire Kind;
        public int Price, Mag, Reserve, Pellets = 1, AmmoPrice;
        public float Damage, Rate, Reload, Spread, Range, Kick, Knock, Burn, Blast;
        public bool Auto;
        public Upgrade[] Upgrades;
        public bool Melee => Kind == Fire.Melee;
    }

    public sealed class Upgrade
    {
        public string Name, Text;
        public int Price;
        public Action<Weapon> Apply;
    }

    public sealed class Skill
    {
        public string Key, Name, Text;
        public int Max;
        public Mod[] Mods;
    }

    public sealed class Relic
    {
        public string Key, Name, Text;
        public Mod[] Mods;
    }

    public sealed class Trap
    {
        public string Key, Name, Text;
        public int Price;
        public float Radius, Damage, Every;
    }

    public sealed class Hero
    {
        public string Key, Name, Text, Unlock;
        public string Weapon;
        public Mod[] Mods;
    }

    public enum Aim { Candle, Player, Nearest }

    public sealed class Foe
    {
        public string Key, Name, Text;
        public float Health, Speed, Damage, Reach, Height, Radius, Pause, Climb = 1.6f;
        public int Xp, Wax, From;
        public float Weight;
        public Aim Aim;
        public bool Boss, Fly;
        /// Digs: walks under the ground. Rises: gets up once. Helmet: what it takes to knock it off.
        public bool Digs, Rises;
        public float Helmet;
        public int Land = -1;
    }

    public static class Content
    {
        static Mod M(Stat s, float a) => new Mod(s, a);
        static Upgrade U(string name, int price, string text, Action<Weapon> f) => new Upgrade { Name = name, Price = price, Text = text, Apply = f };

        public static readonly Weapon[] Weapons =
        {
            new Weapon { Key = "pistol", Name = "Tallow Pistol", Text = "Never runs out. Aim for the wick.", Kind = Fire.Shot, Mag = 8, Reserve = -1, Damage = 24, Rate = 4.6f, Reload = 1.15f, Spread = 0.5f, Range = 60, Kick = 1f, Knock = 0.8f, Upgrades = new[]
            {
                U("Longer barrel", 90, "+50% damage", w => w.Damage *= 1.5f), U("Twin chamber", 140, "Holds 16 shots", w => w.Mag = 16), U("Lit tip", 220, "Shots set the Hollow on fire", w => w.Burn = 0.45f)
            } },
            new Weapon { Key = "snuffer", Name = "Snuffer", Text = "Quiet, quick and always ready.", Kind = Fire.Melee, Mag = 0, Damage = 52, Rate = 1.9f, Range = 2.7f, Kick = 1.2f, Knock = 4f, Upgrades = new[]
            {
                U("Weighted cone", 80, "+45% damage", w => w.Damage *= 1.45f), U("Long handle", 120, "Reaches further", w => w.Range = 3.7f), U("Quick wrist", 180, "Swings 40% faster", w => w.Rate *= 1.4f)
            } },
            new Weapon { Key = "shotgun", Name = "Bellows Shotgun", Text = "Clears a doorway in one breath.", Kind = Fire.Shot, Price = 180, AmmoPrice = 30, Mag = 4, Reserve = 40, Pellets = 9, Damage = 13, Rate = 1.35f, Reload = 1.9f, Spread = 5f, Range = 26, Kick = 3f, Knock = 3f, Upgrades = new[]
            {
                U("Packed shot", 150, "13 pellets per shot", w => w.Pellets = 13), U("Deep bellows", 190, "Holds 8 shells", w => w.Mag = 8), U("Gale", 260, "Throws the Hollow back", w => { w.Knock = 9f; w.Damage *= 1.2f; })
            } },
            new Weapon { Key = "repeater", Name = "Wick Repeater", Text = "Spits needles as fast as you can feed it.", Kind = Fire.Shot, Price = 320, AmmoPrice = 45, Mag = 40, Reserve = 240, Damage = 13, Rate = 11f, Reload = 2.2f, Spread = 2.2f, Range = 45, Kick = 0.5f, Knock = 0.5f, Auto = true, Upgrades = new[]
            {
                U("Second drum", 200, "Holds 70 needles", w => w.Mag = 70), U("Straight needles", 180, "Half the spread, +25% damage", w => { w.Spread *= 0.5f; w.Damage *= 1.25f; }), U("Hot drum", 300, "Fires 30% faster", w => w.Rate *= 1.3f)
            } },
            new Weapon { Key = "crossbow", Name = "Taper Crossbow", Text = "A burning bolt that goes through a whole line.", Kind = Fire.Bolt, Price = 380, AmmoPrice = 40, Mag = 1, Reserve = 32, Damage = 190, Rate = 2f, Reload = 1.15f, Spread = 0f, Range = 80, Kick = 2f, Knock = 5f, Burn = 0.6f, Upgrades = new[]
            {
                U("Steel limbs", 220, "+60% damage", w => w.Damage *= 1.6f), U("Double string", 240, "Holds 3 bolts", w => w.Mag = 3), U("Powder tip", 320, "Bolts explode where they stop", w => w.Blast = 3f)
            } },
            new Weapon { Key = "hammer", Name = "Bell Hammer", Text = "Slow, heavy, and everything around it falls.", Kind = Fire.Melee, Price = 420, Mag = 0, Damage = 130, Rate = 0.95f, Range = 3.4f, Kick = 3f, Knock = 9f, Upgrades = new[]
            {
                U("Heavier bell", 220, "+50% damage", w => w.Damage *= 1.5f), U("Toll", 280, "Each swing shakes the ground around you", w => w.Blast = 3.6f), U("Oiled grip", 240, "Swings 45% faster", w => w.Rate *= 1.45f)
            } },
            new Weapon { Key = "thrower", Name = "Oil Breath", Text = "A river of fire. Short, but nothing crosses it.", Kind = Fire.Flame, Price = 520, AmmoPrice = 60, Mag = 100, Reserve = 400, Damage = 8, Rate = 18f, Reload = 2.4f, Spread = 7f, Range = 9f, Kick = 0.15f, Burn = 0.5f, Auto = true, Upgrades = new[]
            {
                U("Wide mouth", 240, "Reaches 13 metres", w => w.Range = 13f), U("Thick oil", 280, "+60% damage", w => w.Damage *= 1.6f), U("Big tank", 220, "Holds 180 oil", w => w.Mag = 180)
            } },
            new Weapon { Key = "launcher", Name = "Lantern Mortar", Text = "Lobs a lit lantern into the thick of them.", Kind = Fire.Lob, Price = 640, AmmoPrice = 70, Mag = 3, Reserve = 24, Damage = 150, Rate = 1.4f, Reload = 2.6f, Spread = 0.4f, Range = 60, Kick = 3f, Knock = 7f, Blast = 4.2f, Burn = 0.5f, Upgrades = new[]
            {
                U("Bigger lanterns", 280, "Blast 40% wider", w => w.Blast *= 1.4f), U("Rack of six", 260, "Holds 6 lanterns", w => w.Mag = 6), U("White fire", 340, "+60% damage", w => w.Damage *= 1.6f)
            } },
            new Weapon { Key = "censer", Name = "Ghost Censer", Text = "Its smoke chills what it does not break.", Kind = Fire.Melee, Price = 560, Mag = 0, Damage = 64, Rate = 2.3f, Range = 4.6f, Kick = 1f, Knock = 2f, Upgrades = new[]
            {
                U("Spiked shell", 240, "+50% damage", w => w.Damage *= 1.5f), U("Longer chain", 220, "Reaches 6 metres", w => w.Range = 6f), U("Green flame", 320, "Sets the Hollow on fire", w => w.Burn = 0.8f)
            } }
        };

        public static int WeaponIndex(string key) { for (int i = 0; i < Weapons.Length; i++) if (Weapons[i].Key == key) return i; return -1; }

        static Skill S(string key, string name, int max, string text, params Mod[] mods) => new Skill { Key = key, Name = name, Max = max, Text = text, Mods = mods };

        public static readonly Skill[] Skills =
        {
            S("grit", "Hard Tallow", 5, "+12% damage", M(Stat.Damage, 0.12f)),
            S("haste", "Quick Fingers", 5, "+10% fire rate", M(Stat.FireRate, 0.10f)),
            S("reload", "Practiced Hands", 4, "Reload 15% faster", M(Stat.Reload, 0.15f)),
            S("mag", "Deep Pockets", 4, "+20% shots before reloading", M(Stat.Mag, 0.20f)),
            S("reserve", "Full Satchel", 3, "+30% ammunition carried", M(Stat.Reserve, 0.30f)),
            S("crit", "Lucky Spark", 5, "+6% critical chance", M(Stat.Crit, 0.06f)),
            S("critpower", "Bright Spark", 4, "Critical hits do +35% more", M(Stat.CritPower, 0.35f)),
            S("head", "Wick Cutter", 4, "Headshots do +25% more", M(Stat.Head, 0.25f)),
            S("pierce", "Clean Through", 2, "Shots go through one more Hollow", M(Stat.Pierce, 1f)),
            S("melee", "Strong Arm", 5, "+20% melee damage", M(Stat.Melee, 0.20f)),
            S("reach", "Long Step", 2, "Melee reaches 15% further", M(Stat.Reach, 0.15f)),
            S("burn", "Hot Wax", 4, "10% chance to set a target on fire", M(Stat.Burn, 0.10f)),
            S("burnpower", "Slow Burn", 4, "Fire does +30% damage", M(Stat.BurnPower, 0.30f)),
            S("chill", "Cold Draft", 3, "8% chance to slow a target", M(Stat.Chill, 0.08f)),
            S("knock", "Heavy Shot", 2, "Hits push 40% harder", M(Stat.Knock, 0.40f)),
            S("health", "Thick Skin", 5, "+20 health", M(Stat.Health, 20f)),
            S("regen", "Warm Blood", 4, "Recover 0.6 health per second", M(Stat.Regen, 0.6f)),
            S("armor", "Leather Coat", 4, "Take 8% less damage", M(Stat.Armor, 0.08f)),
            S("stamina", "Long Breath", 3, "+30 stamina", M(Stat.Stamina, 30f)),
            S("speed", "Light Feet", 4, "Move 6% faster", M(Stat.Speed, 0.06f)),
            S("jump", "Spring Heel", 2, "Jump 15% higher", M(Stat.Jump, 0.15f)),
            S("climb", "Roof Cat", 2, "Climb 40% faster", M(Stat.Climb, 0.40f)),
            S("leech", "Borrowed Warmth", 3, "Recover 1 health per kill", M(Stat.Leech, 1f)),
            S("stand", "Last Inch", 3, "+25% damage below a third of your health", M(Stat.LastStand, 0.25f)),
            S("thorns", "Hot Coat", 3, "Whoever hits you takes 40 damage", M(Stat.Thorns, 40f)),
            S("wax", "Wax Gatherer", 4, "+15% wax", M(Stat.Wax, 0.15f)),
            S("xp", "Night Reader", 4, "+12% experience", M(Stat.Xp, 0.12f)),
            S("magnet", "Drawn to Light", 2, "Pick things up from 60% further", M(Stat.Magnet, 0.60f)),
            S("price", "Haggler", 3, "The peddler charges 8% less", M(Stat.Price, 0.08f)),
            S("ammo", "Scavenger", 3, "+5% chance of ammunition per kill", M(Stat.AmmoDrop, 0.05f)),
            S("bombs", "Bomb Belt", 3, "Carry 2 more bombs", M(Stat.Bombs, 2f)),
            S("bombpower", "Black Powder", 4, "Explosions do +25% damage", M(Stat.BombPower, 0.25f)),
            S("blast", "Volatile Wax", 3, "7% chance that a kill explodes", M(Stat.KillBlast, 0.07f)),
            S("chealth", "Thicker Candle", 4, "The candle gains 80 health", M(Stat.CandleHealth, 80f)),
            S("cregen", "Slow Drip", 3, "The candle recovers 1 health per second", M(Stat.CandleRegen, 1f)),
            S("carmor", "Glass Shade", 3, "The candle takes 10% less damage", M(Stat.CandleArmor, 0.10f)),
            S("aura", "Fierce Flame", 4, "The candle burns the Hollow that touch it", M(Stat.CandleAura, 14f)),
            S("near", "By Its Light", 3, "+15% damage near the candle", M(Stat.NearCandle, 0.15f)),
            S("traps", "Tinkerer", 4, "Traps do +30% damage", M(Stat.TrapPower, 0.30f)),
            S("air", "From Above", 3, "+20% damage from a roof or in the air", M(Stat.Airborne, 0.20f)),
        };

        static Relic R(string key, string name, string text, params Mod[] mods) => new Relic { Key = key, Name = name, Text = text, Mods = mods };

        public static readonly Relic[] Relics =
        {
            R("matchbox", "Wet Matchbox", "+35% fire damage, 15% chance to set on fire", M(Stat.BurnPower, 0.35f), M(Stat.Burn, 0.15f)),
            R("tooth", "Leaper's Tooth", "+30% critical damage, +8% critical chance", M(Stat.CritPower, 0.30f), M(Stat.Crit, 0.08f)),
            R("bellrope", "Bell Rope", "Melee does +50% damage", M(Stat.Melee, 0.50f)),
            R("thimble", "Iron Thimble", "Take 15% less damage", M(Stat.Armor, 0.15f)),
            R("hourglass", "Cracked Hourglass", "+25% fire rate, 10% slower steps", M(Stat.FireRate, 0.25f), M(Stat.Speed, -0.10f)),
            R("glassheart", "Glass Heart", "+45% damage, -40 health", M(Stat.Damage, 0.45f), M(Stat.Health, -40f)),
            R("breadcrust", "Bread Crust", "+60 health", M(Stat.Health, 60f)),
            R("ledger", "Peddler's Ledger", "Everything costs 20% less", M(Stat.Price, 0.20f)),
            R("purse", "Bottomless Purse", "+40% wax", M(Stat.Wax, 0.40f)),
            R("diary", "Burnt Diary", "+30% experience", M(Stat.Xp, 0.30f)),
            R("lodestone", "Lodestone", "Wax and supplies fly to you", M(Stat.Magnet, 3f)),
            R("powderhorn", "Powder Horn", "Explosions do +60% damage", M(Stat.BombPower, 0.60f)),
            R("goosefat", "Goose Fat", "Reload 40% faster", M(Stat.Reload, 0.40f)),
            R("quiver", "Second Belt", "+50% shots before reloading", M(Stat.Mag, 0.50f)),
            R("needle", "Long Needle", "Shots go through 2 more Hollow", M(Stat.Pierce, 2f)),
            R("frostpane", "Frosted Pane", "20% chance to slow what you hit", M(Stat.Chill, 0.20f)),
            R("catskull", "Cat Skull", "Fall once and stand up again", M(Stat.Revive, 1f)),
            R("wishbone", "Wishbone", "One more card to choose from", M(Stat.Choices, 1f)),
            R("resin", "Pine Resin", "The candle gains 200 health", M(Stat.CandleHealth, 200f)),
            R("glassdome", "Glass Dome", "The candle takes 25% less damage", M(Stat.CandleArmor, 0.25f)),
            R("toolbox", "Rusty Toolbox", "2 more traps, +25% trap damage", M(Stat.TrapSlots, 2f), M(Stat.TrapPower, 0.25f)),
            R("spur", "Rider's Spur", "Move 18% faster", M(Stat.Speed, 0.18f)),
            R("leechjar", "Jar of Leeches", "Recover 2 health per kill, -20 health", M(Stat.Leech, 2f), M(Stat.Health, -20f)),
            R("crownshard", "Crown Shard", "+50% damage to bosses", M(Stat.BossPower, 0.50f)),
        };

        public static readonly Trap[] Traps =
        {
            new Trap { Key = "spikes", Name = "Spike Board", Text = "Hurts whatever walks over it.", Price = 60, Radius = 1.3f, Damage = 26, Every = 0.7f },
            new Trap { Key = "brazier", Name = "Brazier", Text = "Sets everything near it on fire.", Price = 110, Radius = 3.6f, Damage = 9, Every = 0.6f },
            new Trap { Key = "bells", Name = "Warding Bells", Text = "Their ringing slows the Hollow.", Price = 90, Radius = 5.5f, Damage = 0, Every = 0.5f },
            new Trap { Key = "lens", Name = "Burning Lens", Text = "Aims a beam at the closest Hollow.", Price = 190, Radius = 13f, Damage = 34, Every = 0.9f },
        };

        public static readonly Hero[] Heroes =
        {
            new Hero { Key = "warden", Name = "The Warden", Text = "Has kept this candle for thirty years.", Weapon = "snuffer", Unlock = "", Mods = new[] { M(Stat.CandleHealth, 60f), M(Stat.NearCandle, 0.10f) } },
            new Hero { Key = "hunter", Name = "The Hunter", Text = "Counts her shots and never misses twice.", Weapon = "crossbow", Unlock = "Reach night 4", Mods = new[] { M(Stat.Head, 0.30f), M(Stat.Speed, 0.06f), M(Stat.Health, -20f) } },
            new Hero { Key = "bellringer", Name = "The Bell Ringer", Text = "Deaf, tireless, and strong as an ox.", Weapon = "hammer", Unlock = "Snuff out 400 Hollow", Mods = new[] { M(Stat.Health, 50f), M(Stat.Melee, 0.25f), M(Stat.Speed, -0.08f) } },
            new Hero { Key = "tinker", Name = "The Tinker", Text = "Trusts machines more than people.", Weapon = "repeater", Unlock = "Build 15 traps", Mods = new[] { M(Stat.TrapPower, 0.40f), M(Stat.TrapSlots, 2f), M(Stat.Damage, -0.10f) } },
            new Hero { Key = "novice", Name = "The Novice", Text = "Too young for this. Learns fast.", Weapon = "shotgun", Unlock = "Raise the flag over the village", Mods = new[] { M(Stat.Xp, 0.35f), M(Stat.Choices, 1f), M(Stat.Health, -30f) } },
        };

        public static readonly Foe[] Foes =
        {
            new Foe { Key = "shambler", Name = "Shambler", Text = "Slow, patient, and only wants the candle.", Health = 58, Speed = 2.0f, Damage = 9, Reach = 1.2f, Height = 1.9f, Radius = 0.42f, Pause = 1.3f, Xp = 9, Wax = 4, From = 1, Weight = 10f, Aim = Aim.Candle },
            new Foe { Key = "runner", Name = "Runner", Text = "Hears you before it sees you.", Health = 38, Speed = 4.7f, Damage = 8, Reach = 1.3f, Height = 1.6f, Radius = 0.38f, Pause = 0.9f, Climb = 3.2f, Xp = 11, Wax = 4, From = 1, Weight = 4f, Aim = Aim.Player },
            new Foe { Key = "leaper", Name = "Leaper", Text = "Jumps from further than you think.", Health = 52, Speed = 3.6f, Damage = 13, Reach = 1.4f, Height = 1.0f, Radius = 0.5f, Pause = 1.6f, Climb = 4.5f, Xp = 14, Wax = 6, From = 2, Weight = 4f, Aim = Aim.Player },
            new Foe { Key = "spitter", Name = "Spitter", Text = "Keeps its distance and spits hot wax.", Health = 66, Speed = 1.9f, Damage = 11, Reach = 15f, Height = 1.8f, Radius = 0.45f, Pause = 2.6f, Xp = 16, Wax = 7, From = 3, Weight = 2.6f, Aim = Aim.Nearest },
            new Foe { Key = "bloater", Name = "Bloater", Text = "Pop it far away from anything you love.", Health = 120, Speed = 1.5f, Damage = 42, Reach = 1.7f, Height = 1.75f, Radius = 0.6f, Pause = 0.8f, Climb = 0.9f, Xp = 20, Wax = 9, From = 3, Weight = 1.8f, Aim = Aim.Candle },
            new Foe { Key = "wailer", Name = "Wailer", Text = "While she sings, the others run.", Health = 105, Speed = 2.1f, Damage = 10, Reach = 1.5f, Height = 2.0f, Radius = 0.42f, Pause = 1.2f, Climb = 2.4f, Xp = 26, Wax = 12, From = 4, Weight = 1.1f, Aim = Aim.Nearest },
            new Foe { Key = "brute", Name = "Brute", Text = "Soaks up everything. Fears the back of its own head.", Health = 460, Speed = 1.65f, Damage = 30, Reach = 2.1f, Height = 2.3f, Radius = 0.8f, Pause = 1.9f, Climb = 1.1f, Xp = 60, Wax = 30, From = 4, Weight = 0.9f, Aim = Aim.Candle },
            new Foe { Key = "king", Name = "The Gloom King", Text = "He was the first to let his candle go out.", Health = 9500, Speed = 2.0f, Damage = 34, Reach = 4.2f, Height = 3.7f, Radius = 1.3f, Pause = 2.4f, Climb = 2.2f, Xp = 900, Wax = 300, From = 6, Weight = 0f, Aim = Aim.Player, Boss = true, Land = 0 },
            new Foe { Key = "briar", Name = "Briar", Text = "Small, sharp, and never alone.", Health = 27, Speed = 4.1f, Damage = 5, Reach = 1.15f, Height = 1.15f, Radius = 0.34f, Pause = 0.9f, Climb = 4.2f, Xp = 6, Wax = 2, From = 1, Weight = 6f, Aim = Aim.Nearest, Land = 1 },
            new Foe { Key = "moth", Name = "Candle Moth", Text = "Flies over your walls and drinks the flame.", Health = 36, Speed = 3.5f, Damage = 8, Reach = 1.5f, Height = 1.5f, Radius = 0.55f, Pause = 1.2f, Xp = 13, Wax = 6, From = 2, Weight = 3f, Aim = Aim.Candle, Fly = true, Land = 1 },
            new Foe { Key = "stag", Name = "The Antlered One", Text = "He carries a candle for every name he forgot.", Health = 10200, Speed = 2.2f, Damage = 36, Reach = 4.2f, Height = 3.7f, Radius = 1.3f, Pause = 2.4f, Climb = 2.2f, Xp = 950, Wax = 320, From = 6, Weight = 0f, Aim = Aim.Player, Boss = true, Land = 1 },
            new Foe { Key = "miner", Name = "Tin Hat", Text = "Shots to the head bounce until the helmet comes off.", Health = 74, Speed = 2.2f, Damage = 12, Reach = 1.5f, Height = 1.9f, Radius = 0.44f, Pause = 1.3f, Xp = 13, Wax = 6, From = 1, Weight = 5f, Aim = Aim.Nearest, Helmet = 60f, Land = 2 },
            new Foe { Key = "mole", Name = "Burrower", Text = "Watch the dirt. It comes up where you stand.", Health = 62, Speed = 3.6f, Damage = 15, Reach = 1.5f, Height = 1.35f, Radius = 0.5f, Pause = 1.2f, Climb = 2f, Xp = 17, Wax = 8, From = 2, Weight = 2.8f, Aim = Aim.Player, Digs = true, Land = 2 },
            new Foe { Key = "foreman", Name = "The Foreman", Text = "He never told them the shift was over.", Health = 11000, Speed = 1.9f, Damage = 38, Reach = 4.2f, Height = 3.6f, Radius = 1.45f, Pause = 2.5f, Climb = 1.9f, Xp = 1000, Wax = 340, From = 6, Weight = 0f, Aim = Aim.Player, Boss = true, Land = 2 },
            new Foe { Key = "sleeper", Name = "Sleeper", Text = "Gets up once, unless you burn it or take its head.", Health = 42, Speed = 2.5f, Damage = 9, Reach = 1.3f, Height = 1.95f, Radius = 0.38f, Pause = 1.2f, Climb = 2f, Xp = 10, Wax = 4, From = 1, Weight = 6f, Aim = Aim.Nearest, Rises = true, Land = 3 },
            new Foe { Key = "mule", Name = "Pallbearer", Text = "Whatever you do to him, the box opens.", Health = 250, Speed = 1.5f, Damage = 18, Reach = 1.8f, Height = 2.0f, Radius = 0.7f, Pause = 1.7f, Climb = 1f, Xp = 34, Wax = 16, From = 3, Weight = 1.5f, Aim = Aim.Candle, Land = 3 },
            new Foe { Key = "sexton", Name = "The Sexton", Text = "He digs one more every night, just in case.", Health = 11800, Speed = 2.3f, Damage = 40, Reach = 4.4f, Height = 4.1f, Radius = 1.25f, Pause = 2.4f, Climb = 2.4f, Xp = 1050, Wax = 360, From = 6, Weight = 0f, Aim = Aim.Player, Boss = true, Land = 3 },
            new Foe { Key = "acolyte", Name = "Acolyte", Text = "Nothing near its light will die easily. Start there.", Health = 135, Speed = 2.0f, Damage = 9, Reach = 1.5f, Height = 2.05f, Radius = 0.42f, Pause = 1.4f, Climb = 2f, Xp = 28, Wax = 14, From = 2, Weight = 1.7f, Aim = Aim.Candle, Land = 4 },
            new Foe { Key = "keeper", Name = "The First Keeper", Text = "The first candle was his. So was the first dark.", Health = 15500, Speed = 2.2f, Damage = 42, Reach = 4.4f, Height = 4.3f, Radius = 1.3f, Pause = 2.2f, Climb = 2.4f, Xp = 1500, Wax = 600, From = 6, Weight = 0f, Aim = Aim.Player, Boss = true, Land = 4 },
        };

        public static int FoeIndex(string key) { for (int i = 0; i < Foes.Length; i++) if (Foes[i].Key == key) return i; return -1; }
    }
}
