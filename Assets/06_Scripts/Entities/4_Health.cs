using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public HealthData healthData;
    Entity entity;

    public float currentHealth { get; private set; }

    /// <summary> Somebody attacked us, and this is who. </summary>
    public event Action<Entity> OnAttacked;

    void Start()
    {
        currentHealth = healthData.Health;
        entity = GetComponent<Entity>();
        HealthBarDisplay.singleton.Add(entity);
    }

    void Update()
    {
        // For testing, a built game does not have this key.
        if (Application.isEditor && Input.GetKeyDown(KeyCode.H))
        {
            GetHit(healthData.Health / 2);
        }
    }

    public void GetHit(float amount, Entity attacker = null)
    {
        if (!entity.IsEnabled)
        {
            return;
        }

        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            die();
            return;
        }

        if (attacker != null)
        {
            OnAttacked?.Invoke(attacker);

            if (entity.fighting != null)
                entity.fighting.DefendAgainst(attacker);
        }

        if (entity.animator != null)
            entity.animator.SetTrigger("GetHit");
    }

    void die()
    {
        entity.IsEnabled = false;

        if (entity.animator != null)
            entity.animator.Play("Death", 0);

        EntityController.singleton.Remove(entity);
        EnemyController.singleton.Remove(entity);
        HealthBarDisplay.singleton.Remove(entity);

        if (entity.entityData.Actor == EntityActor.enemy)
            ResourceController.singleton.AddGold(healthData.GoldReward);

        // Leave time for the death animation, which buildings do not have.
        Destroy(gameObject, entity.animator != null ? 10f : 0f);
    }
}
