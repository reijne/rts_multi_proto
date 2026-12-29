using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A bar in the interface that gets shorter, and red when there is little left.
/// </summary>
public class HealthBar : MonoBehaviour
{
    [SerializeField]
    Image fill;

    [SerializeField]
    Color healthy = new Color(0.2f, 0.85f, 0.25f);

    [SerializeField]
    Color wounded = new Color(0.95f, 0.25f, 0.15f);

    [Tooltip("Below this part of the health the bar has the other color.")]
    [Range(0f, 1f)]
    [SerializeField]
    float woundedBelow = 0.35f;

    /// <param name="fraction"> From 0 to 1. </param>
    public void Show(float fraction)
    {
        // Not `fillAmount`, that only works with a picture.
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        fill.color = fraction < woundedBelow ? wounded : healthy;
    }
}
