using UnityEngine;

/// <summary>
///     Shows a sword instead of the normal cursor, when a click is an attack.
/// </summary>
public class AttackCursor : MonoBehaviour
{
    [SerializeField]
    Texture2D sword;

    [Tooltip("The point of the sword, in pixels from the top left.")]
    [SerializeField]
    Vector2 point;

    bool isShown = false;

    void Update()
    {
        bool isAttack =
            EntityController.singleton.IsAttackClick
            && !Game.IsCursorOnInterface;

        if (isAttack != isShown)
            show(isAttack);
    }

    void OnDisable() => show(false);

    void show(bool isAttack)
    {
        isShown = isAttack;
        Cursor.SetCursor(
            isAttack ? sword : null,
            isAttack ? point : Vector2.zero,
            CursorMode.Auto
        );
    }
}
