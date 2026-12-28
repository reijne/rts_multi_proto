using UnityEditor;
using UnityEngine;

/// <summary>
///     A play button next to every sound in the inspector. It plays the clip
///     itself, so without the volume and the pitch of the sound set.
/// </summary>
[CustomPropertyDrawer(typeof(Sound))]
public class SoundDrawer : PropertyDrawer
{
    const float buttonWidth = 20f;
    const float space = 4f;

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

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        callAudioUtil("StopAllPreviewClips");
        callAudioUtil("PlayPreviewClip", clip, 0, false);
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
    ///     Unity has no public way to play a clip in the editor. This one is
    ///     silent for clips made by a script, so only use it for files.
    /// </summary>
    static void callAudioUtil(string method, params object[] arguments) =>
        typeof(Editor).Assembly
            .GetType("UnityEditor.AudioUtil")
            .GetMethod(method)
            .Invoke(null, arguments);
}
