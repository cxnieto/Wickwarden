using System;
using System.Collections.Generic;

namespace Wick.Core
{
    [Serializable]
    public sealed class Arm
    {
        public string key;
        public int mag, reserve, upgrades;
    }

    [Serializable]
    public sealed class Placed
    {
        public string key;
        public float x, z, turn;
    }

    /// One attempt at saving the village. Everything here can be saved between nights and picked up again.
    [Serializable]
    public sealed class RunState
    {
        public bool active;
        public string hero = "warden";
        public int map;
        /// 0 story, 1 endless horde, 2 night of the day, 3 bosses only.
        public int mode, stage, twist;
        public int night = 1, wax = 60, xp, level = 1, points, bombs = 2, kills, revives, rerolls, relicsOwed, seed = 1;
        public float health = -1f, candle = -1f, time;
        public bool flagged;
        public List<Arm> arms = new List<Arm>();
        public List<int> skills = new List<int>();
        public List<string> relics = new List<string>();
        public List<Placed> traps = new List<Placed>();
    }

    public sealed class Run
    {
        public const float BaseHealth = 100f, BaseCandle = 420f, BaseStamina = 100f;
        public const int BaseBombs = 4, BaseTraps = 6, BombPrice = 25, HealPrice = 35, MendPrice = 45;

        public readonly RunState S;
        public readonly Sheet Sheet = new Sheet();
        public readonly Hero Hero;
        readonly Dictionary<string, Weapon> built = new Dictionary<string, Weapon>();
        Dice dice;

        public Run(RunState s)
        {
            S = s;
            dice = new Dice((uint)(s.seed + s.night * 31 + s.level * 7 + 1));
            Hero = Array.Find(Content.Heroes, h => h.Key == s.hero) ?? Content.Heroes[0];
            while (s.skills.Count < Content.Skills.Length) s.skills.Add(0);
            if (s.arms.Count == 0)
            {
                Give("pistol");
                Give(Hero.Weapon);
            }
            Refresh();
            if (s.health < 0f) s.health = MaxHealth;
            if (s.candle < 0f) s.candle = MaxCandle;
        }

        public static RunState Fresh(string hero, int seed, int map = 0, int mode = 0)
        {
            var s = new RunState { active = true, hero = hero, seed = seed, map = map, mode = mode };
            if (mode != Mode.Bosses) return s;
            s.map = 0;
            s.night = 3;
            s.wax = 650;
            s.points = 6;
            s.relicsOwed = 2;
            s.bombs = 4;
            return s;
        }

        /// Everybody gets the same warden, place, trick and things on the same day.
        public static RunState Daily(int day)
        {
            var d = new Dice((uint)day * 2654435761u + 17u);
            for (int i = 0; i < 5; i++) d.Range(9);
            var s = new RunState { active = true, seed = day, mode = Mode.Daily, map = d.Range(Land.All.Length), hero = Content.Heroes[d.Range(Content.Heroes.Length)].Key, night = 3 + d.Range(3), wax = 260, bombs = 3, points = 5 };
            s.twist = 1 + d.Range(Mode.Twists.Length - 1);
            var guns = new List<Weapon>();
            foreach (var w in Content.Weapons) if (w.Price > 0 && !w.Melee) guns.Add(w);
            var gun = guns[d.Range(guns.Count)];
            s.arms.Add(new Arm { key = "pistol", mag = Content.Weapons[Content.WeaponIndex("pistol")].Mag });
            string own = Array.Find(Content.Heroes, h => h.Key == s.hero).Weapon;
            if (own != "pistol") { var w = Content.Weapons[Content.WeaponIndex(own)]; s.arms.Add(new Arm { key = own, mag = w.Mag, reserve = Math.Max(0, w.Reserve) }); }
            if (gun.Key != own) s.arms.Add(new Arm { key = gun.Key, mag = gun.Mag, reserve = Math.Max(0, gun.Reserve) });
            for (int i = 0; i < 2; i++)
            {
                string k;
                do k = Content.Relics[d.Range(Content.Relics.Length)].Key; while (s.relics.Contains(k));
                s.relics.Add(k);
            }
            return s;
        }

        /// What a Night of the Day is worth: mostly who you put down, then how well you kept things.
        public int Score(int kills, int heads, bool won) => kills * 10 + heads * 5 + (won ? 1000 + (int)(1000f * S.candle / MaxCandle) + (int)(500f * S.health / MaxHealth) : 0);

        /// On the road: what you built stays behind, and the peddler pays you all of it.
        public void Travel(int map)
        {
            foreach (var p in S.traps) { var t = Array.Find(Content.Traps, q => q.Key == p.key); if (t != null) S.wax += Price(t.Price); }
            S.traps.Clear();
            S.map = map;
            S.candle = MaxCandle;
            S.health = MaxHealth;
        }

        /// The endless horde has no mornings: an hour goes by, and that is all you get.
        public bool Hour()
        {
            S.wax += 50 + S.night * 10;
            S.night++;
            S.candle = Math.Min(MaxCandle, S.candle + MaxCandle * 0.12f);
            Heal(MaxHealth * 0.2f);
            Ammo(0.2f);
            if (S.night % 2 == 0) return false;
            S.relicsOwed++;
            S.rerolls = 1;
            return true;
        }

        public void Refresh()
        {
            Sheet.Clear();
            Sheet.Add(Hero.Mods);
            for (int i = 0; i < Content.Skills.Length; i++) if (S.skills[i] > 0) Sheet.Add(Content.Skills[i].Mods, S.skills[i]);
            foreach (string k in S.relics) { var r = Array.Find(Content.Relics, q => q.Key == k); if (r != null) Sheet.Add(r.Mods); }
        }

        // ---- what the numbers come to -------------------------------------------------

        public float MaxHealth => Math.Max(20f, BaseHealth + Sheet[Stat.Health]);
        public float MaxCandle => (BaseCandle + Sheet[Stat.CandleHealth]) * (S.twist == Mode.ThinWax ? 0.6f : 1f);
        public float MaxStamina => BaseStamina + Sheet[Stat.Stamina];
        public int MaxBombs => BaseBombs + (int)Sheet[Stat.Bombs];
        public int MaxTraps => BaseTraps + (int)Sheet[Stat.TrapSlots];
        public int Price(int full) => Math.Max(1, (int)Math.Round(full * (1f - Math.Min(0.5f, Sheet[Stat.Price]))));

        public Arm Find(string key) => S.arms.Find(a => a.key == key);

        public Weapon Weapon(string key)
        {
            if (built.TryGetValue(key, out var w)) return w;
            var b = Content.Weapons[Content.WeaponIndex(key)];
            w = new Weapon { Key = b.Key, Name = b.Name, Text = b.Text, Kind = b.Kind, Price = b.Price, Mag = b.Mag, Reserve = b.Reserve, Pellets = b.Pellets, AmmoPrice = b.AmmoPrice, Damage = b.Damage, Rate = b.Rate, Reload = b.Reload, Spread = b.Spread, Range = b.Range, Kick = b.Kick, Knock = b.Knock, Burn = b.Burn, Blast = b.Blast, Auto = b.Auto, Upgrades = b.Upgrades };
            var arm = Find(key);
            if (arm != null) for (int i = 0; i < b.Upgrades.Length; i++) if ((arm.upgrades & 1 << i) != 0) b.Upgrades[i].Apply(w);
            return built[key] = w;
        }

        public int MagSize(Weapon w) => w.Mag <= 1 ? w.Mag + (w.Mag == 1 && Sheet[Stat.Mag] >= 0.5f ? 1 : 0) : (int)Math.Round(w.Mag * Sheet.Scale(Stat.Mag));
        public int ReserveSize(Weapon w) => w.Reserve < 0 ? -1 : (int)Math.Round(w.Reserve * Sheet.Scale(Stat.Reserve));
        public float Rate(Weapon w) => w.Rate * Sheet.Scale(Stat.FireRate);
        public float ReloadTime(Weapon w) => w.Reload / Sheet.Scale(Stat.Reload);

        /// One hit before armour: head, critical, height and light all stack on the weapon's damage.
        public float Hit(Weapon w, bool head, bool boss, bool nearCandle, bool high, out bool crit)
        {
            float d = w.Damage * Sheet.Scale(Stat.Damage);
            if (w.Melee) d *= Sheet.Scale(Stat.Melee);
            if (w.Kind == Fire.Lob) d *= Sheet.Scale(Stat.BombPower);
            if (head) d *= 2f + Sheet[Stat.Head];
            if (S.twist == Mode.Glass) d *= 1.8f;
            crit = dice.Chance(0.04f + Sheet[Stat.Crit]);
            if (crit) d *= 1.8f + Sheet[Stat.CritPower];
            if (boss) d *= Sheet.Scale(Stat.BossPower);
            if (nearCandle) d *= Sheet.Scale(Stat.NearCandle);
            if (high) d *= Sheet.Scale(Stat.Airborne);
            if (S.health < MaxHealth / 3f) d *= Sheet.Scale(Stat.LastStand);
            return d;
        }

        public bool Roll(float chance) => dice.Chance(chance);

        // ---- damage and recovery ------------------------------------------------------

        /// Returns true when the warden falls for good.
        public bool Hurt(float amount)
        {
            if (S.twist == Mode.Glass) amount *= 1.8f;
            S.health -= amount * (1f - Math.Min(0.7f, Sheet[Stat.Armor]));
            if (S.health > 0f) return false;
            if (S.revives < (int)Sheet[Stat.Revive])
            {
                S.revives++;
                S.health = MaxHealth * 0.6f;
                return false;
            }
            S.health = 0f;
            return true;
        }

        public bool HurtCandle(float amount)
        {
            S.candle = Math.Max(0f, S.candle - amount * (1f - Math.Min(0.7f, Sheet[Stat.CandleArmor])));
            return S.candle <= 0f;
        }

        public void Tick(float dt)
        {
            S.time += dt;
            if (S.health > 0f) S.health = Math.Min(MaxHealth, S.health + Sheet[Stat.Regen] * dt);
            if (S.candle > 0f) S.candle = Math.Min(MaxCandle, S.candle + Sheet[Stat.CandleRegen] * dt);
        }

        public void Heal(float amount) => S.health = Math.Min(MaxHealth, S.health + amount);

        // ---- experience ---------------------------------------------------------------

        public static int Need(int level) => 100 + 60 * (level - 1);

        public int Kill(Foe f, bool elite)
        {
            S.kills++;
            S.wax += (int)Math.Ceiling(f.Wax * (elite ? 4 : 1) * Sheet.Scale(Stat.Wax) * 0.4f);
            if (Sheet[Stat.Leech] > 0f) Heal(Sheet[Stat.Leech]);
            return Learn((int)Math.Round(f.Xp * (elite ? 3 : 1) * Sheet.Scale(Stat.Xp)));
        }

        public int Learn(int amount)
        {
            int before = S.level;
            S.xp += amount;
            while (S.xp >= Need(S.level))
            {
                S.xp -= Need(S.level);
                S.level++;
                S.points++;
            }
            return S.level - before;
        }

        public List<int> SkillCards()
        {
            var open = new List<int>();
            for (int i = 0; i < Content.Skills.Length; i++) if (S.skills[i] < Content.Skills[i].Max) open.Add(i);
            var picks = new List<int>();
            int n = 3 + (int)Sheet[Stat.Choices];
            while (picks.Count < n && open.Count > 0)
            {
                int k = dice.Range(open.Count);
                picks.Add(open[k]);
                open.RemoveAt(k);
            }
            return picks;
        }

        public bool Learn(Skill skill)
        {
            int i = Array.IndexOf(Content.Skills, skill);
            if (S.points <= 0 || i < 0 || S.skills[i] >= skill.Max) return false;
            S.points--;
            S.skills[i]++;
            Gain();
            return true;
        }

        public List<Relic> RelicCards()
        {
            var open = new List<Relic>();
            foreach (var r in Content.Relics) if (!S.relics.Contains(r.Key)) open.Add(r);
            var picks = new List<Relic>();
            while (picks.Count < 3 && open.Count > 0)
            {
                int k = dice.Range(open.Count);
                picks.Add(open[k]);
                open.RemoveAt(k);
            }
            return picks;
        }

        public void Take(Relic r)
        {
            if (S.relics.Contains(r.Key)) return;
            S.relics.Add(r.Key);
            if (S.relicsOwed > 0) S.relicsOwed--;
            Gain();
        }

        /// More maximum health also fills the new part, so a card never feels empty.
        void Gain()
        {
            float h = MaxHealth, c = MaxCandle;
            Refresh();
            S.health = Math.Min(MaxHealth, S.health + Math.Max(0f, MaxHealth - h));
            S.candle = Math.Min(MaxCandle, S.candle + Math.Max(0f, MaxCandle - c));
        }

        // ---- the peddler --------------------------------------------------------------

        public void Give(string key)
        {
            if (Find(key) != null) return;
            var w = Content.Weapons[Content.WeaponIndex(key)];
            S.arms.Add(new Arm { key = key, mag = w.Mag, reserve = Math.Max(0, w.Reserve) });
        }

        bool Pay(int full)
        {
            int p = Price(full);
            if (S.wax < p) return false;
            S.wax -= p;
            return true;
        }

        public bool Buy(Weapon w)
        {
            if (Find(w.Key) != null || !Pay(w.Price)) return false;
            Give(w.Key);
            return true;
        }

        public bool BuyUpgrade(string key, int i)
        {
            var arm = Find(key);
            if (arm == null || (arm.upgrades & 1 << i) != 0 || !Pay(Content.Weapons[Content.WeaponIndex(key)].Upgrades[i].Price)) return false;
            arm.upgrades |= 1 << i;
            built.Remove(key);
            arm.mag = MagSize(Weapon(key));
            return true;
        }

        public bool BuyAmmo(string key)
        {
            var arm = Find(key);
            var w = Weapon(key);
            if (arm == null || w.Reserve <= 0 || arm.reserve >= ReserveSize(w) || !Pay(w.AmmoPrice)) return false;
            arm.reserve = ReserveSize(w);
            return true;
        }

        public bool BuyBomb() { if (S.bombs >= MaxBombs || !Pay(BombPrice)) return false; S.bombs++; return true; }
        public bool BuyHeal() { if (S.health >= MaxHealth - 0.5f || !Pay(HealPrice)) return false; Heal(MaxHealth * 0.5f); return true; }
        public bool BuyMend() { if (S.candle >= MaxCandle - 0.5f || !Pay(MendPrice)) return false; S.candle = Math.Min(MaxCandle, S.candle + MaxCandle * 0.35f); return true; }

        public bool Place(Trap t, float x, float z, float turn)
        {
            if (S.traps.Count >= MaxTraps || !Pay(t.Price)) return false;
            S.traps.Add(new Placed { key = t.Key, x = x, z = z, turn = turn });
            return true;
        }

        public void Remove(Placed p)
        {
            if (!S.traps.Remove(p)) return;
            var t = Array.Find(Content.Traps, q => q.Key == p.key);
            if (t != null) S.wax += Price(t.Price) / 2;
        }

        /// A box of supplies: a third of the reserve of every gun you own.
        public void Ammo(float share = 0.34f)
        {
            foreach (var a in S.arms)
            {
                var w = Weapon(a.key);
                if (w.Reserve > 0) a.reserve = Math.Min(ReserveSize(w), a.reserve + (int)Math.Ceiling(ReserveSize(w) * share));
            }
        }

        public bool Reload(string key)
        {
            var arm = Find(key);
            var w = Weapon(key);
            int want = MagSize(w) - arm.mag;
            if (want <= 0) return false;
            if (w.Reserve < 0) { arm.mag += want; return true; }
            int got = Math.Min(want, arm.reserve);
            arm.mag += got;
            arm.reserve -= got;
            return got > 0;
        }

        // ---- night after night --------------------------------------------------------

        public void Dawn()
        {
            S.wax += 40 + S.night * 15;
            S.night++;
            S.relicsOwed++;
            S.rerolls = 1;
            Heal(MaxHealth * 0.5f);
            S.candle = Math.Min(MaxCandle, S.candle + MaxCandle * 0.25f);
            Ammo(0.25f);
            dice = new Dice((uint)(S.seed + S.night * 31 + S.level * 7 + 1));
        }
    }
}
