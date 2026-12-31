using TMPro;
using UnityEngine;

/// <summary>
///     A wooden sign that stands in a ruin, to build it again. It is in the world
///     and not on the screen, so it is as big as what stands around it.
/// </summary>
public class RuinSign : InterfaceButton
{
    [SerializeField]
    TextMeshPro cost;

    // A bit closer to the camera than the middle of the ruin.
    static readonly Vector3 fromMiddle = new Vector3(0f, 0f, -1f);

    /// <summary> Nothing when there is no ruin for this sign. </summary>
    public Ruin Ruin { get; private set; }

    public override string TooltipTitle =>
        $"Rebuild the {Ruin.Type.DisplayName.ToLower()}";

    public override string TooltipText =>
        UnitText.Gold(Ruin.Cost)
        + $"\nIt stands again after {Ruin.Seconds} seconds, at level 1.";

    public void Show(Ruin ruin)
    {
        Ruin = ruin;
        bool isShown =
            ruin != null
            && ruin.IsReady
            && !ruin.IsRebuilding
            && !Match.singleton.IsOver;
        gameObject.SetActive(isShown);
        if (!isShown)
            return;

        transform.position = ruin.transform.position + fromMiddle;
        cost.text = ruin.Cost.ToString();
        cost.color =
            ResourceController.singleton.Gold >= ruin.Cost
                ? Color.white
                : TrainingButton.TooExpensive;
    }

    protected override void press()
    {
        if (Game.IsPlaying)
            Ruin.Rebuild();
    }

    /// <summary> There is nothing to stop yet, so send the men there. </summary>
    public override void Cancel()
    {
        EntityController player = EntityController.singleton;
        if (Game.IsPlaying && player.Selection.Count > 0)
            Game.GetHit().ifJust(spot => player.OrderSelection(spot));
    }
}
