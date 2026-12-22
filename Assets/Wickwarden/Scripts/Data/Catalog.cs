using System;
using UnityEngine;
using Wick.Core;

/// The list of everything in the game. Order matters: saved games remember skills by their position here.
[CreateAssetMenu(menuName = "Wickwarden/Catalog")]
public class Catalog : ScriptableObject
{
    public PlaceCard[] places;
    public WeaponCard[] weapons;
    public FoeCard[] foes;
    public TrapCard[] traps;
    public HeroCard[] heroes;
    public SkillCard[] skills;
    public RelicCard[] relics;

    static Catalog me;

    public void Use()
    {
        me = this;
        Content.Use(Array.ConvertAll(weapons, c => c.stats), Array.ConvertAll(skills, c => c.stats), Array.ConvertAll(relics, c => c.stats), Array.ConvertAll(traps, c => c.stats),
            Array.ConvertAll(heroes, c => c.stats), Array.ConvertAll(foes, c => c.stats), Array.ConvertAll(places, c => c.stats));
    }

    public static GameObject Weapon(string key) => Array.Find(me.weapons, c => c.stats.Key == key).prefab;
    public static GameObject Foe(string key) => Array.Find(me.foes, c => c.stats.Key == key).prefab;
    public static GameObject Trap(string key) => Array.Find(me.traps, c => c.stats.Key == key).prefab;
}
