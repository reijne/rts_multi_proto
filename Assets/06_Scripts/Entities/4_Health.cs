using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public HealthData healthData;
    Entity entity;

    public float currentHealth { get; private set; }

    /// <summary> Somebody attacked us, and this is who. </summary>
    public event Action<Entity> OnAttacked;

    float lastAttack = float.NegativeInfinity;

    /// <summary> Whether somebody attacked us in the last two seconds. </summary>
    public bool IsUnderAttack => Time.time - lastAttack < 2f;

    void Awake()
    {
        currentHealth = healthData.Health;
        entity = GetComponent<Entity>();
    }

    void Start()
    {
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

    public bool IsWounded =>
        entity.IsEnabled && currentHealth < healthData.Health;

    /// <summary> How healthy we are, from 0 to 1. </summary>
    public float Fraction => currentHealth / healthData.Health;

    public void Heal(float amount)
    {
        if (entity.IsEnabled)
            currentHealth = Mathf.Min(
                currentHealth + amount,
                healthData.Health
            );
    }

    /// <summary> Lose a part of what is left, so nobody dies of this. </summary>
    /// <param name="part"> From 0 to 1. </param>
    public void Weaken(float part)
    {
        if (entity.IsEnabled)
            currentHealth = Mathf.Max(1f, currentHealth * (1f - part));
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
            lastAttack = Time.time;
            if (
                entity.IsBuilding
                && entity.entityData.Actor == EntityActor.player
            )
                SoundPlayer.PlayNews(Sound.UnderAttack, Sound.TellUnderAttack);

            OnAttacked?.Invoke(attacker);

            if (entity.fighting != null)
                entity.fighting.DefendAgainst(attacker);
        }

        if (entity.animator != null)
            entity.animator.SetTrigger("GetHit");
    }

    void die()
    {
        SoundPlayer.PlayAt(
            entity.IsBuilding ? Sound.BuildingDestroyed : healthData.DeathSound,
            transform.position
        );
        entity.IsEnabled = false;

        if (entity.animator != null)
            entity.animator.Play("Death", 0);

        EntityController.singleton.Remove(entity);
        EnemyController.singleton.Remove(entity);
        HealthBarDisplay.singleton.Remove(entity);

        if (entity.entityData.Actor == EntityActor.enemy)
        {
            ResourceController.singleton.AddGold(healthData.GoldReward);
            SoundPlayer.PlayAt(Sound.Gold, transform.position);
        }

        if (Match.singleton != null)
            Match.singleton.CountDeath(entity);

        // Leave time for the death animation, which buildings do not have.
        Destroy(gameObject, entity.animator != null ? 10f : 0f);
    }
}
