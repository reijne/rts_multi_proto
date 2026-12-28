/// <summary>
///     Everything in the game that makes a sound. Add new ones at the end, since
///     the sound sets remember their number.
/// </summary>
public enum Sound
{
    None,

    // The interface.
    Click,
    SelectUnits,
    SelectBuilding,
    Order,
    Train,
    NotEnoughGold,

    // Units and buildings.
    UnitReady,
    Sword,
    Fireball,
    FireHit,
    IceBolt,
    IceHit,
    Throw,
    Thud,
    Smash,
    LichBolt,
    LichHit,
    Death,
    BuildingDestroyed,

    // News.
    UnderAttack,
    PortalCaptured,
    PortalLost,
    Victory,
    Defeat,

    // Later additions.
    Heal,
    Roar,
    Footstep,
    Upgrade,
    GruntDeath,
    LichDeath,
    GolemDeath,
}
