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

    [Tooltip("After every so many seconds, groups are one unit bigger.")]
    [SerializeField]
    float secondsToGrow = 60f;

    [SerializeField]
    int maximumPerAttack = 6;

    [Tooltip("No new group leaves while this many units are alive.")]
    [SerializeField]
    int maximumAlive = 20;

    [Tooltip("Every group picks one of these spots to walk past.")]
    [SerializeField]
    Transform[] routes = { };

    [Tooltip("Groups can also go straight to the player.")]
    [SerializeField]
    bool canGoStraight = true;

    [Header("Strong units, optional")]
    [Tooltip("These take turns to come along with an attack.")]
    [SerializeField]
    SpawningData[] strongUnits = { };

    [Tooltip("One of them comes along every so many attacks.")]
    [SerializeField]
    int attacksPerStrongUnit = 4;

    [Header("Portal, optional")]
    [Tooltip("Adds one unit to every attack while it belongs to the enemy.")]
    [SerializeField]
    CapturePoint portal;

    [Tooltip(
        "This many also leave with every attack to take the portal back, while it belongs to the player."
    )]
    [SerializeField]
    int unitsPerPortalAttack = 2;

    [Tooltip("No more go to the portal while this many are there.")]
    [SerializeField]
    int maximumGuards = 6;

    class Attacker
    {
        public Entity unit;

        // Where to go first, before attacking the player.
        public Vector3? via;
    }

    readonly List<Attacker> attackers = new List<Attacker>();
    readonly List<Entity> guards = new List<Entity>();

    const float secondsBetweenOrders = 2f;
    const float closeToRoute = 8f;

    Entity entity;
    Spawning spawning;
    float firstAttack;
    float nextAttack;
    float nextOrders;
    int attacks = 0;

    void Start()
    {
        entity = GetComponent<Entity>();
        spawning = GetComponent<Spawning>();
        firstAttack = Time.time + firstAttackAfter;
        nextAttack = firstAttack;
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
        guards.RemoveAll(isDead);

        // The player has nothing left to attack.
        if (getPlayerPosition(transform.position) == null)
            return;

        sendAttackers();

        if (portal == null)
            return;

        // Either way the player has to watch two places at once.
        if (portal.Owner == EntityActor.enemy)
            sendFromPortal();
        else
            sendGuards();
    }

    /// <summary> Groups get bigger during the match. </summary>
    int getGroupSize()
    {
        int growth = Mathf.FloorToInt(
            (Time.time - firstAttack) / secondsToGrow
        );
        return Mathf.Clamp(
            unitsPerAttack + growth,
            unitsPerAttack,
            maximumPerAttack
        );
    }

    /// <summary> How many of these units can leave, without going over the limit. </summary>
    int limit(int amount) =>
        Mathf.Clamp(maximumAlive - attackers.Count - guards.Count, 0, amount);

    void sendGuards()
    {
        int amount = limit(
            Mathf.Min(unitsPerPortalAttack, maximumGuards - guards.Count)
        );

        for (int i = 0; i < amount; i++)
        {
            Vector3 spot = portal.GetRandomSpot();
            Entity guard = spawning.SpawnUnit(spawning.units[0], spot);
            guard.fighting.Post = spot;
            guards.Add(guard);
        }
    }

    void sendAttackers()
    {
        // Not predictable, so the player has to scout.
        int choices = routes.Length + (canGoStraight ? 1 : 0);
        int route = Random.Range(0, choices);
        Vector3? via = route < routes.Length ? routes[route].position : null;
        Vector3 destination =
            via ?? getPlayerPosition(transform.position).Value;

        attacks++;
        SpawningData strongUnit = getStrongUnit();
        if (strongUnit != null && limit(1) > 0)
            addAttacker(spawning.SpawnUnit(strongUnit, destination), via);

        int amount = limit(getGroupSize());
        for (int i = 0; i < amount; i++)
            addAttacker(
                spawning.SpawnUnit(spawning.units[0], destination),
                via
            );
    }

    /// <returns> Nothing when none comes along with this attack. </returns>
    SpawningData getStrongUnit()
    {
        if (strongUnits.Length == 0 || attacks % attacksPerStrongUnit != 0)
            return null;

        int turn = attacks / attacksPerStrongUnit - 1;
        return strongUnits[turn % strongUnits.Length];
    }

    void sendFromPortal()
    {
        if (limit(1) == 0)
            return;

        Vector3 destination = getPlayerPosition(portal.Exit).Value;
        addAttacker(
            spawning.SpawnUnitAt(spawning.units[0], portal.Exit, destination),
            null
        );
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
                attacker.unit.moving.Execute(Order.AttackMove(target.Value));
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
