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
    [SerializeField]
    OnOffButton fullScreen;

    [SerializeField]
    Button back;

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

        screenEdge.OnChanged += isOn => GameSettings.IsScreenEdgeOn = isOn;
        screenShake.OnChanged += isOn => GameSettings.IsScreenShakeOn = isOn;
        fullScreen.OnChanged += isOn => GameSettings.IsFullScreen = isOn;

        back.OnPress(Close);
    }

    public void Open()
    {
        cameraSpeed.minValue = GameSettings.SlowestCamera;
        cameraSpeed.maxValue = GameSettings.FastestCamera;

        show(volume, SoundPlayer.IsMuted ? 0f : GameSettings.Volume);
        show(voices, GameSettings.VoiceVolume);
        show(music, GameSettings.MusicVolume);
        show(nature, GameSettings.NatureVolume);
        show(cameraSpeed, GameSettings.CameraSpeed);

        screenEdge.Show(GameSettings.IsScreenEdgeOn);
        screenShake.Show(GameSettings.IsScreenShakeOn);
        fullScreen.Show(GameSettings.IsFullScreen);

        gameObject.SetActive(true);
    }

    public void Close()
    {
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
