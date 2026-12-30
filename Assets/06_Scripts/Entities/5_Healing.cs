using UnityEngine;

/// <summary>
///     Heals the units around it, the most wounded one first. Does not fight.
/// </summary>
public class Healing : MonoBehaviour
{
    public HealingData healingData;

    Entity entity;
    Moving moving;
    float nextHeal;
    float nextCheck;

    void Awake()
    {
        entity = GetComponent<Entity>();
        moving = GetComponent<Moving>();
    }

    void Update()
    {
        if (!entity.IsEnabled)
            return;

        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + Random.Range(0.4f, 0.6f);
            stayClose();
        }

        // Also while walking, so it can help the ones that run away.
        if (Time.time >= nextHeal)
            healSomebody();
    }

    /// <summary>
    ///     Stay near a group that fights, instead of walking past it. For all
    ///     others the orders of the player come first.
    /// </summary>
    void stayClose()
    {
        Entity ally = moving.IsAvoidingFights
            ? null
            : moving.IsOrdered
                ? findFighterOnTheWay()
                : findAllyAround(moving.Place ?? transform.position);

        if (ally == null)
        {
            moving.StopChasing();
            return;
        }

        // On the side we come from, since the enemy is on the other one.
        Vector3 fromAlly = transform.position - ally.transform.position;
        float angle = Mathf.Atan2(fromAlly.x, fromAlly.z) * Mathf.Rad2Deg;
        moving.Chase(new MovingTarget(ally, healingData.Range * 0.8f, angle));
    }

    /// <summary> Somebody who is on the way too, and has to fight first. </summary>
    Entity findFighterOnTheWay() =>
        findAlly(
            transform.position,
            healingData.Vision,
            isWounded: false,
            isOnTheWay: true
        );

    /// <summary>
    ///     Somebody who needs us, close to where the player left us. Whoever is
    ///     wounded after a fight comes back by itself, so we do not go far.
    /// </summary>
    Entity findAllyAround(Vector3 place) =>
        findAlly(
            place,
            healingData.Range + healingData.StepsToWounded,
            isWounded: true
        ) ?? findAlly(place, healingData.Vision, isWounded: false);

    void healSomebody()
    {
        Entity ally = findAlly(
            transform.position,
            healingData.Range,
            isWounded: true
        );
        if (ally == null)
            return;

        nextHeal = Time.time + healingData.Cooldown / entity.SpeedFactor;
        ally.health.Heal(healingData.Amount);

        SoundPlayer.PlayAt(healingData.Sound, ally.transform.position);
        if (healingData.EffectPrefab != null)
            Instantiate(
                healingData.EffectPrefab,
                ally.transform.position + Vector3.up,
                Quaternion.identity
            );

        if (entity.animator != null)
            entity.animator.SetTrigger("Attack");
    }

    /// <summary> The most wounded ally, or the closest one that fights. </summary>
    /// <param name="spot"> Look around this spot. </param>
    /// <param name="isOnTheWay"> Only the ones that have to go somewhere. </param>
    Entity findAlly(
        Vector3 spot,
        float distance,
        bool isWounded,
        bool isOnTheWay = false
    )
    {
        var inRange = GridPlane.singleton.GetEntitiesInRange(
            spot,
            Mathf.CeilToInt(distance)
        );

        Entity best = null;
        float bestScore = float.PositiveInfinity;

        foreach (Entity ally in inRange)
        {
            if (
                ally == entity
                || !ally.IsEnabled
                || ally.IsBuilding
                || ally.health == null
                || ally.entityData.Actor != entity.entityData.Actor
                || Vector3.Distance(spot, ally.GetNearestPoint(spot)) > distance
                || (isOnTheWay && !ally.moving.IsOrdered)
            )
                continue;

            bool fits = isWounded
                ? ally.health.IsWounded
                : ally.fighting != null && ally.fighting.IsFighting;
            float score = isWounded
                ? ally.health.Fraction
                : entity.GetDistanceTo(ally);

            if (fits && score < bestScore)
            {
                best = ally;
                bestScore = score;
            }
        }

        return best;
    }
}
