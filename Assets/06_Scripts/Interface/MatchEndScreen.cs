using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Tells who won and how it went, and starts another match.
/// </summary>
public class MatchEndScreen : MonoBehaviour
{
    [SerializeField]
    Match match;

    [Tooltip("Everything that is hidden during the match.")]
    [SerializeField]
    CanvasGroup content;

    [SerializeField]
    MapList maps;

    [SerializeField]
    LastMoment lastMoment;

    [Header("Title")]
    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI subtitle;

    [SerializeField]
    GameObject wonBanner;

    [SerializeField]
    GameObject lostBanner;

    [Header("How it went")]
    [SerializeField]
    TextMeshProUGUI time;

    [SerializeField]
    TextMeshProUGUI enemiesDefeated;

    [SerializeField]
    TextMeshProUGUI unitsLost;

    [SerializeField]
    TextMeshProUGUI goldEarned;

    [Header("More numbers")]
    [Tooltip("The page that opens first.")]
    [SerializeField]
    GameObject resultPage;

    [SerializeField]
    MatchNumbers numbersPage;

    [SerializeField]
    Button openNumbers;

    [Header("Buttons")]
    [SerializeField]
    Button playAgain;

    [SerializeField]
    Button nextMap;

    [SerializeField]
    Button mainMenu;

    const float secondsToFade = 0.4f;
    const float secondsPerNumber = 0.6f;

    void Awake()
    {
        content.gameObject.SetActive(false);
        match.OnEnded += () =>
        {
            if (match.IsWon)
                maps.WinCurrent();
            StartCoroutine(show());
        };

        openNumbers.OnPress(() => showNumbers(true));
        numbersPage.OnClosed += () => showNumbers(false);
        playAgain.OnPress(MapList.LoadAgain);
        nextMap.OnPress(() => MapList.Load(maps.GetNext()));
        mainMenu.OnPress(MapList.LoadMainMenu);
    }

    IEnumerator show()
    {
        // Nothing falls when the player leaves by themself.
        if (!match.IsRetreat)
            yield return lastMoment.Play(match);
        Announcement.Hide();
        Time.timeScale = 0f;

        title.text = match.IsWon ? "Victory" : "Defeat";
        subtitle.text = match.IsWon
            ? match.Goal.WonText
            : match.IsRetreat
                ? "Your army went home"
                : "Your base was destroyed";
        wonBanner.SetActive(match.IsWon);
        lostBanner.SetActive(!match.IsWon);

        showResult(0f);
        showNumbers(false);

        MapList.Map next = maps.GetNext();
        nextMap.gameObject.SetActive(
            next != null && maps.GetLock(next) == null
        );

        // A click that was meant for the fight should not press a button.
        content.interactable = false;
        content.gameObject.SetActive(true);
        for (float passed = 0f; passed < secondsToFade; )
        {
            passed += Time.unscaledDeltaTime;
            content.alpha = passed / secondsToFade;
            yield return null;
        }
        content.interactable = true;
        yield return countUp();
    }

    /// <summary> One number after the other, or all at once after a click. </summary>
    IEnumerator countUp()
    {
        for (float shown = 0f; shown < 4f && !Input.anyKeyDown; )
        {
            yield return null;
            shown += Time.unscaledDeltaTime / secondsPerNumber;
            showResult(shown);
        }
        showResult(4f);
    }

    /// <param name="shown"> How many of the numbers, 1.5 is one and a half. </param>
    void showResult(float shown)
    {
        time.text = MatchGraph.FormatTime(match.Seconds * Mathf.Clamp01(shown));
        enemiesDefeated.text = getPart(match.Stats.EnemiesDefeated, shown - 1f);
        unitsLost.text = getPart(match.Stats.UnitsLost, shown - 2f);
        goldEarned.text = getPart(
            ResourceController.singleton.GoldEarned,
            shown - 3f
        );
    }

    static string getPart(int number, float part) =>
        Mathf.RoundToInt(number * Mathf.Clamp01(part)).ToString();

    void showNumbers(bool isShown)
    {
        resultPage.SetActive(!isShown);
        numbersPage.gameObject.SetActive(isShown);
        if (isShown)
            numbersPage.Show(match);
    }
}
