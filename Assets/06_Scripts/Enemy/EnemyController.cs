using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    public static EnemyController singleton { get; private set; }

    [SerializeField]
    GameObject enemyPrefab;

    List<Entity> enemies = new List<Entity>();

    void Awake()
    {
        if (singleton != null && singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        singleton = this;
        DontDestroyOnLoad(gameObject);

        if (enemyPrefab == null)
            throw new Exception("EnemyController: requires an enemy prefab.");
    }

    public void Add(Entity entity)
    {
        enemies.Add(entity);
        Moving movingEntity = entity.GetComponent<Moving>();
        if (movingEntity != null)
        {
            // TODO: Figure out spawning of enemies and where they should go.
            // movingEntity.MoveTo(new Vector3(0, 0, 0));
        }
    }

    public void Remove(Entity entity)
    {
        enemies.Remove(entity);
    }

    private void spawnEnemy(Vector3? playerPosition)
    {
        // Many cells are water, trees or hills, so try a few.
        for (int attempt = 0; attempt < 50; attempt++)
        {
            if (
                !tryGetWalkableSpot(
                    getRandomCell(),
                    playerPosition,
                    out Vector3 spot
                )
            )
                continue;

            // The entity adds itself to our enemies when it starts.
            Instantiate(enemyPrefab, spot, Quaternion.identity);
            return;
        }

        Debug.LogWarning("EnemyController: found no walkable spot for an enemy.");
    }

    private Vector3Int getRandomCell()
    {
        Vector2Int size = GridPlane.singleton.GridSize;
        return new Vector3Int(
            UnityEngine.Random.Range(0, size.x),
            0,
            UnityEngine.Random.Range(0, size.y)
        );
    }

    /// <summary>
    ///     Find the spot in this cell where an enemy can stand, and walk to the player.
    /// </summary>
    /// <returns> Whether there is such a spot. </returns>
    private bool tryGetWalkableSpot(
        Vector3Int cell,
        Vector3? playerPosition,
        out Vector3 spot
    )
    {
        spot = Vector3.zero;

        // Look down from above, so we land on top of plateaus and bridges.
        Vector3 above =
            GridPlane.singleton.Grid.GetCellCenterWorld(cell)
            + Vector3.up * 200f;

        if (
            !Physics.Raycast(
                above,
                Vector3.down,
                out RaycastHit ground,
                Mathf.Infinity,
                Layers.Environment
            )
            || !NavMesh.SamplePosition(
                ground.point,
                out NavMeshHit walkable,
                1f,
                NavMesh.AllAreas
            )
        )
            return false;

        spot = walkable.position;
        if (playerPosition == null)
            return true;

        NavMeshPath path = new NavMeshPath();
        NavMesh.CalculatePath(
            spot,
            playerPosition.Value,
            NavMesh.AllAreas,
            path
        );

        return path.status == NavMeshPathStatus.PathComplete;
    }

    /// <summary> Walkable ground next to any of the player's units or buildings. </summary>
    private Vector3? getPlayerPosition()
    {
        foreach (Entity entity in EntityController.singleton.entities)
        {
            if (
                NavMesh.SamplePosition(
                    entity.transform.position,
                    out NavMeshHit spot,
                    entity.size,
                    NavMesh.AllAreas
                )
            )
                return spot.position;
        }

        return null;
    }

    private void spawnEnemies(int amountOfSpawns)
    {
        Vector3? playerPosition = getPlayerPosition();

        for (int i = 0; i < amountOfSpawns; i++)
        {
            spawnEnemy(playerPosition);
        }
    }

    private void destroyEnemies()
    {
        Debug.Log($"destroyEnemies, enemies.count: {enemies.Count}");
        int enemiesCount = enemies.Count;
        for (int i = 0; i < enemiesCount; i++)
        {
            Entity enemy = enemies[i];

            // Disable first, so units chasing this enemy let go of it.
            enemy.IsEnabled = false;
            HealthBarDisplay.singleton.Remove(enemy);
            Destroy(enemy.gameObject);
        }
        enemies.Clear();
    }

    private void Update()
    {
        // These keys are for testing, a built game does not have them.
        if (!Application.isEditor)
            return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            spawnEnemies(10);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            spawnEnemies(20);
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            spawnEnemies(30);
        }

        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            Debug.Log($"Alpha0 pressed");
            destroyEnemies();
        }
    }

    void moveEnemies(PopulatedFlowField flowField)
    {
        performActionOnEnemies(
            (enemy, _) =>
            {
                Vector3 moveDirection = flowField.GetDirection(
                    enemy.transform.position
                );
                // enemy.linearVelocity = moveDirection * 5;
            }
        );
    }

    void FixedUpdate() { }

    void performActionOnEnemies(Action<Entity, int> performAction)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            performAction(enemies[i], i);
        }
    }
}
