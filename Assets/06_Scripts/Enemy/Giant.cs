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

    [Tooltip("How much the camera shakes, in meters.")]
    [SerializeField]
    float roarShake = 0.6f;

    [SerializeField]
    float stepShake = 0.12f;

    Entity entity;
    bool isSeen = false;

    // A foot touches the ground at the start of the animation, and halfway.
    const string walkingState = "Run";
    const int stepsPerAnimation = 2;
    int? lastStep;

    void Start()
    {
        entity = GetComponent<Entity>();
    }

    void Update()
    {
        if (!entity.IsEnabled || !FogOfWar.IsVisible(transform.position))
        {
            lastStep = null;
            return;
        }

        if (!isSeen)
            roar();

        followSteps();
    }

    void roar()
    {
        isSeen = true;

        // Also when we look at another part of the map.
        SoundPlayer.Play(Sound.Roar);
        Announcement.Show(message, messageColor);
        CameraController.singleton.Shake(roarShake, transform.position);
    }

    /// <summary> Every step sounds at the moment that the foot lands. </summary>
    void followSteps()
    {
        AnimatorStateInfo state = entity.animator.GetCurrentAnimatorStateInfo(
            0
        );
        if (!state.IsName(walkingState))
        {
            lastStep = null;
            return;
        }

        int current = Mathf.FloorToInt(
            state.normalizedTime * stepsPerAnimation
        );
        if (lastStep != null && current != lastStep)
            step();

        lastStep = current;
    }

    void step()
    {
        SoundPlayer.PlayAt(Sound.Footstep, transform.position);
        CameraController.singleton.Shake(stepShake, transform.position);
    }
}
