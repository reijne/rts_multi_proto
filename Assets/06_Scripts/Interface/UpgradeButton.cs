using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Brings the selected buildings to the next level.
/// </summary>
public class UpgradeButton : InterfaceButton
{
    [SerializeField]
    TextMeshProUGUI cost;

    [SerializeField]
    CanvasGroup group;

    [Tooltip("Gets smaller until the next level is ready.")]
    [SerializeField]
    Image progress;

    TrainingRow row;

    // The first building that can get better, or else one that is busy with it.
    Spawning building;

    public override string TooltipTitle =>
        $"Upgrade to level {building.Level + 1} [{GameKeys.GetName(GameKey.Upgrade)}]";

    public override string TooltipText
    {
        get
        {
            if (building.IsUpgrading)
                return $"Ready in {building.SecondsLeftToUpgrade} seconds."
                    + "\nTraining waits until then."
                    + "\nRight-click stops it and gives the gold back.";

            int now = building.GetUnitsTogether(building.units[0]);
            int next = now / building.Level * (building.Level + 1);
            return UnitText.Gold(building.UpgradeCost)
                + $"\n{next} units come out together, instead of {now}."
                + "\nTraining waits while the building gets better.";
        }
    }

    /// <param name="building"> Nothing when there are no levels left. </param>
    public void Show(TrainingRow row, Spawning building)
    {
        this.row = row;
        this.building = building;

        gameObject.SetActive(building != null);
        if (building == null)
            return;

        progress.fillAmount = building.IsUpgrading
            ? 1f - building.UpgradeProgress
            : 0f;
        showCost();
    }

    void showCost()
    {
        bool canPay =
            building.IsUpgrading
            || ResourceController.singleton.Gold >= building.UpgradeCost;
        cost.text = building.UpgradeCost.ToString();
        cost.color = canPay ? Color.white : TrainingButton.TooExpensive;
        group.alpha = canPay ? 1f : 0.6f;
    }

    protected override void press()
    {
        foreach (Spawning selected in row.Buildings)
            selected.Upgrade();
    }

    public override void Cancel()
    {
        foreach (Spawning selected in row.Buildings)
            selected.CancelUpgrade();
    }
}
