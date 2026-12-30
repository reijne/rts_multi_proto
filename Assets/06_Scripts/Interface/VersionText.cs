using TMPro;
using UnityEngine;

/// <summary>
///     Tells which version of the game this is, so players can say so.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class VersionText : MonoBehaviour
{
    void Awake() =>
        GetComponent<TextMeshProUGUI>().text = $"Version {Application.version}";
}
