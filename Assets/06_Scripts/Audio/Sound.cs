/// <summary>
///     Everything in the game that makes a sound. Add new ones at the end, since
///     the sound set remembers their number.
/// </summary>
public enum Sound
{
    None,

    // The interface.
    Click,
    SelectFootman,
    SelectFootmanBuilding,
    Order,
    Train,
    NotEnoughGold,

    // Units and buildings.
    UnitReady,
    FootmanHit,
    Fireball,
    FireHit,
    IceBolt,
    IceHit,
    Smash = 15,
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
    SelectWizard,
    SelectWizardBuilding,
    GruntHit,
    HitBuilding,
    GruntShout,
    Gold,
    AttackComing,
    MatchStart,
    VictoryLast,
    FootmanSelectVoice,
    FootmanOrderVoice,
    Birds,
    River,
    Birdsong,
    MenuMusic,

    // What somebody says.
    WizardSelectVoice,
    WizardOrderVoice,
    GruntVoice,
    TellUnderAttack,
    TellPortalCaptured,
    TellPortalLost,
    TellGolem,
    TellLich,
    StoryCanyonPass,
    StoryRiverCrossing,
    StoryCrownHill,

    // Added after the choices of round 4.
    Breeze,
    VictoryVillage,
    StoryTwinPortals,
    TellStronger,
    TellFirstPortal,
    TellGateOpen,

    // What happens to the goal of a map.
    TellRaided,
    TellOneLeft,
    TellThreeSides,
    MusicRaided,
    MusicOneLeft,
    MusicGolem,
    MusicSiege,
    Thunder,
}
