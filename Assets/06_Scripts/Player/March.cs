using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
///     Units that the player sent somewhere together. As long as they are on
///     their way, nobody runs ahead of the others.
/// </summary>
public class March
{
    static readonly List<March> marches = new List<March>();
    static float nextUpdate;

    readonly List<Entity> units;

    // Whoever is further away than this from all others, does not hold them up.
    const float closeBy = 10f;

    const float slowestPace = 0.5f;
    const float roomPerUnit = 0.8f;
    const float secondsBetweenUpdates = 0.2f;

    March(List<Entity> units) => this.units = units;

    /// <summary> Forget the marches of an earlier match. </summary>
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration
    )]
    static void reset() => marches.Clear();

    /// <summary>
    ///     From now on these units walk together. When they are spread over the
    ///     map, every group walks on its own.
    /// </summary>
    public static void Start(IEnumerable<Entity> units)
    {
        var left = units.ToList();
        Leave(left);

        while (left.Count > 0)
        {
            var group = new List<Entity> { left[0] };
            left.RemoveAt(0);
            for (int i = 0; i < group.Count; i++)
            {
                Vector3 spot = group[i].transform.position;
                group.AddRange(left.Where(isClose));
                left.RemoveAll(isClose);

                bool isClose(Entity unit) =>
                    Vector3.Distance(unit.transform.position, spot) < closeBy;
            }

            if (group.Count > 1)
                marches.Add(new March(group));
        }

        nextUpdate = 0f;
    }

    /// <summary> Everybody walks at their own speed again. </summary>
    public static void Leave(IEnumerable<Entity> units)
    {
        foreach (Entity unit in units)
        {
            unit.moving.SpeedLimit = Mathf.Infinity;
            foreach (March march in marches)
                march.units.Remove(unit);
        }
    }

    /// <summary> Has to be called every frame. </summary>
    public static void UpdateAll()
    {
        if (Time.time < nextUpdate)
            return;

        nextUpdate = Time.time + secondsBetweenUpdates;
        foreach (March march in marches)
            march.update();
        marches.RemoveAll(march => march.units.Count == 0);
    }

    void update()
    {
        units.RemoveAll(AttackGroup.IsDead);

        // Whoever is there does not have to wait anymore.
        Leave(units.FindAll(unit => unit.moving.CurrentOrder == null));

        if (units.Count == 1)
            Leave(units.ToList());
        else if (units.Count > 1)
            Pace.Keep(units, slowestPace, roomPerUnit);
    }
}
