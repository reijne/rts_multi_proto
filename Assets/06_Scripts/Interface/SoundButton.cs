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

    void Start() => showIcon();

    void Update()
    {
        if (Input.GetKeyDown(key))
            toggle();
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
        showIcon();
    }

    void showIcon() => icon.sprite = SoundPlayer.IsMuted ? offIcon : onIcon;
}
