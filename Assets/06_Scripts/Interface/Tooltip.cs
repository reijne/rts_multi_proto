using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A small panel that explains the button under the cursor.
/// </summary>
public class Tooltip : MonoBehaviour
{
    public static Tooltip singleton { get; private set; }

    [Tooltip("Gets as big as the texts in it.")]
    [SerializeField]
    RectTransform panel;

    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI text;

    [Tooltip("What is in one of these is explained above all of it.")]
    [SerializeField]
    RectTransform[] keepVisible;

    // Between the button and the panel, and the panel and the edge of the screen.
    const float margin = 12f;

    InterfaceButton button;

    void Awake()
    {
        singleton = this;
        panel.gameObject.SetActive(false);
    }

    public void Show(InterfaceButton button) => this.button = button;

    public void Hide(InterfaceButton button)
    {
        if (this.button == button)
            this.button = null;
    }

    // After the buttons decided what they show.
    void LateUpdate()
    {
        bool isShown = button != null && button.isActiveAndEnabled;
        panel.gameObject.SetActive(isShown);
        if (!isShown)
            return;

        title.text = button.TooltipTitle;
        text.text = button.TooltipText;

        // So we know how big it is.
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        place(button.transform);
    }

    /// <summary> Above the button, or below it when there is no room. </summary>
    void place(Transform target)
    {
        var area = (RectTransform)transform;
        Bounds around = target is RectTransform onScreen
            ? getBounds(onScreen)
            : getBounds(target.GetComponentInChildren<Collider>());
        Vector2 size = panel.rect.size;
        Rect screen = area.rect;

        float y = around.max.y + margin;
        foreach (RectTransform whole in keepVisible)
            if (target.IsChildOf(whole))
                y = getBounds(whole).max.y + margin;

        if (y + size.y > screen.yMax - margin)
            y = around.min.y - margin - size.y;

        float x = Mathf.Clamp(
            around.center.x - size.x / 2f,
            screen.xMin + margin,
            screen.xMax - margin - size.x
        );

        panel.localPosition = new Vector3(x, y);
    }

    Bounds getBounds(RectTransform target) =>
        RectTransformUtility.CalculateRelativeRectTransformBounds(
            transform,
            target
        );

    /// <summary> Of a button that stands in the world. </summary>
    Bounds getBounds(Collider target)
    {
        Entity.TryGetScreenRect(target.bounds, out Rect fromTop);
        Vector2 min = toLocal(fromTop.xMin, Screen.height - fromTop.yMax);
        Vector2 max = toLocal(fromTop.xMax, Screen.height - fromTop.yMin);
        return new Bounds((min + max) / 2f, max - min);
    }

    Vector2 toLocal(float x, float y)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform,
            new Vector2(x, y),
            null,
            out Vector2 local
        );
        return local;
    }
}
