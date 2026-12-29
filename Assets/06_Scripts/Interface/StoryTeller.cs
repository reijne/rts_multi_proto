using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Tells what happened before, when the player starts a map for the first
///     time. The words are on the screen as well, until the voice is done.
/// </summary>
public class StoryTeller : MonoBehaviour
{
    [SerializeField]
    MapList maps;

    [SerializeField]
    CanvasGroup content;

    [SerializeField]
    TextMeshProUGUI text;

    [Tooltip("A click on it stops the story.")]
    [SerializeField]
    Button skip;

    // After the first notes of the horn that starts the match.
    const float delay = 2.5f;
    const float secondsToFade = 0.4f;

    // Nothing when there is no story to tell.
    Sound story = Sound.None;

    void Start()
    {
        content.alpha = 0f;
        content.blocksRaycasts = false;
        skip.OnPress(SoundPlayer.StopTelling);

        MapList.Map map = maps.GetCurrent();
        if (!MapList.IsFirstTry || map == null || map.story == "")
            return;

        text.text = map.story;
        story = map.storyVoice;
        SoundPlayer.Tell(story, delay);
    }

    void Update()
    {
        // The voice waits while the menu is open.
        if (PauseMenu.IsOpen)
            return;

        bool isTelling = story != Sound.None && SoundPlayer.IsTelling(story);
        content.blocksRaycasts = isTelling;
        content.alpha = Mathf.MoveTowards(
            content.alpha,
            isTelling ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );
    }
}
