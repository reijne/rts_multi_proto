using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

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

    [Header("Outposts, optional")]
    [Tooltip(
        "Buildings that take turns to send one of their units along, as long as they stand."
    )]
    [SerializeField]
    Spawning[] outposts = { };

    [Tooltip("One of them does that every so many attacks.")]
    [SerializeField]
    int attacksPerStrongUnit = 4;

    [Header("Portal, optional")]
    [Tooltip("Adds one unit to every attack while it belongs to the enemy.")]
    [SerializeField]
    CapturePoint portal;

    [Tooltip("Comes out of the portal too, behind the other one.")]
    [SerializeField]
    SpawningData portalSupport;

    [Tooltip("That happens every so many attacks.")]
    [SerializeField]
    int attacksPerSupport = 2;

    [Tooltip(
        "This many also leave with every attack to take the portal back, while it belongs to the player."
    )]
    [SerializeField]
    int unitsPerPortalAttack = 2;

    [Tooltip("No more go to the portal while this many are there.")]
    [SerializeField]
    int maximumGuards = 6;

    readonly List<Entity> attackers = new List<Entity>();
    readonly List<Entity> guards = new List<Entity>();

    const float secondsBetweenOrders = 2f;

    // Guards in front of the portal, and the ones that shoot behind it.
    const float frontDistance = 5f;
    const float supportDistance = 4f;
    const float roomPerGuard = 2f;

    static readonly Color warning = new Color(1f, 0.45f, 0.35f);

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
        attackers.RemoveAll(isDead);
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
            // The last one of a bigger group stays behind the others.
            bool isSupport = portalSupport != null && i > 0 && i == amount - 1;
            Vector3 spot = getGuardSpot(isSupport);
            Entity guard = spawning.SpawnUnit(
                isSupport ? portalSupport : spawning.units[0],
                spot
            );
            guard.fighting.Post = spot;
            guards.Add(guard);
        }
    }

    /// <summary> A free spot between the portal and the player, or behind the portal. </summary>
    Vector3 getGuardSpot(bool isSupport)
    {
        Vector3 middle = portal.transform.position;
        Vector3 toPlayer = getPlayerPosition(middle).Value - middle;
        toPlayer.y = 0f;

        Vector3 facing = toPlayer.normalized * (isSupport ? -1f : 1f);
        float distance = isSupport ? supportDistance : frontDistance;
        float step =
            2f * Mathf.Rad2Deg * Mathf.Asin(roomPerGuard / 2f / distance);

        // From the middle to both sides.
        for (int i = 0; i < Mathf.FloorToInt(360f / step); i++)
        {
            float angle = (i + 1) / 2 * step * (i % 2 == 0 ? 1f : -1f);
            Vector3 wanted =
                middle + Quaternion.Euler(0f, angle, 0f) * facing * distance;

            if (
                NavMesh.SamplePosition(
                    wanted,
                    out NavMeshHit ground,
                    1f,
                    NavMesh.AllAreas
                )
                && !guards.Exists(
                    guard =>
                        Vector3.Distance(
                            guard.fighting.Post.Value,
                            ground.position
                        )
                        < roomPerGuard * 0.8f
                )
            )
                return ground.position;
        }

        return portal.GetRandomSpot();
    }

    void sendAttackers()
    {
        // Not predictable, so the player has to scout.
        int choices = routes.Length + (canGoStraight ? 1 : 0);
        int route = Random.Range(0, choices);
        Vector3? via = route < routes.Length ? routes[route].position : null;

        attacks++;
        Spawning outpost = getOutpost();
        if (outpost != null && limit(1) > 0)
        {
            // It walks slower than the others, or comes from somewhere else.
            SpawningData unit = outpost.units[0];
            send(new[] { outpost.SpawnUnit(unit, getStart(via)) }, via);

            SoundPlayer.PlayNews(Sound.AttackComing, unit.UnitData.NewsVoice);
            Announcement.Show(
                $"The enemy sends a {unit.UnitData.DisplayName.ToLower()}!",
                warning
            );
        }

        var group = new List<Entity>();
        int amount = limit(getGroupSize());
        for (int i = 0; i < amount; i++)
            group.Add(spawning.SpawnUnit(spawning.units[0], getStart(via)));

        send(group, via);
    }

    /// <summary> Where a group goes first. </summary>
    Vector3 getStart(Vector3? via) =>
        via ?? getPlayerPosition(transform.position).Value;

    /// <returns> Nothing when none sends a unit along with this attack. </returns>
    Spawning getOutpost()
    {
        if (attacks % attacksPerStrongUnit != 0)
            return null;

        Spawning[] standing = System.Array.FindAll(
            outposts,
            outpost =>
                outpost != null && outpost.GetComponent<Entity>().IsEnabled
        );
        if (standing.Length == 0)
            return null;

        int turn = attacks / attacksPerStrongUnit - 1;
        return standing[turn % standing.Length];
    }

    void sendFromPortal()
    {
        if (limit(1) == 0)
            return;

        Vector3 destination = getPlayerPosition(portal.Exit).Value;
        var group = new List<Entity>
        {
            spawning.SpawnUnitAt(spawning.units[0], portal.Exit, destination),
        };

        bool hasSupport =
            portalSupport != null && attacks % attacksPerSupport == 0;
        if (hasSupport && limit(2) == 2)
            group.Add(
                spawning.SpawnUnitAt(portalSupport, portal.Exit, destination)
            );

        send(group, null);
    }

    /// <summary> Send a group to the player, in formation. </summary>
    void send(IReadOnlyList<Entity> group, Vector3? via)
    {
        if (group.Count == 0)
            return;

        // Attackers have no spot to walk back to.
        foreach (Entity unit in group)
            unit.fighting.Post = null;
        attackers.AddRange(group);

        Vector3 start = group[0].transform.position;
        if (via != null)
            Formation.AttackMove(group, via.Value, via.Value - start);

        Vector3 last = via ?? start;
        Vector3 target = getPlayerPosition(last).Value;
        Formation.AttackMove(group, target, target - last, isNext: via != null);
    }

    /// <summary> Units that are done go on to the next building. </summary>
    void giveOrders()
    {
        foreach (Entity attacker in attackers)
        {
            if (
                isDead(attacker)
                || attacker.fighting.IsFighting
                || attacker.moving.CurrentOrder != null
            )
                continue;

            Vector3? target = getPlayerPosition(attacker.transform.position);
            if (target != null)
                attacker.moving.Execute(Order.AttackMove(target.Value));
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
