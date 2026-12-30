using TMPro;
using UnityEngine;

/// <summary>
///     Other words for the version that runs in a browser, because some keys
///     belong to the browser there.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class BrowserText : MonoBehaviour
{
    [SerializeField]
    string inBrowser;

    void Awake()
    {
        if (Game.IsInBrowser)
            GetComponent<TextMeshProUGUI>().text = inBrowser;
    }
}
