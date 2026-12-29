using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
///     The little red circle on a button. It does the same as the right mouse
///     button, for players who do not know about that.
/// </summary>
public class CancelButton : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData click) =>
        GetComponentInParent<InterfaceButton>().Cancel();
}
