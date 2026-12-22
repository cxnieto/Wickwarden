using System;

namespace Wick.Core
{
    public enum Fire { Shot, Melee, Bolt, Flame, Lob }

    [Serializable]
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

    [Serializable]
    public sealed class Upgrade
    {
        public string Name, Text;
        public int Price;
        public Change[] Changes;

        public void Apply(Weapon w) { foreach (var c in Changes) c.Apply(w); }
    }

    public enum Part { Damage, Rate, Mag, Reload, Spread, Range, Knock, Burn, Blast, Pellets }

    /// One number of a weapon, replaced or multiplied.
    [Serializable]
    public struct Change
    {
        public Part Part;
        public bool Times;
        public float Value;

        float On(float was) => Times ? was * Value : Value;

        public void Apply(Weapon w)
        {
            switch (Part)
            {
                case Part.Damage: w.Damage = On(w.Damage); break;
                case Part.Rate: w.Rate = On(w.Rate); break;
                case Part.Mag: w.Mag = (int)On(w.Mag); break;
                case Part.Reload: w.Reload = On(w.Reload); break;
                case Part.Spread: w.Spread = On(w.Spread); break;
                case Part.Range: w.Range = On(w.Range); break;
                case Part.Knock: w.Knock = On(w.Knock); break;
                case Part.Burn: w.Burn = On(w.Burn); break;
                case Part.Blast: w.Blast = On(w.Blast); break;
                case Part.Pellets: w.Pellets = (int)On(w.Pellets); break;
            }
        }
    }

    [Serializable]
    public sealed class Skill
    {
        public string Key, Name, Text;
        public int Max;
        public Mod[] Mods;
    }

    [Serializable]
    public sealed class Relic
    {
        public string Key, Name, Text;
        public Mod[] Mods;
    }

    [Serializable]
    public sealed class Trap
    {
        public string Key, Name, Text;
        public int Price;
        public float Radius, Damage, Every;
    }

    [Serializable]
    public sealed class Hero
    {
        public string Key, Name, Text, Unlock;
        public string Weapon;
        public Mod[] Mods;
    }

    public enum Aim { Candle, Player, Nearest }

    [Serializable]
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

    /// Everything there is in the game. The numbers live in Data, one asset each; the Catalog hands them over when the game starts.
    public static class Content
    {
        public static Weapon[] Weapons { get; private set; }
        public static Skill[] Skills { get; private set; }
        public static Relic[] Relics { get; private set; }
        public static Trap[] Traps { get; private set; }
        public static Hero[] Heroes { get; private set; }
        public static Foe[] Foes { get; private set; }

        public static void Use(Weapon[] weapons, Skill[] skills, Relic[] relics, Trap[] traps, Hero[] heroes, Foe[] foes, Land[] lands)
        {
            (Weapons, Skills, Relics, Traps, Heroes, Foes) = (weapons, skills, relics, traps, heroes, foes);
            Land.Use(lands);
        }

        public static int WeaponIndex(string key) => Array.FindIndex(Weapons, w => w.Key == key);
        public static int FoeIndex(string key) => Array.FindIndex(Foes, f => f.Key == key);
    }
}
