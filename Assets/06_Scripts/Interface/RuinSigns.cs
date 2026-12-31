using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Gives every ruin of the player a sign.
/// </summary>
public class RuinSigns : MonoBehaviour
{
    [Tooltip("The example for all others, hidden.")]
    [SerializeField]
    RuinSign template;

    readonly List<RuinSign> signs = new List<RuinSign>();

    void Awake() => template.gameObject.SetActive(false);

    // After the camera moved.
    void LateUpdate()
    {
        while (signs.Count < Ruin.All.Count)
            signs.Add(Instantiate(template, transform));

        for (int i = 0; i < signs.Count; i++)
            signs[i].Show(i < Ruin.All.Count ? Ruin.All[i] : null);
    }
}
