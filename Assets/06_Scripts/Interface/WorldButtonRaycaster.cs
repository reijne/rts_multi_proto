using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
///     Finds the buttons that stand in the world, for the same clicks and tooltips
///     as the ones on the screen. Those always go first, and so does a unit that
///     stands in front of it.
///
///     Belongs on the camera. The buttons have a collider in the UI layer.
/// </summary>
public class WorldButtonRaycaster : PhysicsRaycaster
{
    protected override void Awake()
    {
        base.Awake();
        eventMask = Layers.UI;
    }

    public override void Raycast(
        PointerEventData cursor,
        List<RaycastResult> results
    )
    {
        int others = results.Count;
        base.Raycast(cursor, results);
        if (
            results.Count > others
            && EntityController.singleton.HasUnitInFront(
                cursor.position,
                results[others].distance
            )
        )
            results.RemoveRange(others, results.Count - others);
    }
}
