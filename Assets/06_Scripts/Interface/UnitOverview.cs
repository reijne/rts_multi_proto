using UnityEngine;

/// <summary>
///     Every kind of unit of the player: how many there are, and below that how
///     many are in training. Always visible.
/// </summary>
public class UnitOverview : MonoBehaviour
{
    [Tooltip("From left to right.")]
    [SerializeField]
    SpawningData[] kinds = { };

    [SerializeField]
    UnitColumn[] columns = { };

    void Update()
    {
        for (int i = 0; i < kinds.Length; i++)
            columns[i].Show(kinds[i]);
    }
}
