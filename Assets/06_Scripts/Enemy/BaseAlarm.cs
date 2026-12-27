using UnityEngine;

/// <summary>
///     Makes all enemies around a building come to help when it is attacked.
/// </summary>
[RequireComponent(typeof(Health))]
public class BaseAlarm : MonoBehaviour
{
    [Tooltip("Units this close come to defend the building.")]
    [SerializeField]
    float distance = 45f;

    const float secondsBetweenAlarms = 2f;

    float nextAlarm;

    void Start()
    {
        GetComponent<Health>().OnAttacked += callDefenders;
    }

    void callDefenders(Entity attacker)
    {
        if (Time.time < nextAlarm)
            return;

        nextAlarm = Time.time + secondsBetweenAlarms;

        foreach (Entity enemy in EnemyController.singleton.Enemies)
        {
            if (
                enemy.fighting != null
                && Vector3.Distance(
                    enemy.transform.position,
                    transform.position
                ) <= distance
            )
                enemy.fighting.DefendBase(attacker);
        }
    }
}
