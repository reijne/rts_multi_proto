using UnityEngine;

/// <summary>
///     A bolt out of the sky that strikes the spot where this object is made. It
///     takes another shape a few times, and then it is gone.
/// </summary>
public class Lightning : MonoBehaviour
{
    [SerializeField]
    LineRenderer bolt;

    [SerializeField]
    Light flash;

    [Tooltip("How far above the ground it starts, in meters.")]
    [SerializeField]
    float height = 32f;

    [SerializeField]
    float secondsToShow = 0.55f;

    [Tooltip("How far to the side it goes at most, in meters.")]
    [SerializeField]
    float width = 2.5f;

    const int corners = 14;
    const float secondsPerShape = 0.09f;

    float width0;
    float brightness0;
    float shownAt;
    float nextShape;

    void Awake()
    {
        width0 = bolt.widthMultiplier;
        brightness0 = flash.intensity;
        shownAt = Time.time;
        Destroy(gameObject, secondsToShow);
    }

    void Update()
    {
        // It fades out calmly instead of flickering, which can hurt somebody.
        float left = 1f - (Time.time - shownAt) / secondsToShow;
        bolt.widthMultiplier = width0 * left;
        flash.intensity = brightness0 * left * left;

        if (Time.time < nextShape)
            return;

        nextShape = Time.time + secondsPerShape;
        changeShape();
    }

    void changeShape()
    {
        bolt.positionCount = corners;
        for (int i = 0; i < corners; i++)
        {
            // Exactly on its target, and further to the side in the sky.
            float up = i / (corners - 1f);
            Vector2 side =
                Random.insideUnitCircle * width * Mathf.Min(1f, up * 3f);
            bolt.SetPosition(i, new Vector3(side.x, up * height, side.y));
        }
    }
}
