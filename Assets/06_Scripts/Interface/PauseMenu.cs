using System;
using TMPro;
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

    [SerializeField]
    StoryTeller story;

    [Header("Buttons")]
    [SerializeField]
    Button menuButton;

    [SerializeField]
    Button resume;

    [SerializeField]
    Button openSettings;

    [SerializeField]
    Button openControls;

    [Tooltip("Hidden on a map without a story.")]
    [SerializeField]
    Button tellStory;

    [SerializeField]
    Button startAgain;

    [SerializeField]
    Button mainMenu;

    [Header("Are you sure")]
    [Tooltip("The part that asks it, instead of the buttons.")]
    [SerializeField]
    GameObject question;

    [SerializeField]
    TextMeshProUGUI questionTitle;

    [SerializeField]
    Button yes;

    [SerializeField]
    Button no;

    // What happens after a yes.
    Action onYes;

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
        tellStory.OnPress(() =>
        {
            close();
            story.TellAgain();
        });
        startAgain.OnPress(() => ask("Start again?", MapList.LoadAgain));
        mainMenu.OnPress(() => ask("Leave this match?", MapList.LoadMainMenu));
        yes.OnPress(() => onYes());
        no.OnPress(showButtons);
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
        else if (question.activeInHierarchy)
            showButtons();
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
        showButtons();
        tellStory.gameObject.SetActive(story.HasStory);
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

    void showButtons()
    {
        question.SetActive(false);
        panel.SetActive(true);
    }

    /// <summary> A match cannot be saved, so this could be a mistake. </summary>
    void ask(string title, Action action)
    {
        onYes = action;
        questionTitle.text = title;
        panel.SetActive(false);
        question.SetActive(true);
    }

    void show(Action page)
    {
        panel.SetActive(false);
        page();
    }
}
