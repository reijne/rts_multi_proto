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

    [Tooltip(
        "Every group walks past one of these spots, or goes straight to the player."
    )]
    [SerializeField]
    Transform[] routes = { };

    class Attacker
    {
        public Entity unit;

        // Where to go first, before attacking the player.
        public Vector3? via;
    }

    readonly List<Attacker> attackers = new List<Attacker>();

    const float secondsBetweenOrders = 2f;
    const float closeToRoute = 8f;

    Entity entity;
    Spawning spawning;
    float nextAttack;
    float nextOrders;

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
        attackers.RemoveAll(attacker => isDead(attacker.unit));

        // The player has nothing left to attack.
        if (getPlayerPosition(transform.position) == null)
            return;

        sendAttackers();
    }

    /// <summary> How many of these units can leave, without going over the limit. </summary>
    int limit(int amount) =>
        Mathf.Clamp(maximumAlive - attackers.Count, 0, amount);

    void sendAttackers()
    {
        // One extra, for going straight to the player.
        int route = Random.Range(0, routes.Length + 1);
        Vector3? via = route < routes.Length ? routes[route].position : null;
        Vector3 destination =
            via ?? getPlayerPosition(transform.position).Value;

        int amount = limit(unitsPerAttack);
        for (int i = 0; i < amount; i++)
            addAttacker(spawning.SpawnUnit(destination), via);
    }

    void addAttacker(Entity unit, Vector3? via)
    {
        // Attackers have no spot to walk back to.
        unit.fighting.Post = null;
        attackers.Add(new Attacker { unit = unit, via = via });
    }

    /// <summary> After a fight units stand still, so send them on their way again. </summary>
    void giveOrders()
    {
        foreach (Attacker attacker in attackers)
        {
            if (isDead(attacker.unit) || attacker.unit.fighting.IsFighting)
                continue;

            Vector3 position = attacker.unit.transform.position;
            if (
                attacker.via != null
                && Vector3.Distance(position, attacker.via.Value) < closeToRoute
            )
                attacker.via = null;

            Vector3? target = attacker.via ?? getPlayerPosition(position);
            if (target != null)
                attacker.unit.moving.MoveTo(target.Value);
        }
    }

    static bool isDead(Entity unit) => unit == null || !unit.IsEnabled;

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
