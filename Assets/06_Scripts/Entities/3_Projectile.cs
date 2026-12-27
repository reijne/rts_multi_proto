using System;
using UnityEngine;

/// <summary>
///     Flies to an enemy, and follows it when it walks away.
/// </summary>
public class Projectile : MonoBehaviour
{
    [Tooltip("In meters per second.")]
    [SerializeField]
    float speed = 16f;

    [Tooltip("How high it goes halfway, for things that are thrown.")]
    [SerializeField]
    float arcHeight = 0f;

    Entity target;
    Action<Vector3> onHit;

    Vector3 start;
    Vector3 end;
    float travelled = 0f;

    /// <param name="onHit"> Gets the spot where it lands. </param>
    public void Launch(Entity target, Action<Vector3> onHit)
    {
        this.target = target;
        this.onHit = onHit;

        start = transform.position;
        end = getAim();
    }

    /// <summary> The middle of a unit, or the wall of a building. </summary>
    Vector3 getAim()
    {
        Vector3 spot = target.GetNearestPoint(start);
        return spot
            + Vector3.up * (target.IsBuilding ? 0f : target.height / 2f);
    }

    void Update()
    {
        // Without a target it still lands where that was.
        if (target != null && target.IsEnabled)
            end = getAim();

        travelled += speed * Time.deltaTime;
        float progress = Mathf.Clamp01(
            travelled / Mathf.Max(0.01f, Vector3.Distance(start, end))
        );

        // Highest in the middle, and nothing extra at the start and the end.
        float arc = arcHeight * 4f * progress * (1f - progress);
        transform.position =
            Vector3.Lerp(start, end, progress) + Vector3.up * arc;

        if (progress < 1f)
            return;

        onHit(end);
        Destroy(gameObject);
    }
}
