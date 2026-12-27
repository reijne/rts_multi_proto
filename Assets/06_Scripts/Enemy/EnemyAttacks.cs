using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Makes an enemy building send groups of units to attack the player.
/// </summary>
[RequireComponent(typeof(Spawning))]
public class EnemyAttacks : MonoBehaviour
{
    [Tooltip("Seconds before the first group leaves.")]
    [SerializeField]
    float firstAttackAfter = 45f;

    [SerializeField]
    float secondsBetweenAttacks = 20f;

    [SerializeField]
    int unitsPerAttack = 2;

    [Tooltip("No new group leaves while this many units are alive.")]
    [SerializeField]
    int maximumAlive = 12;

    [Tooltip("Optional: every second group guards this spot instead.")]
    [SerializeField]
    Transform guardPoint;

    [SerializeField]
    int maximumGuards = 4;

    // Units on their way to the player, and units sent to the guard point.
    readonly List<Entity> attackers = new List<Entity>();
    readonly List<Entity> guards = new List<Entity>();

    const float secondsBetweenOrders = 2f;
    const float closeToGuardPoint = 5f;

    Entity entity;
    Spawning spawning;
    float nextAttack;
    float nextOrders;
    bool guardsAreNext = false;

    void Start()
    {
        entity = GetComponent<Entity>();
        spawning = GetComponent<Spawning>();
        nextAttack = Time.time + firstAttackAfter;
    }

    void Update()
    {
        if (!entity.IsEnabled)
            return;

        if (Time.time >= nextAttack)
        {
            nextAttack = Time.time + secondsBetweenAttacks;
            sendGroup();
        }

        if (Time.time >= nextOrders)
        {
            nextOrders = Time.time + secondsBetweenOrders;
            giveOrders();
        }
    }

    void sendGroup()
    {
        attackers.RemoveAll(isDead);
        guards.RemoveAll(isDead);

        bool sendGuards =
            guardPoint != null
            && guardsAreNext
            && guards.Count < maximumGuards;
        guardsAreNext = !guardsAreNext;

        Vector3? destination = sendGuards
            ? guardPoint.position
            : getPlayerPosition(transform.position);

        // The player has nothing left to attack.
        if (destination == null)
            return;

        int alive = attackers.Count + guards.Count;
        int amount = Mathf.Min(unitsPerAttack, maximumAlive - alive);

        for (int i = 0; i < amount; i++)
        {
            Entity unit = spawning.SpawnUnit(destination.Value);
            (sendGuards ? guards : attackers).Add(unit);

            // Attackers have no spot to walk back to.
            unit.fighting.Post = sendGuards ? destination : null;
        }
    }

    /// <summary> After a fight units stand still, so send them on their way again. </summary>
    void giveOrders()
    {
        foreach (Entity attacker in attackers)
        {
            if (!isFree(attacker))
                continue;

            Vector3? target = getPlayerPosition(attacker.transform.position);
            if (target != null)
                attacker.moving.MoveTo(target.Value);
        }

        foreach (Entity guard in guards)
        {
            if (
                isFree(guard)
                && Vector3.Distance(
                    guard.transform.position,
                    guardPoint.position
                ) > closeToGuardPoint
            )
                guard.moving.MoveTo(guardPoint.position);
        }
    }

    static bool isDead(Entity unit) => unit == null || !unit.IsEnabled;

    static bool isFree(Entity unit) =>
        !isDead(unit) && !unit.fighting.IsFighting;

    /// <summary> The nearest player building, or the nearest unit when there are none. </summary>
    static Vector3? getPlayerPosition(Vector3 from)
    {
        Entity nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (Entity entity in EntityController.singleton.entities)
        {
            if (nearest != null && nearest.IsBuilding != entity.IsBuilding)
            {
                if (nearest.IsBuilding)
                    continue;

                nearestDistance = float.PositiveInfinity;
            }

            float distance = Vector3.Distance(from, entity.transform.position);
            if (distance < nearestDistance)
            {
                nearest = entity;
                nearestDistance = distance;
            }
        }

        return nearest == null ? null : nearest.GetNearestPoint(from);
    }
}
