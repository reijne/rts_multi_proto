using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
///     Everything that has a key. The numbers are saved in the prefabs, so a new
///     one gets the next number.
/// </summary>
public enum GameKey
{
    None = 0,

    CameraUp = 1,
    CameraLeft = 2,
    CameraDown = 3,
    CameraRight = 4,

    Attack = 5,
    Stop = 6,

    Home = 7,
    Barracks = 8,
    WizardHouse = 9,

    TrainFirst = 10,
    TrainSecond = 11,
    TrainThird = 12,
    TrainFourth = 13,
    Upgrade = 14,

    // Held while the player presses a number.
    MakeGroup = 15,
    Sound = 16,
    Menu = 17,

    NextKind = 18,

    Line = 19,
    Box = 20,
    Spread = 21,
    Split = 22,
}

/// <summary> The keys that belong together, as a start. </summary>
public enum KeySet
{
    /// <summary> The left hand moves the camera, like in a shooter. </summary>
    Wasd,

    /// <summary> The letters are for orders, like in older strategy games. </summary>
    Classic,
}

/// <summary>
///     The keys that the player chose, also for the next time.
/// </summary>
public static class GameKeys
{
    static readonly Dictionary<GameKey, KeyCode> wasd = new Dictionary<
        GameKey,
        KeyCode
    >
    {
        { GameKey.CameraUp, KeyCode.W },
        { GameKey.CameraLeft, KeyCode.A },
        { GameKey.CameraDown, KeyCode.S },
        { GameKey.CameraRight, KeyCode.D },
        { GameKey.Attack, KeyCode.R },
        { GameKey.Stop, KeyCode.G },
        { GameKey.Home, KeyCode.H },
        { GameKey.Barracks, KeyCode.F },
        { GameKey.WizardHouse, KeyCode.V },
        { GameKey.TrainFirst, KeyCode.Q },
        { GameKey.TrainSecond, KeyCode.E },
        { GameKey.TrainThird, KeyCode.R },
        { GameKey.TrainFourth, KeyCode.T },
        { GameKey.Upgrade, KeyCode.U },
        { GameKey.MakeGroup, makeGroup },
        { GameKey.Sound, KeyCode.M },
        { GameKey.Menu, KeyCode.F10 },
        { GameKey.NextKind, KeyCode.Tab },
        { GameKey.Line, KeyCode.Z },
        { GameKey.Box, KeyCode.X },
        { GameKey.Spread, KeyCode.C },
        { GameKey.Split, KeyCode.B },
    };

    // What is not in here is the same as in the other set.
    static readonly Dictionary<GameKey, KeyCode> classic = new Dictionary<
        GameKey,
        KeyCode
    >
    {
        { GameKey.CameraUp, KeyCode.UpArrow },
        { GameKey.CameraLeft, KeyCode.LeftArrow },
        { GameKey.CameraDown, KeyCode.DownArrow },
        { GameKey.CameraRight, KeyCode.RightArrow },
        { GameKey.Attack, KeyCode.A },
        { GameKey.Stop, KeyCode.S },
        { GameKey.WizardHouse, KeyCode.G },
        { GameKey.TrainSecond, KeyCode.W },
        { GameKey.TrainThird, KeyCode.E },
        { GameKey.TrainFourth, KeyCode.R },
        { GameKey.Split, KeyCode.V },
    };

    // Ctrl and a number can go to another tab of a browser.
    static KeyCode makeGroup =>
        Game.IsInBrowser ? KeyCode.LeftAlt : KeyCode.LeftControl;

    // The name on the key, when it is not the name that Unity gives it.
    static readonly Dictionary<KeyCode, string> names = new Dictionary<
        KeyCode,
        string
    >
    {
        { KeyCode.LeftControl, "Ctrl" },
        { KeyCode.LeftAlt, "Alt" },
        { KeyCode.UpArrow, "Up" },
        { KeyCode.DownArrow, "Down" },
        { KeyCode.LeftArrow, "Left" },
        { KeyCode.RightArrow, "Right" },
        { KeyCode.Return, "Enter" },
        { KeyCode.Backspace, "Back" },
        { KeyCode.Delete, "Del" },
        { KeyCode.Insert, "Ins" },
        { KeyCode.PageUp, "PgUp" },
        { KeyCode.PageDown, "PgDn" },
        { KeyCode.BackQuote, "`" },
        { KeyCode.Minus, "-" },
        { KeyCode.Equals, "=" },
        { KeyCode.LeftBracket, "[" },
        { KeyCode.RightBracket, "]" },
        { KeyCode.Backslash, "\\" },
        { KeyCode.Semicolon, ";" },
        { KeyCode.Quote, "'" },
        { KeyCode.Comma, "," },
        { KeyCode.Period, "." },
        { KeyCode.Slash, "/" },
        { KeyCode.KeypadPlus, "Num +" },
        { KeyCode.KeypadMinus, "Num -" },
        { KeyCode.KeypadMultiply, "Num *" },
        { KeyCode.KeypadDivide, "Num /" },
        { KeyCode.KeypadPeriod, "Num ." },
        { KeyCode.KeypadEnter, "Num Enter" },
        { KeyCode.Mouse2, "Wheel" },
        { KeyCode.Mouse3, "Mouse 4" },
        { KeyCode.Mouse4, "Mouse 5" },
    };

    // These always mean something else, so they can not get another job.
    static readonly HashSet<KeyCode> reserved = new HashSet<KeyCode>
    {
        KeyCode.None,
        KeyCode.Escape,
        KeyCode.Mouse0,
        KeyCode.Mouse1,
        KeyCode.LeftShift,
        KeyCode.RightShift,
        KeyCode.LeftControl,
        KeyCode.LeftAlt,
        KeyCode.LeftWindows,
        KeyCode.RightWindows,
        KeyCode.Menu,
        KeyCode.CapsLock,
        KeyCode.Numlock,
        KeyCode.Print,
        KeyCode.SysReq,
    };

    static readonly Dictionary<GameKey, KeyCode> chosen = load();

    const string prefix = "Key.";
    const string askedKey = "Key.IsChosen";

    static bool isChoosing = false;
    static int lastChoice = -1;

    /// <summary> The player has another key for something. </summary>
    public static event Action OnChanged;

    /// <summary> Whether the player told which set of keys they like. </summary>
    public static bool IsSetChosen => PlayerPrefs.GetInt(askedKey, 0) > 0;

    /// <summary>
    ///     While the player chooses a key it does nothing else, also not in the
    ///     other scripts that look at the same press.
    /// </summary>
    public static bool IsChoosing
    {
        get => isChoosing || lastChoice == Time.frameCount;
        set
        {
            if (isChoosing && !value)
                lastChoice = Time.frameCount;
            isChoosing = value;
        }
    }

    static Dictionary<GameKey, KeyCode> load()
    {
        var keys = new Dictionary<GameKey, KeyCode>();
        foreach (GameKey key in wasd.Keys)
            keys[key] = (KeyCode)
                PlayerPrefs.GetInt(prefix + key, (int)wasd[key]);

        return keys;
    }

    public static KeyCode Get(GameKey key) =>
        chosen.TryGetValue(key, out KeyCode code) ? code : KeyCode.None;

    public static KeyCode Get(GameKey key, KeySet set) =>
        set == KeySet.Classic && classic.TryGetValue(key, out KeyCode code)
            ? code
            : wasd[key];

    /// <summary> Pressed just now. </summary>
    public static bool IsPressed(GameKey key) =>
        !IsChoosing && Input.GetKeyDown(Get(key));

    public static bool IsHeld(GameKey key)
    {
        if (IsChoosing)
            return false;

        KeyCode code = Get(key);
        return Input.GetKey(code) || Input.GetKey(getTwin(code));
    }

    /// <summary> The same key at the other side of the keyboard. </summary>
    static KeyCode getTwin(KeyCode code) =>
        code == KeyCode.LeftControl
            ? KeyCode.RightControl
            : code == KeyCode.LeftAlt
                ? KeyCode.RightAlt
                : KeyCode.None;

    /// <summary>
    ///     Which way the player moves the camera, from -1 to 1. The arrows do
    ///     that as well, as long as they have no other job.
    /// </summary>
    public static Vector2 GetCameraDirection() =>
        new Vector2(
            getMove(GameKey.CameraRight, KeyCode.RightArrow)
                - getMove(GameKey.CameraLeft, KeyCode.LeftArrow),
            getMove(GameKey.CameraUp, KeyCode.UpArrow)
                - getMove(GameKey.CameraDown, KeyCode.DownArrow)
        );

    static float getMove(GameKey key, KeyCode arrow) =>
        IsHeld(key)
        || (!IsChoosing && Input.GetKey(arrow) && !chosen.ContainsValue(arrow))
            ? 1f
            : 0f;

    /// <summary> What is on the key, for the player. </summary>
    public static string GetName(GameKey key) => GetName(Get(key));

    public static string GetName(KeyCode code) =>
        names.TryGetValue(code, out string name)
            ? name
            : code.ToString().Replace("Keypad", "Num ");

    /// <summary>
    ///     Puts the name of a key in the place of its {Name}, and the four keys
    ///     of the camera in the place of {Camera}.
    /// </summary>
    public static string Fill(string text) =>
        Regex.Replace(
            text.Replace("{Camera}", getCameraNames()),
            @"\{(\w+)\}",
            match =>
                Enum.TryParse(match.Groups[1].Value, out GameKey key)
                    ? GetName(key)
                    : match.Value
        );

    static string getCameraNames() =>
        Get(GameKey.CameraUp) == KeyCode.UpArrow
            ? "the arrow keys"
            : "{CameraUp}, {CameraLeft}, {CameraDown} and {CameraRight}";

    /// <summary> Whether the player can choose this one. </summary>
    public static bool IsAllowed(GameKey key, KeyCode code)
    {
        // A press of Ctrl or Alt already changes what a click does.
        if (
            key == GameKey.MakeGroup
            && (code == KeyCode.LeftControl || code == KeyCode.LeftAlt)
        )
            return true;

        bool isNumber = code >= KeyCode.Alpha0 && code <= KeyCode.Alpha9;
        return !isNumber
            && !reserved.Contains(code)
            && code < KeyCode.Mouse5
            && getTwinned(code) == code;
    }

    /// <summary> The left one, for the keys that are there twice. </summary>
    static KeyCode getTwinned(KeyCode code) =>
        code == KeyCode.RightControl
            ? KeyCode.LeftControl
            : code == KeyCode.RightAlt || code == KeyCode.AltGr
                ? KeyCode.LeftAlt
                : code;

    /// <returns> The key that is pressed just now, or nothing. </returns>
    public static KeyCode FindPressed()
    {
        foreach (KeyCode code in Enum.GetValues(typeof(KeyCode)))
            if (code < KeyCode.Mouse5 && Input.GetKeyDown(code))
                return getTwinned(code);

        return KeyCode.None;
    }

    /// <returns> What else this key does at the same time, or nothing. </returns>
    public static GameKey FindOther(GameKey key, KeyCode code)
    {
        foreach (GameKey other in chosen.Keys)
            if (
                other != key
                && chosen[other] == code
                && isUsedTogether(key, other)
            )
                return other;

        return GameKey.None;
    }

    /// <summary>
    ///     A key can have one job for the units and one for the buildings,
    ///     because those are never selected together.
    /// </summary>
    static bool isUsedTogether(GameKey one, GameKey other) =>
        getUser(one) == User.Anybody
        || getUser(other) == User.Anybody
        || getUser(one) == getUser(other);

    enum User
    {
        Anybody,
        Units,
        Buildings,
    }

    static User getUser(GameKey key)
    {
        switch (key)
        {
            case GameKey.Attack:
            case GameKey.Stop:
            case GameKey.NextKind:
            case GameKey.Line:
            case GameKey.Box:
            case GameKey.Spread:
            case GameKey.Split:
                return User.Units;
            case GameKey.TrainFirst:
            case GameKey.TrainSecond:
            case GameKey.TrainThird:
            case GameKey.TrainFourth:
            case GameKey.Upgrade:
                return User.Buildings;
            default:
                return User.Anybody;
        }
    }

    public static void Set(GameKey key, KeyCode code)
    {
        chosen[key] = code;
        save();
    }

    /// <summary>
    ///     Whether everything on this key can go to the one that is free then.
    /// </summary>
    public static bool CanSwap(GameKey key, KeyCode code)
    {
        foreach (GameKey other in chosen.Keys)
            if (chosen[other] == code && !IsAllowed(other, Get(key)))
                return false;

        return true;
    }

    /// <summary> Everything on these two keys changes places. </summary>
    public static void Swap(GameKey key, KeyCode code)
    {
        KeyCode old = Get(key);
        foreach (GameKey other in new List<GameKey>(chosen.Keys))
            if (chosen[other] == code)
                chosen[other] = old;
            else if (chosen[other] == old)
                chosen[other] = code;

        save();
    }

    /// <summary> Forget what the player chose, and start with this set. </summary>
    public static void Use(KeySet set)
    {
        foreach (GameKey key in wasd.Keys)
            chosen[key] = Get(key, set);

        PlayerPrefs.SetInt(askedKey, 1);
        save();
    }

    /// <summary> Whether the player changed nothing in this set. </summary>
    public static bool IsUsing(KeySet set)
    {
        foreach (GameKey key in wasd.Keys)
            if (chosen[key] != Get(key, set))
                return false;

        return true;
    }

    static void save()
    {
        foreach (GameKey key in chosen.Keys)
            PlayerPrefs.SetInt(prefix + key, (int)chosen[key]);

        // A browser does not tell when the player closes the page.
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }
}
