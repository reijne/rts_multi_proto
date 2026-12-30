using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Shows how many units of one kind the player has. A click selects them.
/// </summary>
public class UnitButton : InterfaceButton
{
    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI amount;

    [SerializeField]
    CanvasGroup group;

    // Jumps up when a new one comes out of training.
    const float biggest = 1.25f;
    const float secondsToShrink = 0.3f;

    readonly List<Entity> units = new List<Entity>();
    EntityData kind;
    float grewAt = float.NegativeInfinity;

    public int Count => units.Count;

    public override string TooltipTitle => $"{Count} x {kind.DisplayName}";
    public override string TooltipText =>
        "Click to select them all.\nWith Shift they join your selection.";

    public void Show(EntityData kind)
    {
        int before = Count;
        this.kind = kind;
        units.Clear();
        foreach (Entity entity in EntityController.singleton.entities)
            if (entity.IsEnabled && entity.entityData == kind)
                units.Add(entity);

        if (Count > before)
            grewAt = Time.time;

        icon.sprite = kind.Icon;
        amount.text = Count.ToString();
        group.alpha = Count > 0 ? 1f : 0.5f;
        transform.localScale =
            Vector3.one
            * Mathf.SmoothStep(
                biggest,
                1f,
                (Time.time - grewAt) / secondsToShrink
            );
    }

    protected override void press()
    {
        if (Count > 0)
            EntityController.singleton.Select(units, Game.IsShiftDown);
    }
}
