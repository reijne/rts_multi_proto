using UnityEngine;

/// <summary>
///     What we always hear: the birds, and the river when we look at it.
/// </summary>
public class Ambience : MonoBehaviour
{
    [Tooltip("The river is at full volume when it is this close, in meters.")]
    [SerializeField]
    float closeToRiver = 8f;

    [Tooltip("The river is silent this far away.")]
    [SerializeField]
    float farFromRiver = 35f;

    // Slow enough to not notice it when we jump to another place on the map.
    const float secondsToFade = 1.5f;

    River[] rivers;

    // One bird that sings close by, now and then.
    const float shortestSilence = 12f;
    const float longestSilence = 35f;

    float nextBird = 0f;
    float birdsLoudness = 0f;
    float riverLoudness = 0f;

    void Start()
    {
        rivers = FindObjectsByType<River>(FindObjectsSortMode.None);
        waitForBird();
    }

    void Update()
    {
        float volume = GameSettings.ToLoudness(GameSettings.NatureVolume);

        // Also goes on while the game is paused.
        float change = Time.unscaledDeltaTime / secondsToFade;

        birdsLoudness = Mathf.MoveTowards(birdsLoudness, 1f, change);
        SoundPlayer.Loop(Sound.Birds, birdsLoudness * volume);
        if (Time.unscaledTime > nextBird)
        {
            // It is in another tree every time.
            float pan = Random.Range(-0.7f, 0.7f);
            SoundPlayer.Play(
                Sound.Birdsong,
                Random.Range(0.5f, 1f) * volume,
                pan
            );
            waitForBird();
        }

        if (rivers.Length == 0 || CameraController.singleton == null)
            return;

        riverLoudness = Mathf.MoveTowards(
            riverLoudness,
            Mathf.InverseLerp(farFromRiver, closeToRiver, getRiverDistance()),
            change
        );
        SoundPlayer.Loop(Sound.River, riverLoudness * volume);
    }

    void waitForBird() =>
        nextBird =
            Time.unscaledTime + Random.Range(shortestSilence, longestSilence);

    float getRiverDistance()
    {
        Vector3 focus = CameraController.singleton.Focus;
        float nearest = float.PositiveInfinity;
        foreach (River river in rivers)
            nearest = Mathf.Min(nearest, river.GetDistance(focus));

        return nearest;
    }
}
