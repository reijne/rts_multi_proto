using TMPro;
using UnityEngine;

/// <summary>
///     The sign with your gold. It shakes and turns red when you want something
///     that is too expensive, so you see it too when the sound is off.
/// </summary>
public class GoldSign : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI text;

    const float secondsToShake = 0.6f;
    const float distance = 12f;
    const float shakesPerSecond = 6f;

    RectTransform sign;
    Vector2 position;
    Color color;

    // From 1 when it starts to shake, to 0 when it hangs still again.
    float left = 0f;

    void Start()
    {
        sign = (RectTransform)transform;
        position = sign.anchoredPosition;
        color = text.color;
        ResourceController.singleton.OnRefused += () => left = 1f;
    }

    void Update()
    {
        if (left <= 0f)
            return;

        left = Mathf.Max(0f, left - Time.unscaledDeltaTime / secondsToShake);
        float swing = Mathf.Sin(
            (1f - left) * secondsToShake * shakesPerSecond * 2f * Mathf.PI
        );

        sign.anchoredPosition =
            position + Vector2.right * (left * left * distance * swing);
        text.color = Color.Lerp(color, TrainingButton.TooExpensive, left * 2f);
    }
}
