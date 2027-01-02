using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
///     Tells what all keys and mouse buttons do. The player can click on a key,
///     and then press another one.
/// </summary>
public class ControlsPage : MonoBehaviour
{
    [SerializeField]
    TextMeshProUGUI message;

    [Header("Ready-made keys")]
    [Tooltip("Makes place for the question.")]
    [SerializeField]
    GameObject sets;

    [SerializeField]
    Button wasd;

    [SerializeField]
    GameObject wasdMark;

    [SerializeField]
    Button classic;

    [SerializeField]
    GameObject classicMark;

    [Header("When a key has another job")]
    [SerializeField]
    GameObject question;

    [SerializeField]
    Button swap;

    [SerializeField]
    Button keep;

    KeyButton[] keys;

    // Nothing when the player is not choosing a key.
    KeyButton asked;
    KeyCode wanted = KeyCode.None;

    void Awake()
    {
        keys = GetComponentsInChildren<KeyButton>(true);
        foreach (KeyButton key in keys)
            key.Setup(ask);

        wasd.OnPress(() => use(KeySet.Wasd));
        classic.OnPress(() => use(KeySet.Classic));
        swap.OnPress(() =>
        {
            GameKeys.Swap(asked.Key, wanted);
            Cancel();
        });
        keep.OnPress(() => Cancel());
    }

    void OnEnable() => showChoice(null);

    void OnDisable() => showChoice(null);

    void use(KeySet set)
    {
        GameKeys.Use(set);
        showChoice(null);
    }

    void ask(KeyButton key) => showChoice(key);

    /// <summary> Keep the key as it was. </summary>
    /// <returns> Whether the player was choosing one. </returns>
    public bool Cancel()
    {
        if (asked == null)
            return false;

        showChoice(null);
        return true;
    }

    /// <param name="key"> Waits for a new key, or nothing when we are done. </param>
    void showChoice(KeyButton key)
    {
        if (asked != null)
            asked.IsWaiting = false;
        asked = key;
        wanted = KeyCode.None;
        listen(key != null);

        sets.SetActive(true);
        question.SetActive(false);
        wasdMark.SetActive(GameKeys.IsUsing(KeySet.Wasd));
        classicMark.SetActive(GameKeys.IsUsing(KeySet.Classic));

        if (key == null)
        {
            message.text = "Click on a key to choose another one.";
            return;
        }

        key.IsWaiting = true;
        message.text =
            $"Press the new key to {describe(key.Key)}. Esc keeps the old one.";
    }

    static void listen(bool isOn)
    {
        GameKeys.IsChoosing = isOn;

        // Otherwise Enter and the arrows press the buttons of this page.
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = !isOn;
    }

    void Update()
    {
        if (asked == null || wanted != KeyCode.None)
            return;

        // The menu itself goes back with this one.
        KeyCode code = GameKeys.FindPressed();
        if (code == KeyCode.None || code == KeyCode.Escape)
            return;

        // That was a click on something else.
        if (code == KeyCode.Mouse0 || code == KeyCode.Mouse1)
            return;

        Choose(code);
    }

    /// <summary> The player pressed this one. </summary>
    public void Choose(KeyCode code)
    {
        GameKey key = asked.Key;
        if (!GameKeys.IsAllowed(key, code))
        {
            message.text =
                $"{GameKeys.GetName(code)} has its own use. Press another key.";
            return;
        }

        GameKey other = GameKeys.FindOther(key, code);
        if (other == GameKey.None)
        {
            GameKeys.Set(key, code);
            Cancel();
            return;
        }

        string name = GameKeys.GetName(code);
        if (!GameKeys.CanSwap(key, code))
        {
            message.text =
                $"{name} is the key to {describe(other)}. Press another key.";
            return;
        }

        wanted = code;
        listen(false);
        message.text = $"{name} is the key to {describe(other)}.";
        sets.SetActive(false);
        question.SetActive(true);
    }

    static string describe(GameKey key)
    {
        switch (key)
        {
            case GameKey.CameraUp:
                return "move the camera up";
            case GameKey.CameraLeft:
                return "move the camera to the left";
            case GameKey.CameraDown:
                return "move the camera down";
            case GameKey.CameraRight:
                return "move the camera to the right";
            case GameKey.Attack:
                return "attack on the way";
            case GameKey.Stop:
                return "stop";
            case GameKey.NextKind:
                return "give orders to one kind of the group";
            case GameKey.Line:
                return "stand in lines";
            case GameKey.Box:
                return "stand in a box";
            case GameKey.Spread:
                return "spread out";
            case GameKey.Split:
                return "split in two";
            case GameKey.Home:
                return "go to your base";
            case GameKey.Barracks:
                return "select the barracks";
            case GameKey.WizardHouse:
                return "select the wizard house";
            case GameKey.TrainFirst:
                return "train the first unit";
            case GameKey.TrainSecond:
                return "train the second unit";
            case GameKey.TrainThird:
                return "train the third unit";
            case GameKey.TrainFourth:
                return "train the fourth unit";
            case GameKey.Upgrade:
                return "upgrade a building";
            case GameKey.MakeGroup:
                return "make a group, together with a number";
            case GameKey.Sound:
                return "turn the sound on or off";
            case GameKey.Menu:
                return "open the menu";
            default:
                return key.ToString();
        }
    }
}
