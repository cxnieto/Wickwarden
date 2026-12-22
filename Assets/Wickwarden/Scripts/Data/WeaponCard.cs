using UnityEngine;
using Wick.Core;

[CreateAssetMenu(menuName = "Wickwarden/Weapon")]
public class WeaponCard : ScriptableObject
{
    public Weapon stats;
    public GameObject prefab;
}
