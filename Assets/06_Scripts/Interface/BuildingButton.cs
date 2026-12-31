using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Selects all buildings of one type, with a click or with their key.
///     Doing that twice also moves the camera there.
/// </summary>
public class BuildingButton
    : InterfaceButton,
        IPointerDownHandler,
        IPointerUpHandler
{
    [SerializeField]
    EntityData type;

    [Tooltip("Hidden when the player has no such building, and no ruin of it.")]
    [SerializeField]
    CanvasGroup content;

    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI key;

    readonly List<Entity> buildings = new List<Entity>();
    readonly DoublePress doublePress = new DoublePress();

    // What is left, when there is no such building anymore.
    Ruin ruin;
    bool isRuin => buildings.Count == 0 && ruin != null;

    const float ruinAlpha = 0.5f;

    public override string TooltipTitle =>
        $"{type.DisplayName} [{type.SelectKey}]";
    public override string TooltipText =>
        isRuin
            ? "Destroyed. Click to go there, and build it again."
            : type.Description + "\nHold and drag to move this button.";

    public EntityData Type => type;

    /// <summary> The buildings that this button selects. </summary>
    public IReadOnlyList<Entity> Buildings => buildings;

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

        ruin = null;
        foreach (Ruin left in Ruin.All)
            if (left.Type == type)
                ruin = left;

        content.gameObject.SetActive(buildings.Count > 0 || isRuin);
        content.alpha = isRuin ? ruinAlpha : 1f;

        if (Game.IsPlaying && Input.GetKeyDown(type.SelectKey))
            press();
    }

    public void OnPointerDown(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            BuildingButtons.singleton.Hold(this, click);
    }

    public void OnPointerUp(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            BuildingButtons.singleton.LetGo();
    }

    protected override void press()
    {
        if (isRuin)
            CameraController.singleton.LookAt(ruin.transform.position);
        if (buildings.Count == 0)
            return;

        EntityController.singleton.Select(buildings);

        if (doublePress.Press())
            CameraController.singleton.LookAt(buildings);
    }
}
