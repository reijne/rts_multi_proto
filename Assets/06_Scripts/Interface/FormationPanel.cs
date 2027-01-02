using UnityEngine;

/// <summary>
///     The formations of the selected group, only there for two units or more.
/// </summary>
public class FormationPanel : MonoBehaviour
{
    [SerializeField]
    GameObject content;

    [SerializeField]
    FormationButton[] buttons;

    void LateUpdate()
    {
        EntityController controller = EntityController.singleton;
        content.SetActive(controller.HasFormation);
        if (!content.activeSelf)
            return;

        foreach (FormationButton button in buttons)
            button.Show(controller.Shape);
    }
}
