using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Tells the player who holds the portal, and when that changes.
/// </summary>
public class CapturePointDisplay : MonoBehaviour
{
    [SerializeField]
    CapturePoint capturePoint;

    [Tooltip("What the player calls it.")]
    [SerializeField]
    string displayName = "portal";

    [Tooltip("Whether to tell in the middle of the screen who captured it.")]
    [SerializeField]
    bool hasMessages = true;

    [Header("Status, always visible")]
    [SerializeField]
    TextMeshProUGUI statusText;

    [SerializeField]
    GameObject progressBar;

    [SerializeField]
    Image progressFill;

    bool isOurs => capturePoint.Owner == EntityActor.player;

    void Start()
    {
        if (hasMessages)
            capturePoint.OnCaptured += showMessage;
    }

    void OnDestroy()
    {
        capturePoint.OnCaptured -= showMessage;
    }

    void Update()
    {
        // The other side is the one that captures.
        bool isCapturing = capturePoint.Progress > 0f;
        Color color = capturePoint.GetColor(
            isCapturing ? capturePoint.Other : capturePoint.Owner
        );

        statusText.text = getStatus();
        statusText.color = Color.Lerp(color, Color.white, 0.45f);

        progressBar.SetActive(isCapturing);
        if (isCapturing)
        {
            progressFill.color = color;
            progressFill.rectTransform.anchorMax = new Vector2(
                capturePoint.Progress,
                1f
            );
        }
    }

    string getStatus()
    {
        if (capturePoint.IsContested)
            return $"Both sides are at the {displayName}";

        if (capturePoint.IsDeserted)
            return $"Nobody guards your {displayName}!";

        if (capturePoint.Progress > 0f)
            return isOurs
                ? $"The enemy is taking your {displayName}!"
                : $"Capturing the {displayName}";

        return isOurs
            ? $"Your {displayName}: earns gold"
            : $"Enemy {displayName}: sends extra enemies";
    }

    void showMessage() =>
        Announcement.Show(
            isOurs ? "Portal captured!" : "Portal lost!",
            Color.Lerp(
                capturePoint.GetColor(capturePoint.Owner),
                Color.white,
                0.3f
            )
        );
}
