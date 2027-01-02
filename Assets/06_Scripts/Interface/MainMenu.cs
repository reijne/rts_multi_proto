using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     The first thing we see: play a map, or change the settings.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Home")]
    [Tooltip("The sign with the title and the buttons.")]
    [SerializeField]
    GameObject home;

    [SerializeField]
    Button chooseMap;

    [SerializeField]
    Button openSettings;

    [SerializeField]
    Button quit;

    [SerializeField]
    SettingsPanel settings;

    [Header("Choose a map")]
    [SerializeField]
    GameObject mapChoice;

    [SerializeField]
    MapList maps;

    [Tooltip("Copied for every map in the list, into the same row.")]
    [SerializeField]
    MapButton mapButton;

    [Tooltip("For somebody who plays for the first time.")]
    [SerializeField]
    Button practice;

    [SerializeField]
    Button back;

    [Header("Feedback")]
    [Tooltip("The sign says that it opens a page in the browser.")]
    [SerializeField]
    Button tellUs;

    // The players leave their comments there, below the game.
    const string page = "https://reijne.itch.io/for-the-crown";

    const float secondsToFadeMusic = 2f;

    float musicLoudness = 0f;

    void Awake()
    {
        chooseMap.OnPress(startPlaying);
        openSettings.OnPress(showSettings);
        quit.OnPress(leave);
        // A browser tab has its own way out, so that board does not hang there.
        quit.transform.parent.gameObject.SetActive(!Game.IsInBrowser);
        tellUs.OnPress(() => BrowserPage.Open(page));
        practice.OnPress(() => play(maps.Practice));
        back.OnPress(showHome);
        settings.OnClosed += showHome;

        for (int i = 0; i < maps.Maps.Length; i++)
        {
            MapList.Map map = maps.Maps[i];
            Instantiate(mapButton, mapButton.transform.parent)
                .Show(maps, i, () => play(map));
        }
        mapButton.gameObject.SetActive(false);

        showHome();
    }

    void Update()
    {
        musicLoudness = Mathf.MoveTowards(
            musicLoudness,
            1f,
            Time.unscaledDeltaTime / secondsToFadeMusic
        );
        SoundPlayer.Loop(
            Sound.MenuMusic,
            musicLoudness * GameSettings.ToLoudness(GameSettings.MusicVolume)
        );

        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (settings.IsOpen)
            settings.Close();
        else
            showHome();
    }

    void showHome()
    {
        mapChoice.SetActive(false);
        settings.gameObject.SetActive(false);
        home.SetActive(true);
    }

    /// <summary> The first time, we ask which keys the player likes. </summary>
    void startPlaying()
    {
        if (GameKeys.IsSetChosen)
        {
            showMaps();
            return;
        }

        home.SetActive(false);
        settings.AskKeys(showMaps);
    }

    void showMaps()
    {
        home.SetActive(false);
        mapChoice.SetActive(true);
    }

    void showSettings()
    {
        home.SetActive(false);
        settings.Open();
    }

    static void leave()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void play(MapList.Map map)
    {
        SoundPlayer.Play(Sound.Click);
        MapList.Load(map);
    }
}
