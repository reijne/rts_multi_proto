using TMPro;
using UnityEngine;

/// <summary>
///     Big news in the middle of the screen, for a few seconds.
/// </summary>
public class Announcement : MonoBehaviour
{
    static Announcement singleton;

    [SerializeField]
    CanvasGroup group;

    [SerializeField]
    TextMeshProUGUI text;

    [SerializeField]
    float secondsToShow = 4f;

    const float secondsToFade = 1f;

    // Starts a bit too big, so it catches the eye.
    const float secondsToShrink = 0.25f;
    const float biggest = 1.4f;

    float shownAt = float.NegativeInfinity;

    void Awake()
    {
        singleton = this;
        group.alpha = 0f;
    }

    public static void Show(string message, Color color)
    {
        if (singleton == null)
            return;

        singleton.text.text = message;
        singleton.text.color = color;
        singleton.shownAt = Time.time;
    }

    /// <summary> Something more important is on the screen now. </summary>
    public static void Hide()
    {
        if (singleton != null)
            singleton.shownAt = float.NegativeInfinity;
    }

    void Update()
    {
        float passed = Time.time - shownAt;
        group.alpha = Mathf.Clamp01((secondsToShow - passed) / secondsToFade);
        text.transform.localScale =
            Vector3.one
            * Mathf.SmoothStep(biggest, 1f, passed / secondsToShrink);
    }
}
