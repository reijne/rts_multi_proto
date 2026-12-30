using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Destroy every building of the enemy.
/// </summary>
public class RaidGoal : IGoal
{
    /// <summary> How many buildings the enemy started with. </summary>
    public int Total { get; private set; } = 0;

    public int Left => CountBuildings(EnemyController.singleton.Enemies);
    public int Raided => Total - Left;

    public bool IsReached => Left == 0;

    public string Text =>
        Total == 1
            ? "Raid the enemy base"
            : $"Raid the enemy buildings: {Raided} of {Total}";

    public string WonText =>
        Total == 1
            ? "You raided the enemy base"
            : $"You raided all {Total} enemy buildings";

    /// <summary> Buildings report themselves in the first moments of a match. </summary>
    public void Count() => Total = Mathf.Max(Total, Left);

    public static int CountBuildings(IReadOnlyList<Entity> entities)
    {
        int amount = 0;
        foreach (Entity entity in entities)
            if (entity.IsBuilding)
                amount++;

        return amount;
    }
}
