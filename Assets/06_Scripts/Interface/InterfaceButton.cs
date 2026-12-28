using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
///     A button that explains itself while the cursor is on it.
/// </summary>
public abstract class InterfaceButton
    : MonoBehaviour,
        IPointerClickHandler,
        IPointerEnterHandler,
        IPointerExitHandler
{
    /// <summary> The first line, what it is. </summary>
    public abstract string TooltipTitle { get; }

    /// <summary> What it does, and what it costs. </summary>
    public abstract string TooltipText { get; }

    protected abstract void press();

    public void OnPointerClick(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            press();
    }

    public void OnPointerEnter(PointerEventData cursor)
    {
        if (Tooltip.singleton != null)
            Tooltip.singleton.Show(this);
    }

    public void OnPointerExit(PointerEventData cursor)
    {
        if (Tooltip.singleton != null)
            Tooltip.singleton.Hide(this);
    }
}
