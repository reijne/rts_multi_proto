using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Tells what happened before, when the player starts a map for the first
///     time, or asks for it in the menu. The words are on the screen as well,
///     until the voice is done and there was enough time to read them.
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

    const float secondsPerLetter = 0.06f;

    // Nothing while there is no story to tell.
    Sound voice = Sound.None;
    float readUntil = float.NegativeInfinity;

    string story => maps.GetCurrent()?.story ?? "";

    /// <summary> Whether something happened here before. </summary>
    public bool HasStory => story != "";

    void Start()
    {
        content.alpha = 0f;
        content.blocksRaycasts = false;
        skip.OnPress(stop);

        if (MapList.IsFirstTry && HasStory)
            tell(delay);
    }

    /// <summary> From the beginning, also when it was told before. </summary>
    public void TellAgain()
    {
        stop();
        tell(0f);
    }

    void tell(float delay)
    {
        text.text = story;
        readUntil = Time.time + delay + story.Length * secondsPerLetter;

        // The player can open the menu before it starts, or the map can take
        // long to open.
        voice = maps.GetCurrent().storyVoice;
        SoundPlayer.Tell(voice, delay, canWait: true);
    }

    void stop()
    {
        SoundPlayer.StopTelling();
        voice = Sound.None;
        readUntil = float.NegativeInfinity;
    }

    void Update()
    {
        // The voice waits while the menu is open.
        if (PauseMenu.IsOpen)
            return;

        bool isTelling =
            Time.time < readUntil
            || (voice != Sound.None && SoundPlayer.IsTelling(voice));
        content.blocksRaycasts = isTelling;
        content.alpha = Mathf.MoveTowards(
            content.alpha,
            isTelling ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );
    }
}
