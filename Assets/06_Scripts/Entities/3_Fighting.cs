using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem.Utilities;

public class Fighting : MonoBehaviour
{
    public FightingData fightingData;
    Entity entity;
    Moving moving;
    float lastAttackTime = Mathf.NegativeInfinity;
    Entity currentTargetEnemy;

    // Whose side we are on, also after we are gone.
    EntityActor fightingActor;

    public bool IsFighting =>
        currentTargetEnemy != null && currentTargetEnemy.IsEnabled;

    /// <summary> The spot this unit walks back to after a fight, if it has one. </summary>
    public Vector3? Post { get; set; }

    // From the first enemy we see or get called to, until there are none left.
    bool isAlarmed = false;

    // We gave up a chase, and ignore enemies until we are back.
    bool isWalkingBack = false;

    // How far this fight may take us from our post, further when we are called
    // to an enemy that is far away.
    float allowedDistance;

    // Where we last saw our enemy, others are probably there too.
    Vector3 fightPosition;

    // When to pass on the call of an ally, so an alarm spreads through a camp.
    float passOnCallAt = Mathf.Infinity;

    const float secondsToPassOnCall = 0.4f;
    const float extraDistanceWhenCalled = 10f;

    const float closeToPost = 1.5f;

    bool drawGizmos = false;

    void Awake()
    {
        entity = GetComponent<Entity>();

        // Possible attributes.
        moving = GetComponent<Moving>();

        allowedDistance = fightingData.ChaseDistance;
        fightingActor = entity.entityData.Actor;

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

        if (!entity.IsEnabled)
            return;

        if (Time.time >= passOnCallAt)
            passOnCall();

        if (Time.time < nextCheckTime)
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

        if (IsFighting)
            fightPosition = currentTargetEnemy.transform.position;

        Entity seen = isWalkingBack ? null : findEnemy();
        if (seen != null)
            startFighting(seen);
        else if (!canKeepChasing())
            stopFighting();

        if (
            IsFighting
            && isAwayFromPost(allowedDistance)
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
        && distanceTo(currentTargetEnemy) <= allowedDistance;

    /// <summary> An enemy we see, or one that stands where our last enemy was. </summary>
    Entity findEnemy()
    {
        Entity seen = getClosestEnemy(transform.position);
        if (seen != null || !isAlarmed || IsFighting)
            return seen;

        return getClosestEnemy(fightPosition);
    }

    void startFighting(Entity enemy)
    {
        currentTargetEnemy = enemy;

        if (!isAlarmed)
            callAllies(enemy);

        isAlarmed = true;
    }

    void stopFighting()
    {
        currentTargetEnemy = null;
        isAlarmed = false;
        allowedDistance = fightingData.ChaseDistance;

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

        answerCall(enemy);

        if (fightingData.PassOnCalls)
            passOnCallAt = Time.time + secondsToPassOnCall;
    }

    /// <summary> The base is under attack, so come from anywhere around it. </summary>
    public void DefendBase(Entity attacker)
    {
        // Units without a post are on their way to attack the other side.
        if (!entity.IsEnabled || IsFighting || moving == null || Post == null)
            return;

        isWalkingBack = false;
        answerCall(attacker);
    }

    void answerCall(Entity enemy)
    {
        isAlarmed = true;
        currentTargetEnemy = enemy;
        fightPosition = enemy.transform.position;

        // Always allow us to get there.
        if (Post != null)
            allowedDistance = Mathf.Max(
                fightingData.ChaseDistance,
                Vector3.Distance(Post.Value, fightPosition)
                    + extraDistanceWhenCalled
            );

        chase(enemy);
    }

    /// <summary> Tell the allies around us too, so the whole camp gets to know. </summary>
    void passOnCall()
    {
        passOnCallAt = Mathf.Infinity;

        if (IsFighting)
            callAllies(currentTargetEnemy);
    }

    /// <summary> Fight back, also when we did not see the attacker coming. </summary>
    public void DefendAgainst(Entity attacker)
    {
        if (!entity.IsEnabled || IsFighting)
            return;

        isWalkingBack = false;
        startFighting(attacker);
    }

    /// <summary> The enemy closest to us, out of those that are in sight of a spot. </summary>
    Entity getClosestEnemy(Vector3 spot)
    {
        ReadOnlyArray<Entity> inRange = GridPlane.singleton.GetEntitiesInRange(
            spot,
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
            if (
                closestEnemy != null
                && closestEnemy.IsBuilding != enemy.IsBuilding
            )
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

        float cooldown = fightingData.Cooldown / entity.SpeedFactor;
        if (Time.time - lastAttackTime < cooldown)
        {
            return;
        }

        transform.LookAt(currentTargetEnemy.transform);
        lastAttackTime = Time.time;

        if (entity.animator != null)
            entity.animator.SetTrigger("Attack");

        if (fightingData.SecondsToRelease > 0f)
            StartCoroutine(releaseLater(currentTargetEnemy));
        else
            release(currentTargetEnemy);
    }

    IEnumerator releaseLater(Entity target)
    {
        yield return new WaitForSeconds(
            fightingData.SecondsToRelease / entity.SpeedFactor
        );

        if (entity.IsEnabled && target != null)
            release(target);
    }

    void release(Entity target)
    {
        if (fightingData.ProjectilePrefab == null)
        {
            hit(target, target.GetNearestPoint(transform.position));
            return;
        }

        SoundPlayer.PlayAt(fightingData.ReleaseSound, transform.position);

        Vector3 hand =
            transform.position
            + transform.forward * entity.halfSize
            + Vector3.up * (entity.height * 0.8f);

        Instantiate(fightingData.ProjectilePrefab, hand, transform.rotation)
            .Launch(target, spot => hit(target, spot));
    }

    /// <summary> Do the damage. We might be gone when a projectile gets there. </summary>
    void hit(Entity target, Vector3 spot)
    {
        SoundPlayer.PlayAt(fightingData.HitSound, spot);

        if (fightingData.HitEffectPrefab != null)
            Instantiate(
                fightingData.HitEffectPrefab,
                spot,
                Quaternion.identity
            );

        if (fightingData.SplashRadius <= 0f)
        {
            damage(target);
            return;
        }

        ReadOnlyArray<Entity> inRange = GridPlane.singleton.GetEntitiesInRange(
            spot,
            Mathf.CeilToInt(fightingData.SplashRadius)
        );

        bool isTargetHit = false;
        foreach (Entity other in inRange)
        {
            if (
                other == null
                || other.health == null
                || other.entityData.Actor == fightingActor
            )
                continue;

            float distance = Vector3.Distance(
                spot,
                other.GetNearestPoint(spot)
            );
            if (distance > fightingData.SplashRadius)
                continue;

            damage(other);
            isTargetHit |= other == target;
        }

        if (!isTargetHit)
            damage(target);
    }

    void damage(Entity enemy)
    {
        if (enemy == null || !enemy.IsEnabled)
            return;

        float amount = fightingData.Damage;
        if (enemy.IsBuilding)
            amount *= fightingData.BuildingDamageMultiplier;

        enemy.health.GetHit(amount, entity);

        if (fightingData.SlowedSpeed < 1f && enemy.IsEnabled)
            Slowed.Apply(
                enemy,
                fightingData.SlowedSpeed,
                fightingData.SecondsSlowed
            );
    }
}
