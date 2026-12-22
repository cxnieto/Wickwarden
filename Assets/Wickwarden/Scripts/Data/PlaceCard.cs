using System;
using UnityEngine;
using Wick.Core;

public enum Weather { Clear, Fireflies, Glints, Mist, Ash }

/// The light of a place: by day, by night, and when its master walks.
[Serializable]
public class Air
{
    [Header("Horizon and fog")] public Color dayLow, nightLow, bossLow;
    [Header("Top of the sky")] public Color dayTop, nightTop, bossTop;
    [Header("Ambient light")] public Color dayAmbient, nightAmbient, bossAmbient;
    [Header("Sun and moon")] public Color sun, moon, bossMoon;
    public float sunPower = 1.25f, moonPower = 0.62f;
    [Header("How far you can see")] public float dayFog = 90f, nightFog = 52f;
    [Header("Lamps by day, red moon")] [Range(0f, 1f)] public float lampDay = 0.12f, red;
}

[CreateAssetMenu(menuName = "Wickwarden/Place")]
public class PlaceCard : ScriptableObject
{
    public Land stats;
    public Air air;
    public Weather weather;
}
