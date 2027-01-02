using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Plays all sounds of the game. Without one in the scene, it is silent.
/// </summary>
public class SoundPlayer : MonoBehaviour
{
    static SoundPlayer singleton;

    [SerializeField]
    SoundSet set;
    public SoundSet Set => set;

    [Range(0f, 1f)]
    [SerializeField]
    float volume = 0.9f;

    [Tooltip(
        "Sounds this far from the middle of the screen are at full volume."
    )]
    [SerializeField]
    float closeDistance = 15f;

    [Tooltip("Sounds this far away are silent.")]
    [SerializeField]
    float farDistance = 50f;

    const int maximumAtOnce = 20;

    // Only for important sounds, so a big fight never hides those.
    const int extraForImportant = 6;
    const int importantPriority = 0;
    const string mutedSetting = "Sound.Muted";

    readonly List<AudioSource> sources = new List<AudioSource>();
    readonly Dictionary<Sound, AudioSource> loops =
        new Dictionary<Sound, AudioSource>();
    readonly Dictionary<Sound, float> lastPlayed =
        new Dictionary<Sound, float>();
    AudioSource voice;

    // Somebody who tells the player something, one thing after the other.
    AudioSource teller;
    readonly Queue<(Sound sound, float time, bool canWait)> toTell =
        new Queue<(Sound sound, float time, bool canWait)>();

    Sound told = Sound.None;

    // The start of a horn is enough to notice it.
    const float secondsBeforeNews = 1.2f;

    // How long the end of another sound still rings under the voice.
    const float secondsOfOverlap = 0.8f;

    // Old news is worse than no news.
    const float oldestNews = 6f;

    /// <summary> Whether the player turned the sound off, also next time. </summary>
    public static bool IsMuted
    {
        get => PlayerPrefs.GetInt(mutedSetting, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(mutedSetting, value ? 1 : 0);
            UpdateVolume();
        }
    }

    /// <summary> Use the volume that the player chose. </summary>
    public static void UpdateVolume() =>
        AudioListener.volume = IsMuted
            ? 0f
            : GameSettings.ToLoudness(GameSettings.Volume);

    void Awake()
    {
        singleton = this;
        UpdateVolume();

        for (int i = 0; i < maximumAtOnce + extraForImportant; i++)
            sources.Add(addSource());

        voice = addSource();
        voice.priority = importantPriority;
        teller = addSource();
        teller.priority = importantPriority;
    }

    void Update()
    {
        if (PauseMenu.IsOpen)
        {
            teller.Pause();
            return;
        }

        teller.UnPause();
        if (
            toTell.Count == 0
            || teller.isPlaying
            || Time.unscaledTime < toTell.Peek().time
        )
            return;

        (Sound sound, float time, bool canWait) = toTell.Dequeue();
        told = sound;
        if (canWait || Time.unscaledTime - time < oldestNews)
            play(sound, voiceLoudness, 0f, teller);
    }

    static float voiceLoudness =>
        GameSettings.ToLoudness(GameSettings.VoiceVolume);

    AudioSource addSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    /// <summary> Play a sound of the interface, always at the same volume. </summary>
    public static void Play(Sound sound) => Play(sound, 1f, 0f);

    /// <param name="loudness"> From 0 to 1, on top of the volume in the set. </param>
    /// <param name="pan"> From -1 for left to 1 for right. </param>
    public static void Play(Sound sound, float loudness, float pan)
    {
        if (singleton != null)
            singleton.play(sound, loudness, pan);
    }

    /// <summary> Play a sound in the world, when we can see that spot. </summary>
    /// <returns> Whether we hear it. </returns>
    public static bool PlayAt(Sound sound, Vector3 spot) =>
        singleton != null
        && FogOfWar.IsVisible(spot)
        && singleton.playAt(sound, spot);

    /// <summary> Let a unit say something, unless anybody is still talking. </summary>
    public static void Say(Sound sound)
    {
        if (
            singleton != null
            && !singleton.voice.isPlaying
            && !singleton.teller.isPlaying
        )
            singleton.play(sound, voiceLoudness, 0f, singleton.voice);
    }

    /// <summary> Play a sound, and then tell what it is about. </summary>
    /// <param name="isWhole"> Whether the end of the sound matters as well. </param>
    public static void PlayNews(Sound sound, Sound news, bool isWhole = false)
    {
        if (singleton == null)
            return;

        // Not again while the sound itself has to wait as well.
        AudioSource source = singleton.play(sound, 1f, 0f);
        if (source == null)
            return;

        Tell(
            news,
            isWhole
                ? Mathf.Max(0f, source.clip.length - secondsOfOverlap)
                : secondsBeforeNews
        );
    }

    /// <summary> Whether there is anything to hear for this. </summary>
    public static bool Has(Sound sound) =>
        singleton != null && singleton.set.Get(sound) != null;

    /// <summary> Tell the player something, after what is told already. </summary>
    /// <param name="delay"> How long to wait first, in seconds. </param>
    /// <param name="canWait"> Worth telling later as well, unlike news. </param>
    public static void Tell(Sound sound, float delay = 0f, bool canWait = false)
    {
        if (Has(sound))
            singleton.toTell.Enqueue(
                (sound, Time.unscaledTime + delay, canWait)
            );
    }

    /// <summary> Say nothing anymore, also not what was still to come. </summary>
    public static void StopTelling()
    {
        if (singleton == null)
            return;

        singleton.toTell.Clear();
        singleton.teller.Stop();
    }

    /// <summary> Whether the player hears this now, or will soon. </summary>
    public static bool IsTelling(Sound sound)
    {
        if (singleton == null)
            return false;

        foreach ((Sound waiting, float _, bool _) in singleton.toTell)
            if (waiting == sound)
                return true;

        return singleton.told == sound && singleton.teller.isPlaying;
    }

    /// <summary> Keep a sound going. Call it again to change how loud it is. </summary>
    /// <param name="loudness"> From 0 to 1, on top of the volume in the set. </param>
    public static void Loop(Sound sound, float loudness)
    {
        if (singleton != null)
            singleton.loop(sound, loudness);
    }

    /// <summary> How loud we play it, before what the player chose. </summary>
    public float GetVolume(Sound sound) =>
        volume * (set.Get(sound)?.volume ?? 0f);

    bool playAt(Sound sound, Vector3 spot)
    {
        if (CameraController.singleton == null)
            return false;

        Vector3 offset = spot - CameraController.singleton.Focus;
        float loudness = Mathf.InverseLerp(
            farDistance,
            closeDistance,
            offset.magnitude
        );

        // Left and right, but never in one ear only.
        float pan = Mathf.Clamp(offset.x / farDistance, -0.6f, 0.6f);
        return loudness > 0f && play(sound, loudness, pan);
    }

    float getSecondsSince(Sound sound) =>
        lastPlayed.TryGetValue(sound, out float time)
            ? Time.unscaledTime - time
            : Mathf.Infinity;

    /// <param name="source"> Leave empty for any that is free. </param>
    /// <returns> Where we hear it, or nothing. </returns>
    AudioSource play(
        Sound sound,
        float loudness,
        float pan,
        AudioSource source = null
    )
    {
        SoundSet.Entry entry = set.Get(sound);
        if (entry == null || getSecondsSince(sound) < entry.pause)
            return null;

        if (source == null)
            source = findFreeSource(entry.isImportant);
        if (source == null)
            return null;

        lastPlayed[sound] = Time.unscaledTime;

        source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
        source.volume = GetVolume(sound) * loudness;
        source.pitch =
            1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
        source.panStereo = pan;
        source.Play();
        return source;
    }

    /// <returns> Nothing when too many sounds are playing. </returns>
    AudioSource findFreeSource(bool isImportant)
    {
        // The last ones are kept for important sounds.
        int start = isImportant ? maximumAtOnce : 0;
        int amount = isImportant ? extraForImportant : maximumAtOnce;
        int index = sources.FindIndex(
            start,
            amount,
            source => !source.isPlaying
        );
        if (index < 0)
            return null;

        sources[index].priority = isImportant ? importantPriority : 128;
        return sources[index];
    }

    void loop(Sound sound, float loudness)
    {
        SoundSet.Entry entry = set.Get(sound);
        if (entry == null)
            return;

        if (!loops.TryGetValue(sound, out AudioSource source))
        {
            source = addSource();
            source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            source.loop = true;
            source.volume = 0f;
            source.Play();
            loops.Add(sound, source);
        }

        source.volume = GetVolume(sound) * loudness;
    }
}
