using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "FightingData",
    menuName = "Scriptable Objects/FightingData"
)]
public class FightingData : ScriptableObject
{
    [SerializeField]
    private Ranges ranges = new Ranges(1.5f, 10);
    public Ranges Ranges => ranges;

    [SerializeField]
    private float damage = 10f;
    public float Damage => damage;

    [SerializeField]
    private float cooldown = 1f;
    public float Cooldown => cooldown;

    [Tooltip("Allies this close join in when this unit starts a fight.")]
    [SerializeField]
    private int callDistance = 12;
    public int CallDistance => callDistance;

    [Tooltip(
        "Units that are called also call the allies around them, so the alarm spreads."
    )]
    [SerializeField]
    private bool passOnCalls = false;
    public bool PassOnCalls => passOnCalls;

    [Tooltip(
        "Give up when the enemy is this far away, or when this far from the spot to guard."
    )]
    [SerializeField]
    private float chaseDistance = 25f;
    public float ChaseDistance => chaseDistance;
}

[Serializable]
public struct Ranges
{
    public float attack;
    public int vision;

    public Ranges(float attack, int vision)
    {
        this.attack = attack;
        this.vision = vision;
    }
}
