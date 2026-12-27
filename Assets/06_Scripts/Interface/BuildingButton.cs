using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Selects all buildings of one type, with a click or with their key.
///     Doing that twice also moves the camera there.
/// </summary>
public class BuildingButton : MonoBehaviour, IPointerClickHandler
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

        if (Input.GetKeyDown(type.SelectKey))
            select();
    }

    public void OnPointerClick(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            select();
    }

    void select()
    {
        if (buildings.Count == 0)
            return;

        EntityController.singleton.Select(buildings);

        if (doublePress.Press())
            CameraController.singleton.LookAt(buildings);
    }
}
