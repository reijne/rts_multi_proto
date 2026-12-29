using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Selects all buildings of one type, with a click or with their key.
///     Doing that twice also moves the camera there.
/// </summary>
public class BuildingButton : InterfaceButton
{
    [SerializeField]
    EntityData type;

    [Tooltip("Hidden when the player has no such building.")]
    [SerializeField]
    GameObject content;

    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI key;

    readonly List<Entity> buildings = new List<Entity>();
    readonly DoublePress doublePress = new DoublePress();

    public override string TooltipTitle =>
        $"{type.DisplayName} [{type.SelectKey}]";
    public override string TooltipText => type.Description;

    void Start()
    {
        icon.sprite = type.Icon;
        key.text = type.SelectKey.ToString();
    }

    void Update()
    {
        buildings.Clear();
        foreach (Entity entity in EntityController.singleton.entities)
            if (entity.entityData == type && entity.IsEnabled)
                buildings.Add(entity);

        content.SetActive(buildings.Count > 0);

        if (!PauseMenu.IsOpen && Input.GetKeyDown(type.SelectKey))
            press();
    }

    protected override void press()
    {
        if (buildings.Count == 0)
            return;

        EntityController.singleton.Select(buildings);

        if (doublePress.Press())
            CameraController.singleton.LookAt(buildings);
    }
}
