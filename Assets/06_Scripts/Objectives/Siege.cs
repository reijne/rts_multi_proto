using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
///     On this map the player defends. Small groups come out of the portals until
///     the player holds both of them. That opens the gates of the enemy camp, and
///     a while later its whole army attacks both portals and the base at once.
///     Whenever a portal falls then, lightning strikes the base.
/// </summary>
public class Siege : MonoBehaviour, IGoal
{
    [Serializable]
    class Side
    {
        [Tooltip("What the player calls the portal.")]
        public string displayName;

        public CapturePoint portal;

        [Tooltip("Outside the gate of the camp that is close to the portal.")]
        public Transform exit;
    }

    [SerializeField]
    MagicGate gate;

    [Tooltip("The building of the enemy, it makes the units.")]
    [SerializeField]
    Spawning camp;

    [SerializeField]
    Side[] sides = { };

    [Header("As long as the gates are shut")]
    [SerializeField]
    float firstAttackAfter = 60f;

    [SerializeField]
    float secondsBetweenAttacks = 25f;

    [SerializeField]
    int unitsPerAttack = 1;

    [Tooltip("After every so many seconds, groups are one unit bigger.")]
    [SerializeField]
    float secondsToGrow = 100f;

    [SerializeField]
    int maximumPerAttack = 3;

    [Tooltip("No new group leaves while this many units are alive.")]
    [SerializeField]
    int maximumAlive = 12;

    [Tooltip("How often they try to take a lost portal back. 1 is always.")]
    [SerializeField]
    [Range(0f, 1f)]
    float chanceToRetake = 0.5f;

    [Header("When the gates are open")]
    [SerializeField]
    int goldForGates = 100;

    [SerializeField]
    float secondsToPrepare = 60f;

    [Tooltip("Waits in the camp, and attacks from three sides.")]
    [SerializeField]
    Entity[] army = { };

    [Tooltip("The part that goes to each portal, the rest goes to the base.")]
    [SerializeField]
    [Range(0f, 0.5f)]
    float partPerPortal = 0.25f;

    [Header("When the player loses a portal")]
    [SerializeField]
    Lightning lightning;

    [Tooltip("The part of their health that all buildings lose.")]
    [SerializeField]
    [Range(0f, 1f)]
    float lightningDamage = 0.5f;

    [Tooltip("How much the camera shakes, in meters.")]
    [SerializeField]
    float lightningShake = 0.6f;

    [Tooltip("What comes out of a portal that the player lost.")]
    [SerializeField]
    int unitsPerPortal = 2;

    [SerializeField]
    float secondsBetweenPortalAttacks = 20f;

    const float secondsBetweenOrders = 0.25f;
    const float secondsUntilLightning = 0.8f;
    const float secondsBetweenBolts = 0.3f;
    const float secondsUntilWarning = 7f;

    static readonly Color good = new Color(0.55f, 0.85f, 1f);
    static readonly Color warning = new Color(1f, 0.45f, 0.35f);

    readonly List<AttackGroup> groups = new List<AttackGroup>();

    // Infinity as long as the gates are shut.
    float siegeAt = float.PositiveInfinity;
    bool isSiege = false;
    float firstAttack;
    float nextAttack;
    float nextOrders;

    /// <summary> The whole army is on its way. </summary>
    public event Action OnSiege;

    int armyLeft => army.Count(unit => !AttackGroup.IsDead(unit));

    bool isCampStanding =>
        camp != null && camp.GetComponent<Entity>().IsEnabled;

    public bool IsReached =>
        !isCampStanding
        || (gate.IsOpen && armyLeft == 0 && gate.Held == gate.Total);

    public string WonText => "You beat their whole army";

    public string Text
    {
        get
        {
            if (!gate.IsOpen)
                return "Hold both portals at the same time: "
                    + $"{gate.Held} of {gate.Total}";

            if (!isSiege)
                return "Defend both portals and your base! They come in "
                    + TimeSpan
                        .FromSeconds(Mathf.Max(0f, siegeAt - Time.time))
                        .ToString(@"m\:ss");

            Side[] lost = getSides(EntityActor.enemy);
            if (lost.Length > 0)
                return lost.Length == 1
                    ? $"Take the {lost[0].displayName} back!"
                    : "Take the portals back!";

            return "Defend both portals and your base! "
                + $"{army.Length - armyLeft} of {army.Length} enemies beaten";
        }
    }

    void Start()
    {
        Match.singleton.Goal = this;
        gate.OnOpened += prepare;
        foreach (Side side in sides)
            side.portal.OnCaptured += () => tellOwner(side);
        firstAttack = Time.time + firstAttackAfter;
        nextAttack = firstAttack;
    }

    void Update()
    {
        if (!isCampStanding || Match.singleton.IsOver)
            return;

        if (Time.time >= nextOrders)
        {
            nextOrders = Time.time + secondsBetweenOrders;
            foreach (AttackGroup group in groups)
                group.Update();
            groups.RemoveAll(group => group.Count == 0);
        }

        if (!isSiege && Time.time >= siegeAt)
            attackEverywhere();

        if (Time.time < nextAttack)
            return;

        if (!gate.IsOpen)
        {
            nextAttack = Time.time + secondsBetweenAttacks;
            sendSmallGroup();
        }
        else if (isSiege)
        {
            nextAttack = Time.time + secondsBetweenPortalAttacks;
            foreach (Side side in getSides(EntityActor.enemy))
                send(unitsPerPortal, side.portal.Exit);
        }
    }

    Side[] getSides(EntityActor owner) =>
        Array.FindAll(sides, side => side.portal.Owner == owner);

    static T pick<T>(T[] options) => options[Random.Range(0, options.Length)];

    /// <summary> Out of one of their portals, or to the one they lost. </summary>
    void sendSmallGroup()
    {
        int growth = Mathf.FloorToInt(
            (Time.time - firstAttack) / secondsToGrow
        );
        int amount = Mathf.Clamp(
            unitsPerAttack + growth,
            unitsPerAttack,
            maximumPerAttack
        );

        Side[] lost = getSides(EntityActor.player);
        if (lost.Length > 0 && Random.value < chanceToRetake)
        {
            // Not through the middle, or one army there could stop them all.
            Side side = pick(lost);
            send(amount, side.exit.position, side.portal);
            return;
        }

        Side[] theirs = getSides(EntityActor.enemy);
        if (theirs.Length > 0)
            send(amount, pick(theirs).portal.Exit);
    }

    /// <param name="portal"> What they have to capture, if anything. </param>
    void send(int amount, Vector3 start, CapturePoint portal = null)
    {
        // The army itself does not count.
        int alive = groups.Sum(group => group.Count);
        int room = maximumAlive - alive + (isSiege ? armyLeft : 0);
        Vector3? target =
            portal != null
                ? portal.transform.position
                : AttackGroup.FindTarget(start);
        if (target == null)
            return;

        var units = new List<Entity>();
        for (int i = 0; i < Mathf.Min(amount, room); i++)
            units.Add(camp.SpawnUnitAt(camp.units[0], start, target.Value));
        groups.Add(new AttackGroup(units, portal: portal));
    }

    /// <summary> Before the gates open, those tell it. </summary>
    void tellOwner(Side side)
    {
        if (!isSiege)
            return;

        if (side.portal.Owner == EntityActor.player)
        {
            Announcement.Show($"The {side.displayName} is yours again!", good);
            return;
        }

        Announcement.Show(
            $"You lost the {side.displayName}!\n"
                + "<size=70%>Lightning strikes your base!</size>",
            warning
        );
        StartCoroutine(strikeBase());
    }

    /// <summary> Every building loses a part of its health, but none falls. </summary>
    IEnumerator strikeBase()
    {
        yield return new WaitForSeconds(secondsUntilLightning);
        SoundPlayer.Play(Sound.Thunder);

        Entity[] buildings = EntityController.singleton.entities
            .Where(entity => entity.IsBuilding)
            .ToArray();
        foreach (Entity building in buildings)
        {
            if (AttackGroup.IsDead(building))
                continue;

            Vector3 spot = building.transform.position;
            Instantiate(lightning, spot, Quaternion.identity);
            CameraController.singleton.Shake(lightningShake, spot);
            building.health.Weaken(lightningDamage);
            yield return new WaitForSeconds(secondsBetweenBolts);
        }
    }

    /// <summary> The gates are open, so everybody gets some time. </summary>
    void prepare()
    {
        siegeAt = Time.time + secondsToPrepare;
        ResourceController.singleton.AddGold(goldForGates);
        Announcement.Show("The gates are open! Their army gets ready...", good);
        StartCoroutine(warn());
    }

    IEnumerator warn()
    {
        yield return new WaitForSeconds(secondsUntilWarning);
        Announcement.Show(
            "If a portal falls, lightning will strike your base!",
            warning
        );
    }

    /// <summary> A part of the army goes to each portal, the rest to the base. </summary>
    void attackEverywhere()
    {
        isSiege = true;
        nextAttack = Time.time + secondsBetweenPortalAttacks;

        // From west to east: the first portal, the base and the other portal.
        var parts = new[]
        {
            new List<Entity>(),
            new List<Entity>(),
            new List<Entity>(),
        };
        foreach (
            var kind in army.Where(unit => !AttackGroup.IsDead(unit))
                .GroupBy(unit => unit.entityData)
        )
        {
            var fromWest = kind.OrderBy(unit => unit.transform.position.x)
                .ToList();
            int perPortal = Mathf.RoundToInt(fromWest.Count * partPerPortal);
            for (int i = 0; i < fromWest.Count; i++)
                parts[
                    i < perPortal
                        ? 0
                        : i < fromWest.Count - perPortal
                            ? 1
                            : 2
                ].Add(fromWest[i]);
        }

        attack(parts[0], sides[0]);
        groups.Add(new AttackGroup(parts[1]));
        attack(parts[2], sides[1]);

        SoundPlayer.PlayNews(Sound.AttackComing, Sound.TellThreeSides);
        Announcement.Show("They attack from three sides!", warning);
        OnSiege?.Invoke();
    }

    void attack(List<Entity> units, Side side) =>
        groups.Add(new AttackGroup(units, side.exit.position, side.portal));
}
