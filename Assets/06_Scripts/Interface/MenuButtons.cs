using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
///     What all buttons of the menus have in common.
/// </summary>
public static class MenuButtons
{
    /// <summary> Do something after a click, with the sound of a button. </summary>
    public static void OnPress(this Button button, UnityAction action)
    {
        button.onClick.AddListener(() => SoundPlayer.Play(Sound.Click));
        button.onClick.AddListener(action);
    }
}
