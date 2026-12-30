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
#else
    static int PageHasCursor() => 1;

    static int PageIsFullScreen() => 0;

    static void PageSetFullScreen(int isOn) { }

    static void PageOpen(string url) => Application.OpenURL(url);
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
}
