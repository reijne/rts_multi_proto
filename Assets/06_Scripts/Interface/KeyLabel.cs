using TMPro;
using UnityEngine;

/// <summary>
///     Shows which key does something, also after the player chose another one.
/// </summary>
public class KeyLabel : MonoBehaviour
{
    [SerializeField]
    GameKey key;

    [SerializeField]
    TextMeshProUGUI text;

    [Tooltip("The picture around a long name gets wider. Can be nothing.")]
    [SerializeField]
    RectTransform cap;

    [SerializeField]
    float widthOfLetter = 40f;

    [SerializeField]
    float widthAround = 24f;

    public GameKey Key => key;

    void OnEnable()
    {
        GameKeys.OnChanged += show;
        show();
    }

    void OnDisable() => GameKeys.OnChanged -= show;

    public void Show(GameKey key)
    {
        this.key = key;
        show();
    }

    void show() => Show(GameKeys.Get(key));

    public void Show(KeyCode code)
    {
        float? angle = getAngle(code);
        text.text = angle == null ? GameKeys.GetName(code) : ">";
        text.rectTransform.localRotation = Quaternion.Euler(
            0f,
            0f,
            angle ?? 0f
        );

        if (cap != null)
            cap.sizeDelta = new Vector2(
                text.text.Length == 1
                    ? widthOfLetter
                    : widthAround + text.GetPreferredValues().x,
                cap.sizeDelta.y
            );
    }

    /// <summary> Which way an arrow points, or nothing for the other keys. </summary>
    static float? getAngle(KeyCode code)
    {
        switch (code)
        {
            case KeyCode.RightArrow:
                return 0f;
            case KeyCode.UpArrow:
                return 90f;
            case KeyCode.LeftArrow:
                return 180f;
            case KeyCode.DownArrow:
                return 270f;
            default:
                return null;
        }
    }
}
