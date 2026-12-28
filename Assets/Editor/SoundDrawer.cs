using UnityEditor;
using UnityEngine;

/// <summary>
///     A play button next to every sound in the inspector. It sounds the same as
///     in the game, so with the volume and the pitch of the sound set.
/// </summary>
[CustomPropertyDrawer(typeof(Sound))]
public class SoundDrawer : PropertyDrawer
{
    const float buttonWidth = 20f;
    const float space = 4f;

    static AudioClip preview;

    public override void OnGUI(
        Rect position,
        SerializedProperty property,
        GUIContent label
    )
    {
        var field = new Rect(position);
        field.width -= buttonWidth + space;
        EditorGUI.PropertyField(field, property, label);

        var button = new Rect(position) { xMin = field.xMax + space };
        var content = new GUIContent(
            EditorGUIUtility.IconContent("PlayButton").image,
            "Hear this sound. When it has more than one clip, you hear a random one."
        );

        var sound = (Sound)property.intValue;
        using (new EditorGUI.DisabledScope(sound == Sound.None))
            if (GUI.Button(button, content, EditorStyles.iconButton))
                Play(sound, property.serializedObject.targetObject as SoundSet);
    }

    /// <param name="set"> Leave empty for the set that the open map uses. </param>
    public static void Play(Sound sound, SoundSet set = null)
    {
        var player = Object.FindFirstObjectByType<SoundPlayer>();
        if (set == null)
            set = player != null ? player.CurrentSet : findSet();

        SoundSet.Entry entry = set != null ? set.Get(sound) : null;
        if (entry == null)
        {
            Debug.LogWarning($"There is no clip for the sound {sound}.");
            return;
        }

        callAudioUtil("StopAllPreviewClips");
        if (preview != null)
            Object.DestroyImmediate(preview);

        preview = getPreview(entry, player != null ? player.Volume : 1f);
        callAudioUtil("PlayPreviewClip", preview, 0, false);
    }

    static SoundSet findSet()
    {
        string[] sets = AssetDatabase.FindAssets($"t:{nameof(SoundSet)}");
        return sets.Length > 0
            ? AssetDatabase.LoadAssetAtPath<SoundSet>(
                AssetDatabase.GUIDToAssetPath(sets[0])
            )
            : null;
    }

    /// <summary>
    ///     The editor always plays a clip at full volume, so we make a copy that
    ///     is as loud and as high as in the game.
    /// </summary>
    static AudioClip getPreview(SoundSet.Entry entry, float volume)
    {
        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        var samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);
        for (int i = 0; i < samples.Length; i++)
            samples[i] *= volume * entry.volume;

        float pitch =
            1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
        var copy = AudioClip.Create(
            clip.name,
            clip.samples,
            clip.channels,
            Mathf.RoundToInt(clip.frequency * pitch),
            stream: false
        );
        copy.hideFlags = HideFlags.HideAndDontSave;
        copy.SetData(samples, 0);
        return copy;
    }

    /// <summary> Unity has no public way to play a clip in the editor. </summary>
    static void callAudioUtil(string method, params object[] arguments) =>
        typeof(Editor).Assembly
            .GetType("UnityEditor.AudioUtil")
            .GetMethod(method)
            .Invoke(null, arguments);
}
