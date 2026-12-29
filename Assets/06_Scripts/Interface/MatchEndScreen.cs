using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    [Tooltip("The scenes to play, in order.")]
    [SerializeField]
    string[] maps;

    /// <summary> Whether we play the last one of the maps. </summary>
    public bool IsLastMap =>
        maps.Length > 0
        && SceneManager.GetActiveScene().name == maps[maps.Length - 1];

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

    const float secondsToFade = 0.4f;

    void Awake()
    {
        content.gameObject.SetActive(false);
        match.OnEnded += () => StartCoroutine(show());

        playAgain.onClick.AddListener(
            () => load(SceneManager.GetActiveScene().name)
        );
        nextMap.onClick.AddListener(() => load(getNextMap()));
    }

    // The next match starts at the normal speed, however we leave this one.
    void OnDestroy() => Time.timeScale = 1f;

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
        nextMap.gameObject.SetActive(getNextMap() != null);

        content.gameObject.SetActive(true);
        for (float passed = 0f; passed < secondsToFade; )
        {
            passed += Time.unscaledDeltaTime;
            content.alpha = passed / secondsToFade;
            yield return null;
        }
    }

    /// <returns> Nothing when this scene is not one of the maps. </returns>
    string getNextMap()
    {
        int current = Array.IndexOf(maps, SceneManager.GetActiveScene().name);
        return current < 0 ? null : maps[(current + 1) % maps.Length];
    }

    static void load(string scene)
    {
        SoundPlayer.Play(Sound.Click);
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
