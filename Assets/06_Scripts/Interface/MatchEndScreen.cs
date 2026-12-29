using System;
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

    [Tooltip("Time to see the last building fall.")]
    [SerializeField]
    float secondsToWait = 1.5f;

    [Header("Title")]
    [SerializeField]
    TextMeshProUGUI title;

    [SerializeField]
    TextMeshProUGUI subtitle;

    [SerializeField]
    Image banner;

    [SerializeField]
    Sprite wonBanner;

    [SerializeField]
    Sprite lostBanner;

    [Header("How it went")]
    [SerializeField]
    TextMeshProUGUI time;

    [SerializeField]
    TextMeshProUGUI enemiesDefeated;

    [SerializeField]
    TextMeshProUGUI unitsLost;

    [SerializeField]
    TextMeshProUGUI goldEarned;

    [Header("Buttons")]
    [SerializeField]
    Button playAgain;

    [SerializeField]
    Button nextMap;

    [SerializeField]
    Button mainMenu;

    const float secondsToFade = 0.4f;

    void Awake()
    {
        content.gameObject.SetActive(false);
        match.OnEnded += () =>
        {
            if (match.IsWon)
                maps.WinCurrent();
            StartCoroutine(show());
        };

        playAgain.OnPress(MapList.LoadAgain);
        nextMap.OnPress(() => MapList.Load(maps.GetNext()));
        mainMenu.OnPress(MapList.LoadMainMenu);
    }

    IEnumerator show()
    {
        yield return new WaitForSecondsRealtime(secondsToWait);
        Time.timeScale = 0f;

        title.text = match.IsWon ? "Victory" : "Defeat";
        subtitle.text = match.IsWon
            ? "You destroyed all enemy buildings"
            : "All your buildings are gone";
        banner.sprite = match.IsWon ? wonBanner : lostBanner;

        time.text = TimeSpan.FromSeconds(match.Seconds).ToString(@"m\:ss");
        enemiesDefeated.text = match.EnemiesDefeated.ToString();
        unitsLost.text = match.UnitsLost.ToString();
        goldEarned.text = ResourceController.singleton.GoldEarned.ToString();

        MapList.Map next = maps.GetNext();
        nextMap.gameObject.SetActive(
            next != null && maps.GetLock(next) == null
        );

        content.gameObject.SetActive(true);
        for (float passed = 0f; passed < secondsToFade; )
        {
            passed += Time.unscaledDeltaTime;
            content.alpha = passed / secondsToFade;
            yield return null;
        }
    }
}
