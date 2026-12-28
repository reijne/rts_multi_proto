using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Shows how many of one unit are in training, in all buildings together.
///     A click selects those buildings.
/// </summary>
public class QueueButton : InterfaceButton
{
    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI amount;

    [Tooltip("Gets smaller until the next unit comes out.")]
    [SerializeField]
    Image progress;

    SpawningData unit;
    int waiting;
    readonly List<Entity> buildings = new List<Entity>();

    public override string TooltipTitle =>
        $"{waiting} x {unit.UnitData.DisplayName}";
    public override string TooltipText =>
        $"In training at the {buildings[0].entityData.DisplayName.ToLower()}.\nClick to select it.";

    /// <summary> Start counting again. </summary>
    public void Show(SpawningData unit)
    {
        this.unit = unit;
        waiting = 0;
        buildings.Clear();
        progress.fillAmount = 1f;
        icon.sprite = unit.UnitData.Icon;
        gameObject.SetActive(true);
    }

    public void Add(Entity building, Spawning spawning, int waiting)
    {
        this.waiting += waiting;
        buildings.Add(building);
        amount.text = this.waiting.ToString();
        progress.fillAmount = Mathf.Min(
            progress.fillAmount,
            1f - spawning.GetProgress(unit)
        );
    }

    protected override void press() =>
        EntityController.singleton.Select(buildings);
}
