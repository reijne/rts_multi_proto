using UnityEngine;

[CreateAssetMenu(
    fileName = "HealthData",
    menuName = "Scriptable Objects/HealthData"
)]
public class HealthData : ScriptableObject
{
    [SerializeField]
    private float health = 100f;
    public float Health => health;

    [SerializeField]
    private int goldReward = 0;

    // Gold the player earns for defeating this, when it is an enemy.
    public int GoldReward => goldReward;

    [SerializeField]
    private Sound deathSound = Sound.Death;
    public Sound DeathSound => deathSound;
}
