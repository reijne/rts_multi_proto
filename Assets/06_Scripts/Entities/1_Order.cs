using UnityEngine;

public enum OrderKind
{
    /// <summary> Go somewhere, without fighting on the way. </summary>
    Move,

    /// <summary> Go somewhere, and fight the enemies on the way. </summary>
    AttackMove,

    /// <summary> Follow one enemy until it is gone. </summary>
    Attack,
}

/// <summary>
///     Something a unit has to do, given by the player or by the enemy camp.
/// </summary>
public readonly struct Order
{
    public readonly OrderKind kind;

    /// <summary> Who to attack, only for that kind of order. </summary>
    public readonly Entity target;

    /// <summary> Where to look after getting there, if that matters. </summary>
    public readonly Vector3? facing;

    readonly Vector3 spot;

    Order(OrderKind kind, Vector3 spot, Vector3? facing, Entity target)
    {
        this.kind = kind;
        this.spot = spot;
        this.facing = facing;
        this.target = target;
    }

    public static Order Move(Vector3 spot, Vector3? facing = null) =>
        new Order(OrderKind.Move, spot, facing, null);

    public static Order AttackMove(Vector3 spot, Vector3? facing = null) =>
        new Order(OrderKind.AttackMove, spot, facing, null);

    public static Order Attack(Entity target) =>
        new Order(OrderKind.Attack, target.transform.position, null, target);

    /// <summary> Where this order brings us, an enemy can walk away. </summary>
    public Vector3 Spot => target != null ? target.transform.position : spot;

    /// <summary> Whether the enemy we have to attack is still there. </summary>
    public bool IsPossible =>
        kind != OrderKind.Attack || (target != null && target.IsEnabled);
}
