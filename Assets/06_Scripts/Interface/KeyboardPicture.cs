using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     A keyboard that shows what the keys of a set are for, in colors.
/// </summary>
public class KeyboardPicture : MonoBehaviour
{
    [Serializable]
    class Cap
    {
        public KeyCode code;
        public Graphic color;

        [Tooltip("The lower half, for a key with two jobs.")]
        public Graphic half;
    }

    [SerializeField]
    KeySet set;

    [SerializeField]
    Cap[] caps;

    [Header("Colors")]
    [SerializeField]
    Color camera = Color.blue;

    [SerializeField]
    Color units = Color.red;

    [SerializeField]
    Color buildings = Color.yellow;

    void Start()
    {
        foreach (Cap cap in caps)
        {
            cap.color.enabled = false;
            cap.half.enabled = false;

            foreach (GameKey key in Enum.GetValues(typeof(GameKey)))
                if (
                    getColor(key) is Color color
                    && GameKeys.Get(key, set) == cap.code
                )
                    paint(cap.color.enabled ? cap.half : cap.color, color);
        }
    }

    static void paint(Graphic part, Color color)
    {
        part.color = color;
        part.enabled = true;
    }

    /// <returns> Nothing for the keys that are not worth a color. </returns>
    Color? getColor(GameKey key)
    {
        switch (key)
        {
            case GameKey.CameraUp:
            case GameKey.CameraLeft:
            case GameKey.CameraDown:
            case GameKey.CameraRight:
                return camera;
            case GameKey.Attack:
            case GameKey.Stop:
            case GameKey.NextKind:
            case GameKey.Line:
            case GameKey.Box:
            case GameKey.Spread:
            case GameKey.Split:
                return units;
            case GameKey.Home:
            case GameKey.Barracks:
            case GameKey.WizardHouse:
            case GameKey.TrainFirst:
            case GameKey.TrainSecond:
            case GameKey.TrainThird:
            case GameKey.TrainFourth:
            case GameKey.Upgrade:
                return buildings;
            default:
                return null;
        }
    }
}
