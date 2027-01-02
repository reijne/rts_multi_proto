using System;
using UnityEngine;

/// <summary> Lets the selected group stand in another way. </summary>
public class FormationButton : InterfaceButton
{
    [SerializeField]
    FormationShape shape;

    [Tooltip("The golden edge around the formation that the group has now.")]
    [SerializeField]
    GameObject chosen;

    GameKey key =>
        Array.Find(EntityController.Shapes, other => other.shape == shape).key;

    public override string TooltipTitle => $"{shape} [{GameKeys.GetName(key)}]";

    public override string TooltipText
    {
        get
        {
            switch (shape)
            {
                case FormationShape.Line:
                    return "Wide rows, so many can fight at the same time. Wizards stand behind.";
                case FormationShape.Box:
                    return "The footmen stand all around the wizards, for when enemies come from every side.";
                case FormationShape.Spread:
                    return "Far apart, so the fists of a golem hit fewer of them at once.";
                case FormationShape.Split:
                    return "Two halves, to come from two sides or to let something big walk through.";
                default:
                    return "";
            }
        }
    }

    public void Show(FormationShape current) =>
        chosen.SetActive(shape == current);

    protected override void press() =>
        EntityController.singleton.Arrange(shape);
}
