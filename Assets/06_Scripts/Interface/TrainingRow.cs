using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     One type of building in the training panel, with what it can train.
/// </summary>
public class TrainingRow : MonoBehaviour
{
    [Tooltip("The places of this row in all columns, also the empty ones.")]
    [SerializeField]
    GameObject[] cells;

    [Header("The buildings")]
    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI title;

    [Tooltip("How many are selected, hidden when it is only one.")]
    [SerializeField]
    GameObject amount;

    [SerializeField]
    TextMeshProUGUI amountText;

    [Header("What they do")]
    [SerializeField]
    TrainingButton[] buttons;

    [SerializeField]
    UpgradeButton upgradeButton;

    /// <summary> The selected buildings, all of the same type. </summary>
    public IReadOnlyList<Spawning> Buildings => buildings;

    public int UnitCount =>
        buildings == null
            ? 0
            : Mathf.Min(buildings[0].units.Length, buttons.Length);

    public bool HasNextLevel =>
        buildings != null
        && buildings.Exists(building => building.HasNextLevel);

    List<Spawning> buildings;

    // What the buttons show now.
    EntityData shown;

    /// <param name="buildings"> Nothing to hide the row. </param>
    public void Show(List<Spawning> buildings)
    {
        this.buildings = buildings;

        foreach (GameObject cell in cells)
            cell.SetActive(buildings != null);
        upgradeButton.Show(
            this,
            buildings?.Find(building => building.CanUpgrade)
                ?? buildings?.Find(building => building.IsUpgrading)
        );

        if (buildings == null)
        {
            shown = null;
            return;
        }

        EntityData type = buildings[0].GetComponent<Entity>().entityData;
        title.text = $"{type.DisplayName}\n{describeLevels()}";
        amount.SetActive(buildings.Count > 1);
        amountText.text = buildings.Count.ToString();

        if (type != shown)
            showType(type);
    }

    void showType(EntityData type)
    {
        shown = type;
        icon.sprite = type.Icon;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool isUsed = i < UnitCount;
            buttons[i].gameObject.SetActive(isUsed);
            if (isUsed)
                buttons[i].Show(
                    this,
                    buildings[0].units[i],
                    Spawning.TrainKeys[i]
                );
        }
    }

    string describeLevels()
    {
        Spawning busy = buildings.Find(building => building.IsUpgrading);
        if (busy != null)
            return $"Level {busy.Level + 1} in {busy.SecondsLeftToUpgrade} s";

        int lowest = int.MaxValue;
        int highest = 0;
        foreach (Spawning building in buildings)
        {
            lowest = Mathf.Min(lowest, building.Level);
            highest = Mathf.Max(highest, building.Level);
        }

        return lowest == highest
            ? $"Level {lowest}"
            : $"Level {lowest} to {highest}";
    }
}
