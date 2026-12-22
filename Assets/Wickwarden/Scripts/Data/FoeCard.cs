using UnityEngine;
using Wick.Core;

[CreateAssetMenu(menuName = "Wickwarden/Hollow")]
public class FoeCard : ScriptableObject
{
    public Foe stats;
    public GameObject prefab;
}
