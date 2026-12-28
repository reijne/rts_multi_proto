using UnityEngine;

/// <summary>
///     Makes sure nobody misses a huge enemy: a roar and a message when we see it
///     for the first time, and the ground shakes with every step.
/// </summary>
[RequireComponent(typeof(Entity))]
public class Giant : MonoBehaviour
{
    [SerializeField]
    string message = "A golem is coming!";

    [SerializeField]
    Color messageColor = new Color(1f, 0.45f, 0.25f);

    [SerializeField]
    float secondsBetweenSteps = 0.9f;

    [Tooltip("How much the camera shakes, in meters.")]
    [SerializeField]
    float roarShake = 0.6f;

    [SerializeField]
    float stepShake = 0.12f;

    Entity entity;
    bool isSeen = false;
    float nextStep;

    void Start()
    {
        entity = GetComponent<Entity>();
    }

    void Update()
    {
        if (!entity.IsEnabled || !FogOfWar.IsVisible(transform.position))
            return;

        if (!isSeen)
            roar();

        if (entity.moving.IsWalking && Time.time >= nextStep)
            step();
    }

    void roar()
    {
        isSeen = true;

        // Also when we look at another part of the map.
        SoundPlayer.Play(Sound.Roar);
        Announcement.Show(message, messageColor);
        CameraController.singleton.Shake(roarShake, transform.position);
    }

    void step()
    {
        nextStep = Time.time + secondsBetweenSteps / entity.SpeedFactor;
        SoundPlayer.PlayAt(Sound.Footstep, transform.position);
        CameraController.singleton.Shake(stepShake, transform.position);
    }
}
