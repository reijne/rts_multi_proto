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

    [Header("Status, always visible")]
    [SerializeField]
    TextMeshProUGUI statusText;

    [SerializeField]
    GameObject progressBar;

    [SerializeField]
    Image progressFill;

    [Header("Message, after a capture")]
    [SerializeField]
    CanvasGroup message;

    [SerializeField]
    TextMeshProUGUI messageText;

    [SerializeField]
    TextMeshProUGUI messageShadow;

    [SerializeField]
    float secondsToShowMessage = 4f;

    const float secondsToFade = 1f;

    float hideMessageAt;

    bool isOurs => capturePoint.Owner == EntityActor.player;

    void Start()
    {
        message.alpha = 0f;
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

        message.alpha = Mathf.Clamp01(
            (hideMessageAt - Time.time) / secondsToFade
        );
    }

    string getStatus()
    {
        if (capturePoint.IsContested)
            return "Both sides are at the portal";

        if (capturePoint.Progress > 0f)
            return isOurs
                ? "The enemy is taking your portal!"
                : "Capturing the portal";

        return isOurs
            ? "Your portal: earns gold"
            : "Enemy portal: sends extra grunts";
    }

    void showMessage()
    {
        messageText.text = isOurs ? "Portal captured!" : "Portal lost!";
        messageShadow.text = messageText.text;
        messageText.color = Color.Lerp(
            capturePoint.GetColor(capturePoint.Owner),
            Color.white,
            0.3f
        );
        hideMessageAt = Time.time + secondsToShowMessage;
    }
}
