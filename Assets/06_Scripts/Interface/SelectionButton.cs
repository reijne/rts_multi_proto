using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     One selected unit, or all selected units of one kind.
/// </summary>
public class SelectionButton : InterfaceButton
{
    [SerializeField]
    Image icon;

    [Tooltip("Hidden when it is only one.")]
    [SerializeField]
    TextMeshProUGUI amount;

    [SerializeField]
    HealthBar healthBar;

    [Tooltip("Pale while the orders are for another kind.")]
    [SerializeField]
    CanvasGroup group;

    const float paleAlpha = 0.35f;

    readonly List<Entity> units = new List<Entity>();

    EntityData kind => units[0].entityData;

    public override string TooltipTitle =>
        units.Count == 1
            ? kind.DisplayName
            : $"{units.Count} x {kind.DisplayName}";

    public override string TooltipText =>
        (
            units.Count == 1
                ? "Click to keep only this one."
                : "Click to keep only these."
        )
        + "\nCtrl+click keeps everybody of this kind."
        + "\nRight-click takes it out of the selection."
        + $"\n{GameKeys.GetName(GameKey.NextKind)} gives orders to one kind at a time.";

    /// <param name="units"> All of the same kind. </param>
    public void Show(IEnumerable<Entity> units)
    {
        this.units.Clear();
        this.units.AddRange(units);

        icon.sprite = kind.Icon;
        amount.text = this.units.Count.ToString();
        amount.enabled = this.units.Count > 1;

        float health = 0f;
        foreach (Entity unit in this.units)
            health += unit.health.Fraction / this.units.Count;
        healthBar.Show(health);
        group.alpha = EntityController.singleton.IsListening(this.units[0])
            ? 1f
            : paleAlpha;

        gameObject.SetActive(true);
    }

    protected override void press()
    {
        EntityController controller = EntityController.singleton;
        EntityData wanted = kind;

        controller.Select(
            Game.IsControlDown
                ? new List<Entity>(controller.Selection).FindAll(
                    entity => entity.entityData == wanted
                )
                : new List<Entity>(units)
        );
    }

    public override void Cancel()
    {
        EntityController.singleton.Deselect(units);
        SoundPlayer.Play(Sound.Click);
    }
}
