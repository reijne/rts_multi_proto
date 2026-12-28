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

    [Tooltip("The key that does the same.")]
    [SerializeField]
    TextMeshProUGUI key;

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

    TrainingPanel panel;
    SpawningData unit;

    public override string TooltipTitle =>
        $"{unit.UnitData.DisplayName} [{key.text}]";
    public override string TooltipText =>
        UnitText.Describe(unit, panel.Buildings[0].GetUnitsTogether(unit));

    public void Show(TrainingPanel panel, SpawningData unit, KeyCode trainKey)
    {
        this.panel = panel;
        this.unit = unit;

        icon.sprite = unit.UnitData.Icon;
        cost.text = unit.UnitCost.ToString();
        key.text = trainKey.ToString();
    }

    void Update()
    {
        bool canPay = ResourceController.singleton.Gold >= unit.UnitCost;
        group.alpha = canPay ? 1f : 0.6f;
        cost.color = canPay ? Color.white : TooExpensive;

        int amount = 0;
        float furthest = 0f;
        foreach (Spawning building in panel.Buildings)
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
        foreach (Spawning building in panel.Buildings)
            building.Train(unit, Input.GetKey(KeyCode.LeftShift));
    }
}
