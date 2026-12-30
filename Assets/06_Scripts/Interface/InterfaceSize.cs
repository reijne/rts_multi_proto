using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Makes everything on this canvas as big as the player wants it.
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
public class InterfaceSize : MonoBehaviour
{
    CanvasScaler scaler;
    Vector2 normal;

    void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        normal = scaler.referenceResolution;
    }

    // A smaller canvas is stretched more, so everything on it is bigger.
    void Update() =>
        scaler.referenceResolution = normal / GameSettings.InterfaceSize;
}
