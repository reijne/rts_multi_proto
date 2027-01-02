using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Trains one kind of unit at the selected buildings.
/// </summary>
public class TrainingButton : InterfaceButton
{
    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI cost;

    [SerializeField]
    GameObject waiting;

    [SerializeField]
    TextMeshProUGUI waitingAmount;

    [Tooltip("Gets smaller until the next unit comes out.")]
    [SerializeField]
    Image progress;

    [SerializeField]
    CanvasGroup group;

    public static readonly Color TooExpensive = new Color(1f, 0.45f, 0.35f);

    TrainingRow row;
    SpawningData unit;
    GameKey key;

    public override string TooltipTitle =>
        $"{unit.UnitData.DisplayName} [{GameKeys.GetName(key)}]";
    public override string TooltipText =>
        UnitText.Describe(unit, row.Buildings[0].GetUnitsTogether(unit));

    public void Show(TrainingRow row, SpawningData unit, GameKey key)
    {
        this.row = row;
        this.unit = unit;
        this.key = key;

        icon.sprite = unit.UnitData.Icon;
        cost.text = unit.UnitCost.ToString();
    }

    void Update()
    {
        bool canPay = ResourceController.singleton.Gold >= unit.UnitCost;
        group.alpha = canPay ? 1f : 0.6f;
        cost.color = canPay ? Color.white : TooExpensive;

        int amount = 0;
        float furthest = 0f;
        foreach (Spawning building in row.Buildings)
        {
            amount += building.CountInQueue(unit);
            furthest = Mathf.Max(furthest, building.GetProgress(unit));
        }

        waiting.SetActive(amount > 0);
        waitingAmount.text = amount.ToString();
        progress.fillAmount = amount > 0 ? 1f - furthest : 0f;
    }

    protected override void press()
    {
        foreach (Spawning building in row.Buildings)
            building.Train(unit, Game.IsShiftDown);
    }

    public override void Cancel() =>
        Spawning.Cancel(row.Buildings, unit, Game.IsShiftDown);
}
