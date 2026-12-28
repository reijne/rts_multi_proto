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

        if (countBuildings(EnemyController.singleton.Enemies) == 0)
            end(isWon: true);
        else if (countBuildings(EntityController.singleton.entities) == 0)
            end(isWon: false);
    }

    static int countBuildings(IReadOnlyList<Entity> entities)
    {
        int amount = 0;
        foreach (Entity entity in entities)
            if (entity.IsBuilding)
                amount++;

        return amount;
    }

    /// <summary> Tell how far we are with destroying the enemy, or how far they are. </summary>
    static void announceBuilding(Entity building)
    {
        bool isOurs = building.entityData.Actor == EntityActor.player;
        int left = countBuildings(
            isOurs
                ? EntityController.singleton.entities
                : EnemyController.singleton.Enemies
        );

        // The end screen tells the rest.
        if (left == 0)
            return;

        string name = building.entityData.DisplayName;
        Announcement.Show(
            isOurs
                ? $"You lost your {name.ToLower()}!"
                : $"{name} destroyed, {left} to go",
            isOurs ? bad : good
        );
    }

    static readonly Color good = new Color(0.6f, 0.85f, 1f);
    static readonly Color bad = new Color(1f, 0.45f, 0.35f);

    void end(bool isWon)
    {
        IsOver = true;
        IsWon = isWon;
        OnEnded?.Invoke();
    }

    public void CountDeath(Entity entity)
    {
        if (IsOver)
            return;

        if (entity.IsBuilding)
        {
            announceBuilding(entity);
            return;
        }

        if (entity.entityData.Actor == EntityActor.player)
            UnitsLost++;
        else
            EnemiesDefeated++;
    }
}
