using UnityEngine;

/// <summary>
///     Where a river runs, so that we hear it when we look at it.
/// </summary>
public class River : MonoBehaviour
{
    [Tooltip("The middle of the water, from one end to the other.")]
    [SerializeField]
    Vector3[] points = { };

    /// <summary> How far the nearest water is, in meters. </summary>
    public float GetDistance(Vector3 from)
    {
        float nearest = float.PositiveInfinity;
        for (int i = 1; i < points.Length; i++)
            nearest = Mathf.Min(
                nearest,
                getDistanceToLine(from, points[i - 1], points[i])
            );

        return nearest;
    }

    /// <summary> Seen from above, so the height does not matter. </summary>
    static float getDistanceToLine(Vector3 from, Vector3 start, Vector3 end)
    {
        var line = new Vector2(end.x - start.x, end.z - start.z);
        var toPoint = new Vector2(from.x - start.x, from.z - start.z);
        float along = Mathf.Clamp01(
            Vector2.Dot(toPoint, line) / line.sqrMagnitude
        );

        return Vector2.Distance(toPoint, line * along);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 1; i < points.Length; i++)
            Gizmos.DrawLine(points[i - 1], points[i]);
    }
}
