using UnityEngine;

/// <summary>
///     An enemy to walk to, and our own place around it.
/// </summary>
public readonly struct MovingTarget
{
    public readonly Entity entity;

    /// <summary> Stand still when the enemy is this close. </summary>
    public readonly float closeEnoughDistance;

    // Where our place is, seen from the enemy.
    readonly float angle;

    // Somewhere above the ground, to find the wall of a building.
    const float wallHeight = 0.5f;
    const float outsideOfBuildings = 60f;

    public MovingTarget(Entity entity, float closeEnoughDistance, float angle)
    {
        this.entity = entity;
        this.closeEnoughDistance = closeEnoughDistance;
        this.angle = angle;
    }

    public Vector3 GetSpot()
    {
        Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        return getEdge(direction) + direction * closeEnoughDistance * 0.9f;
    }

    /// <summary> The wall on our side for a building, the middle for a unit. </summary>
    Vector3 getEdge(Vector3 direction)
    {
        Vector3 middle = entity.transform.position;
        if (!entity.IsBuilding)
            return middle;

        var toMiddle = new Ray(
            middle + Vector3.up * wallHeight + direction * outsideOfBuildings,
            -direction
        );

        if (
            !entity.collider.Raycast(
                toMiddle,
                out RaycastHit wall,
                outsideOfBuildings
            )
        )
            return middle;

        return new Vector3(wall.point.x, middle.y, wall.point.z);
    }
}
