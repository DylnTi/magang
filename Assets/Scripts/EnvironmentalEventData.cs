using System;
using UnityEngine;

[Serializable]
public class EnvironmentalEventData
{
    public string eventName;
    [TextArea] public string description;
    [Min(0)] public int weight = 1;
    public int ispuChange;
    [Min(0.1f)] public float plantGrowthMultiplier = 1f;
    public bool watersAllPlants;
}