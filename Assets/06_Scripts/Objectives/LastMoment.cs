using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
///     The end of a match, before the scroll with the numbers. The camera goes to
///     the last building, the time slows down while it falls, and the winners
///     cheer.
/// </summary>
public class LastMoment : MonoBehaviour
{
    [SerializeField]
    float seconds = 5.5f;

    [Tooltip("How high the camera is, when it was higher before.")]
    [SerializeField]
    float cameraHeight = 24f;

    [Header("Slower")]
    [Tooltip("The building shakes first, and then it falls.")]
    [SerializeField]
    float slowAfter = 2f;

    [SerializeField]
    float secondsSlow = 1.8f;

    [Tooltip("1 is the normal speed.")]
    [SerializeField]
    float slowSpeed = 0.4f;

    const float secondsToSlowDown = 0.3f;
    const float cheerAfter = 1f;

    // The player may still be clicking because of the fight.
    const float secondsToSkip = 1.5f;

    const string cheer = "Victory";

    /// <summary> Show it all, or until the player presses something. </summary>
    public IEnumerator Play(Match match)
    {
        Announcement.Hide();
        CameraController.singleton.Show(match.LastSpot, cameraHeight);

        IReadOnlyList<Entity> ours = EntityController.singleton.entities;
        IReadOnlyList<Entity> theirs = EnemyController.singleton.Enemies;
        rest(ours);
        rest(theirs);

        bool isCheering = false;
        for (float passed = 0f; passed < seconds; )
        {
            passed += Time.unscaledDeltaTime;
            Time.timeScale = getSpeed(passed);

            if (!isCheering && passed > cheerAfter)
            {
                isCheering = true;
                startCheering(match.IsWon ? ours : theirs);
            }

            if (passed > secondsToSkip && Input.anyKeyDown)
                break;
            yield return null;
        }
    }

    float getSpeed(float passed)
    {
        float inside = Mathf.Min(
            passed - slowAfter,
            slowAfter + secondsSlow - passed
        );
        return Mathf.Lerp(1f, slowSpeed, inside / secondsToSlowDown);
    }

    /// <summary> The fight is over, also for the ones that are left. </summary>
    static void rest(IReadOnlyList<Entity> entities)
    {
        foreach (Entity entity in entities)
        {
            if (entity == null || entity.IsBuilding)
                continue;

            entity.moving.Stop();
            if (entity.fighting != null)
                entity.fighting.enabled = false;
            if (entity.TryGetComponent(out Healing healing))
                healing.enabled = false;
        }
    }

    static void startCheering(IReadOnlyList<Entity> entities)
    {
        // Nobody starts at exactly the same moment.
        foreach (Entity entity in entities)
            if (entity != null && entity.animator != null)
                entity.animator.CrossFadeInFixedTime(
                    cheer,
                    0.25f,
                    0,
                    Random.Range(0f, 0.8f)
                );
    }
}
