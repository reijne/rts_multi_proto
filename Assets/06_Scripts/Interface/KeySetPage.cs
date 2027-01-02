using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Asks somebody who plays for the first time which keys they like.
/// </summary>
public class KeySetPage : MonoBehaviour
{
    [SerializeField]
    Button wasd;

    [SerializeField]
    Button classic;

    /// <summary> The player made a choice. </summary>
    public event Action OnChosen;

    void Awake()
    {
        wasd.OnPress(() => choose(KeySet.Wasd));
        classic.OnPress(() => choose(KeySet.Classic));
    }

    void choose(KeySet set)
    {
        GameKeys.Use(set);
        OnChosen?.Invoke();
    }
}
