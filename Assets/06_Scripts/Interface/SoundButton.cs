using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Turns the sound off and on, with a click or with M.
/// </summary>
public class SoundButton : MonoBehaviour, IPointerClickHandler
{
    [SerializeField]
    Image icon;

    [SerializeField]
    Sprite onIcon;

    [SerializeField]
    Sprite offIcon;

    const KeyCode key = KeyCode.M;

    void Update()
    {
        if (Input.GetKeyDown(key))
            toggle();

        // The settings menu can turn it on as well.
        showIcon();
    }

    public void OnPointerClick(PointerEventData click)
    {
        if (click.button == PointerEventData.InputButton.Left)
            toggle();
    }

    void toggle()
    {
        SoundPlayer.IsMuted = !SoundPlayer.IsMuted;
        SoundPlayer.Play(Sound.Click);

        // A browser does not tell when the player closes the page.
        PlayerPrefs.Save();
    }

    void showIcon() => icon.sprite = SoundPlayer.IsMuted ? offIcon : onIcon;
}
