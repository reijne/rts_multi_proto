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

    /// <summary> Whether the player gave up. </summary>
    public bool IsRetreat { get; private set; } = false;

    public float Seconds { get; private set; } = 0f;

    /// <summary> What happened until now, to tell about it at the end. </summary>
    public MatchStats Stats { get; } = new MatchStats();

    /// <summary> Where the last building or unit of the losing side fell. </summary>
    public Vector3 LastSpot => IsWon ? lastEnemySpot : lastOwnSpot;

    Vector3 lastEnemySpot;
    Vector3 lastOwnSpot;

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

        Stats.Update(Seconds);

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
                Announcement.Show($"You lost your {name.ToLower()}!", News.Bad);
        }
        else if (!Raid.IsReached)
        {
            Announcement.Show(
                $"{name} raided! {Raid.Raided} of {Raid.Total}",
                News.Good
            );
            OnRaided?.Invoke();
        }
    }

    /// <summary> The player gives up, so the enemy wins. </summary>
    public void Retreat()
    {
        if (IsOver)
            return;

        IsRetreat = true;
        end(isWon: false);
    }

    void end(bool isWon)
    {
        IsOver = true;
        IsWon = isWon;
        Stats.Remember(Seconds);
        OnEnded?.Invoke();
    }

    public void CountDeath(Entity entity)
    {
        if (IsOver)
            return;

        if (entity.entityData.Actor == EntityActor.player)
            lastOwnSpot = entity.transform.position;
        else
            lastEnemySpot = entity.transform.position;

        if (entity.IsBuilding)
            announceBuilding(entity);
        else
            Stats.CountDeath(entity);
    }
}
