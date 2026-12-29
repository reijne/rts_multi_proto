using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     The first thing we see: play a map, or change the settings.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("The designs to choose from. F8 shows the next one.")]
    [SerializeField]
    MainMenuDesign[] designs;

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

    const string designSetting = "MainMenu.Design";
    const float secondsToFadeMusic = 2f;

    int design = 0;
    float musicLoudness = 0f;

    void Awake()
    {
        design = PlayerPrefs.GetInt(designSetting, 0) % designs.Length;
        foreach (MainMenuDesign choice in designs)
        {
            choice.Play.OnPress(showMaps);
            choice.Settings.OnPress(showSettings);
            choice.Quit.OnPress(quit);
        }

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

        if (Input.GetKeyDown(KeyCode.F8))
            showNextDesign();

        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (settings.IsOpen)
            settings.Close();
        else
            showHome();
    }

    void showNextDesign()
    {
        design = (design + 1) % designs.Length;
        PlayerPrefs.SetInt(designSetting, design);
        showDesign();
    }

    void showDesign()
    {
        bool isHome = !mapChoice.activeSelf && !settings.IsOpen;
        for (int i = 0; i < designs.Length; i++)
            designs[i].Show(isVisible: i == design, hasButtons: isHome);
    }

    void showHome()
    {
        mapChoice.SetActive(false);
        settings.gameObject.SetActive(false);
        loading.SetActive(false);
        showDesign();
    }

    void showMaps()
    {
        mapChoice.SetActive(true);
        showDesign();
    }

    void showSettings()
    {
        settings.Open();
        showDesign();
    }

    static void quit()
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
