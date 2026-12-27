using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public static EnemyController singleton { get; private set; }

    List<Entity> enemies = new List<Entity>();
    public IReadOnlyList<Entity> Enemies => enemies;

    void Awake()
    {
        if (singleton != null && singleton != this)
        {
            Destroy(gameObject);
            return;
        }

        singleton = this;
        DontDestroyOnLoad(gameObject);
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
