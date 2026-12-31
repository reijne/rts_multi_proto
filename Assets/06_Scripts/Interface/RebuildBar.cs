using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     How long it takes until a building stands again, above the building while
///     it rises.
/// </summary>
public class RebuildBar : InterfaceButton
{
    [SerializeField]
    TextMeshProUGUI seconds;

    [SerializeField]
    Image progress;

    /// <summary> Nothing when there is no ruin for this bar. </summary>
    public Ruin Ruin { get; private set; }

    public override string TooltipTitle =>
        $"Rebuilding the {Ruin.Type.DisplayName.ToLower()}";

    public override string TooltipText =>
        $"Ready in {Ruin.SecondsLeft} seconds."
        + "\nRight-click stops it and gives the gold back.";

    public void Show(Ruin ruin)
    {
        Ruin = ruin;
        bool isBusy =
            ruin != null && ruin.IsRebuilding && !Match.singleton.IsOver;
        Vector3 inView = isBusy
            ? Camera.main.WorldToViewportPoint(ruin.Top)
            : Vector3.back;
        gameObject.SetActive(inView.z > 0f);
        if (inView.z <= 0f)
            return;

        var body = (RectTransform)transform;
        body.anchorMin = body.anchorMax = inView;
        seconds.text = $"{ruin.SecondsLeft} s";
        progress.rectTransform.anchorMax = new Vector2(ruin.Progress, 1f);
    }

    protected override void press() { }

    public override void Cancel()
    {
        if (Game.IsPlaying)
            Ruin.Cancel();
    }
}
