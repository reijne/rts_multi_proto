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

    // Without a voice, there has to be enough time to read.
    const float secondsPerLetter = 0.06f;

    // Nothing when there is no story to tell.
    Sound story = Sound.None;
    float readFrom = float.PositiveInfinity;
    float readUntil = float.NegativeInfinity;

    void Start()
    {
        content.alpha = 0f;
        content.blocksRaycasts = false;
        skip.OnPress(stop);

        MapList.Map map = maps.GetCurrent();
        if (!MapList.IsFirstTry || map == null || map.story == "")
            return;

        text.text = map.story;
        story = map.storyVoice;
        if (SoundPlayer.Has(story))
        {
            SoundPlayer.Tell(story, delay);
            return;
        }

        readFrom = Time.time + delay;
        readUntil = readFrom + map.story.Length * secondsPerLetter;
    }

    void stop()
    {
        SoundPlayer.StopTelling();
        readUntil = float.NegativeInfinity;
    }

    void Update()
    {
        // The voice waits while the menu is open.
        if (PauseMenu.IsOpen)
            return;

        bool isTelling =
            (Time.time >= readFrom && Time.time < readUntil)
            || (story != Sound.None && SoundPlayer.IsTelling(story));
        content.blocksRaycasts = isTelling;
        content.alpha = Mathf.MoveTowards(
            content.alpha,
            isTelling ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );
    }
}
