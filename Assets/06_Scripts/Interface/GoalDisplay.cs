using TMPro;
using UnityEngine;

/// <summary>
///     Tells at the top of the screen what the player has to do to win.
/// </summary>
public class GoalDisplay : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI text;

    [SerializeField]
    GameObject content;

    void Update()
    {
        Match match = Match.singleton;
        content.SetActive(match != null && !match.IsOver);
        if (content.activeSelf)
            text.text = match.Goal.Text;
    }
}
