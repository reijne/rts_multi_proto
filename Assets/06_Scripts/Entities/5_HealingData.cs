using UnityEngine;

[CreateAssetMenu(
    fileName = "HealingData",
    menuName = "Scriptable Objects/HealingData"
)]
public class HealingData : ScriptableObject
{
    [Tooltip("How much health one spell gives back.")]
    [SerializeField]
    private float amount = 10f;
    public float Amount => amount;

    [SerializeField]
    private float cooldown = 1.5f;
    public float Cooldown => cooldown;

    [SerializeField]
    private float range = 7f;
    public float Range => range;

    [Tooltip("Walks to allies that fight this close.")]
    [SerializeField]
    private int vision = 14;
    public int Vision => vision;

    [Tooltip(
        "How far it leaves its place for somebody who is wounded, and not fighting."
    )]
    [SerializeField]
    private float stepsToWounded = 4f;
    public float StepsToWounded => stepsToWounded;

    [SerializeField]
    private Sound sound = Sound.None;
    public Sound Sound => sound;

    [Tooltip("Appears on the unit that is healed.")]
    [SerializeField]
    private GameObject effectPrefab;
    public GameObject EffectPrefab => effectPrefab;
}
