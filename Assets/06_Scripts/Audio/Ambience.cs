using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     The nature around us. The river sounds when we look at it. The birds and
///     the wind only do while it is calm, so when no enemy is in sight.
/// </summary>
public class Ambience : MonoBehaviour
{
    [Tooltip("The river is at full volume when it is this close, in meters.")]
    [SerializeField]
    float closeToRiver = 8f;

    [Tooltip("The river is silent this far away.")]
    [SerializeField]
    float farFromRiver = 35f;

    [Tooltip("How long we see no enemy before it is calm, in seconds.")]
    [SerializeField]
    float secondsToCalm = 6f;

    // Slow enough to not notice it when we jump to another place on the map.
    const float secondsToFade = 1.5f;
    const float secondsToFadeBirds = 4f;

    // The birds sing for a while, and then they are silent for a while.
    const float shortestSong = 25f;
    const float longestSong = 50f;
    const float shortestSilence = 20f;
    const float longestSilence = 60f;

    // One bird close by, now and then while the others sing.
    const float shortestWait = 8f;
    const float longestWait = 25f;

    River[] rivers;
    Woods[] woods;

    float lastEnemy = 0f;
    bool areBirdsSinging = false;
    float nextChange = 0f;
    float nextBird = 0f;

    float birdsLoudness = 0f;
    float breezeLoudness = 0f;
    float riverLoudness = 0f;

    /// <summary> Whether we did not see any enemy for a while. </summary>
    public bool IsCalm => Time.unscaledTime > lastEnemy + secondsToCalm;

    void Start()
    {
        rivers = FindObjectsByType<River>(FindObjectsSortMode.None);
        woods = FindObjectsByType<Woods>(FindObjectsSortMode.None);

        // Not at the same moment as the horn that starts the match.
        lastEnemy = Time.unscaledTime;
        waitForBirds();
    }

    void Update()
    {
        if (isEnemyInSight())
            lastEnemy = Time.unscaledTime;

        // Also goes on while the game is paused.
        float volume = GameSettings.ToLoudness(GameSettings.NatureVolume);
        updateBirds(volume);

        if (CameraController.singleton == null)
            return;

        Vector3 focus = CameraController.singleton.Focus;
        if (woods.Length > 0)
            fade(
                Sound.Breeze,
                ref breezeLoudness,
                IsCalm ? getTreeDensity(focus) : 0f,
                volume
            );
        if (rivers.Length > 0)
            fade(
                Sound.River,
                ref riverLoudness,
                Mathf.InverseLerp(
                    farFromRiver,
                    closeToRiver,
                    getRiverDistance(focus)
                ),
                volume
            );
    }

    void updateBirds(float volume)
    {
        if (Time.unscaledTime > nextChange)
        {
            areBirdsSinging = !areBirdsSinging;
            nextChange =
                Time.unscaledTime
                + (
                    areBirdsSinging
                        ? Random.Range(shortestSong, longestSong)
                        : Random.Range(shortestSilence, longestSilence)
                );
        }

        bool isSinging = areBirdsSinging && IsCalm;
        fade(
            Sound.Birds,
            ref birdsLoudness,
            isSinging ? 1f : 0f,
            volume,
            secondsToFadeBirds
        );

        if (!isSinging || Time.unscaledTime < nextBird)
            return;

        // It is in another tree every time.
        nextBird = Time.unscaledTime + Random.Range(shortestWait, longestWait);
        SoundPlayer.Play(
            Sound.Birdsong,
            Random.Range(0.5f, 1f) * volume,
            Random.Range(-0.7f, 0.7f)
        );
    }

    /// <summary> Begin with a short silence. </summary>
    void waitForBirds() =>
        nextChange = Time.unscaledTime + Random.Range(5f, shortestSilence);

    static void fade(
        Sound sound,
        ref float loudness,
        float wanted,
        float volume,
        float seconds = secondsToFade
    )
    {
        loudness = Mathf.MoveTowards(
            loudness,
            wanted,
            Time.unscaledDeltaTime / seconds
        );
        SoundPlayer.Loop(sound, loudness * volume);
    }

    /// <summary> Only units, since a building never comes any closer. </summary>
    static bool isEnemyInSight()
    {
        if (EnemyController.singleton == null)
            return false;

        IReadOnlyList<Entity> enemies = EnemyController.singleton.Enemies;
        for (int i = 0; i < enemies.Count; i++)
            if (!enemies[i].IsBuilding && !enemies[i].IsHidden)
                return true;

        return false;
    }

    float getTreeDensity(Vector3 focus)
    {
        float highest = 0f;
        foreach (Woods wood in woods)
            highest = Mathf.Max(highest, wood.GetDensity(focus));

        return highest;
    }

    float getRiverDistance(Vector3 focus)
    {
        float nearest = float.PositiveInfinity;
        foreach (River river in rivers)
            nearest = Mathf.Min(nearest, river.GetDistance(focus));

        return nearest;
    }
}
