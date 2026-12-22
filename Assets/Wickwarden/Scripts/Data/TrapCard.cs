using UnityEngine;
using Wick.Core;

[CreateAssetMenu(menuName = "Wickwarden/Trap")]
public class TrapCard : ScriptableObject
{
    public Trap stats;
    public GameObject prefab;
}
