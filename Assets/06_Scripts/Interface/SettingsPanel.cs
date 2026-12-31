using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     Where the player changes the settings, in the main menu and during a match.
///     Everything works right away, so there is nothing to confirm.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField]
    Slider volume;

    [SerializeField]
    Slider voices;

    [SerializeField]
    Slider music;

    [SerializeField]
    Slider nature;

    [Header("Camera")]
    [SerializeField]
    Slider cameraSpeed;

    [SerializeField]
    OnOffButton screenEdge;

    [SerializeField]
    OnOffButton screenShake;

    [Header("Screen")]
    [Tooltip("Of the buttons and panels during a match.")]
    [SerializeField]
    Slider interfaceSize;

    [Tooltip("The arrows of the mouse, in the same order as in `GameCursor`.")]
    [SerializeField]
    PictureChoice arrow;

    [SerializeField]
    OnOffButton fullScreen;

    [Header("The pages")]
    [SerializeField]
    GameObject settingsPage;

    [SerializeField]
    Button back;

    [SerializeField]
    Button openControls;

    [Tooltip("Tells what all keys and mouse buttons do.")]
    [SerializeField]
    GameObject controlsPage;

    [SerializeField]
    Button backFromControls;

    [SerializeField]
    Button openCredits;

    [Tooltip("Tells who made the pictures, the letters and the sounds.")]
    [SerializeField]
    GameObject creditsPage;

    [SerializeField]
    Button backFromCredits;

    // We came here from the settings, so go back to those as well.
    bool isAfterSettings = false;

    bool wasFullScreen = false;

    /// <summary> The player is done here. </summary>
    public event Action OnClosed;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        connect(
            volume,
            value =>
            {
                GameSettings.Volume = value;
                SoundPlayer.IsMuted = false;
            }
        );
        connect(
            voices,
            value =>
            {
                GameSettings.VoiceVolume = value;

                // Let the player hear how loud that is.
                SoundPlayer.Say(Sound.FootmanOrderVoice);
            }
        );
        connect(music, value => GameSettings.MusicVolume = value);
        connect(nature, value => GameSettings.NatureVolume = value);
        connect(cameraSpeed, value => GameSettings.CameraSpeed = value);
        connect(interfaceSize, value => GameSettings.InterfaceSize = value);

        screenEdge.OnChanged += isOn => GameSettings.IsScreenEdgeOn = isOn;
        screenShake.OnChanged += isOn => GameSettings.IsScreenShakeOn = isOn;
        arrow.OnChanged += chosen => GameSettings.Arrow = chosen;
        fullScreen.OnChanged += isOn => GameSettings.IsFullScreen = isOn;

        back.OnPress(Close);
        backFromControls.OnPress(Close);
        backFromCredits.OnPress(Close);
        openControls.OnPress(() => showNextPage(controlsPage));
        openCredits.OnPress(() => showNextPage(creditsPage));
    }

    void Update()
    {
        // It takes a moment, and some keys leave full screen as well.
        if (wasFullScreen != GameSettings.IsFullScreen)
            showFullScreen();
    }

    public void Open()
    {
        cameraSpeed.minValue = GameSettings.SlowestCamera;
        cameraSpeed.maxValue = GameSettings.FastestCamera;
        interfaceSize.minValue = GameSettings.SmallestInterface;
        interfaceSize.maxValue = GameSettings.BiggestInterface;

        show(volume, SoundPlayer.IsMuted ? 0f : GameSettings.Volume);
        show(voices, GameSettings.VoiceVolume);
        show(music, GameSettings.MusicVolume);
        show(nature, GameSettings.NatureVolume);
        show(cameraSpeed, GameSettings.CameraSpeed);
        show(interfaceSize, GameSettings.InterfaceSize);

        screenEdge.Show(GameSettings.IsScreenEdgeOn);
        screenShake.Show(GameSettings.IsScreenShakeOn);
        arrow.Show(GameSettings.Arrow);
        showFullScreen();
        showPage(settingsPage);
    }

    void showFullScreen()
    {
        wasFullScreen = GameSettings.IsFullScreen;
        fullScreen.Show(wasFullScreen);
    }

    /// <summary> Go straight to the page with the controls. </summary>
    public void OpenControls() => showPage(controlsPage);

    void showNextPage(GameObject page)
    {
        showPage(page);
        isAfterSettings = true;
    }

    void showPage(GameObject page)
    {
        isAfterSettings = false;
        settingsPage.SetActive(page == settingsPage);
        controlsPage.SetActive(page == controlsPage);
        creditsPage.SetActive(page == creditsPage);
        gameObject.SetActive(true);
    }

    /// <summary> One page back, or away from here. </summary>
    public void Close()
    {
        if (isAfterSettings)
        {
            showPage(settingsPage);
            return;
        }

        PlayerPrefs.Save();
        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }

    static void connect(Slider slider, Action<float> change)
    {
        slider.onValueChanged.AddListener(value =>
        {
            change(value);
            showPercentage(slider);
        });
    }

    /// <summary> Move the slider, without changing the setting itself. </summary>
    static void show(Slider slider, float value)
    {
        slider.SetValueWithoutNotify(value);
        showPercentage(slider);
    }

    static void showPercentage(Slider slider) =>
        slider.GetComponentInChildren<TextMeshProUGUI>(true).text =
            $"{Mathf.RoundToInt(slider.value * 100f)}%";
}
