using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Enemies that walk to the player and fight together. Nobody runs ahead of
///     the slowest one.
/// </summary>
public class AttackGroup
{
    readonly List<Entity> units;

    // They stay here until it is theirs, before they go on. Can be nothing.
    CapturePoint portal;

    // Since when somebody has nothing to do anymore.
    float idleSince;

    // Do not wait any longer for somebody who cannot get there.
    const float longestWait = 5f;

    // This far from a fight, somebody is not helping.
    const float closeToFight = 6f;

    // Further from the middle of the group than this, we have to wait or hurry.
    const float roomPerUnit = 1.2f;
    const float distanceToCatchUp = 6f;
    const float slowestPace = 0.2f;

    public int Count => units.Count;

    /// <param name="via"> Where they walk past, if that matters. </param>
    /// <param name="portal"> What they capture first, if anything. </param>
    public AttackGroup(
        IEnumerable<Entity> units,
        Vector3? via = null,
        CapturePoint portal = null
    )
    {
        this.units = new List<Entity>(units);
        this.portal = portal;
        idleSince = Time.time;
        if (Count == 0)
            return;

        // Attackers have no spot to walk back to.
        foreach (Entity unit in this.units)
            unit.fighting.Post = null;

        Vector3 last = getMiddle();
        if (via != null)
        {
            Formation.AttackMove(this.units, via.Value, via.Value - last);
            last = via.Value;
        }

        Vector3? target =
            portal != null ? portal.transform.position : FindTarget(last);
        if (target != null)
            Formation.AttackMove(
                this.units,
                target.Value,
                target.Value - last,
                isNext: via != null
            );
    }

    /// <summary> Has to be called a few times per second. </summary>
    public void Update()
    {
        units.RemoveAll(IsDead);
        if (Count == 0)
            return;

        keepTogether();

        Entity fighter = units.Find(unit => unit.fighting.IsFighting);
        List<Entity> idle = units.FindAll(
            unit =>
                !unit.fighting.IsFighting && unit.moving.CurrentOrder == null
        );

        if (idle.Count == 0)
            idleSince = Time.time;
        else if (fighter != null)
            help(fighter, idle);
        else if (portal != null)
            leavePortal();
        else if (idle.Count == Count || Time.time - idleSince > longestWait)
            goOn();
    }

    /// <summary> Walk as fast as the slowest one, and wait for who is behind. </summary>
    void keepTogether()
    {
        float slowest = Mathf.Infinity;
        foreach (Entity unit in units)
            slowest = Mathf.Min(slowest, unit.moving.movingData.MovementSpeed);

        Vector3 middle = getMiddle();
        float room = roomPerUnit * Mathf.Sqrt(Count);

        foreach (Entity unit in units)
        {
            Transform body = unit.transform;
            float ahead = Vector3.Dot(body.position - middle, body.forward);
            float tooFar =
                Mathf.Max(0f, Mathf.Abs(ahead) - room) / distanceToCatchUp;

            unit.moving.SpeedLimit =
                slowest
                * (
                    ahead > 0f
                        ? Mathf.Lerp(1f, slowestPace, tooFar)
                        : 1f + tooFar
                );
        }
    }

    static void help(Entity fighter, List<Entity> idle)
    {
        Vector3 fight = fighter.transform.position;
        foreach (Entity unit in idle)
            if (Vector3.Distance(unit.transform.position, fight) > closeToFight)
                unit.moving.Execute(Order.AttackMove(fight));
    }

    void leavePortal()
    {
        if (portal.Owner != EntityActor.enemy)
            return;

        portal = null;
        goOn();
    }

    /// <summary> To the next building. </summary>
    void goOn()
    {
        Vector3 middle = getMiddle();
        Vector3? target = FindTarget(middle);
        if (target != null)
            Formation.AttackMove(units, target.Value, target.Value - middle);

        idleSince = Time.time;
    }

    Vector3 getMiddle()
    {
        Vector3 sum = Vector3.zero;
        foreach (Entity unit in units)
            sum += unit.transform.position;

        return sum / Count;
    }

    public static bool IsDead(Entity unit) => unit == null || !unit.IsEnabled;

    /// <summary> The nearest player building, or the nearest unit when there are none. </summary>
    public static Vector3? FindTarget(Vector3 from)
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
