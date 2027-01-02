/// <summary>
///     Makes a group of the selected units, for somebody who does not know the
///     keys, or plays where a browser keeps those for itself.
/// </summary>
public class NewGroupButton : InterfaceButton
{
    ControlGroups groups;
    int index;

    int number => ControlGroups.GetNumber(index);

    public override string TooltipTitle =>
        $"Make a group [{GameKeys.GetName(GameKey.MakeGroup)}+{number}]";

    public override string TooltipText =>
        $"Then {number} selects these units again.";

    /// <param name="index"> The place for the group, or -1 to hide this. </param>
    public void Show(ControlGroups groups, int index)
    {
        this.groups = groups;
        this.index = index;
        gameObject.SetActive(index >= 0);
    }

    protected override void press() => groups.Assign(index, false);
}
