using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Spawning : MonoBehaviour
{
    [Tooltip(
        "What can be trained here, in the order of the keys Q, E, R and T."
    )]
    public SpawningData[] units;

    [Tooltip(
        "What the next levels cost. With every level as many units more come out together as at the start."
    )]
    [SerializeField]
    int[] upgradeCosts = { };

    [Tooltip("Nothing is trained here in the meantime.")]
    [SerializeField]
    float secondsToUpgrade = 10f;

    [Tooltip("Appears on the building after an upgrade.")]
    [SerializeField]
    GameObject upgradeEffectPrefab;

    [Tooltip(
        "What the building gets with every level, the first one at level 2."
    )]
    [SerializeField]
    GameObject[] levelParts = { };

    public int Level { get; private set; } = 1;
    public bool HasNextLevel => Level <= upgradeCosts.Length;
    public bool CanUpgrade => HasNextLevel && !IsUpgrading;

    /// <summary> What the next level costs, only when there is one. </summary>
    public int UpgradeCost => upgradeCosts[Level - 1];

    /// <summary> Busy with the next level, so training has to wait. </summary>
    public bool IsUpgrading { get; private set; } = false;

    /// <summary> How far the next level is, from 0 to 1. </summary>
    public float UpgradeProgress =>
        IsUpgrading ? secondsUpgraded / secondsToUpgrade : 0f;

    public int SecondsLeftToUpgrade =>
        Mathf.CeilToInt(secondsToUpgrade - secondsUpgraded);

    /// <summary> The keys that train the first unit, the second one, and so on. </summary>
    public static readonly GameKey[] TrainKeys =
    {
        GameKey.TrainFirst,
        GameKey.TrainSecond,
        GameKey.TrainThird,
        GameKey.TrainFourth,
    };

    /// <summary> How many units Shift trains at once. </summary>
    public const int ManyUnits = 5;

    const float maximumDistanceToGround = 5f;

    // Never exists if we have no prefab in data.
    GameObject spawnPointIndicator;

    // Private attributes that are guaranteed to exist.
    Entity entity;

    readonly List<SpawningData> queue = new List<SpawningData>();

    // How long the first units of the queue are in training.
    float secondsTrained = 0f;
    float secondsUpgraded = 0f;

    void Awake()
    {
        if (units.Length == 0 || units[0].EntityPrefab == null)
            throw new Exception(
                "Spawning: requires an entity prefab to spawn (instantiate)"
            );
    }

    void Start()
    {
        entity = GetComponent<Entity>();

        entity.OnSelected += () => showSpawnPointVisibility(true);
        entity.OnDeselected += () => showSpawnPointVisibility(false);
        ShowLevel();
    }

    /// <summary> Show the parts that belong to this level. </summary>
    public void ShowLevel()
    {
        for (int i = 0; i < levelParts.Length; i++)
            levelParts[i].SetActive(Level >= i + 2);
    }

    void showSpawnPointVisibility(bool show)
    {
        if (spawnPointIndicator == null)
            return;

        spawnPointIndicator.SetActive(show);
    }

    void Update()
    {
        handleKeyboard();
    }

    void FixedUpdate()
    {
        if (IsUpgrading)
            workOnUpgrade();
        else
            train();
    }

    void updateSpawnPointIndicator(Vector3 dest)
    {
        spawnPointIndicator = Game.InstantiateOrMove(
            units[0].SpawnPointIndicatorPrefab,
            spawnPointIndicator,
            dest
        );
    }

    /// <summary> Units that come out from now on go here. </summary>
    public void SetGatheringPoint(Vector3 spot) =>
        updateSpawnPointIndicator(spot);

    public void AddUnitToQueue(SpawningData unit, int amount)
    {
        for (int i = 0; i < amount; i++)
            queue.Add(unit);
    }

    /// <summary> How many units are waiting to come out. </summary>
    public int QueueLength => queue.Count;

    /// <summary> How many of this unit are waiting to come out. </summary>
    public int CountInQueue(SpawningData unit) =>
        queue.FindAll(queued => queued == unit).Count;

    /// <summary> How far the next one of this unit is, from 0 to 1. </summary>
    public float GetProgress(SpawningData unit)
    {
        int place = queue.IndexOf(unit);
        return place >= 0 && place < nextAmount
            ? Mathf.Clamp01(secondsTrained / secondsToTrain)
            : 0f;
    }

    /// <summary>
    ///     How many come out together next: the first ones of the queue, also
    ///     when they are different units.
    /// </summary>
    int nextAmount =>
        queue.Count == 0
            ? 0
            : Mathf.Min(queue.Count, GetUnitsTogether(queue[0]));

    /// <summary> How long the next ones take, on average. </summary>
    float secondsToTrain
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < nextAmount; i++)
                total += queue[i].Cooldown;

            return total / nextAmount;
        }
    }

    void handleKeyboard()
    {
        if (
            !entity.IsEnabled
            || !entity.IsSelected
            || !EntityController.singleton.IsListening(entity)
            || !Game.IsPlaying
        )
            return;

        for (int i = 0; i < units.Length && i < TrainKeys.Length; i++)
            if (GameKeys.IsPressed(TrainKeys[i]))
                Train(units[i], Game.IsShiftDown);

        if (GameKeys.IsPressed(GameKey.Upgrade))
            Upgrade();
    }

    /// <summary> How many of a unit come out at once. </summary>
    public int GetUnitsTogether(SpawningData unit) =>
        unit.UnitsPerSpawn * Level;

    /// <summary> Pay for the next level, when there is one. </summary>
    public void Upgrade()
    {
        if (!CanUpgrade)
            return;

        if (!ResourceController.singleton.TrySpendGold(UpgradeCost))
        {
            ResourceController.singleton.Refuse();
            return;
        }

        IsUpgrading = true;
        secondsUpgraded = 0f;
        SoundPlayer.Play(Sound.Train);
    }

    /// <summary> Stop working on the next level, and give the gold back. </summary>
    public void CancelUpgrade()
    {
        if (!IsUpgrading)
            return;

        IsUpgrading = false;
        ResourceController.singleton.GiveBack(UpgradeCost);
        SoundPlayer.Play(Sound.Click);
    }

    void workOnUpgrade()
    {
        secondsUpgraded += Time.fixedDeltaTime;
        if (secondsUpgraded < secondsToUpgrade)
            return;

        IsUpgrading = false;
        Level++;
        ShowLevel();
        SoundPlayer.Play(Sound.Upgrade);
        if (upgradeEffectPrefab != null)
            Instantiate(
                upgradeEffectPrefab,
                transform.position + Vector3.up * (entity.height / 2f),
                Quaternion.identity
            );
    }

    /// <summary> Train one unit, or as many as we can pay for when asked for more. </summary>
    public void Train(SpawningData unit, bool many)
    {
        int amount = many ? ManyUnits : 1;
        while (amount > 0 && !tryTrain(unit, amount))
            amount--;

        if (amount == 0)
            ResourceController.singleton.Refuse();
    }

    /// <summary> Pay for units and add them to the queue. </summary>
    /// <returns> Whether there was enough gold. </returns>
    bool tryTrain(SpawningData unit, int amount)
    {
        if (!ResourceController.singleton.TrySpendGold(unit.UnitCost * amount))
            return false;

        SoundPlayer.Play(Sound.Train);
        AddUnitToQueue(unit, amount);
        return true;
    }

    /// <summary>
    ///     Take one unit out of the queues, or more when asked for, and give the
    ///     gold back. The longest queue goes first.
    /// </summary>
    public static void Cancel(
        IReadOnlyList<Spawning> buildings,
        SpawningData unit,
        bool many
    )
    {
        int amount = many ? ManyUnits : 1;
        int cancelled = 0;
        while (cancelled < amount && tryCancel(buildings, unit))
            cancelled++;

        if (cancelled > 0)
            SoundPlayer.Play(Sound.Click);
    }

    /// <returns> Whether there was any unit left to cancel. </returns>
    static bool tryCancel(IReadOnlyList<Spawning> buildings, SpawningData unit)
    {
        Spawning longest = null;
        int most = 0;
        foreach (Spawning building in buildings)
        {
            int waiting = building.CountInQueue(unit);
            if (waiting <= most)
                continue;

            longest = building;
            most = waiting;
        }

        if (longest == null)
            return false;

        // The last one, so the unit that is almost ready still comes.
        int last = longest.queue.LastIndexOf(unit);
        longest.queue.RemoveAt(last);
        if (last == 0)
            longest.secondsTrained = 0f;

        ResourceController.singleton.GiveBack(unit.UnitCost);
        return true;
    }

    void train()
    {
        if (queue.Count == 0)
            return;

        secondsTrained += Time.fixedDeltaTime;
        if (secondsTrained < secondsToTrain)
            return;

        secondsTrained = 0f;
        spawn();
    }

    /// <summary> Where new units go: the chosen spawn point, or in front of the building. </summary>
    Vector3 getSpawnDestination()
    {
        if (spawnPointIndicator != null)
            return spawnPointIndicator.transform.position;

        return transform.position + transform.forward * entity.size;
    }

    /// <summary> Spawn the next few units from the queue. </summary>
    void spawn()
    {
        Vector3 destination = getSpawnDestination();
        List<SpawningData> ready = queue.GetRange(0, nextAmount);
        queue.RemoveRange(0, ready.Count);
        SoundPlayer.Play(Sound.UnitReady);

        foreach (SpawningData unit in ready)
        {
            SpawnUnit(unit, destination);
            if (entity.entityData.Actor == EntityActor.player)
                Match.singleton.Stats.CountTrained();
        }
    }

    /// <summary> Place one unit outside the building, and send it on its way. </summary>
    public Entity SpawnUnit(SpawningData unit, Vector3 destination)
    {
        Vector3 direction = (destination - transform.position).normalized;

        // Ensure we do not spawn inside the building, just pick "forward".
        if (direction == Vector3.zero)
            direction = transform.forward;

        // Half extents of the building in world space
        Vector3 halfExtents = entity.collider.bounds.size / 1.8f;

        // Build the offset: only use X and Z, so it stays at our height.
        Vector3 outside =
            transform.position
            + new Vector3(
                direction.x * halfExtents.x,
                0f,
                direction.z * halfExtents.z
            );

        // Buildings can stand on a hill, or close to a cliff.
        if (
            NavMesh.SamplePosition(
                outside,
                out NavMeshHit ground,
                maximumDistanceToGround,
                NavMesh.AllAreas
            )
        )
            outside = ground.position;

        return SpawnUnitAt(unit, outside, destination);
    }

    /// <summary> Place one unit anywhere on the map, and send it on its way. </summary>
    public Entity SpawnUnitAt(
        SpawningData unit,
        Vector3 position,
        Vector3 destination
    )
    {
        GameObject ent = Instantiate(
            unit.EntityPrefab,
            position,
            Quaternion.identity
        );
        ent.GetComponent<Moving>().Execute(Order.AttackMove(destination));
        return ent.GetComponent<Entity>();
    }
}
