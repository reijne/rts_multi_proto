using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Offers to stop when a match is as good as lost: one building left, hardly
///     anybody to fight, and not enough gold to change that. Asks only once, and
///     the match goes on in the meantime.
/// </summary>
public class RetreatOffer : MonoBehaviour
{
    [SerializeField]
    CanvasGroup content;

    [SerializeField]
    Button retreat;

    [SerializeField]
    Button fightOn;

    // Also counts who is in training, and who we can still pay for.
    const int fewUnits = 5;

    // It has to be like that for a while, and not only during a fight.
    const float secondsToBeSure = 10f;
    const float secondsToFade = 0.4f;

    bool isAnswered = false;
    float hopelessFor = 0f;

    void Awake()
    {
        content.alpha = 0f;
        content.blocksRaycasts = false;

        retreat.OnPress(() =>
        {
            isAnswered = true;
            Match.singleton.Retreat();
        });
        fightOn.OnPress(() => isAnswered = true);
    }

    void Update()
    {
        bool isAsking = !isAnswered && !Match.singleton.IsOver && isHopeless();
        hopelessFor = isAsking ? hopelessFor + Time.deltaTime : 0f;

        bool isShown = hopelessFor > secondsToBeSure;
        content.blocksRaycasts = isShown && Game.IsPlaying;
        content.alpha = Mathf.MoveTowards(
            content.alpha,
            isShown ? 1f : 0f,
            Time.unscaledDeltaTime / secondsToFade
        );
    }

    static bool isHopeless()
    {
        int gold = ResourceController.singleton.Gold;
        if (
            Ruin.All.Count == 0
            || Ruin.All.Any(ruin => ruin.IsRebuilding || gold >= ruin.Cost)
        )
            return false;

        int units = 0;
        Spawning last = null;
        foreach (Entity entity in EntityController.singleton.entities)
        {
            if (!entity.IsBuilding)
                units++;
            else if (last != null)
                return false;
            else
                last = entity.spawning;
        }
        if (last == null)
            return false;

        int cheapest = last.units.Min(unit => unit.UnitCost);
        return units + last.QueueLength + gold / cheapest <= fewUnits;
    }
}
