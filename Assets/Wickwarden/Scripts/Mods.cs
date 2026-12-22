using System.Collections.Generic;
using UnityEngine;
using Wick.Core;

/// How bonuses are drawn and written.
public static class Mods
{
    static readonly Dictionary<string, string> icons = new()
    {
        ["grit"] = "power", ["haste"] = "rate", ["reload"] = "reload", ["mag"] = "mag", ["reserve"] = "bag", ["crit"] = "crit", ["critpower"] = "spark", ["head"] = "head", ["pierce"] = "pierce", ["melee"] = "melee",
        ["reach"] = "reach", ["burn"] = "flame", ["burnpower"] = "flame2", ["chill"] = "chill", ["knock"] = "knock", ["health"] = "heart", ["regen"] = "regen", ["armor"] = "shield", ["stamina"] = "lungs", ["speed"] = "boot",
        ["jump"] = "jump", ["climb"] = "climb", ["leech"] = "leech", ["stand"] = "stand", ["thorns"] = "thorns", ["wax"] = "coin", ["xp"] = "book", ["magnet"] = "magnet", ["price"] = "tag", ["ammo"] = "crate",
        ["bombs"] = "bomb", ["bombpower"] = "blast", ["blast"] = "skull", ["chealth"] = "candle", ["cregen"] = "candledrip", ["carmor"] = "candleshield", ["aura"] = "aura", ["near"] = "near", ["traps"] = "trap", ["air"] = "air"
    };

    static readonly Dictionary<string, string> relics = new()
    {
        ["matchbox"] = "match", ["tooth"] = "tooth", ["bellrope"] = "bell", ["thimble"] = "thimble", ["hourglass"] = "hour", ["glassheart"] = "heart", ["breadcrust"] = "bread", ["ledger"] = "book", ["purse"] = "coin", ["diary"] = "flame",
        ["lodestone"] = "magnet", ["powderhorn"] = "horn", ["goosefat"] = "resin", ["quiver"] = "mag", ["needle"] = "needle", ["frostpane"] = "pane", ["catskull"] = "cat", ["wishbone"] = "wish", ["resin"] = "candledrip", ["glassdome"] = "dome",
        ["toolbox"] = "tools", ["spur"] = "spur", ["leechjar"] = "jar", ["crownshard"] = "shard"
    };

    public static string Icon(string skill) => "i_" + icons[skill];
    public static string RelicIcon(string relic) => "i_" + relics[relic];

    public static Color Tone(Stat s) => s switch
    {
        >= Stat.CandleHealth and <= Stat.TrapSlots => Theme.Wax,
        >= Stat.Health and <= Stat.Revive => Theme.Moss,
        >= Stat.Wax and <= Stat.AmmoDrop => Theme.Moon,
        _ => Theme.Blood
    };

    public static string Text(Mod m)
    {
        string name = m.Stat switch { Stat.CandleHealth => "candle health", Stat.NearCandle => "damage near the candle", Stat.Head => "headshot damage", Stat.Speed => "speed", Stat.Health => "health", Stat.Melee => "melee damage", Stat.TrapPower => "trap damage", Stat.TrapSlots => "more traps", Stat.Damage => "damage", Stat.Xp => "experience", Stat.Choices => "more card", _ => m.Stat.ToString() };
        bool whole = Mathf.Abs(m.Amount) >= 1f;
        return (m.Amount > 0f ? "+" : "") + (whole ? m.Amount.ToString("0") : Mathf.RoundToInt(m.Amount * 100f) + "%") + " " + Loc.T(name);
    }
}
