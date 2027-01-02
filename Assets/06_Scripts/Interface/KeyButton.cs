using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A key on the page with the controls. A click lets the player choose
///     another one.
/// </summary>
public class KeyButton : MonoBehaviour
{
    [SerializeField]
    KeyLabel label;

    [SerializeField]
    Button button;

    [Tooltip("Changes color while the player chooses.")]
    [SerializeField]
    Graphic cap;

    [SerializeField]
    Color normal = Color.white;

    [SerializeField]
    Color waiting = Color.red;

    public GameKey Key => label.Key;

    /// <summary> Waits for the new key. </summary>
    public bool IsWaiting
    {
        set => cap.color = value ? waiting : normal;
    }

    public void Setup(Action<KeyButton> choose) =>
        button.OnPress(() => choose(this));
}
