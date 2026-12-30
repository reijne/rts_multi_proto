using System.Collections;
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

    [SerializeField]
    Button back;

    [Tooltip("Shown while a map loads.")]
    [SerializeField]
    GameObject loading;

    const float secondsToFadeMusic = 2f;

    float musicLoudness = 0f;

    void Awake()
    {
        chooseMap.OnPress(showMaps);
        openSettings.OnPress(showSettings);
        quit.OnPress(leave);
        // A browser tab has its own way out, so that board does not hang there.
        quit.transform.parent.gameObject.SetActive(!Game.IsInBrowser);
        back.OnPress(showHome);
        settings.OnClosed += showHome;

        for (int i = 0; i < maps.Maps.Length; i++)
        {
            MapList.Map map = maps.Maps[i];
            Instantiate(mapButton, mapButton.transform.parent)
                .Show(maps, i, () => StartCoroutine(play(map)));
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
        loading.SetActive(false);
        home.SetActive(true);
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

    IEnumerator play(MapList.Map map)
    {
        SoundPlayer.Play(Sound.Click);
        loading.SetActive(true);

        // Two frames, so the player sees it before the game stands still.
        yield return null;
        yield return null;
        MapList.Load(map);
    }
}
