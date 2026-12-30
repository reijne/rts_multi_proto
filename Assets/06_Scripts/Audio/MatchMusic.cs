using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Most of a match has no music, because a match can take long. Big moments
///     get a tune, that plays once.
/// </summary>
[RequireComponent(typeof(SoundPlayer))]
public class MatchMusic : MonoBehaviour
{
    const float secondsToFade = 2f;

    readonly Dictionary<Sound, float> startedAt =
        new Dictionary<Sound, float>();

    SoundPlayer player;
    AudioSource source;
    Sound playing = Sound.None;

    // The other tune fades out first, so there are never two.
    Sound wanted = Sound.None;
    float loudness = 1f;

    void Start()
    {
        player = GetComponent<SoundPlayer>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.priority = 0;

        if (Match.singleton == null)
            return;

        Match.singleton.OnEnded += () => wanted = Sound.None;
        Match.singleton.OnRaided += () =>
            want(
                Match.singleton.Raid.Left == 1
                    ? Sound.MusicOneLeft
                    : Sound.MusicRaided
            );

        foreach (
            EnemyAttacks attacks in FindObjectsByType<EnemyAttacks>(
                FindObjectsSortMode.None
            )
        )
            attacks.OnSent += unit => want(unit.AttackMusic);

        var gate = FindFirstObjectByType<MagicGate>();
        if (gate != null)
            gate.OnOpened += () => want(Sound.MusicRaided);

        var siege = FindFirstObjectByType<Siege>();
        if (siege != null)
            siege.OnSiege += () => want(Sound.MusicSiege);
    }

    void want(Sound tune)
    {
        SoundSet.Entry entry = player.Set.Get(tune);
        if (entry == null || Match.singleton.IsOver)
            return;

        if (
            startedAt.TryGetValue(tune, out float time)
            && Time.unscaledTime - time < entry.pause
        )
            return;

        startedAt[tune] = Time.unscaledTime;
        wanted = tune;
    }

    void Update()
    {
        if (PauseMenu.IsOpen)
        {
            source.Pause();
            return;
        }

        source.UnPause();
        loudness = Mathf.MoveTowards(
            loudness,
            playing == wanted ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );

        if (playing != wanted && (playing == Sound.None || loudness == 0f))
            startWanted();

        if (playing == Sound.None)
            return;

        source.volume =
            player.GetVolume(playing)
            * GameSettings.ToLoudness(GameSettings.MusicVolume)
            * loudness;
        if (!source.isPlaying)
            playing = wanted = Sound.None;
    }

    void startWanted()
    {
        source.Stop();
        playing = wanted;
        loudness = 1f;
        if (playing == Sound.None)
            return;

        AudioClip[] clips = player.Set.Get(playing).clips;
        source.clip = clips[Random.Range(0, clips.Length)];
        source.Play();
    }
}
