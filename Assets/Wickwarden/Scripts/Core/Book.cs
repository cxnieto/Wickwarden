using System;
using System.Collections.Generic;

namespace Wick.Core
{
    /// What stays when a run ends: totals, best marks, feats and unlocked wardens.
    [Serializable]
    public sealed class Book
    {
        public int runs, wins, bestNight, bestLevel, kills, heads, burns, blasts, kings, traps, waxEarned, elites, climbs, bestKills, woods, stags, briars, moths, bestWood;
        public int Furthest => System.Math.Max(bestNight, bestWood);
        public float time, bestTime;
        public bool flawless, untouched, poor, meleeOnly, taught;
        public List<string> feats = new List<string>();
        public List<string> seenFoes = new List<string>(), seenRelics = new List<string>(), wonWith = new List<string>();

        public bool Unlocked(Hero h) => h.Key switch
        {
            "hunter" => bestNight >= 4,
            "bellringer" => kills >= 400,
            "tinker" => traps >= 15,
            "novice" => wins >= 1,
            _ => true
        };
    }

    public sealed class Feat
    {
        public string Name, Text;
        public Func<Book, bool> Done;
    }

    public static class Feats
    {
        static Feat F(string n, string t, Func<Book, bool> d) => new Feat { Name = n, Text = t, Done = d };

        public static readonly Feat[] All =
        {
            F("First Light", "See the sun come up once", b => b.Furthest >= 2),
            F("Night Shift", "Reach night 4", b => b.Furthest >= 4),
            F("The King Is Here", "Reach night 6", b => b.bestNight >= 6),
            F("Raise the Flag", "Finish the village", b => b.wins >= 1),
            F("Habit", "Finish the village 5 times", b => b.wins >= 5),
            F("Long Night", "Reach night 10", b => b.Furthest >= 10),
            F("No Morning", "Reach night 15", b => b.Furthest >= 15),
            F("Snuffed", "Snuff out 100 Hollow", b => b.kills >= 100),
            F("Undertaker", "Snuff out 1,000 Hollow", b => b.kills >= 1000),
            F("The Last Wick", "Snuff out 5,000 Hollow", b => b.kills >= 5000),
            F("Wick Cutter", "Land 200 killing headshots", b => b.heads >= 200),
            F("Bonfire", "Burn 150 Hollow to nothing", b => b.burns >= 150),
            F("Loud Neighbour", "Blow up 150 Hollow", b => b.blasts >= 150),
            F("Kingslayer", "Beat the Gloom King", b => b.kings >= 1),
            F("Dynasty", "Beat the Gloom King 10 times", b => b.kings >= 10),
            F("Home Improvement", "Build 25 traps", b => b.traps >= 25),
            F("Rich in Wax", "Earn 10,000 wax", b => b.waxEarned >= 10000),
            F("Big Game", "Snuff out 25 golden Hollow", b => b.elites >= 25),
            F("Roof Cat", "Climb 50 walls", b => b.climbs >= 50),
            F("Well Read", "Reach level 20 in one run", b => b.bestLevel >= 20),
            F("Not a Scratch", "Finish a night from the third on without being hurt", b => b.untouched),
            F("Steady Flame", "Finish a night from the third on with the candle untouched", b => b.flawless),
            F("Old Ways", "Finish a night from the third on using only melee", b => b.meleeOnly),
            F("Full House", "Finish the village with every warden", b => b.wonWith.Count >= Content.Heroes.Length),
            F("Out of the Woods", "Finish the Old Wood", b => b.woods >= 1),
            F("Firewood", "Snuff out 200 Briars", b => b.briars >= 200),
            F("Lights Off", "Bring down 100 Candle Moths", b => b.moths >= 100),
        };

        public static List<Feat> Check(Book b)
        {
            var l = new List<Feat>();
            foreach (var f in All)
                if (!b.feats.Contains(f.Name) && f.Done(b)) { b.feats.Add(f.Name); l.Add(f); }
            return l;
        }
    }
}
