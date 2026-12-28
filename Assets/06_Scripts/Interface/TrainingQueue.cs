using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     All units that are in training, always visible.
/// </summary>
public class TrainingQueue : MonoBehaviour
{
    [SerializeField]
    QueueButton[] buttons;

    // Every kind of unit keeps its button, as long as there are any.
    readonly List<SpawningData> shown = new List<SpawningData>();

    void Update()
    {
        shown.RemoveAll(unit => !isInTraining(unit));
        foreach (Entity entity in EntityController.singleton.entities)
            if (entity.TryGetComponent(out Spawning building))
                foreach (SpawningData unit in building.units)
                    if (
                        building.CountInQueue(unit) > 0 && !shown.Contains(unit)
                    )
                        shown.Add(unit);

        for (int i = 0; i < buttons.Length; i++)
        {
            if (i < shown.Count)
                show(buttons[i], shown[i]);
            else
                buttons[i].gameObject.SetActive(false);
        }
    }

    static bool isInTraining(SpawningData unit) =>
        EntityController.singleton.entities.Exists(
            entity =>
                entity.TryGetComponent(out Spawning building)
                && building.CountInQueue(unit) > 0
        );

    static void show(QueueButton button, SpawningData unit)
    {
        button.Show(unit);

        foreach (Entity entity in EntityController.singleton.entities)
        {
            if (!entity.TryGetComponent(out Spawning building))
                continue;

            int waiting = building.CountInQueue(unit);
            if (waiting > 0)
                button.Add(entity, building, waiting);
        }
    }
}
