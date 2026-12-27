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

    /// <summary> The selected buildings, all of the same type. </summary>
    public IReadOnlyList<Spawning> Buildings => buildings;

    readonly List<Spawning> buildings = new List<Spawning>();

    // What the buttons show now.
    EntityData shown;

    void Update()
    {
        findBuildings();
        content.SetActive(buildings.Count > 0);

        EntityData type = buildings.Count > 0 ? getType(buildings[0]) : null;
        if (type == shown)
            return;

        shown = type;
        if (type != null)
            showUnits(type, buildings[0].units);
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

    void showUnits(EntityData type, SpawningData[] units)
    {
        title.text = type.DisplayName;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool isUsed = i < units.Length;
            buttons[i].gameObject.SetActive(isUsed);

            if (isUsed)
                buttons[i].Show(this, units[i], Spawning.TrainKeys[i]);
        }
    }
}
