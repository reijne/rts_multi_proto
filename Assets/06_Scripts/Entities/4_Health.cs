using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public HealthData healthData;
    Entity entity;

    public float currentHealth { get; private set; }

    /// <summary> Somebody attacked us, and this is who. </summary>
    public event Action<Entity> OnAttacked;

    float lastAttack = float.NegativeInfinity;

    // How long a fallen unit lies there, and how long it takes to disappear.
    const float secondsToLie = 7f;
    const float secondsToSink = 3f;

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

    public bool IsWounded =>
        entity.IsEnabled && currentHealth < healthData.Health;

    /// <summary> How healthy we are, from 0 to 1. </summary>
    public float Fraction => currentHealth / healthData.Health;

    public void Heal(float amount)
    {
        if (!entity.IsEnabled)
            return;

        float before = currentHealth;
        currentHealth = Mathf.Min(before + amount, healthData.Health);
        if (
            Match.singleton != null
            && entity.entityData.Actor == EntityActor.player
        )
            Match.singleton.Stats.CountHealing(currentHealth - before);
    }

    public void GetHit(float amount, Entity attacker = null)
    {
        if (!entity.IsEnabled)
        {
            return;
        }

        float damage = Mathf.Min(amount, currentHealth);
        currentHealth -= amount;
        if (currentHealth <= 0)
            die();
        if (Match.singleton != null)
            Match.singleton.Stats.CountHit(entity, damage, attacker);
        if (!entity.IsEnabled)
            return;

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
            GoldPopups.Show(
                healthData.GoldReward,
                transform.position + Vector3.up * entity.height
            );
            SoundPlayer.PlayAt(Sound.Gold, transform.position);
        }

        if (Match.singleton != null)
            Match.singleton.CountDeath(entity);

        // Another object shows how a building falls.
        if (entity.IsBuilding)
            Destroy(gameObject);
        else
            StartCoroutine(sink());
    }

    /// <summary> Lie there for a while, and then disappear into the ground. </summary>
    IEnumerator sink()
    {
        yield return new WaitForSeconds(secondsToLie);

        float speed = Mathf.Max(1f, entity.size) / secondsToSink;
        for (float passed = 0f; passed < secondsToSink; )
        {
            passed += Time.deltaTime;
            transform.position += speed * Time.deltaTime * Vector3.down;
            yield return null;
        }

        Destroy(gameObject);
    }
}
