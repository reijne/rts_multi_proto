using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
///     Groups of units and buildings behind the number keys.
///     Ctrl or the plus makes a group of the selection, and the number alone
///     selects it.
/// </summary>
public class ControlGroups : MonoBehaviour
{
    [Tooltip("One for each of the keys 1 to 9 and 0.")]
    [SerializeField]
    ControlGroupButton[] buttons;

    [Tooltip("The plus, only there when it can make a new group.")]
    [SerializeField]
    NewGroupButton newGroup;

    readonly List<Entity>[] groups = new List<Entity>[10];
    readonly DoublePress[] doublePresses = new DoublePress[10];

    void Awake()
    {
        for (int i = 0; i < groups.Length; i++)
        {
            groups[i] = new List<Entity>();
            doublePresses[i] = new DoublePress();
            buttons[i].Setup(this, i);
        }
    }

    void Update()
    {
        for (int i = 0; i < groups.Length; i++)
        {
            groups[i].RemoveAll(entity => entity == null || !entity.IsEnabled);

            if (
                Game.IsPlaying
                && Input.GetKeyDown(KeyCode.Alpha0 + GetNumber(i))
            )
                handleKey(i);

            buttons[i].Show(groups[i]);
        }

        newGroup.Show(this, findFree());
    }

    /// <summary> The 0 is the last one, like on the keyboard. </summary>
    public static int GetNumber(int index) => (index + 1) % 10;

    // Ctrl always works, when a browser does not take it.
    static bool isMakingGroup =>
        GameKeys.IsHeld(GameKey.MakeGroup) || Game.IsControlDown;

    /// <returns>
    ///     The place for a group of the selected units, or -1 when they are one
    ///     already, and when there is nothing to make a group of.
    /// </returns>
    int findFree()
    {
        IReadOnlyList<Entity> selection = EntityController.singleton.Selection;
        if (
            selection.All(entity => entity.IsBuilding)
            || Array.Exists(groups, group => isSelected(group, selection))
        )
            return -1;

        return Array.FindIndex(groups, group => group.Count == 0);
    }

    static bool isSelected(
        List<Entity> group,
        IReadOnlyList<Entity> selection
    ) =>
        group.Count == selection.Count
        && group.TrueForAll(entity => entity.IsSelected);

    void handleKey(int index)
    {
        if (isMakingGroup)
            Assign(index, Game.IsShiftDown);
        else
            SelectGroup(index, Game.IsShiftDown);
    }

    /// <summary> Make the selection this group. </summary>
    /// <param name="keepCurrent"> Add the selection to the group instead. </param>
    public void Assign(int index, bool keepCurrent)
    {
        List<Entity> group = groups[index];
        if (!keepCurrent)
            group.Clear();

        foreach (Entity entity in EntityController.singleton.Selection)
            if (!group.Contains(entity))
                group.Add(entity);
    }

    /// <summary> The units stay, but the number is free again. </summary>
    public void Forget(int index) => groups[index].Clear();

    /// <summary> Select a group, doing that twice also moves the camera there. </summary>
    /// <param name="keepCurrent"> Add the group to what is selected. </param>
    public void SelectGroup(int index, bool keepCurrent)
    {
        List<Entity> group = groups[index];
        if (group.Count == 0)
            return;

        EntityController.singleton.Select(group, keepCurrent);

        if (doublePresses[index].Press())
            CameraController.singleton.LookAt(group);
    }
}
