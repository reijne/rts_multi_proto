using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Decides when somebody has won: the side that loses all its buildings has
///     lost. Also counts what happened during the match.
/// </summary>
public class Match : MonoBehaviour
{
    public static Match singleton { get; private set; }

    /// <summary> Somebody won, see `IsWon` for who. </summary>
    public event Action OnEnded;

    public bool IsOver { get; private set; } = false;

    /// <summary> Whether the player won, after the match is over. </summary>
    public bool IsWon { get; private set; } = false;

    public float Seconds { get; private set; } = 0f;
    public int UnitsLost { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;

    // The buildings report themselves in the first moments.
    const float secondsToGetReady = 0.5f;

    void Awake() => singleton = this;

    void Update()
    {
        if (IsOver)
            return;

        Seconds = Time.timeSinceLevelLoad;
        if (Seconds < secondsToGetReady)
            return;

        if (!hasBuildings(EnemyController.singleton.Enemies))
            end(isWon: true);
        else if (!hasBuildings(EntityController.singleton.entities))
            end(isWon: false);
    }

    static bool hasBuildings(IReadOnlyList<Entity> entities)
    {
        foreach (Entity entity in entities)
            if (entity.IsBuilding)
                return true;

        return false;
    }

    void end(bool isWon)
    {
        IsOver = true;
        IsWon = isWon;
        OnEnded?.Invoke();
    }

    public void CountDeath(Entity entity)
    {
        if (IsOver || entity.IsBuilding)
            return;

        if (entity.entityData.Actor == EntityActor.player)
            UnitsLost++;
        else
            EnemiesDefeated++;
    }
}
