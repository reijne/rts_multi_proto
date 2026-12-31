using UnityEngine;

/// <summary>
///     What the player chose in the settings menu, also for the next time.
/// </summary>
public static class GameSettings
{
    static readonly Setting volume = new Setting("Sound.Volume", 1f);
    static readonly Setting voices = new Setting("Sound.Voices", 1f);
    static readonly Setting music = new Setting("Sound.Music", 1f);
    static readonly Setting nature = new Setting("Sound.Nature", 1f);
    static readonly Setting interfaceSize = new Setting("Interface.Size", 1f);
    static readonly Setting arrow = new Setting("Interface.Arrow", 0f);
    static readonly Setting cameraSpeed = new Setting("Camera.Speed", 1f);
    static readonly Setting screenEdge = new Setting("Camera.ScreenEdge", 1f);
    static readonly Setting screenShake = new Setting("Camera.Shake", 1f);

    public const float SlowestCamera = 0.5f;
    public const float FastestCamera = 2f;

    public const float SmallestInterface = 0.75f;
    public const float BiggestInterface = 1.25f;

    /// <summary> Of everything together, from 0 to 1. </summary>
    public static float Volume
    {
        get => volume.Value;
        set
        {
            volume.Value = value;
            SoundPlayer.UpdateVolume();
        }
    }

    /// <summary> Of the voices, on top of the volume of everything. </summary>
    public static float VoiceVolume
    {
        get => voices.Value;
        set => voices.Value = value;
    }

    /// <summary> Of the music, on top of the volume of everything. </summary>
    public static float MusicVolume
    {
        get => music.Value;
        set => music.Value = value;
    }

    /// <summary> Of the birds and the river, on top of the volume of everything. </summary>
    public static float NatureVolume
    {
        get => nature.Value;
        set => nature.Value = value;
    }

    /// <summary> How fast the camera moves, where 1 is the normal speed. </summary>
    public static float CameraSpeed
    {
        get => cameraSpeed.Value;
        set =>
            cameraSpeed.Value = Mathf.Clamp(
                value,
                SlowestCamera,
                FastestCamera
            );
    }

    /// <summary> How big the buttons and panels are, where 1 is normal. </summary>
    public static float InterfaceSize
    {
        get => interfaceSize.Value;
        set =>
            interfaceSize.Value = Mathf.Clamp(
                value,
                SmallestInterface,
                BiggestInterface
            );
    }

    /// <summary> Which of the arrows the mouse is, counted from 0. </summary>
    public static int Arrow
    {
        get => Mathf.RoundToInt(arrow.Value);
        set => arrow.Value = value;
    }

    /// <summary> Whether the camera moves when the cursor is at the edge. </summary>
    public static bool IsScreenEdgeOn
    {
        get => screenEdge.IsOn;
        set => screenEdge.IsOn = value;
    }

    /// <summary> Whether the camera shakes, for example when a golem walks. </summary>
    public static bool IsScreenShakeOn
    {
        get => screenShake.IsOn;
        set => screenShake.IsOn = value;
    }

    /// <summary> Unity remembers this one by itself. </summary>
    public static bool IsFullScreen
    {
        get => Game.IsInBrowser ? BrowserPage.IsFullScreen : Screen.fullScreen;
        set
        {
            // The page decides how big the game is, when it is not full screen.
            if (Game.IsInBrowser)
            {
                BrowserPage.IsFullScreen = value;
                return;
            }

            float size = value ? 1f : windowSize;
            Screen.SetResolution(
                Mathf.RoundToInt(Display.main.systemWidth * size),
                Mathf.RoundToInt(Display.main.systemHeight * size),
                value
                    ? FullScreenMode.FullScreenWindow
                    : FullScreenMode.Windowed
            );
        }
    }

    // A window that is a part of the screen, so its edges are always visible.
    const float windowSize = 0.75f;

    /// <summary>
    ///     How loud a slider from 0 to 1 sounds. We hear small steps better when
    ///     it is soft, so halfway is a quarter of the strength.
    /// </summary>
    public static float ToLoudness(float volume) => volume * volume;

    /// <summary> One number that is saved on this computer. </summary>
    class Setting
    {
        readonly string key;
        float value;

        public Setting(string key, float normal)
        {
            this.key = key;
            value = PlayerPrefs.GetFloat(key, normal);
        }

        public float Value
        {
            get => value;
            set
            {
                this.value = value;
                PlayerPrefs.SetFloat(key, value);
            }
        }

        public bool IsOn
        {
            get => value > 0f;
            set => Value = value ? 1f : 0f;
        }
    }
}
