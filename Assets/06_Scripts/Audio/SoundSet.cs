using System;
using UnityEngine;

/// <summary>
///     The clips for all sounds, and how loud they are. The files are all equally
///     loud, so only the volumes here decide what stands out.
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

        [Tooltip("The same sound waits this long, in seconds.")]
        [Min(0f)]
        public float pause = 0.07f;

        [Tooltip("Also plays when there are already too many other sounds.")]
        public bool isImportant = false;
    }

    [SerializeField]
    Entry[] entries = { };

    /// <returns> Nothing when there is no clip for it. </returns>
    public Entry Get(Sound sound)
    {
        foreach (Entry entry in entries)
            if (entry.sound == sound && entry.clips.Length > 0)
                return entry;

        return null;
    }
}
