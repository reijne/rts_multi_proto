using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
///     Shows how many units the player has. A click selects all of them.
/// </summary>
public class UnitCounter : InterfaceButton
{
    [SerializeField]
    TextMeshProUGUI amount;

    List<Entity> units = new List<Entity>();

    public override string TooltipTitle =>
        units.Count == 1 ? "1 unit" : $"{units.Count} units";

    public override string TooltipText
    {
        get
        {
            IEnumerable<string> kinds = units
                .GroupBy(unit => unit.entityData)
                .OrderByDescending(kind => kind.Count())
                .Select(kind => $"{kind.Count()} x {kind.Key.DisplayName}");

            return string.Join("\n", kinds.Append("Click to select them all."));
        }
    }

    void Update()
    {
        units = EntityController.singleton.entities.FindAll(
            entity => !entity.IsBuilding && entity.IsEnabled
        );
        amount.text = units.Count.ToString();
    }

    protected override void press() => EntityController.singleton.Select(units);
}
