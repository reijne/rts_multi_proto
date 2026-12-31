using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Stands above a ruin, to build it again. Shows what that costs, and then
///     how long it takes.
/// </summary>
public class RuinSign : InterfaceButton
{
    [SerializeField]
    TextMeshProUGUI title;

    [Tooltip("Hidden while the building rises.")]
    [SerializeField]
    CanvasGroup price;

    [SerializeField]
    TextMeshProUGUI cost;

    [Tooltip("Hidden until somebody works on it.")]
    [SerializeField]
    GameObject progressBar;

    [SerializeField]
    Image progress;

    /// <summary> Nothing when there is no ruin for this sign. </summary>
    public Ruin Ruin { get; private set; }

    public override string TooltipTitle =>
        $"Rebuild the {Ruin.Type.DisplayName.ToLower()}";

    public override string TooltipText =>
        Ruin.IsRebuilding
            ? $"Ready in {Ruin.SecondsLeft} seconds."
                + "\nRight-click stops it and gives the gold back."
            : UnitText.Gold(Ruin.Cost)
                + $"\nIt stands again after {Ruin.Seconds} seconds, at level 1.";

    public void Show(Ruin ruin)
    {
        Ruin = ruin;
        Vector3 inView = ruin == null ? Vector3.back : getView(ruin.Top);
        bool isShown = inView.z > 0f && ruin.IsReady && !Match.singleton.IsOver;
        gameObject.SetActive(isShown);
        if (!isShown)
            return;

        var body = (RectTransform)transform;
        body.anchorMin = body.anchorMax = inView;

        bool isBusy = ruin.IsRebuilding;
        title.text = isBusy ? $"{ruin.SecondsLeft} s" : "Rebuild";
        progressBar.SetActive(isBusy);
        progress.rectTransform.anchorMax = new Vector2(ruin.Progress, 1f);

        bool canPay = ResourceController.singleton.Gold >= ruin.Cost;
        price.gameObject.SetActive(!isBusy);
        price.alpha = canPay ? 1f : 0.8f;
        cost.text = ruin.Cost.ToString();
        cost.color = canPay ? Color.white : TrainingButton.TooExpensive;
    }

    static Vector3 getView(Vector3 spot) =>
        Camera.main.WorldToViewportPoint(spot);

    protected override void press()
    {
        if (Game.IsPlaying)
            Ruin.Rebuild();
    }

    public override void Cancel()
    {
        if (Game.IsPlaying)
            Ruin.Cancel();
    }
}
