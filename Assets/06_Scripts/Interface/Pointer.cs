using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Points at a spot on the map with an arrow. When the player looks somewhere
///     else, a row of arrows at the edge of the screen shows which way it is.
/// </summary>
public class Pointer : MonoBehaviour
{
    /// <summary> Only on maps that point at something. </summary>
    public static Pointer singleton { get; private set; }

    [Tooltip("In something as big as the screen. Points down.")]
    [SerializeField]
    RectTransform arrow;

    [Tooltip(
        "They light up one after the other. Points right, and ends there."
    )]
    [SerializeField]
    RectTransform row;

    [SerializeField]
    Graphic[] rowArrows;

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

    const float rowsPerSecond = 0.9f;
    const float leastAlpha = 0.45f;

    /// <summary> No arrow when the player already sees the spot. </summary>
    public bool IsOnlyAtEdge { get; set; } = false;

    void Awake() => singleton = this;

    void LateUpdate()
    {
        bool isShown = Target != null && Game.IsPlaying;
        bool isHere = isShown && isInSight(Target.Value);
        arrow.gameObject.SetActive(isHere && !IsOnlyAtEdge);
        row.gameObject.SetActive(isShown && !isHere);

        if (isHere)
            pointAt(Target.Value);
        else if (isShown)
            showWay(Target.Value);
    }

    static bool isInSight(Vector3 spot)
    {
        Vector3 view = Camera.main.WorldToViewportPoint(spot);
        return view.z > 0f && isInside(view.x) && isInside(view.y);
    }

    /// <summary> From above, because it is down there. </summary>
    void pointAt(Vector3 spot)
    {
        Vector3 view = Camera.main.WorldToViewportPoint(spot);
        Vector2 size = ((RectTransform)arrow.parent).rect.size;
        Vector2 place = (new Vector2(view.x, view.y) - Vector2.one / 2f) * size;
        place.y = Mathf.Min(place.y, size.y / 2f - marginAboveSpot);

        float back = Mathf.Abs(
            Mathf.Sin(Time.unscaledTime * Mathf.PI * jumpsPerSecond)
        );
        arrow.anchoredPosition = place + Vector2.up * back * jump;
    }

    /// <summary> Up on the screen is always the same way on the map. </summary>
    void showWay(Vector3 spot)
    {
        Vector3 toSpot = spot - CameraController.singleton.Focus;
        Vector2 way = new Vector2(toSpot.x, toSpot.z).normalized;
        Vector2 size = ((RectTransform)row.parent).rect.size;

        row.anchoredPosition = way * getRoom(way, size);
        row.localRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg
        );

        // A light that runs in that direction, and then starts again.
        float light =
            Mathf.Repeat(Time.unscaledTime * rowsPerSecond, 1f)
            * (rowArrows.Length + 1);
        for (int i = 0; i < rowArrows.Length; i++)
        {
            Color color = rowArrows[i].color;
            color.a = Mathf.Lerp(1f, leastAlpha, Mathf.Abs(light - i - 1f));
            rowArrows[i].color = color;
        }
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
