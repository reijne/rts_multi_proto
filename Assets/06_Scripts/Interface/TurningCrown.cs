using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A crown that turns around, so the player sees that something is happening.
///
///     In a browser the page itself shows it. The game stands still there while a
///     map opens, and the page does not.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class TurningCrown : MonoBehaviour
{
    [Tooltip("The pictures are next to each other, and the page has the same.")]
    [SerializeField]
    int pictures = 24;

    [SerializeField]
    float picturesPerSecond = 20f;

    RawImage image;

    void Awake() => image = GetComponent<RawImage>();

    void Start()
    {
        // From the bottom left, in pixels.
        var corners = new Vector3[4];
        image.rectTransform.GetWorldCorners(corners);
        Vector2 middle = (corners[0] + corners[2]) / 2f;
        float size = corners[2].y - corners[0].y;

        image.enabled = !BrowserPage.ShowCrown(
            middle.x / Screen.width,
            1f - middle.y / Screen.height,
            size / Screen.height
        );
    }

    /// <summary> The new scene is there. </summary>
    public void Hide() => BrowserPage.HideCrown();

    void OnDestroy() => Hide();

    void Update()
    {
        int now = (int)(Time.unscaledTime * picturesPerSecond) % pictures;
        image.uvRect = new Rect((float)now / pictures, 0f, 1f / pictures, 1f);
    }
}
