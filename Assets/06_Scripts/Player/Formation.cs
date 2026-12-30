using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
///     Gives every unit of a group its own spot: fighters with swords in front,
///     then the ones that shoot, and healers at the back.
/// </summary>
public static class Formation
{
    enum Line
    {
        Front,
        Shooters,
        Healers,
    }

    // More than this is shooting.
    const float longestSword = 4f;

    // Twice as wide as it is deep, so many can fight at the same time.
    const float widthToDepth = 2f;

    const float spacePerUnit = 1.5f;
    const float longestDetour = 1.2f;

    static Line getLine(Entity unit)
    {
        if (unit.fighting == null)
            return Line.Healers;

        return unit.fighting.fightingData.Ranges.attack > longestSword
            ? Line.Shooters
            : Line.Front;
    }

    /// <summary> Whether this unit needs others in front of it. </summary>
    public static bool IsBehind(Entity unit) => getLine(unit) != Line.Front;

    /// <summary> Send a whole group to attack, everybody to their own spot. </summary>
    /// <param name="isNext"> Finish the current orders first. </param>
    public static void AttackMove(
        IReadOnlyCollection<Entity> units,
        Vector3 middle,
        Vector3 facing,
        bool isNext = false
    )
    {
        foreach (var (unit, spot) in GetSpots(units, middle, facing))
        {
            Order order = Order.AttackMove(spot, facing);
            if (isNext)
                unit.moving.AddToRoute(order);
            else
                unit.moving.Execute(order);
        }
    }

    /// <param name="facing"> Where the front has to be, seen from the middle. </param>
    public static Dictionary<Entity, Vector3> GetSpots(
        IReadOnlyCollection<Entity> units,
        Vector3 middle,
        Vector3 facing
    )
    {
        var spots = new Dictionary<Entity, Vector3>();
        if (units.Count == 0)
            return spots;

        middle = getGround(middle, middle);
        facing.y = 0f;
        facing =
            facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, facing);

        List<List<Entity>> rows = getRows(units, facing);
        float depth = rows.Sum(getSpace);
        float toFront = depth / 2f;

        foreach (List<Entity> row in rows)
        {
            float space = getSpace(row);
            Vector3 rowMiddle = middle + facing * (toFront - space / 2f);
            toFront -= space;

            // Everybody stays on their own side, so nobody has to cross over.
            var fromLeft = row.OrderBy(
                    unit => Vector3.Dot(unit.transform.position, right)
                )
                .ToList();

            for (int i = 0; i < fromLeft.Count; i++)
                spots[fromLeft[i]] = getGround(
                    rowMiddle + right * (i - (row.Count - 1) / 2f) * space,
                    middle
                );
        }

        return spots;
    }

    static List<List<Entity>> getRows(
        IReadOnlyCollection<Entity> units,
        Vector3 facing
    )
    {
        int unitsPerRow = Mathf.CeilToInt(
            Mathf.Sqrt(units.Count * widthToDepth)
        );
        var rows = new List<List<Entity>>();

        foreach (var line in units.GroupBy(getLine).OrderBy(line => line.Key))
        {
            var fromFront = line.OrderByDescending(
                    unit => Vector3.Dot(unit.transform.position, facing)
                )
                .ToList();

            for (int i = 0; i < fromFront.Count; i += unitsPerRow)
                rows.Add(fromFront.Skip(i).Take(unitsPerRow).ToList());
        }

        return rows;
    }

    static float getSpace(List<Entity> row) =>
        row.Max(unit => unit.size) * spacePerUnit;

    /// <summary> The closest spot where somebody can stand. </summary>
    /// <param name="middle"> The group stays on this side of cliffs and fences. </param>
    static Vector3 getGround(Vector3 spot, Vector3 middle)
    {
        foreach (float distance in new[] { 1.5f, 5f })
        {
            if (
                !NavMesh.SamplePosition(
                    spot,
                    out NavMeshHit ground,
                    distance,
                    NavMesh.AllAreas
                )
            )
                continue;

            if (spot == middle || isCloseBy(middle, ground.position))
                return ground.position;

            break;
        }

        return NavMesh.Raycast(
            middle,
            spot,
            out NavMeshHit edge,
            NavMesh.AllAreas
        )
            ? edge.position
            : middle;
    }

    /// <summary> Whether we can walk between two spots without a long way around. </summary>
    static bool isCloseBy(Vector3 from, Vector3 to)
    {
        if (!NavMesh.Raycast(from, to, out _, NavMesh.AllAreas))
            return true;

        var path = new NavMeshPath();
        if (
            !NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path)
            || path.status != NavMeshPathStatus.PathComplete
        )
            return false;

        float length = 0f;
        for (int i = 1; i < path.corners.Length; i++)
            length += Vector3.Distance(path.corners[i - 1], path.corners[i]);

        return length <= Vector3.Distance(from, to) * longestDetour + 0.5f;
    }
}
