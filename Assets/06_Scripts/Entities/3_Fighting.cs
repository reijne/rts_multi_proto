using UnityEngine;
using UnityEngine.InputSystem.Utilities;

public class Fighting : MonoBehaviour
{
    public FightingData fightingData;
    Entity entity;
    Moving moving;
    float lastAttackTime = Mathf.NegativeInfinity;
    Entity currentTargetEnemy;

    public bool IsFighting =>
        currentTargetEnemy != null && currentTargetEnemy.IsEnabled;

    /// <summary> The spot this unit walks back to after a fight, if it has one. </summary>
    public Vector3? Post { get; set; }

    // From the first enemy we see or get called to, until there are none left.
    bool isAlarmed = false;

    // We gave up a chase, and ignore enemies until we are back.
    bool isWalkingBack = false;

    const float closeToPost = 1.5f;

    bool drawGizmos = false;

    void Awake()
    {
        entity = GetComponent<Entity>();

        // Possible attributes.
        moving = GetComponent<Moving>();

        // Enemies guard the spot where they are placed on the map.
        if (entity.entityData.Actor == EntityActor.enemy)
            Post = transform.position;
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos)
            return;

        // Debug: show attack range of the fighter.
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, fightingData.Ranges.attack);

        // Debug: show vision of the fighter.
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, fightingData.Ranges.vision);
    }

    float nextCheckTime = 1.5f;

    void Update()
    {
        // if (Input.GetKeyDown(KeyCode.G))
        //     drawGizmos = !drawGizmos;

        if (!entity.IsEnabled || Time.time < nextCheckTime)
            return;

        nextCheckTime = Time.time + Random.Range(1f, 1.5f);

        updateTarget();
        attack();
    }

    float distanceTo(Entity target) =>
        Vector3.Distance(
            transform.position,
            target.GetNearestPoint(transform.position)
        );

    bool isAwayFromPost(float distance) =>
        Post != null
        && Vector3.Distance(transform.position, Post.Value) > distance;

    /// <summary> Pick the enemy to fight, or give up. </summary>
    void updateTarget()
    {
        if (isWalkingBack && !isAwayFromPost(closeToPost))
            isWalkingBack = false;

        Entity seen = isWalkingBack ? null : getClosetEnemyInSight();
        if (seen != null)
            startFighting(seen);
        else if (!canKeepChasing())
            stopFighting();

        if (
            IsFighting
            && isAwayFromPost(fightingData.ChaseDistance)
            && isGettingAway(currentTargetEnemy)
        )
        {
            stopFighting();
            isWalkingBack = true;
        }

        if (!IsFighting && moving != null && isAwayFromPost(closeToPost))
            moving.MoveTo(Post.Value);
    }

    bool isGettingAway(Entity enemy) =>
        distanceTo(enemy) > getAttackRange()
        || (enemy.moving != null && enemy.moving.IsWalking);

    /// <summary> Follow an enemy we no longer see, unless we got a new order. </summary>
    bool canKeepChasing() =>
        IsFighting
        && moving != null
        && moving.IsChasing
        && distanceTo(currentTargetEnemy) <= fightingData.ChaseDistance;

    void startFighting(Entity enemy)
    {
        currentTargetEnemy = enemy;

        // Only the first one calls, otherwise the whole camp comes at once.
        if (!isAlarmed)
            callAllies(enemy);

        isAlarmed = true;
    }

    void stopFighting()
    {
        currentTargetEnemy = null;
        isAlarmed = false;

        if (moving != null)
            moving.StopChasing();
    }

    void callAllies(Entity enemy)
    {
        ReadOnlyArray<Entity> inRange = GridPlane.singleton.GetEntitiesInRange(
            transform.position,
            fightingData.CallDistance
        );

        for (int i = 0; i < inRange.Count; i++)
        {
            Entity ally = inRange[i];
            if (
                ally != entity
                && ally.fighting != null
                && !ally.isDifferentTeam(entity)
                && distanceTo(ally) <= fightingData.CallDistance
            )
                ally.fighting.JoinFight(enemy);
        }
    }

    /// <summary> An ally nearby calls for help against this enemy. </summary>
    public void JoinFight(Entity enemy)
    {
        if (!entity.IsEnabled || isAlarmed || isWalkingBack || moving == null)
            return;

        // The orders of the player come first.
        if (entity.entityData.Actor == EntityActor.player && moving.IsWalking)
            return;

        isAlarmed = true;
        currentTargetEnemy = enemy;
        chase(enemy);
    }

    /// <summary> Fight back, also when we did not see the attacker coming. </summary>
    public void DefendAgainst(Entity attacker)
    {
        if (!entity.IsEnabled || IsFighting)
            return;

        isWalkingBack = false;
        startFighting(attacker);
    }

    Entity getClosetEnemyInSight()
    {
        ReadOnlyArray<Entity> inRange = GridPlane.singleton.GetEntitiesInRange(
            transform.position,
            fightingData.Ranges.vision
        );

        Entity closestEnemy = null;
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < inRange.Count; i++)
        {
            Entity enemy = inRange[i];
            if (enemy.health == null || !enemy.isDifferentTeam(entity))
                continue;

            // Units go first, only attack a building when nobody defends it.
            if (closestEnemy != null && closestEnemy.IsBuilding != enemy.IsBuilding)
            {
                if (enemy.IsBuilding)
                    continue;

                closestDistance = float.PositiveInfinity;
            }

            float distanceToEnemy = distanceTo(enemy);
            if (distanceToEnemy < closestDistance)
            {
                closestEnemy = enemy;
                closestDistance = distanceToEnemy;
            }
        }

        return closestEnemy;
    }

    float getAttackRange()
    {
        return entity.size + fightingData.Ranges.attack;
    }

    void chase(Entity enemy)
    {
        moving.MoveTo(
            new MovingTarget(
                enemy,
                // TODO: Make this into actual value instead of magic number?
                // Idea is we move slightly close than actual attack range so we have
                // time to attack in case someone moves.
                getAttackRange() * 0.9f
            )
        );
    }

    void attack()
    {
        if (currentTargetEnemy == null)
            return;

        float attackRange = getAttackRange();
        if (distanceTo(currentTargetEnemy) > attackRange)
        {
            if (moving != null)
                chase(currentTargetEnemy);
            return;
        }

        if (Time.time - lastAttackTime < fightingData.Cooldown)
        {
            return;
        }

        transform.LookAt(currentTargetEnemy.transform);
        currentTargetEnemy.health.GetHit(fightingData.Damage, entity);
        lastAttackTime = Time.time;

        if (entity.animator != null)
            entity.animator.SetTrigger("Attack");
    }
}
