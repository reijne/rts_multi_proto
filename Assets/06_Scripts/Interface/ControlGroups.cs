using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Groups of units and buildings behind the number keys.
///     Ctrl makes a group of the selection, and the number alone selects it.
/// </summary>
public class ControlGroups : MonoBehaviour
{
    [Tooltip("One for each of the keys 1 to 9 and 0.")]
    [SerializeField]
    ControlGroupButton[] buttons;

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
                !PauseMenu.IsOpen
                && Input.GetKeyDown(KeyCode.Alpha0 + getNumber(i))
            )
                handleKey(i);

            buttons[i].Show(groups[i]);
        }
    }

    /// <summary> The 0 is the last one, like on the keyboard. </summary>
    static int getNumber(int index) => (index + 1) % 10;

    void handleKey(int index)
    {
        bool isShift =
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool isControl =
            Input.GetKey(KeyCode.LeftControl)
            || Input.GetKey(KeyCode.RightControl);

        if (isControl)
            Assign(index, isShift);
        else
            SelectGroup(index, isShift);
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
