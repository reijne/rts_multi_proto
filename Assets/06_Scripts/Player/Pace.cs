using System.Collections.Generic;
using UnityEngine;

/// <summary> Lets units that go somewhere together arrive together. </summary>
public static class Pace
{
    const float distanceToCatchUp = 6f;

    /// <summary>
    ///     Walk as fast as the slowest one, and wait for who is behind. Whoever
    ///     shoots stays behind the others.
    /// </summary>
    /// <param name="slowest"> How much slower than that somebody may walk to wait. </param>
    /// <param name="roomPerUnit"> How far apart a group of this size can be. </param>
    public static void Keep(
        IReadOnlyList<Entity> units,
        float slowest,
        float roomPerUnit
    )
    {
        float speed = Mathf.Infinity;
        bool hasFront = false;
        bool hasBack = false;
        Vector3 middle = Vector3.zero;
        foreach (Entity unit in units)
        {
            speed = Mathf.Min(speed, unit.moving.movingData.MovementSpeed);
            hasFront |= !Formation.IsBehind(unit);
            hasBack |= Formation.IsBehind(unit);
            middle += unit.transform.position / units.Count;
        }

        // In a box nobody is behind, and a spread group needs more room.
        FormationShape shape = units[0].moving.Shape;
        if (shape == FormationShape.Box)
            hasFront = false;

        float room =
            roomPerUnit
            * Mathf.Sqrt(units.Count)
            * (shape == FormationShape.Spread ? Formation.SpreadRoom : 1f);
        foreach (Entity unit in units)
        {
            Transform body = unit.transform;
            float ahead = Vector3.Dot(body.position - middle, body.forward);
            if (hasFront && hasBack)
                ahead += Formation.IsBehind(unit) ? room : -room / 2f;

            float tooFar =
                Mathf.Max(0f, Mathf.Abs(ahead) - room) / distanceToCatchUp;

            unit.moving.SpeedLimit =
                speed
                * (ahead > 0f ? Mathf.Lerp(1f, slowest, tooFar) : 1f + tooFar);
        }
    }
}
