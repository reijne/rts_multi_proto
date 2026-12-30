using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Shows how many of one unit are in training, in all buildings together.
///     A click selects those buildings, the right button takes one unit out.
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
    readonly List<Entity> buildings = new List<Entity>();
    readonly List<Spawning> queues = new List<Spawning>();

    public int Waiting { get; private set; } = 0;

    public override string TooltipTitle =>
        $"{Waiting} x {unit.UnitData.DisplayName}";
    public override string TooltipText =>
        $"In training at the {buildings[0].entityData.DisplayName.ToLower()}."
        + $"\nClick to select it.\nRight-click takes one out, with Shift {Spawning.ManyUnits}.";

    /// <summary> Only there when some are in training. </summary>
    public void Show(SpawningData unit)
    {
        this.unit = unit;
        Waiting = 0;
        buildings.Clear();
        queues.Clear();
        float furthest = 0f;

        foreach (Entity entity in EntityController.singleton.entities)
        {
            Spawning building = entity.spawning;
            if (building == null || building.CountInQueue(unit) == 0)
                continue;

            Waiting += building.CountInQueue(unit);
            buildings.Add(entity);
            queues.Add(building);
            furthest = Mathf.Max(furthest, building.GetProgress(unit));
        }

        icon.sprite = unit.UnitData.Icon;
        amount.text = Waiting.ToString();
        progress.fillAmount = 1f - furthest;
        gameObject.SetActive(Waiting > 0);
    }

    protected override void press() =>
        EntityController.singleton.Select(buildings);

    public override void Cancel() =>
        Spawning.Cancel(queues, unit, Game.IsShiftDown);
}
