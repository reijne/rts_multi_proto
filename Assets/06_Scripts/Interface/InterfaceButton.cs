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

    /// <summary> Take back what a click did, for the buttons that can. </summary>
    public virtual void Cancel() { }

    public void OnPointerClick(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            press();
        else if (click.button == PointerEventData.InputButton.Right)
            Cancel();
    }

    public void OnPointerEnter(PointerEventData cursor)
    {
        if (Tooltip.singleton != null)
            Tooltip.singleton.Show(this);
    }

    public void OnPointerExit(PointerEventData cursor) => hideTooltip();

    // Then the cursor never leaves it.
    void OnDisable() => hideTooltip();

    void hideTooltip()
    {
        if (Tooltip.singleton != null)
            Tooltip.singleton.Hide(this);
    }
}
