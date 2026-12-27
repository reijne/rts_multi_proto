using System;
using UnityEngine;

public class Spawning : MonoBehaviour
{
    public SpawningData spawningData;

    // Never exists if we have no prefab in data.
    GameObject spawnPointIndicator;

    // Private attributes that are guaranteed to exist.
    Entity entity;

    float timeOfLastSpawn;
    int UnitQueue = 0;

    void Awake()
    {
        if (spawningData.EntityPrefab == null)
            throw new Exception(
                "Spawning: requires an entity prefab to spawn (instantiate)"
            );
    }

    void Start()
    {
        timeOfLastSpawn = Time.time;
        entity = GetComponent<Entity>();

        entity.OnSelected += () => showSpawnPointVisibility(true);
        entity.OnDeselected += () => showSpawnPointVisibility(false);
    }

    void showSpawnPointVisibility(bool show)
    {
        if (spawnPointIndicator == null)
            return;

        spawnPointIndicator.SetActive(show);
    }

    void Update()
    {
        handleMouse();
        handleKeyboard();
    }

    void FixedUpdate()
    {
        spawn();
    }

    void updateSpawnPointIndicator(Vector3 dest)
    {
        spawnPointIndicator = Game.InstantiateOrMove(
            spawningData.SpawnPointIndicatorPrefab,
            spawnPointIndicator,
            dest
        );
    }

    void handleMouse()
    {
        if (entity.IsSelected && Input.GetMouseButtonDown(1))
            Game.GetHit().ifJust(updateSpawnPointIndicator);
    }

    public void AddUnitToQueue(int amount)
    {
        UnitQueue += amount;
        ResourceController.singleton.IncrementGlobalQueue(amount);
    }

    void handleKeyboard()
    {
        if (!entity.IsEnabled || !entity.IsSelected)
            return;

        if (!Input.GetKeyDown(KeyCode.Q))
            return;

        if (Input.GetKey(KeyCode.LeftShift) && tryTrain(5))
            return;

        tryTrain(1);
    }

    /// <summary> Pay for units and add them to the queue. </summary>
    /// <returns> Whether there was enough gold. </returns>
    bool tryTrain(int amount)
    {
        if (
            !ResourceController.singleton.TrySpendGold(
                spawningData.UnitCost * amount
            )
        )
            return false;

        AddUnitToQueue(amount);
        return true;
    }

    void spawn()
    {
        if (
            UnitQueue <= 0
            || timeOfLastSpawn + spawningData.Cooldown > Time.time
        )
            return;

        unsafeSpawn();
    }

    /// <summary> Where new units go: the chosen spawn point, or in front of the building. </summary>
    Vector3 getSpawnDestination()
    {
        if (spawnPointIndicator != null)
            return spawnPointIndicator.transform.position;

        return transform.position + transform.forward * entity.size;
    }

    /// <summary> Spawn the next few units from the queue. </summary>
    void unsafeSpawn()
    {
        Vector3 destination = getSpawnDestination();
        int amount = Mathf.Min(spawningData.UnitsPerSpawn, UnitQueue);

        for (int i = 0; i < amount; i++)
        {
            timeOfLastSpawn = Time.time;
            UnitQueue -= 1;
            ResourceController.singleton.DecrementGlobalQueue();

            SpawnUnit(destination);
        }
    }

    /// <summary> Place one unit outside the building, and send it on its way. </summary>
    public Entity SpawnUnit(Vector3 destination)
    {
        Vector3 direction = (destination - transform.position).normalized;

        // Ensure we do not spawn inside the building, just pick "forward".
        if (direction == Vector3.zero)
            direction = transform.forward;

        // Half extents of the building in world space
        Vector3 halfExtents = entity.collider.bounds.size / 1.8f;

        // Build the offset: only use X and Z, match Y with current position
        Vector3 spawnOffset = new Vector3(
            direction.x * halfExtents.x,
            transform.position.y, // Height of the building.
            direction.z * halfExtents.z
        );

        // Final spawn point is the building position + offset
        Vector3 instantiatePosition = transform.position + spawnOffset;

        // Match Y with the building's base Y
        instantiatePosition.y = 0;

        return SpawnUnitAt(instantiatePosition, destination);
    }

    /// <summary> Place one unit anywhere on the map, and send it on its way. </summary>
    public Entity SpawnUnitAt(Vector3 position, Vector3 destination)
    {
        GameObject ent = Instantiate(
            spawningData.EntityPrefab,
            position,
            Quaternion.identity
        );
        ent.GetComponent<Moving>().MoveTo(destination);
        return ent.GetComponent<Entity>();
    }
}
