using System;
using UnityEngine;

/// <summary>
///     Decides when somebody has won: the player by reaching the goal, the enemy
///     by destroying all buildings of the player. Also counts what happened.
/// </summary>
public class Match : MonoBehaviour
{
    public static Match singleton { get; private set; }

    /// <summary> Somebody won, see `IsWon` for who. </summary>
    public event Action OnEnded;

    /// <summary> A building of the enemy fell, but there are more. </summary>
    public event Action OnRaided;

    /// <summary> What the player has to do on this map. </summary>
    public IGoal Goal { get; set; }

    /// <summary> How far the player is with the buildings of the enemy. </summary>
    public RaidGoal Raid { get; } = new RaidGoal();

    public bool IsOver { get; private set; } = false;

    /// <summary> Whether the player won, after the match is over. </summary>
    public bool IsWon { get; private set; } = false;

    public float Seconds { get; private set; } = 0f;
    public int UnitsLost { get; private set; } = 0;
    public int EnemiesDefeated { get; private set; } = 0;

    // The buildings report themselves in the first moments.
    const float secondsToGetReady = 0.5f;

    void Awake()
    {
        singleton = this;
        Goal = Raid;
    }

    void Update()
    {
        if (IsOver)
            return;

        Seconds = Time.timeSinceLevelLoad;
        Raid.Count();
        if (Seconds < secondsToGetReady)
            return;

        if (Goal.IsReached)
            end(isWon: true);
        else if (countOurBuildings() == 0)
            end(isWon: false);
    }

    static int countOurBuildings() =>
        RaidGoal.CountBuildings(EntityController.singleton.entities);

    /// <summary> Tell how far we are with destroying the enemy, or how far they are. </summary>
    void announceBuilding(Entity building)
    {
        string name = building.entityData.DisplayName;

        // The end screen tells about the last one.
        if (building.entityData.Actor == EntityActor.player)
        {
            if (countOurBuildings() > 0)
                Announcement.Show($"You lost your {name.ToLower()}!", bad);
        }
        else if (!Raid.IsReached)
        {
            Announcement.Show(
                $"{name} raided! {Raid.Raided} of {Raid.Total}",
                good
            );
            OnRaided?.Invoke();
        }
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
