#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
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
#else
    static int PageHasCursor() => 1;

    static int PageIsFullScreen() => 0;

    static void PageSetFullScreen(int isOn) { }
#endif

    /// <summary> False once the cursor left the page. </summary>
    public static bool HasCursor => PageHasCursor() == 1;

    /// <summary> Setting it only works right after a click or a key. </summary>
    public static bool IsFullScreen
    {
        get => PageIsFullScreen() == 1;
        set => PageSetFullScreen(value ? 1 : 0);
    }
}
