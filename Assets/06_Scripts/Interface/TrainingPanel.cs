using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
///     Shows what can be trained while a building is selected.
/// </summary>
public class TrainingPanel : MonoBehaviour
{
    [Tooltip("Everything that is hidden while no building is selected.")]
    [SerializeField]
    GameObject content;

    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TrainingButton[] buttons;

    [SerializeField]
    UpgradeButton upgradeButton;

    /// <summary> The selected buildings, all of the same type. </summary>
    public IReadOnlyList<Spawning> Buildings => buildings;

    readonly List<Spawning> buildings = new List<Spawning>();

    // What the buttons show now.
    EntityData shown;

    void Update()
    {
        findBuildings();
        content.SetActive(buildings.Count > 0);

        if (buildings.Count > 0)
            showTitle(buildings[0]);
        upgradeButton.Show(
            this,
            buildings.Find(building => building.CanUpgrade)
        );

        EntityData type = buildings.Count > 0 ? getType(buildings[0]) : null;
        if (type == shown)
            return;

        shown = type;
        if (type != null)
            showUnits(buildings[0].units);
    }

    void showTitle(Spawning building)
    {
        title.text = getType(building).DisplayName;
        if (building.Level > 1)
            title.text += $", level {building.Level}";
    }

    static EntityData getType(Spawning building) =>
        building.GetComponent<Entity>().entityData;

    void findBuildings()
    {
        buildings.Clear();

        foreach (Entity entity in EntityController.singleton.Selection)
        {
            if (
                entity.IsEnabled
                && entity.TryGetComponent(out Spawning building)
                && (
                    buildings.Count == 0
                    || getType(buildings[0]) == entity.entityData
                )
            )
                buildings.Add(building);
        }
    }

    void showUnits(SpawningData[] units)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            bool isUsed = i < units.Length;
            buttons[i].gameObject.SetActive(isUsed);

            if (isUsed)
                buttons[i].Show(this, units[i], Spawning.TrainKeys[i]);
        }
    }
}
