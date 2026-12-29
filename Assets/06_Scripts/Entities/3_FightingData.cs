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

    [Header("Magic and heavy attacks, optional")]
    [Tooltip("Flies to the enemy, and does the damage when it gets there.")]
    [SerializeField]
    private Projectile projectilePrefab;
    public Projectile ProjectilePrefab => projectilePrefab;

    [Tooltip("When in the attack animation the hit or the projectile comes.")]
    [SerializeField]
    private float secondsToRelease = 0f;
    public float SecondsToRelease => secondsToRelease;

    [Tooltip("Also hits all enemies this close to the target.")]
    [SerializeField]
    private float splashRadius = 0f;
    public float SplashRadius => splashRadius;

    [Tooltip("Buildings get this many times the damage.")]
    [SerializeField]
    private float buildingDamageMultiplier = 1f;
    public float BuildingDamageMultiplier => buildingDamageMultiplier;

    [Tooltip("How fast enemies still are after a hit, 1 is normal.")]
    [Range(0.1f, 1f)]
    [SerializeField]
    private float slowedSpeed = 1f;
    public float SlowedSpeed => slowedSpeed;

    [SerializeField]
    private float secondsSlowed = 3f;
    public float SecondsSlowed => secondsSlowed;

    [Tooltip("How much the camera shakes when a hit lands, in meters.")]
    [SerializeField]
    private float shake = 0f;
    public float Shake => shake;

    [Header("Sounds")]
    [Tooltip("When a projectile leaves.")]
    [SerializeField]
    private Sound releaseSound = Sound.None;
    public Sound ReleaseSound => releaseSound;

    [SerializeField]
    private Sound hitSound = Sound.FootmanHit;

    [Tooltip("When it hits a building. Nothing means the same as other hits.")]
    [SerializeField]
    private Sound buildingHitSound = Sound.HitBuilding;

    public Sound GetHitSound(Entity target) =>
        target.IsBuilding && buildingHitSound != Sound.None
            ? buildingHitSound
            : hitSound;

    [Tooltip("When it sees an enemy, and calls the others.")]
    [SerializeField]
    private Sound alarmSound = Sound.None;
    public Sound AlarmSound => alarmSound;

    [Tooltip("What it says now and then when it sees an enemy.")]
    [SerializeField]
    private Sound alarmVoice = Sound.None;
    public Sound AlarmVoice => alarmVoice;

    [Tooltip("Appears where the hit lands.")]
    [SerializeField]
    private GameObject hitEffectPrefab;
    public GameObject HitEffectPrefab => hitEffectPrefab;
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
