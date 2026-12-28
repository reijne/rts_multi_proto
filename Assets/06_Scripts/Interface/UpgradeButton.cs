using TMPro;
using UnityEngine;

/// <summary>
///     Brings the selected buildings to the next level.
/// </summary>
public class UpgradeButton : InterfaceButton
{
    [SerializeField]
    TextMeshProUGUI cost;

    [SerializeField]
    CanvasGroup group;

    TrainingPanel panel;

    // The first building that can still get better.
    Spawning building;

    public override string TooltipTitle =>
        $"Upgrade to level {building.Level + 1} [{Spawning.UpgradeKey}]";

    public override string TooltipText
    {
        get
        {
            int now = building.GetUnitsTogether(building.units[0]);
            int next = now / building.Level * (building.Level + 1);
            return UnitText.Gold(building.UpgradeCost)
                + $"\n{next} units come out together, instead of {now}.";
        }
    }

    /// <param name="building"> Nothing when there are no levels left. </param>
    public void Show(TrainingPanel panel, Spawning building)
    {
        this.panel = panel;
        this.building = building;

        gameObject.SetActive(building != null);
        if (building != null)
            showCost();
    }

    void showCost()
    {
        bool canPay = ResourceController.singleton.Gold >= building.UpgradeCost;
        cost.text = building.UpgradeCost.ToString();
        cost.color = canPay ? Color.white : TrainingButton.TooExpensive;
        group.alpha = canPay ? 1f : 0.6f;
    }

    protected override void press()
    {
        foreach (Spawning selected in panel.Buildings)
            selected.Upgrade();
    }
}
