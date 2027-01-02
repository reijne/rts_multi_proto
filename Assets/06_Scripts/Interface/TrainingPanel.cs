using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Shows what can be trained while buildings are selected: a row for every
///     type of building, and a column for every key.
/// </summary>
public class TrainingPanel : MonoBehaviour
{
    [Tooltip("Everything that is hidden while no building is selected.")]
    [SerializeField]
    GameObject content;

    [Tooltip("One for every type of building that can be selected together.")]
    [SerializeField]
    TrainingRow[] rows;

    [Tooltip("In the order of the keys that train a unit.")]
    [SerializeField]
    GameObject[] unitColumns;

    [Tooltip("Always the last one, whatever is selected.")]
    [SerializeField]
    GameObject upgradeColumn;

    // The selected buildings, grouped by type.
    readonly List<List<Spawning>> types = new List<List<Spawning>>();

    void Update()
    {
        findBuildings();
        content.SetActive(types.Count > 0);

        int units = 0;
        bool hasNextLevel = false;
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].Show(i < types.Count ? types[i] : null);
            units = Mathf.Max(units, rows[i].UnitCount);
            hasNextLevel |= rows[i].HasNextLevel;
        }

        for (int i = 0; i < unitColumns.Length; i++)
            unitColumns[i].SetActive(i < units);
        upgradeColumn.SetActive(hasNextLevel);
    }

    static EntityData getType(Spawning building) =>
        building.GetComponent<Entity>().entityData;

    void findBuildings()
    {
        types.Clear();

        foreach (Entity entity in EntityController.singleton.Selection)
        {
            if (
                !entity.IsEnabled
                || !entity.TryGetComponent(out Spawning building)
            )
                continue;

            List<Spawning> same = types.Find(
                type => getType(type[0]) == entity.entityData
            );
            if (same != null)
                same.Add(building);
            else
                types.Add(new List<Spawning> { building });
        }

        // In the order of the buttons, whatever is selected first.
        types.Sort(
            (a, b) =>
                BuildingButtons.singleton
                    .GetPlace(getType(a[0]))
                    .CompareTo(
                        BuildingButtons.singleton.GetPlace(getType(b[0]))
                    )
        );
    }
}
