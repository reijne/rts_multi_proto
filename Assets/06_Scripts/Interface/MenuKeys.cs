using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Lets the arrow keys choose a button of this menu. The first press goes to
///     the first button, and Unity itself finds the way from there.
/// </summary>
public class MenuKeys : MonoBehaviour
{
    [Tooltip("Can be nothing, then it is the first one inside.")]
    [SerializeField]
    Selectable first;

    // After the event system, or the same press would go to the second button.
    void LateUpdate()
    {
        if (
            Input.GetButtonDown("Vertical") || Input.GetButtonDown("Horizontal")
        )
            chooseFirst();
    }

    /// <summary> Only when no button of this menu is chosen yet. </summary>
    void chooseFirst()
    {
        GameObject chosen = EventSystem.current.currentSelectedGameObject;
        if (chosen != null && chosen.transform.IsChildOf(transform))
            return;

        (first != null ? first : GetComponentInChildren<Selectable>()).Select();
    }
}
