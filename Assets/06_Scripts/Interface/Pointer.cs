using UnityEngine;

/// <summary>
///     Points at a spot on the map with an arrow. That stays at the edge of the
///     screen when the player looks somewhere else.
/// </summary>
public class Pointer : MonoBehaviour
{
    [Tooltip("In something as big as the screen. The picture points right.")]
    [SerializeField]
    RectTransform arrow;

    /// <summary> Nothing when there is nothing to point at. </summary>
    public Vector3? Target { get; set; } = null;

    // This part of the screen from the edge, the spot is hard to see.
    const float edge = 0.04f;

    // Leaves room for everything else on the screen.
    const float marginAside = 90f;
    const float marginAbove = 320f;
    const float marginBelow = 270f;

    // The arrow itself is above the spot, and may not go behind the hint.
    const float marginAboveSpot = 440f;

    const float jump = 22f;
    const float jumpsPerSecond = 1.1f;

    void LateUpdate()
    {
        arrow.gameObject.SetActive(Target != null && Game.IsPlaying);
        if (arrow.gameObject.activeSelf)
            pointAt(Target.Value);
    }

    void pointAt(Vector3 spot)
    {
        Vector3 view = Camera.main.WorldToViewportPoint(spot);
        Vector2 size = ((RectTransform)arrow.parent).rect.size;
        Vector2 place = (new Vector2(view.x, view.y) - Vector2.one / 2f) * size;
        Vector2 way = Vector2.down;

        if (view.z < 0f || !isInside(view.x) || !isInside(view.y))
        {
            // Behind the camera everything is the other way around.
            way = (view.z < 0f ? -place : place).normalized;
            place = way * getRoom(way, size);
        }
        else
            place.y = Mathf.Min(place.y, size.y / 2f - marginAboveSpot);

        float back = Mathf.Abs(
            Mathf.Sin(Time.unscaledTime * Mathf.PI * jumpsPerSecond)
        );
        arrow.anchoredPosition = place - way * back * jump;
        arrow.localRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg
        );
    }

    static bool isInside(float part) => part > edge && part < 1f - edge;

    /// <summary> How far we can go this way, from the middle of the screen. </summary>
    static float getRoom(Vector2 way, Vector2 size)
    {
        float aside = size.x / 2f - marginAside;
        float upOrDown = size.y / 2f - (way.y > 0f ? marginAbove : marginBelow);
        return Mathf.Min(
            aside / Mathf.Max(0.001f, Mathf.Abs(way.x)),
            upOrDown / Mathf.Max(0.001f, Mathf.Abs(way.y))
        );
    }
}
