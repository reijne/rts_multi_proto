using UnityEngine;

/// <summary>
///     One kind of unit in the overview.
/// </summary>
public class UnitColumn : MonoBehaviour
{
    [SerializeField]
    UnitButton units;

    [SerializeField]
    QueueButton queue;

    /// <summary> Only there when the player has some, or trains some. </summary>
    public void Show(SpawningData unit)
    {
        units.Show(unit.UnitData);
        queue.Show(unit);
        gameObject.SetActive(units.Count > 0 || queue.Waiting > 0);
    }
}
