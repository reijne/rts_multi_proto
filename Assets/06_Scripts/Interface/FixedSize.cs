using UnityEngine;

/// <summary>
///     Keeps a menu as big as it is, whatever the player chooses for the rest of
///     the interface. Menus just fit on the screen, and the slider for the size
///     should not move while the player drags it.
/// </summary>
public class FixedSize : MonoBehaviour
{
    [Tooltip("The size of the screen that this menu is made for.")]
    [SerializeField]
    Vector2 screen = new Vector2(1920f, 1080f);

    Canvas canvas;

    void OnEnable()
    {
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        LateUpdate();
    }

    void LateUpdate()
    {
        Rect all = canvas.pixelRect;
        float size = Mathf.Min(all.width / screen.x, all.height / screen.y);
        transform.localScale = Vector3.one * (size / canvas.scaleFactor);
    }
}
