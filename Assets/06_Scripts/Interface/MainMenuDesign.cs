using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     How the main menu looks: a picture of the game, with the title and buttons.
/// </summary>
public class MainMenuDesign : MonoBehaviour
{
    [Tooltip("The title and the buttons, without the picture behind it.")]
    [SerializeField]
    GameObject front;

    [SerializeField]
    Button play;
    public Button Play => play;

    [SerializeField]
    Button settings;
    public Button Settings => settings;

    [SerializeField]
    Button quit;
    public Button Quit => quit;

    /// <param name="hasButtons"> Without them, only the picture stays. </param>
    public void Show(bool isVisible, bool hasButtons)
    {
        gameObject.SetActive(isVisible);
        front.SetActive(hasButtons);
    }
}
