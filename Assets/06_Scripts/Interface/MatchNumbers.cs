using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     The second page after a match: how both armies grew, where the gold came
///     from, and some more numbers for fun.
/// </summary>
public class MatchNumbers : MonoBehaviour
{
    public event Action OnClosed;

    [SerializeField]
    MatchGraph armies;

    [SerializeField]
    MatchGraph gold;

    [Header("Numbers")]
    [SerializeField]
    TextMeshProUGUI damageDone;

    [SerializeField]
    TextMeshProUGUI damageTaken;

    [SerializeField]
    TextMeshProUGUI healed;

    [SerializeField]
    TextMeshProUGUI unitsTrained;

    [SerializeField]
    TextMeshProUGUI biggestArmy;

    [SerializeField]
    TextMeshProUGUI goldSpent;

    [SerializeField]
    TextMeshProUGUI bravest;

    [SerializeField]
    Button back;

    void Awake() => back.OnPress(() => OnClosed?.Invoke());

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            OnClosed?.Invoke();
    }

    public void Show(Match match)
    {
        MatchStats stats = match.Stats;
        float[] seconds = stats.Moments.Select(now => now.Seconds).ToArray();
        armies.Show(
            seconds,
            stats.Moments.Select(now => now.Army).ToArray(),
            stats.Moments.Select(now => now.Enemies).ToArray()
        );
        gold.Show(seconds, stats.Moments.Select(now => now.Gold).ToArray());

        damageDone.text = stats.DamageDone.ToString("0");
        damageTaken.text = stats.DamageTaken.ToString("0");
        healed.text = stats.Healed.ToString("0");
        unitsTrained.text = stats.UnitsTrained.ToString();
        biggestArmy.text = stats.BiggestArmy.ToString();
        goldSpent.text = ResourceController.singleton.GoldSpent.ToString();
        bravest.text =
            stats.BravestName == null
                ? "Nobody"
                : $"{stats.BravestName}, beat {stats.BravestCount} "
                    + (stats.BravestCount == 1 ? "enemy" : "enemies");
    }
}
