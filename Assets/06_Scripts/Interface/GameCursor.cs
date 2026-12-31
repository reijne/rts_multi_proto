using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Shows what a click does: a sword for an attack, a hand for a button, and an
///     arrow for everything else.
/// </summary>
public class GameCursor : MonoBehaviour
{
    [Serializable]
    struct Look
    {
        public Texture2D picture;

        [Tooltip("Where it points at, in pixels from the top left.")]
        public Vector2 point;
    }

    [Tooltip("The player chooses one of these in the settings.")]
    [SerializeField]
    Look[] arrows;

    [SerializeField]
    Look button;

    [SerializeField]
    Look attack;

    readonly List<RaycastResult> underCursor = new List<RaycastResult>();
    Texture2D shown = null;

    void Update()
    {
        Look look = getLook();
        if (look.picture == shown)
            return;

        shown = look.picture;
        Cursor.SetCursor(look.picture, look.point, CursorMode.Auto);
    }

    Look arrow => arrows[Mathf.Clamp(GameSettings.Arrow, 0, arrows.Length - 1)];

    Look getLook()
    {
        if (Game.IsCursorOnInterface)
            return isOnButton() ? button : arrow;

        // There are no units in the main menu.
        bool isAttack =
            EntityController.singleton != null
            && EntityController.singleton.IsAttackClick;
        return isAttack ? attack : arrow;
    }

    bool isOnButton()
    {
        EventSystem events = EventSystem.current;
        events.RaycastAll(
            new PointerEventData(events) { position = Input.mousePosition },
            underCursor
        );
        if (underCursor.Count == 0)
            return false;

        GameObject top = underCursor[0].gameObject;
        Selectable selectable = top.GetComponentInParent<Selectable>();
        return selectable != null
            ? selectable.IsInteractable()
            : top.GetComponentInParent<InterfaceButton>() != null;
    }
}
