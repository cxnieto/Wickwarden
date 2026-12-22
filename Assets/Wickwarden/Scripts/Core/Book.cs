using System;
using System.Collections.Generic;

namespace Wick.Core
{
    /// What stays when a run ends: totals, best marks, feats and unlocked wardens.
    [Serializable]
    public sealed class Book
    {
        public int runs, wins, bestNight, bestLevel, kills, heads, burns, blasts, kings, traps, waxEarned, elites, climbs, bestKills, woods, stags, briars, moths, bestWood;
        public int mines, graves, naves, bestMine, bestGrave, bestNave, foremen, sextons, keepers, helmets, moles, sleepers, mules, acolytes;
        public int hours, duels, dailyWins, dailyWon, dailyDay, dailyBest;
        public float duelTime;
        public int Furthest => Math.Max(Math.Max(bestNight, bestWood), Math.Max(bestMine, Math.Max(bestGrave, bestNave)));
        public int Bosses => (kings > 0 ? 1 : 0) + (stags > 0 ? 1 : 0) + (foremen > 0 ? 1 : 0) + (sextons > 0 ? 1 : 0) + (keepers > 0 ? 1 : 0);

        /// The totals are plain fields because that is what the save file can hold; these find the right one for a place.
        public int Won(int land) => land switch { 0 => wins, 1 => woods, 2 => mines, 3 => graves, _ => naves };
        public int Best(int land) => land switch { 0 => bestNight, 1 => bestWood, 2 => bestMine, 3 => bestGrave, _ => bestNave };

        public void Win(int land)
        {
            switch (land) { case 0: wins++; break; case 1: woods++; break; case 2: mines++; break; case 3: graves++; break; default: naves++; break; }
        }

        public void Reach(int land, int night)
        {
            switch (land)
            {
                case 0: bestNight = Math.Max(bestNight, night); break;
                case 1: bestWood = Math.Max(bestWood, night); break;
                case 2: bestMine = Math.Max(bestMine, night); break;
                case 3: bestGrave = Math.Max(bestGrave, night); break;
                default: bestNave = Math.Max(bestNave, night); break;
            }
        }

        public void Down(string foe)
        {
            switch (foe)
            {
                case "king": kings++; break;
                case "stag": stags++; break;
                case "foreman": foremen++; break;
                case "sexton": sextons++; break;
                case "keeper": keepers++; break;
                case "briar": briars++; break;
                case "moth": moths++; break;
                case "mole": moles++; break;
                case "sleeper": sleepers++; break;
                case "mule": mules++; break;
                case "acolyte": acolytes++; break;
            }
        }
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
            F("Not a Scratch", "From night three on: take no damage", b => b.untouched),
            F("Steady Flame", "From night three on: candle untouched", b => b.flawless),
            F("Old Ways", "From night three on: melee only", b => b.meleeOnly),
            F("Full House", "Finish the village with every warden", b => b.wonWith.Count >= Content.Heroes.Length),
            F("Out of the Woods", "Finish the Old Wood", b => b.woods >= 1),
            F("Firewood", "Snuff out 200 Briars", b => b.briars >= 200),
            F("Lights Off", "Bring down 100 Candle Moths", b => b.moths >= 100),
            F("Clocking Out", "Finish the Deep Mine", b => b.mines >= 1),
            F("Hats Off", "Knock off 100 helmets", b => b.helmets >= 100),
            F("Pest Control", "Put down 100 Burrowers", b => b.moles >= 100),
            F("Rest in Peace", "Finish the Hill of Names", b => b.graves >= 1),
            F("And Stay Down", "Put 150 Sleepers back to sleep", b => b.sleepers >= 150),
            F("Special Delivery", "Stop 40 Pallbearers", b => b.mules >= 40),
            F("Five Candles", "Finish the Last Cathedral", b => b.naves >= 1),
            F("Lights Out in Church", "Snuff out 60 Acolytes", b => b.acolytes >= 60),
            F("Who Is Who", "Beat all five bosses", b => b.Bosses >= 5),
            F("Guest List", "Beat the five of them in one go", b => b.duels >= 1),
            F("All Night Long", "Last 10 hours in the Endless Horde", b => b.hours >= 10),
            F("Night of the Day", "Win a Night of the Day", b => b.dailyWins >= 1),
            F("Regular", "Win seven Nights of the Day", b => b.dailyWins >= 7),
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
