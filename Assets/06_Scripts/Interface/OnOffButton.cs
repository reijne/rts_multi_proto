using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A setting that is on or off, and changes with a click.
/// </summary>
[RequireComponent(typeof(Button))]
public class OnOffButton : MonoBehaviour
{
    [SerializeField]
    Image background;

    [SerializeField]
    Sprite onBackground;

    [SerializeField]
    Sprite offBackground;

    /// <summary> The player clicked on it, and this is what it is now. </summary>
    public event Action<bool> OnChanged;

    public bool IsOn { get; private set; }

    void Awake() =>
        GetComponent<Button>()
            .OnPress(() =>
            {
                Show(!IsOn);
                OnChanged?.Invoke(IsOn);
            });

    public void Show(bool isOn)
    {
        IsOn = isOn;
        background.sprite = isOn ? onBackground : offBackground;
    }
}
