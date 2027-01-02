using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Shows one control group: its number, what is in it, and how many.
/// </summary>
public class ControlGroupButton : InterfaceButton
{
    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI number;

    [SerializeField]
    TextMeshProUGUI amount;

    [Tooltip("Visible while the whole group is selected.")]
    [SerializeField]
    GameObject selectedFrame;

    readonly Dictionary<EntityData, int> amounts =
        new Dictionary<EntityData, int>();

    ControlGroups groups;
    int index;

    public void Setup(ControlGroups groups, int index)
    {
        this.groups = groups;
        this.index = index;
        number.text = ControlGroups.GetNumber(index).ToString();
    }

    public void Show(List<Entity> group)
    {
        gameObject.SetActive(group.Count > 0);
        if (group.Count == 0)
            return;

        icon.sprite = getMostCommon(group).Icon;
        amount.text = group.Count.ToString();
        selectedFrame.SetActive(group.TrueForAll(entity => entity.IsSelected));
    }

    EntityData getMostCommon(List<Entity> group)
    {
        amounts.Clear();
        EntityData mostCommon = group[0].entityData;

        foreach (Entity entity in group)
        {
            amounts.TryGetValue(entity.entityData, out int count);
            amounts[entity.entityData] = count + 1;

            if (amounts[entity.entityData] > amounts[mostCommon])
                mostCommon = entity.entityData;
        }

        return mostCommon;
    }

    public override string TooltipTitle =>
        $"Group {ControlGroups.GetNumber(index)} [{ControlGroups.GetNumber(index)}]";

    public override string TooltipText =>
        "Click to select it, and twice to go there."
        + "\nWith Shift it joins your selection."
        + "\nRight-click forgets the group.";

    protected override void press() =>
        groups.SelectGroup(index, Game.IsShiftDown);

    public override void Cancel() => groups.Forget(index);
}
