using UnityEngine;

/// <summary>
///     Shows how bad it is with a building: smoke from the roof when it is badly
///     hurt, and it falls down at the end.
/// </summary>
[RequireComponent(typeof(Entity))]
public class BuildingDamage : MonoBehaviour
{
    [Tooltip("A part of the building, that does not play by itself.")]
    [SerializeField]
    ParticleSystem smoke;

    [Tooltip("Takes the place of the building when it is destroyed.")]
    [SerializeField]
    FallingBuilding fallingPrefab;

    // It smokes below this health, and more and more until there is none left.
    const float smokingFraction = 0.5f;
    const float leastSmoke = 2f;
    const float mostSmoke = 7f;

    Entity entity;

    void Start()
    {
        entity = GetComponent<Entity>();
        entity.onDisable += fall;
    }

    void Update()
    {
        float fraction = entity.health.Fraction;
        bool isSmoking = entity.IsEnabled && fraction < smokingFraction;
        if (isSmoking)
        {
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.rateOverTime = Mathf.Lerp(
                mostSmoke,
                leastSmoke,
                fraction / smokingFraction
            );
        }

        if (isSmoking && !smoke.isPlaying)
            smoke.Play();
        else if (!isSmoking && smoke.isEmitting)
            smoke.Stop();
    }

    void fall()
    {
        Vector3 middle = entity.collider.bounds.center;
        middle.y = transform.position.y;
        FallingBuilding falling = Instantiate(
            fallingPrefab,
            middle,
            Quaternion.identity
        );
        falling.Take(entity);

        if (GetComponent<Rebuilding>() != null)
            Ruin.Leave(entity, falling);
    }
}
