using System;
using UnityEngine;

/// <summary>
///     The clips for all sounds. Make another one to try other sounds.
/// </summary>
[CreateAssetMenu(
    fileName = "SoundSet",
    menuName = "Scriptable Objects/SoundSet"
)]
public class SoundSet : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Sound sound;

        [Tooltip("One of these is picked every time.")]
        public AudioClip[] clips = { };

        [Range(0f, 1f)]
        public float volume = 1f;

        [Tooltip(
            "How much higher or lower it can be, so it is never the same."
        )]
        [Range(0f, 0.3f)]
        public float pitchVariation = 0.05f;
    }

    [SerializeField]
    string displayName = "";
    public string DisplayName => displayName;

    [Tooltip("Used for the sounds that this set does not have.")]
    [SerializeField]
    SoundSet fallback;

    [SerializeField]
    Entry[] entries = { };

    /// <returns> Nothing when the fallback does not have the sound either. </returns>
    public Entry Get(Sound sound)
    {
        foreach (Entry entry in entries)
            if (entry.sound == sound && entry.clips.Length > 0)
                return entry;

        return fallback != null ? fallback.Get(sound) : null;
    }
}
