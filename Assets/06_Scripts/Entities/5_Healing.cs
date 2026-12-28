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

    /// <summary> Stay near a group that fights, instead of walking past it. </summary>
    void stayClose()
    {
        // The orders of the player come first.
        if (moving.IsAvoidingFights)
            return;

        Entity ally =
            findAlly(healingData.Vision, isWounded: true)
            ?? findAlly(healingData.Vision, isWounded: false);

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

    void healSomebody()
    {
        Entity ally = findAlly(healingData.Range, isWounded: true);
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
    Entity findAlly(float distance, bool isWounded)
    {
        var inRange = GridPlane.singleton.GetEntitiesInRange(
            transform.position,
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
                || entity.GetDistanceTo(ally) > distance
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
