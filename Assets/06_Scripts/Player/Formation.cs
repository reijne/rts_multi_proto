using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary> The ways in which a group can stand. </summary>
public enum FormationShape
{
    /// <summary> Wide rows, so many can fight at the same time. </summary>
    Line,

    /// <summary> The swords all around the others. </summary>
    Box,

    /// <summary> Far apart, so a big hit does not get everybody. </summary>
    Spread,

    /// <summary> Two halves with room in between. </summary>
    Split,
}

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

    /// <summary> How much further apart a spread group stands. </summary>
    public const float SpreadRoom = 2.4f;

    const float roomBetweenHalves = 9f;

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
        Vector3 facing,
        FormationShape shape = FormationShape.Line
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

        foreach (var (unit, place) in getPlaces(units, right, facing, shape))
            spots[unit] = getGround(
                middle + right * place.x + facing * place.y,
                middle
            );

        return spots;
    }

    /// <returns> Meters to the right and to the front, from the middle. </returns>
    static Dictionary<Entity, Vector2> getPlaces(
        IReadOnlyCollection<Entity> units,
        Vector3 right,
        Vector3 facing,
        FormationShape shape
    )
    {
        switch (shape)
        {
            case FormationShape.Box:
                return getBox(units, right, facing);
            case FormationShape.Spread:
                return getLines(units, right, facing, widthToDepth, SpreadRoom);
            case FormationShape.Split:
                return getHalves(units, right, facing);
            default:
                return getLines(units, right, facing, widthToDepth);
        }
    }

    /// <param name="room"> How much further apart than normal. </param>
    static Dictionary<Entity, Vector2> getLines(
        IReadOnlyCollection<Entity> units,
        Vector3 right,
        Vector3 facing,
        float widthToDepth,
        float room = 1f
    )
    {
        var places = new Dictionary<Entity, Vector2>();
        List<List<Entity>> rows = getRows(units, facing, widthToDepth);
        float toFront = rows.Sum(getSpace) * room / 2f;

        foreach (List<Entity> row in rows)
        {
            float space = getSpace(row) * room;

            // Everybody stays on their own side, so nobody has to cross over.
            var fromLeft = row.OrderBy(
                    unit => Vector3.Dot(unit.transform.position, right)
                )
                .ToList();

            for (int i = 0; i < fromLeft.Count; i++)
                places[fromLeft[i]] = new Vector2(
                    (i - (row.Count - 1) / 2f) * space,
                    toFront - space / 2f
                );

            toFront -= space;
        }

        return places;
    }

    /// <summary> Two groups next to each other, each with its own lines. </summary>
    static Dictionary<Entity, Vector2> getHalves(
        IReadOnlyCollection<Entity> units,
        Vector3 right,
        Vector3 facing
    )
    {
        var halves = new[] { new List<Entity>(), new List<Entity>() };
        foreach (var line in units.GroupBy(getLine))
        {
            var fromLeft = line.OrderBy(
                    unit => Vector3.Dot(unit.transform.position, right)
                )
                .ToList();

            // The smallest half gets the one that is left.
            int extra = halves[0].Count <= halves[1].Count ? 1 : 0;
            int toTheLeft = (fromLeft.Count + extra) / 2;
            halves[0].AddRange(fromLeft.Take(toTheLeft));
            halves[1].AddRange(fromLeft.Skip(toTheLeft));
        }

        var places = new Dictionary<Entity, Vector2>();
        for (int i = 0; i < halves.Length; i++)
        {
            if (halves[i].Count == 0)
                continue;

            var lines = getLines(halves[i], right, facing, widthToDepth);
            float width = lines.Values.Max(place => place.x);
            float side = i == 0 ? -1f : 1f;
            foreach (var (unit, place) in lines)
                places[unit] =
                    place
                    + Vector2.right * side * (roomBetweenHalves / 2f + width);
        }

        return places;
    }

    /// <summary> Wizards in the middle, and the swords all around them. </summary>
    static Dictionary<Entity, Vector2> getBox(
        IReadOnlyCollection<Entity> units,
        Vector3 right,
        Vector3 facing
    )
    {
        var inside = units.Where(IsBehind).ToList();
        if (inside.Count == 0 || inside.Count == units.Count)
            return getLines(units, right, facing, 1f);

        var places = getLines(inside, right, facing, 1f);
        float space = getSpace(units);
        var half = new Vector2(
            places.Values.Max(place => place.x),
            places.Values.Max(place => place.y)
        );

        Vector3 middle = Vector3.zero;
        foreach (Entity unit in units)
            middle += unit.transform.position / units.Count;
        Vector2 getPlaceNow(Entity unit)
        {
            Vector3 fromMiddle = unit.transform.position - middle;
            return new Vector2(
                Vector3.Dot(fromMiddle, right),
                Vector3.Dot(fromMiddle, facing)
            );
        }

        // Whoever is close to the middle gets a spot in the first ring.
        var around = units
            .Where(unit => !IsBehind(unit))
            .OrderBy(unit => getPlaceNow(unit).sqrMagnitude)
            .ToList();
        while (around.Count > 0)
        {
            half += Vector2.one * space;
            float length = 4f * (half.x + half.y);
            int amount = Mathf.Min(
                around.Count,
                Mathf.FloorToInt(length / space)
            );
            var spots = new List<Vector2>();
            for (int i = 0; i < amount; i++)
                spots.Add(getSpotOnBox(half, (float)i / amount));

            giveClosest(
                around.Take(amount).OrderBy(unit => angle(getPlaceNow(unit))),
                spots.OrderBy(angle),
                getPlaceNow,
                places
            );
            around.RemoveRange(0, amount);
        }

        return places;
    }

    static float angle(Vector2 place) => Mathf.Atan2(place.y, place.x);

    /// <param name="part">
    ///     From 0 to 1, starts in the middle of the front and goes around.
    /// </param>
    static Vector2 getSpotOnBox(Vector2 half, float part)
    {
        float left = part * 4f * (half.x + half.y);
        if (left <= half.x)
            return new Vector2(left, half.y);

        left -= half.x;
        if (left <= 2f * half.y)
            return new Vector2(half.x, half.y - left);

        left -= 2f * half.y;
        if (left <= 2f * half.x)
            return new Vector2(half.x - left, -half.y);

        left -= 2f * half.x;
        if (left <= 2f * half.y)
            return new Vector2(-half.x, left - half.y);

        return new Vector2(left - 2f * half.y - half.x, half.y);
    }

    /// <summary>
    ///     Both are in the order of a circle, so only how far we turn it makes a
    ///     difference for how much everybody has to walk.
    /// </summary>
    static void giveClosest(
        IEnumerable<Entity> units,
        IEnumerable<Vector2> spots,
        System.Func<Entity, Vector2> getPlaceNow,
        Dictionary<Entity, Vector2> places
    )
    {
        List<Entity> all = units.ToList();
        List<Vector2> circle = spots.ToList();
        float getWalk(int turn) =>
            all.Select(
                    (unit, i) =>
                        Vector2.Distance(
                            getPlaceNow(unit),
                            circle[(i + turn) % circle.Count]
                        )
                )
                .Sum();

        int best = Enumerable.Range(0, circle.Count).OrderBy(getWalk).First();
        for (int i = 0; i < all.Count; i++)
            places[all[i]] = circle[(i + best) % circle.Count];
    }

    static List<List<Entity>> getRows(
        IReadOnlyCollection<Entity> units,
        Vector3 facing,
        float widthToDepth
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

    static float getSpace(IReadOnlyCollection<Entity> row) =>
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
