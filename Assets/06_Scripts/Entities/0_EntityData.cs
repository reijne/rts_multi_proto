using UnityEngine;

public enum EntityActor
{
    enemy,
    player,
}

[CreateAssetMenu(
    fileName = "EntityData",
    menuName = "Scriptable Objects/EntityData"
)]
public class EntityData : ScriptableObject
{
    [SerializeField]
    private EntityActor actor = EntityActor.enemy;

    public EntityActor Actor => actor;

    [Tooltip("What the player calls it.")]
    [SerializeField]
    private string displayName = "";
    public string DisplayName => displayName;

    [Tooltip("What it is good at, for the player.")]
    [TextArea]
    [SerializeField]
    private string description = "";
    public string Description => description;

    [SerializeField]
    private Sprite icon;
    public Sprite Icon => icon;

    [Tooltip("The key that selects all buildings of this type.")]
    [SerializeField]
    private GameKey selectKey = GameKey.None;
    public GameKey SelectKey => selectKey;

    [Tooltip("Selected by the key that goes to the base, like a town center.")]
    [SerializeField]
    private bool isHome = false;
    public bool IsHome => isHome;

    [Tooltip("When the player selects it.")]
    [SerializeField]
    private Sound selectSound = Sound.None;
    public Sound SelectSound => selectSound;

    [Tooltip("What it says when the player selects it.")]
    [SerializeField]
    private Sound selectVoice = Sound.None;
    public Sound SelectVoice => selectVoice;

    [Tooltip("What it says when it gets an order.")]
    [SerializeField]
    private Sound orderVoice = Sound.None;
    public Sound OrderVoice => orderVoice;

    [Tooltip("What the player hears when the enemy sends it.")]
    [SerializeField]
    private Sound newsVoice = Sound.None;
    public Sound NewsVoice => newsVoice;

    [Tooltip("The tune for when the enemy sends it.")]
    [SerializeField]
    private Sound attackMusic = Sound.None;
    public Sound AttackMusic => attackMusic;

    [Tooltip("How far it lifts the fog of war, in meters.")]
    [SerializeField]
    private float visionRange = 18f;
    public float VisionRange => visionRange;
}
