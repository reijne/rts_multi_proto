using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     Gives every ruin of the player a sign in the world, and a bar on the screen
///     while it is built again.
/// </summary>
public class RuinSigns : MonoBehaviour
{
    [Tooltip("Stands in the ruin.")]
    [SerializeField]
    RuinSign signPrefab;

    [Tooltip("The example for all others, hidden.")]
    [SerializeField]
    RebuildBar barTemplate;

    readonly List<RuinSign> signs = new List<RuinSign>();
    readonly List<RebuildBar> bars = new List<RebuildBar>();

    void Awake() => barTemplate.gameObject.SetActive(false);

    // After the camera moved.
    void LateUpdate()
    {
        while (signs.Count < Ruin.All.Count)
        {
            signs.Add(Instantiate(signPrefab));
            bars.Add(Instantiate(barTemplate, transform));
        }

        for (int i = 0; i < signs.Count; i++)
        {
            Ruin ruin = i < Ruin.All.Count ? Ruin.All[i] : null;
            signs[i].Show(ruin);
            bars[i].Show(ruin);
        }
    }
}
