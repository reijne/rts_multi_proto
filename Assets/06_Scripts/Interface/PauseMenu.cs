using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Stops the time during a match, to change the settings or to leave. Opens
///     with the button, with F10, or with Escape when nothing is selected.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Tooltip("Everything that is hidden during the match.")]
    [SerializeField]
    GameObject content;

    [Tooltip("The part with the buttons, that makes place for the settings.")]
    [SerializeField]
    GameObject panel;

    [SerializeField]
    SettingsPanel settings;

    [Header("Buttons")]
    [SerializeField]
    Button menuButton;

    [SerializeField]
    Button resume;

    [SerializeField]
    Button openSettings;

    [SerializeField]
    Button openControls;

    [SerializeField]
    Button mainMenu;

    // The same key as in Age of Empires 2.
    const KeyCode key = KeyCode.F10;

    /// <summary> Whether the match waits, so keys and clicks are for the menu. </summary>
    public static bool IsOpen { get; private set; } = false;

    void Awake()
    {
        IsOpen = false;
        content.SetActive(false);
        settings.OnClosed += () => panel.SetActive(true);

        menuButton.OnPress(open);
        resume.OnPress(close);
        openSettings.OnPress(() => show(settings.Open));
        openControls.OnPress(() => show(settings.OpenControls));
        mainMenu.OnPress(MapList.LoadMainMenu);
    }

    void OnDestroy() => IsOpen = false;

    void Update()
    {
        if (Input.GetKeyDown(key))
        {
            if (IsOpen)
                close();
            else
                open();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
            handleEscape();
    }

    /// <summary> One step back, or open the menu when there is nothing to cancel. </summary>
    void handleEscape()
    {
        if (settings.IsOpen)
            settings.Close();
        else if (IsOpen)
            close();
        else if (!EntityController.singleton.Cancel())
            open();
    }

    void open()
    {
        // The end of the match has its own screen.
        if (IsOpen || Match.singleton.IsOver)
            return;

        IsOpen = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        settings.gameObject.SetActive(false);
        content.SetActive(true);
    }

    void close()
    {
        while (settings.IsOpen)
            settings.Close();

        IsOpen = false;
        Time.timeScale = 1f;
        content.SetActive(false);
    }

    void show(Action page)
    {
        panel.SetActive(false);
        page();
    }
}
