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
    private KeyCode selectKey = KeyCode.None;
    public KeyCode SelectKey => selectKey;

    [Tooltip("When the player selects it.")]
    [SerializeField]
    private Sound selectSound = Sound.None;
    public Sound SelectSound => selectSound;

    [Tooltip("How far it lifts the fog of war, in meters.")]
    [SerializeField]
    private float visionRange = 18f;
    public float VisionRange => visionRange;
}
