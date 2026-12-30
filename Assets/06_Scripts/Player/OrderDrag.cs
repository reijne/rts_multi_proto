using UnityEngine;

/// <summary>
///     A click on the ground, as long as the button is down. Dragging turns the
///     formation: its front will look at the cursor.
/// </summary>
public class OrderDrag
{
    /// <summary> Where the units have to go. </summary>
    public readonly Vector3 spot;

    readonly int button;
    readonly Vector2 start;
    readonly float startTime;

    // A shorter drag, in pixels or in seconds, is a click with an unsteady hand.
    const float shortest = 30f;
    const float secondsToStart = 0.25f;

    /// <param name="button"> The number of the mouse button that is down. </param>
    public OrderDrag(Vector3 spot, int button)
    {
        this.spot = spot;
        this.button = button;
        start = Input.mousePosition;
        startTime = Time.unscaledTime;
    }

    public bool IsReleased => !Input.GetMouseButton(button);

    /// <summary> Where the front has to look. </summary>
    /// <returns> Nothing when it was only a click. </returns>
    public Vector3? GetFacing() => GetFacing(Input.mousePosition);

    public Vector3? GetFacing(Vector2 cursor)
    {
        if (
            Time.unscaledTime - startTime < secondsToStart
            || Vector2.Distance(cursor, start) < shortest
        )
            return null;

        // Hills would make it jump, so look at a flat ground instead.
        Ray ray = Camera.main.ScreenPointToRay(cursor);
        if (!new Plane(Vector3.up, spot).Raycast(ray, out float distance))
            return null;

        Vector3 facing = ray.GetPoint(distance) - spot;
        return facing == Vector3.zero ? null : facing;
    }
}
