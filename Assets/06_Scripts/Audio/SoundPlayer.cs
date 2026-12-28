using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Plays all sounds of the game. Without one in the scene, it is silent.
/// </summary>
public class SoundPlayer : MonoBehaviour
{
    static SoundPlayer singleton;

    [Tooltip("The first one is used. F8 switches to the next while playing.")]
    [SerializeField]
    SoundSet[] sets;

    [Range(0f, 1f)]
    [SerializeField]
    float volume = 0.7f;

    [Tooltip(
        "Sounds this far from the middle of the screen are at full volume."
    )]
    [SerializeField]
    float closeDistance = 15f;

    [Tooltip("Sounds this far away are silent.")]
    [SerializeField]
    float farDistance = 50f;

    [Tooltip("The same sound waits this long, in seconds.")]
    [SerializeField]
    float pauseBetweenSame = 0.07f;

    [Tooltip("How often we are told about an attack, in seconds.")]
    [SerializeField]
    float pauseBetweenAlarms = 20f;

    const KeyCode nextSetKey = KeyCode.F8;
    const int maximumAtOnce = 20;
    const string mutedSetting = "Sound.Muted";

    readonly List<AudioSource> sources = new List<AudioSource>();
    readonly Dictionary<Sound, float> lastPlayed =
        new Dictionary<Sound, float>();
    int currentSet = 0;

    public SoundSet CurrentSet => sets[currentSet];
    public float Volume => volume;

    /// <summary> Whether the player turned the sound off, also next time. </summary>
    public static bool IsMuted
    {
        get => PlayerPrefs.GetInt(mutedSetting, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(mutedSetting, value ? 1 : 0);
            AudioListener.volume = value ? 0f : 1f;
        }
    }

    void Awake()
    {
        singleton = this;
        AudioListener.volume = IsMuted ? 0f : 1f;

        for (int i = 0; i < maximumAtOnce; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sources.Add(source);
        }
    }

    void Update()
    {
        if (!Input.GetKeyDown(nextSetKey) || sets.Length < 2)
            return;

        currentSet = (currentSet + 1) % sets.Length;
        Debug.Log($"Sounds: {CurrentSet.DisplayName}");
        Play(Sound.UnitReady);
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

    /// <summary> Warn the player, but not for every single hit. </summary>
    public static void PlayAlarm()
    {
        if (singleton != null)
            singleton.playAlarm();
    }

    void playAlarm()
    {
        if (getSecondsSince(Sound.UnderAttack) >= pauseBetweenAlarms)
            play(Sound.UnderAttack, 1f, 0f);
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

    void play(Sound sound, float loudness, float pan)
    {
        SoundSet.Entry entry = CurrentSet.Get(sound);
        if (entry == null || getSecondsSince(sound) < pauseBetweenSame)
            return;

        AudioSource source = sources.Find(source => !source.isPlaying);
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
}
