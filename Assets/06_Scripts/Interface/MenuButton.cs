using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Shows which button of a menu is chosen, with the mouse or with the arrow
///     keys. A wooden sign swings on its chains, and ink changes color.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class MenuButton
    : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler
{
    [Tooltip("The picture or the words that change color.")]
    [SerializeField]
    Graphic graphic;

    [SerializeField]
    Color normal = Color.white;

    [SerializeField]
    Color chosen = Color.white;

    [Tooltip("Hangs on chains, and turns around its pivot. Can be nothing.")]
    [SerializeField]
    RectTransform sign;

    [SerializeField]
    float degrees = 2.4f;

    [Tooltip("Only there while this button is chosen. Can be nothing.")]
    [SerializeField]
    GameObject mark;

    const float swingsPerSecond = 1.3f;
    const float secondsToCalm = 0.8f;

    Selectable selectable;

    // Long ago, so the sign hangs still.
    float chosenAt = -100f;

    // Moving the mouse over something else does not count while dragging.
    static bool isDragging => Input.GetMouseButton(0);

    void Awake() => selectable = GetComponent<Selectable>();

    void OnEnable() => show(false);

    void OnDisable()
    {
        // Otherwise it is still chosen when this menu comes back.
        EventSystem events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject == gameObject)
            events.SetSelectedGameObject(null);
        show(false);
    }

    public void OnPointerEnter(PointerEventData pointer)
    {
        if (selectable.IsInteractable() && !isDragging)
            selectable.Select();
    }

    public void OnPointerExit(PointerEventData pointer)
    {
        EventSystem events = EventSystem.current;
        if (events.currentSelectedGameObject == gameObject && !isDragging)
            events.SetSelectedGameObject(null);
    }

    public void OnSelect(BaseEventData data)
    {
        chosenAt = Time.unscaledTime;
        show(true);
    }

    public void OnDeselect(BaseEventData data) => show(false);

    void show(bool isChosen)
    {
        graphic.color = isChosen ? chosen : normal;
        if (mark != null)
            mark.SetActive(isChosen);
    }

    void Update()
    {
        if (sign == null)
            return;

        // The time stands still in the menus of a match.
        float passed = Time.unscaledTime - chosenAt;
        float angle =
            degrees
            * Mathf.Exp(-passed / secondsToCalm)
            * Mathf.Sin(passed * swingsPerSecond * Mathf.PI * 2f);
        sign.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
