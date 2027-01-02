using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Shows the selected units: one unit with what it can do, a group with an
///     icon for everybody, and an army with an icon for every kind.
/// </summary>
public class SelectionPanel : MonoBehaviour
{
    [Tooltip("Everything that is hidden while no unit is selected.")]
    [SerializeField]
    RectTransform content;

    [Tooltip("The buildings are down there, so then we move up.")]
    [SerializeField]
    RectTransform trainingPanel;

    [Header("One unit")]
    [Tooltip("Gets wider for somebody who can do a lot.")]
    [SerializeField]
    LayoutElement single;

    [SerializeField]
    float smallestWidth = 520f;

    [SerializeField]
    Image icon;

    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    HealthBar healthBar;

    [SerializeField]
    TextMeshProUGUI health;

    [SerializeField]
    TextMeshProUGUI skills;

    [Header("More units")]
    [SerializeField]
    GridLayoutGroup group;

    [Tooltip("With more units than this, there is one for every kind.")]
    [SerializeField]
    SelectionButton[] buttons;

    [SerializeField]
    int unitsPerRow = 12;

    // The keys of the training panel stick out a little.
    const float margin = 14f;

    // Shown now, so the texts are only made once.
    Entity described;

    void LateUpdate()
    {
        List<Entity> units = EntityController.singleton.Selection
            .Where(entity => !entity.IsBuilding && entity.IsEnabled)
            .ToList();

        content.gameObject.SetActive(units.Count > 0);
        if (units.Count == 0)
            return;

        single.gameObject.SetActive(units.Count == 1);
        group.gameObject.SetActive(units.Count > 1);
        if (units.Count == 1)
            showOne(units[0]);
        else
            showGroup(units);

        float bottom = trainingPanel.gameObject.activeSelf
            ? trainingPanel.rect.height + margin
            : 0f;
        content.anchoredPosition = new Vector2(0f, bottom);
    }

    void showOne(Entity unit)
    {
        healthBar.Show(unit.health.Fraction);
        health.text =
            $"{Mathf.CeilToInt(unit.health.currentHealth)} / {unit.health.healthData.Health:0}";

        if (unit == described)
            return;

        described = unit;
        icon.sprite = unit.entityData.Icon;
        title.text = unit.entityData.DisplayName;
        skills.text = UnitText.Describe(unit);
        single.preferredWidth = Mathf.Max(
            smallestWidth,
            skills.rectTransform.anchoredPosition.x + skills.preferredWidth
        );
    }

    void showGroup(List<Entity> units)
    {
        // The same kinds next to each other, and one icon for each in an army.
        var kinds = units.GroupBy(unit => unit.entityData);
        List<IEnumerable<Entity>> shown =
            units.Count > buttons.Length
                ? kinds.Select(kind => kind.AsEnumerable()).ToList()
                : kinds
                    .SelectMany(kind => kind)
                    .Select(unit => Enumerable.Repeat(unit, 1))
                    .ToList();

        for (int i = 0; i < buttons.Length; i++)
        {
            if (i < shown.Count)
                buttons[i].Show(shown[i]);
            else
                buttons[i].gameObject.SetActive(false);
        }

        group.constraintCount = Mathf.Min(shown.Count, unitsPerRow);
    }
}
