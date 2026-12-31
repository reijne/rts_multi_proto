#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using UnityEngine;
#endif

/// <summary>
///     What the page around the game knows, and Unity does not tell us.
/// </summary>
public static class BrowserPage
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern int PageHasCursor();

    [DllImport("__Internal")]
    static extern int PageIsFullScreen();

    [DllImport("__Internal")]
    static extern void PageSetFullScreen(int isOn);

    [DllImport("__Internal")]
    static extern void PageOpen(string url);

    [DllImport("__Internal")]
    static extern int PageShowCrown(float x, float y, float size);

    [DllImport("__Internal")]
    static extern void PageHideCrown();
#else
    static int PageHasCursor() => 1;

    static int PageIsFullScreen() => 0;

    static void PageSetFullScreen(int isOn) { }

    static void PageOpen(string url) => Application.OpenURL(url);

    static int PageShowCrown(float x, float y, float size) => 0;

    static void PageHideCrown() { }
#endif

    /// <summary> False once the cursor left the page. </summary>
    public static bool HasCursor => PageHasCursor() == 1;

    /// <summary> Setting it only works right after a click or a key. </summary>
    public static bool IsFullScreen
    {
        get => PageIsFullScreen() == 1;
        set => PageSetFullScreen(value ? 1 : 0);
    }

    /// <summary> Open another page, in a new tab. </summary>
    public static void Open(string url) => PageOpen(url);

    /// <summary>
    ///     Show the crown of the page above the game, that also turns while the
    ///     game stands still.
    /// </summary>
    /// <param name="x"> The middle, as a part of the width of the game. </param>
    /// <param name="y"> The middle, as a part of the height, from the top. </param>
    /// <param name="size"> As a part of the height. </param>
    /// <returns> Whether the page has one. </returns>
    public static bool ShowCrown(float x, float y, float size) =>
        PageShowCrown(x, y, size) == 1;

    public static void HideCrown() => PageHideCrown();
}
