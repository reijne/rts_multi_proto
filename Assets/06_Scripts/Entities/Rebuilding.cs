using UnityEngine;

/// <summary>
///     The player can build this again after it is destroyed, see `Ruin`.
/// </summary>
[RequireComponent(typeof(Entity))]
public class Rebuilding : MonoBehaviour
{
    [Tooltip("How much gold it takes.")]
    [SerializeField]
    int cost = 250;

    [SerializeField]
    float seconds = 30f;

    [Tooltip("Appears when it stands again.")]
    [SerializeField]
    GameObject effectPrefab;

    public int Cost => cost;
    public float Seconds => seconds;
    public GameObject EffectPrefab => effectPrefab;
}
