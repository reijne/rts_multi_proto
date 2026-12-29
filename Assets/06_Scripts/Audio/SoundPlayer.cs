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
    }

    AudioSource addSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    /// <summary> Play a sound of the interface, always at the same volume. </summary>
    public static void Play(Sound sound)
    {
        if (singleton != null)
            singleton.play(sound, 1f, 0f);
    }

    /// <summary> Play a sound in the world, when we can see that spot. </summary>
    public static void PlayAt(Sound sound, Vector3 spot)
    {
        if (singleton != null && FogOfWar.IsVisible(spot))
            singleton.playAt(sound, spot);
    }

    /// <summary> Let a unit say something, unless one is still talking. </summary>
    public static void Say(Sound sound)
    {
        if (singleton != null && !singleton.voice.isPlaying)
            singleton.play(
                sound,
                GameSettings.ToLoudness(GameSettings.VoiceVolume),
                0f,
                singleton.voice
            );
    }

    /// <summary> Keep a sound going. Call it again to change how loud it is. </summary>
    /// <param name="loudness"> From 0 to 1, on top of the volume in the set. </param>
    public static void Loop(Sound sound, float loudness)
    {
        if (singleton != null)
            singleton.loop(sound, loudness);
    }

    void playAt(Sound sound, Vector3 spot)
    {
        if (CameraController.singleton == null)
            return;

        Vector3 offset = spot - CameraController.singleton.Focus;
        float loudness = Mathf.InverseLerp(
            farDistance,
            closeDistance,
            offset.magnitude
        );

        // Left and right, but never in one ear only.
        float pan = Mathf.Clamp(offset.x / farDistance, -0.6f, 0.6f);
        if (loudness > 0f)
            play(sound, loudness, pan);
    }

    float getSecondsSince(Sound sound) =>
        lastPlayed.TryGetValue(sound, out float time)
            ? Time.unscaledTime - time
            : Mathf.Infinity;

    /// <param name="source"> Leave empty for any that is free. </param>
    void play(Sound sound, float loudness, float pan, AudioSource source = null)
    {
        SoundSet.Entry entry = set.Get(sound);
        if (entry == null || getSecondsSince(sound) < entry.pause)
            return;

        if (source == null)
            source = findFreeSource(entry.isImportant);
        if (source == null)
            return;

        lastPlayed[sound] = Time.unscaledTime;

        source.clip = entry.clips[Random.Range(0, entry.clips.Length)];
        source.volume = volume * entry.volume * loudness;
        source.pitch =
            1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
        source.panStereo = pan;
        source.Play();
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
            source.clip = entry.clips[0];
            source.loop = true;
            source.volume = 0f;
            source.Play();
            loops.Add(sound, source);
        }

        source.volume = volume * entry.volume * loudness;
    }
}
